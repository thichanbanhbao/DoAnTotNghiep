using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text;
using JobMarket.BLL.Services;
using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using JobMarket.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Controllers
{
    /// <summary>
    /// ATS cho nhà tuyển dụng: Kanban kéo-thả, đặt lịch phỏng vấn, xuất danh sách, dashboard HR.
    /// </summary>
    public class AtsController : Controller
    {
        private static readonly string[] Stages = { "Pending", "Reviewed", "Interviewing", "Accepted", "Rejected" };

        // Cache điểm AI theo job (30 phút) để Kanban/Export dùng lại, tránh gọi Python nhiều lần
        private static readonly ConcurrentDictionary<int, (DateTime At, List<MatchingResult> Results)> AiCache = new();

        private readonly JobMarketDbContext _context;
        private readonly ApplicationService _applicationService;
        private readonly NotificationService _notificationService;
        private readonly EmailService _emailService;
        private readonly AIService _aiService;
        private readonly ILogger<AtsController> _logger;
        private readonly JobMarket.Web.Services.AuditService _audit;

        public AtsController(
            JobMarketDbContext context,
            ApplicationService applicationService,
            NotificationService notificationService,
            EmailService emailService,
            AIService aiService,
            ILogger<AtsController> logger,
            JobMarket.Web.Services.AuditService audit)
        {
            _audit = audit;
            _context = context;
            _applicationService = applicationService;
            _notificationService = notificationService;
            _emailService = emailService;
            _aiService = aiService;
            _logger = logger;
        }

        private int GetCurrentUserId()
        {
            var claim = User.FindFirst("UserID");
            return claim != null && int.TryParse(claim.Value, out var id) ? id : 0;
        }

        // ================== KANBAN ==================

        [HttpGet]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> Board(int id)
        {
            var userId = GetCurrentUserId();
            var job = await _context.Jobs.AsNoTracking()
                .FirstOrDefaultAsync(j => j.JobID == id && j.Company.UserID == userId);
            if (job == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy tin tuyển dụng hoặc bạn không có quyền truy cập.";
                return RedirectToAction("Posted", "Job");
            }

            var apps = await _context.Applications.AsNoTracking()
                .Include(a => a.User).Include(a => a.Resume)
                .Where(a => a.JobID == id)
                .OrderByDescending(a => a.AppliedAt)
                .ToListAsync();

            var appIds = apps.Select(a => a.ApplicationID).ToList();
            var schedules = await _context.InterviewSchedules.AsNoTracking()
                .Where(s => appIds.Contains(s.ApplicationID) && s.Status == "Scheduled")
                .ToListAsync();

            var premium = (await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserID == userId))?.HasActivePremium ?? false;

            var model = new AtsBoardViewModel
            {
                JobId = job.JobID,
                JobTitle = job.Title,
                IsPremium = premium,
                Cards = apps.Select(a => new AtsCardViewModel
                {
                    ApplicationId = a.ApplicationID,
                    UserId = a.UserID,
                    FullName = a.User.FullName,
                    Email = a.User.Email,
                    Phone = a.User.Phone ?? "",
                    AppliedAt = a.AppliedAt,
                    Status = Stages.Contains(a.Status) ? a.Status : "Pending",
                    CoverLetter = a.CoverLetter ?? "",
                    IsAutoApplied = a.IsAutoApplied,
                    ResumeUrl = a.Resume != null
                        ? (string.IsNullOrEmpty(a.Resume.FileUrl) ? $"/CV/View/{a.Resume.ResumeID}?jobId={a.JobID}" : a.Resume.FileUrl)
                        : null,
                    NextInterview = schedules.Where(s => s.ApplicationID == a.ApplicationID)
                        .OrderBy(s => s.ScheduledAt).Select(s => (DateTime?)s.ScheduledAt).FirstOrDefault()
                }).ToList()
            };

            // Điểm AI đã có trong cache (chỉ hiển thị cho tài khoản Pro còn hạn)
            if (premium && AiCache.TryGetValue(id, out var cached) && DateTime.Now - cached.At < TimeSpan.FromMinutes(30))
            {
                foreach (var r in cached.Results)
                {
                    var card = model.Cards.FirstOrDefault(c => c.ApplicationId == r.id);
                    if (card != null) ApplyAiInsight(card, r);
                }
                // HR thường lọc theo AI: xếp ứng viên điểm cao lên đầu mỗi cột
                model.Cards = model.Cards.OrderByDescending(c => c.AiScore ?? -1).ThenByDescending(c => c.AppliedAt).ToList();
            }

            return View(model);
        }

        private static double? DetailPct(Dictionary<string, double>? d, string key)
        {
            if (d == null || !d.TryGetValue(key, out var v)) return null;
            return Math.Round(Math.Clamp(v, 0, 1) * 100);
        }

        private static void ApplyAiInsight(AtsCardViewModel card, MatchingResult r)
        {
            card.AiScore = Math.Round(r.score);
            card.AiTier = r.tier;
            card.Skills = r.matched_skills.Take(6).ToList();
            card.MissingSkills = r.missing_skills.Take(5).ToList();
            card.SkillPct = DetailPct(r.details, "Skill Ratio");
            card.ExpPct = DetailPct(r.details, "Exp Ratio");
            card.EduPct = DetailPct(r.details, "Edu Ratio");
            card.SemPct = DetailPct(r.details, "Semantic Cosine");
        }

        [HttpPost]
        [Authorize(Roles = "Employer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkReviewed(int applicationId)
        {
            try
            {
                var userId = GetCurrentUserId();
                var app = await _context.Applications.AsNoTracking()
                    .FirstOrDefaultAsync(a => a.ApplicationID == applicationId && a.Job.Company.UserID == userId);
                if (app == null)
                    return Json(new { success = false, changed = false, message = "Bạn không có quyền với hồ sơ này." });

                // Chỉ tự động nhảy sang "Đã xem" khi hồ sơ đang ở "Chờ duyệt" (Pending).
                // Tuyệt đối không ghi đè các vòng sau (Phỏng vấn, Trúng tuyển, Từ chối).
                if (!string.Equals(app.Status, "Pending", StringComparison.OrdinalIgnoreCase))
                    return Json(new { success = true, changed = false, status = app.Status });

                var ok = await _applicationService.UpdateStatusAsync(applicationId, "Reviewed");
                if (ok) await _audit.LogAsync("Xem CV ứng viên", "Application", $"Hồ sơ #{applicationId} tự động chuyển Pending → Reviewed");
                return Json(new { success = ok, changed = ok, status = ok ? "Reviewed" : app.Status });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ATS MarkReviewed failed");
                return Json(new { success = false, changed = false });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Employer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Move(int applicationId, string status)
        {
            try
            {
                if (!Stages.Contains(status))
                    return Json(new { success = false, message = "Trạng thái không hợp lệ." });

                var userId = GetCurrentUserId();
                if (!await OwnsApplicationAsync(applicationId, userId))
                    return Json(new { success = false, message = "Bạn không có quyền với hồ sơ này." });

                var ok = await _applicationService.UpdateStatusAsync(applicationId, status);
                if (ok) await _audit.LogAsync("Đổi trạng thái ứng viên", "Application", $"Hồ sơ #{applicationId} → {status}");
                return Json(new { success = ok, message = ok ? "Đã cập nhật trạng thái." : "Không tìm thấy hồ sơ." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ATS Move failed");
                return Json(new { success = false, message = "Không thể thực hiện thao tác lúc này. Vui lòng thử lại." });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Employer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ScoreAI(int jobId)
        {
            try
            {
                var userId = GetCurrentUserId();
                var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserID == userId);
                if (user == null || !user.HasActivePremium)
                    return Json(new { success = false, requirePremium = true, message = "Tính năng AI Lọc & Chấm điểm CV chỉ dành cho gói Business Elite. Vui lòng nâng cấp để sử dụng." });

                var results = await ComputeAiAsync(jobId, userId);
                if (results == null)
                    return Json(new { success = false, message = "Không tìm thấy tin tuyển dụng." });
                if (results.Count == 0)
                    return Json(new { success = false, message = "Không thể phân tích dữ liệu AI lúc này." });

                return Json(new
                {
                    success = true,
                    results = results.Select(r =>
                    {
                        var c = new AtsCardViewModel();
                        ApplyAiInsight(c, r);
                        return new
                        {
                            id = r.id,
                            score = c.AiScore,
                            tier = c.AiTier,
                            skills = c.Skills,
                            missing = c.MissingSkills,
                            skillPct = c.SkillPct,
                            expPct = c.ExpPct,
                            eduPct = c.EduPct,
                            semPct = c.SemPct
                        };
                    })
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ATS ScoreAI failed");
                return Json(new { success = false, message = "Không thể phân tích AI lúc này." });
            }
        }

        // ================== LỊCH PHỎNG VẤN ==================

        public class ScheduleRequest
        {
            public int ApplicationId { get; set; }
            public DateTime ScheduledAt { get; set; }
            public string Mode { get; set; } = "Online";
            public string? LocationOrLink { get; set; }
            public string? Note { get; set; }
        }

        [HttpPost]
        [Authorize(Roles = "Employer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Schedule([FromBody] ScheduleRequest req)
        {
            try
            {
                if (req == null) return Json(new { success = false, message = "Dữ liệu không hợp lệ." });
                if (req.Mode != "Online" && req.Mode != "Offline")
                    return Json(new { success = false, message = "Hình thức phỏng vấn không hợp lệ." });
                if (req.ScheduledAt <= DateTime.Now)
                    return Json(new { success = false, message = "Thời gian phỏng vấn phải ở tương lai." });
                var place = req.LocationOrLink?.Trim();
                if (string.IsNullOrEmpty(place))
                    return Json(new { success = false, message = req.Mode == "Online" ? "Vui lòng nhập link họp." : "Vui lòng nhập địa điểm." });
                if (place.Length > 500 || (req.Note?.Length ?? 0) > 1000)
                    return Json(new { success = false, message = "Nội dung quá dài." });
                if (req.Mode == "Online" &&
                    !(Uri.TryCreate(place, UriKind.Absolute, out var meetUri) && (meetUri.Scheme == "http" || meetUri.Scheme == "https")))
                    return Json(new { success = false, message = "Link họp phải bắt đầu bằng http:// hoặc https://" });

                var userId = GetCurrentUserId();
                var app = await _context.Applications
                    .Include(a => a.User).Include(a => a.Job).ThenInclude(j => j.Company)
                    .FirstOrDefaultAsync(a => a.ApplicationID == req.ApplicationId && a.Job.Company.UserID == userId);
                if (app == null)
                    return Json(new { success = false, message = "Bạn không có quyền với hồ sơ này." });

                var schedule = new InterviewSchedule
                {
                    ApplicationID = app.ApplicationID,
                    ScheduledAt = req.ScheduledAt,
                    Mode = req.Mode,
                    LocationOrLink = place,
                    Note = string.IsNullOrWhiteSpace(req.Note) ? null : req.Note.Trim(),
                    Status = "Scheduled",
                    CreatedAt = DateTime.Now
                };
                _context.InterviewSchedules.Add(schedule);
                app.Status = "Interviewing";
                await _context.SaveChangesAsync();
                await _audit.LogAsync("Đặt lịch phỏng vấn", "InterviewSchedule", $"Hồ sơ #{app.ApplicationID} lúc {req.ScheduledAt:dd/MM/yyyy HH:mm}");

                var when = req.ScheduledAt.ToString("HH:mm 'ngày' dd/MM/yyyy", CultureInfo.InvariantCulture);
                var jobTitle = app.Job.Title;
                var company = app.Job.Company.CompanyName;

                await _notificationService.CreateNotificationAsync(
                    app.UserID,
                    "📅 Bạn có lịch phỏng vấn mới",
                    $"{WebUtility.HtmlEncode(company)} mời bạn phỏng vấn vị trí <strong>{WebUtility.HtmlEncode(jobTitle)}</strong> lúc <strong>{when}</strong> ({(req.Mode == "Online" ? "Online" : "Trực tiếp")}).",
                    "/Job/Applied");

                if (!string.IsNullOrWhiteSpace(app.User?.Email))
                {
                    var body = AtsEmailTemplates.InterviewEmail(app.User!.FullName, company, jobTitle,
                        req.ScheduledAt, req.Mode, place, schedule.Note);
                    var ics = AtsEmailTemplates.BuildIcs($"itv-{schedule.InterviewScheduleID}-{app.ApplicationID}@jobmarket",
                        $"Phỏng vấn {jobTitle} - {company}", req.ScheduledAt, 60, place, schedule.Note, company);
                    await _emailService.SendEmailAsync(app.User.Email,
                        $"[JobMarket] Lịch phỏng vấn vị trí {jobTitle} tại {company}", body,
                        "phong-van.ics", Encoding.UTF8.GetBytes(ics), "text/calendar");
                }

                return Json(new
                {
                    success = true,
                    formattedTime = req.ScheduledAt.ToString("HH:mm dd/MM/yyyy", CultureInfo.InvariantCulture),
                    message = "Đã đặt lịch phỏng vấn và gửi thông báo cho ứng viên."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ATS Schedule failed");
                return Json(new { success = false, message = "Không thể đặt lịch lúc này. Vui lòng thử lại." });
            }
        }

        [HttpGet]
        [Authorize(Roles = "Candidate")]
        public async Task<IActionResult> MyInterviews()
        {
            var userId = GetCurrentUserId();
            var list = await _context.InterviewSchedules.AsNoTracking()
                .Where(s => s.Application.UserID == userId && s.Status == "Scheduled" && s.ScheduledAt >= DateTime.Now.AddHours(-2))
                .OrderBy(s => s.ScheduledAt)
                .Select(s => new InterviewItemViewModel
                {
                    JobId = s.Application.JobID,
                    JobTitle = s.Application.Job.Title,
                    CompanyName = s.Application.Job.Company.CompanyName,
                    ScheduledAt = s.ScheduledAt,
                    Mode = s.Mode,
                    LocationOrLink = s.LocationOrLink ?? "",
                    Note = s.Note ?? ""
                }).ToListAsync();
            return PartialView("_MyInterviews", list);
        }

        // ================== XUẤT DANH SÁCH ==================

        [HttpGet]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> Export(int id, string format = "csv")
        {
            var userId = GetCurrentUserId();
            var job = await _context.Jobs.AsNoTracking()
                .FirstOrDefaultAsync(j => j.JobID == id && j.Company.UserID == userId);
            if (job == null) return NotFound();

            var apps = await _context.Applications.AsNoTracking()
                .Include(a => a.User)
                .Where(a => a.JobID == id)
                .OrderByDescending(a => a.AppliedAt).ToListAsync();

            var premium = (await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserID == userId))?.HasActivePremium ?? false;
            Dictionary<int, MatchingResult> ai = new();
            if (premium && AiCache.TryGetValue(id, out var cached) && DateTime.Now - cached.At < TimeSpan.FromMinutes(30))
                ai = cached.Results.ToDictionary(r => r.id, r => r);

            string Label(string s) => s switch
            {
                "Pending" => "Chờ duyệt",
                "Reviewed" => "Đã xem",
                "Interviewing" => "Phỏng vấn",
                "Accepted" => "Trúng tuyển",
                "Rejected" => "Từ chối",
                _ => s
            };

            var sb = new StringBuilder();
            sb.AppendLine("STT,Họ tên,Email,Số điện thoại,Ngày ứng tuyển,Trạng thái,Điểm AI (%),Kỹ năng khớp,Kỹ năng thiếu");
            int i = 1;
            foreach (var a in apps)
            {
                ai.TryGetValue(a.ApplicationID, out var r);
                sb.AppendLine(string.Join(",",
                    i++.ToString(),
                    Csv(a.User.FullName), Csv(a.User.Email), Csv(a.User.Phone ?? ""),
                    a.AppliedAt.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                    Csv(Label(a.Status)),
                    r != null ? Math.Round(r.score).ToString(CultureInfo.InvariantCulture) : "",
                    Csv(r != null ? string.Join("; ", r.matched_skills) : ""),
                    Csv(r != null ? string.Join("; ", r.missing_skills) : "")));
            }

            if (format == "xlsx")
            {
                var rows = apps.Select((a, idx) =>
                {
                    ai.TryGetValue(a.ApplicationID, out var r);
                    return (IReadOnlyList<object?>)new object?[]
                    {
                        idx + 1, a.User.FullName, a.User.Email, a.User.Phone ?? "",
                        a.AppliedAt.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture), Label(a.Status),
                        r != null ? (object)Math.Round(r.score) : "",
                        r != null ? string.Join("; ", r.matched_skills) : "",
                        r != null ? string.Join("; ", r.missing_skills) : ""
                    };
                }).ToList();
                var xlsx = JobMarket.Web.Services.XlsxWriter.Build("Ứng viên",
                    new[] { "STT", "Họ tên", "Email", "Số điện thoại", "Ngày ứng tuyển", "Trạng thái", "Điểm AI (%)", "Kỹ năng khớp", "Kỹ năng thiếu" }, rows);
                return File(xlsx, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"ung-vien-job-{id}-{DateTime.Now:yyyyMMdd}.xlsx");
            }

            var bytes = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", $"ung-vien-job-{id}-{DateTime.Now:yyyyMMdd}.csv");
        }

        /// <summary>Chống CSV/Formula injection và escape theo RFC 4180.</summary>
        private static string Csv(string value)
        {
            value ??= "";
            if (value.Length > 0 && "=+-@\t\r".Contains(value[0])) value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        // ================== SO SÁNH ỨNG VIÊN ==================

        [HttpGet]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> Compare(int jobId, string? ids)
        {
            var userId = GetCurrentUserId();
            var job = await _context.Jobs.AsNoTracking()
                .FirstOrDefaultAsync(j => j.JobID == jobId && j.Company.UserID == userId);
            if (job == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy tin tuyển dụng hoặc bạn không có quyền truy cập.";
                return RedirectToAction("Posted", "Job");
            }

            var idList = (ids ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => int.TryParse(s, out var n) ? n : 0).Where(n => n > 0).Distinct().Take(3).ToList();
            if (idList.Count < 2)
            {
                TempData["ErrorMessage"] = "Vui lòng chọn từ 2 đến 3 ứng viên để so sánh.";
                return RedirectToAction("Board", new { id = jobId });
            }

            var apps = await _context.Applications.AsNoTracking()
                .Include(a => a.User).Include(a => a.Resume)
                .Where(a => a.JobID == jobId && idList.Contains(a.ApplicationID)).ToListAsync();
            if (apps.Count < 2)
            {
                TempData["ErrorMessage"] = "Không đủ hồ sơ hợp lệ để so sánh.";
                return RedirectToAction("Board", new { id = jobId });
            }

            var itv = await _context.InterviewSchedules.AsNoTracking()
                .Where(s => idList.Contains(s.ApplicationID) && s.Status == "Scheduled").ToListAsync();
            var premium = (await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserID == userId))?.HasActivePremium ?? false;
            AiCache.TryGetValue(jobId, out var cached);
            var aiOk = premium && cached.Results != null && DateTime.Now - cached.At < TimeSpan.FromMinutes(30);

            var model = new AtsCompareViewModel
            {
                JobId = jobId,
                JobTitle = job.Title,
                Candidates = idList.Select(i => apps.FirstOrDefault(a => a.ApplicationID == i)).Where(a => a != null).Select(a =>
                {
                    var r = (aiOk && cached.Results != null) ? cached.Results.FirstOrDefault(x => x.id == a!.ApplicationID) : null;
                    return new AtsCompareItem
                    {
                        ApplicationId = a!.ApplicationID,
                        FullName = a.User.FullName,
                        Email = a.User.Email,
                        Phone = a.User.Phone ?? "",
                        AppliedAt = a.AppliedAt,
                        Status = a.Status,
                        CoverLetter = a.CoverLetter ?? "",
                        ResumeUrl = a.Resume != null
                            ? (string.IsNullOrEmpty(a.Resume.FileUrl) ? $"/CV/View/{a.Resume.ResumeID}?jobId={a.JobID}" : a.Resume.FileUrl)
                            : null,
                        AiScore = r != null ? Math.Round(r.score) : null,
                        Matched = r?.matched_skills ?? new List<string>(),
                        Missing = r?.missing_skills ?? new List<string>(),
                        NextInterview = itv.Where(s => s.ApplicationID == a.ApplicationID).OrderBy(s => s.ScheduledAt)
                            .Select(s => (DateTime?)s.ScheduledAt).FirstOrDefault()
                    };
                }).ToList()
            };
            return View(model);
        }

        // ================== DASHBOARD HR ==================

        [HttpGet]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> DashboardData()
        {
            var userId = GetCurrentUserId();
            var jobs = _context.Jobs.AsNoTracking().Where(j => j.Company.UserID == userId);
            var apps = _context.Applications.AsNoTracking().Where(a => a.Job.Company.UserID == userId);

            var totalJobs = await jobs.CountAsync();
            var activeJobs = await jobs.CountAsync(j => j.Status == "Active");
            var byStatus = await apps.GroupBy(a => a.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
            int C(string s) => byStatus.FirstOrDefault(x => x.Key == s)?.Count ?? 0;

            var total = byStatus.Sum(x => x.Count);
            var reviewedPlus = total - C("Pending");              // đã được xem xét (kể cả bị từ chối)
            var interviewPlus = C("Interviewing") + C("Accepted"); // vào vòng phỏng vấn trở lên
            var accepted = C("Accepted");
            double Rate(int a, int b) => b == 0 ? 0 : Math.Round(a * 100.0 / b, 1);

            var since = DateTime.Today.AddDays(-6);
            var daily = await apps.Where(a => a.AppliedAt >= since)
                .GroupBy(a => a.AppliedAt.Date).Select(g => new { Day = g.Key, Count = g.Count() }).ToListAsync();
            var days = Enumerable.Range(0, 7).Select(d => since.AddDays(d)).ToList();

            var newCandidates = await apps.CountAsync(a => a.AppliedAt >= DateTime.Now.AddDays(-7));
            var upcoming = await _context.InterviewSchedules.AsNoTracking()
                .CountAsync(s => s.Application.Job.Company.UserID == userId && s.Status == "Scheduled" && s.ScheduledAt >= DateTime.Now);

            var topJobs = await jobs.Select(j => new { j.Title, Count = j.Applications.Count })
                .OrderByDescending(x => x.Count).Take(5).ToListAsync();

            return Json(new
            {
                totalJobs,
                activeJobs,
                totalApplicants = total,
                newCandidates7d = newCandidates,
                upcomingInterviews = upcoming,
                funnel = new
                {
                    labels = new[] { "Ứng tuyển", "Đã xem", "Phỏng vấn", "Trúng tuyển" },
                    values = new[] { total, reviewedPlus, interviewPlus, accepted },
                    rates = new[] { 100.0, Rate(reviewedPlus, total), Rate(interviewPlus, reviewedPlus), Rate(accepted, interviewPlus) }
                },
                status = new
                {
                    labels = new[] { "Chờ duyệt", "Đã xem", "Phỏng vấn", "Trúng tuyển", "Từ chối" },
                    values = new[] { C("Pending"), C("Reviewed"), C("Interviewing"), C("Accepted"), C("Rejected") }
                },
                daily = new
                {
                    labels = days.Select(d => d.ToString("dd/MM")).ToArray(),
                    values = days.Select(d => daily.FirstOrDefault(x => x.Day == d)?.Count ?? 0).ToArray()
                },
                topJobs = new
                {
                    labels = topJobs.Select(t => t.Title).ToArray(),
                    values = topJobs.Select(t => t.Count).ToArray()
                }
            });
        }

        // ================== HELPERS ==================

        private async Task<bool> OwnsApplicationAsync(int applicationId, int userId)
        {
            return await _context.Applications.AsNoTracking()
                .AnyAsync(a => a.ApplicationID == applicationId && a.Job.Company.UserID == userId);
        }

        /// <summary>Trả null nếu không sở hữu job; danh sách rỗng nếu AI lỗi.</summary>
        private async Task<List<MatchingResult>?> ComputeAiAsync(int jobId, int userId)
        {
            var job = await _context.Jobs.AsNoTracking()
                .FirstOrDefaultAsync(j => j.JobID == jobId && j.Company.UserID == userId);
            if (job == null) return null;

            var apps = await _context.Applications.AsNoTracking()
                .Include(a => a.User).Include(a => a.Resume)
                .Where(a => a.JobID == jobId).ToListAsync();
            if (apps.Count == 0) return new List<MatchingResult>();

            var applicants = apps.Select(a => new ApplicantViewModel
            {
                Id = a.ApplicationID,
                JobId = a.JobID,
                FullName = a.User.FullName,
                Message = a.CoverLetter ?? "",
                ResumeUrl = a.Resume != null && !string.IsNullOrEmpty(a.Resume.FileUrl) ? a.Resume.FileUrl : "",
                ResumeHtmlContent = a.Resume?.HtmlContent
            }).ToList();

            var jobModel = new JobPostViewModel
            {
                Title = job.Title,
                Description = job.Description ?? "",
                Requirements = job.Requirements ?? ""
            };

            var results = await _aiService.MatchCVsAsync(jobModel, applicants);
            if (results.Count > 0) AiCache[jobId] = (DateTime.Now, results);
            return results;
        }
    }
}
