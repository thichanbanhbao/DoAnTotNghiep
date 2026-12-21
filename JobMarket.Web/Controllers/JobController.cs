using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobMarket.Models.ViewModels;
using JobMarket.BLL.Services;
using System.Security.Claims;
using JobMarket.DAL.Data;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System.Linq;

namespace JobMarket.Web.Controllers
{
    public class JobController : Controller
    {
        private readonly JobService _jobService;
        private readonly ApplicationService _applicationService;
        private readonly SavedJobService _savedJobService;
        private readonly NotificationService _notificationService;
        private readonly AIService _aiService;
        private readonly JobMarketDbContext _context;
        private readonly EmailService? _emailService;

        public JobController(
            JobService jobService, 
            ApplicationService applicationService, 
            SavedJobService savedJobService, 
            NotificationService notificationService,
            AIService aiService, 
            JobMarketDbContext context,
            EmailService? emailService = null)
        {
            _jobService = jobService;
            _applicationService = applicationService;
            _savedJobService = savedJobService;
            _notificationService = notificationService;
            _aiService = aiService;
            _context = context;
            _emailService = emailService;
        }

        // Helper: Lấy UserID từ Claims
        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst("UserID");
            return userIdClaim != null ? int.Parse(userIdClaim.Value) : 0;
        }

        // ==========================================
        // CÔNG KHAI - Tìm kiếm việc làm
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Index(JobSearchViewModel searchParams)
        {
            int? currentUserId = null;
            if (User.Identity?.IsAuthenticated == true)
            {
                currentUserId = GetCurrentUserId();
                ViewBag.SavedJobIds = await _savedJobService.GetSavedJobIdsAsync(currentUserId.Value);
                ViewBag.AppliedJobIds = await _applicationService.GetAppliedJobIdsAsync(currentUserId.Value);
            }

            // Xóa cookie dùng chung cũ (nếu còn tồn tại trên trình duyệt) để không rò rỉ gợi ý giữa các tài khoản
            if (Request.Cookies.ContainsKey("jm_last_search"))
            {
                Response.Cookies.Delete("jm_last_search");
            }

            // Tách biệt hoàn toàn lịch sử tìm kiếm theo từng UserID riêng biệt; khách chưa đăng nhập dùng cookie phiên tạm riêng
            bool isSignedInUser = currentUserId.HasValue && currentUserId.Value > 0;
            string searchCookieKey = isSignedInUser
                ? $"jm_last_search_u_{currentUserId!.Value}"
                : "jm_last_search_guest";

            string? lastSearch = Request.Cookies[searchCookieKey];

            if (!string.IsNullOrWhiteSpace(searchParams.Keyword))
            {
                lastSearch = searchParams.Keyword.Trim();
                var cookieOpts = new Microsoft.AspNetCore.Http.CookieOptions
                {
                    HttpOnly = true,
                    SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax
                };
                if (isSignedInUser)
                {
                    cookieOpts.Expires = DateTimeOffset.Now.AddDays(30);
                }
                Response.Cookies.Append(searchCookieKey, lastSearch, cookieOpts);
            }

            var model = await _jobService.SearchJobsAsync(searchParams, currentUserId, lastSearch);

            return View(model);
        }

        // ==========================================
        // ỨNG VIÊN - Lưu việc làm
        // ==========================================

        [HttpPost]
        [Authorize(Roles = "Candidate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleSave(int id)
        {
            try
            {
                if (id <= 0) return Json(new { success = false, message = "ID công việc không hợp lệ" });

                var userId = GetCurrentUserId();
                if (userId == 0) return Json(new { success = false, message = "Bạn cần đăng nhập để thực hiện" });
                
                var isSaved = await _savedJobService.ToggleSaveAsync(userId, id);
                return Json(new { success = true, saved = isSaved, message = isSaved ? "Đã lưu việc làm" : "Đã bỏ lưu việc làm" });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Không thể thực hiện thao tác lúc này. Vui lòng thử lại." });
            }
        }

        [HttpGet]
        [Authorize(Roles = "Candidate")]
        public async Task<IActionResult> Saved()
        {
            var userId = GetCurrentUserId();
            var model = await _savedJobService.GetSavedJobsAsync(userId);
            var applied = await _applicationService.GetAppliedJobsAsync(userId);
            ViewBag.AppliedCount = applied.Count;
            return View(model);
        }

        // ==========================================
        // ỨNG VIÊN - Ứng tuyển việc làm
        // ==========================================

        [HttpPost]
        [Authorize(Roles = "Candidate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apply(int jobId, string? coverLetter, int? resumeId)
        {
            var userId = GetCurrentUserId();
            var (success, message) = await _applicationService.ApplyAsync(userId, jobId, coverLetter, resumeId);
            return Json(new { success, message });
        }

        [HttpGet]
        [Authorize(Roles = "Candidate")]
        public async Task<IActionResult> Applied()
        {
            var userId = GetCurrentUserId();
            var model = await _applicationService.GetAppliedJobsAsync(userId);
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Candidate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Withdraw(int jobId)
        {
            var userId = GetCurrentUserId();
            var app = await _context.Applications
                .Include(a => a.User)
                .Include(a => a.Job)
                    .ThenInclude(j => j.Company)
                .FirstOrDefaultAsync(a => a.UserID == userId && a.JobID == jobId);
            if (app == null)
            {
                return Json(new { success = false, message = "Không tìm thấy đơn ứng tuyển." });
            }
            if (app.Status == "Accepted" || app.Status == "Rejected")
            {
                return Json(new { success = false, message = "Không thể rút hồ sơ đã có kết quả cuối cùng." });
            }

            string prevStatus = app.Status ?? "Pending";
            string jobTitle = app.Job?.Title ?? "công việc";
            string companyName = app.Job?.Company?.CompanyName ?? "Doanh nghiệp";
            int employerUserId = app.Job?.Company?.UserID ?? 0;
            string candidateName = app.User?.FullName ?? "Ứng viên";

            // Hủy các lịch phỏng vấn đang chờ của đơn này (nếu có) trước khi xóa đơn
            var pendingSchedules = await _context.InterviewSchedules
                .Where(s => s.ApplicationID == app.ApplicationID)
                .ToListAsync();
            bool hadScheduledInterview = pendingSchedules.Any(s => s.Status == "Scheduled");
            if (pendingSchedules.Count > 0)
            {
                _context.InterviewSchedules.RemoveRange(pendingSchedules);
            }

            _context.Applications.Remove(app);
            await _context.SaveChangesAsync();

            try
            {
                // Thông báo xác nhận cho chính ứng viên
                await _notificationService.CreateNotificationAsync(
                    userId,
                    "↩️ Đã rút hồ sơ ứng tuyển",
                    $"Bạn đã rút hồ sơ khỏi vị trí \"{jobTitle}\" tại {companyName}.",
                    "/Job/Applied"
                );

                // Chỉ thông báo cho HR khi HR ĐÃ tiếp nhận xem (Reviewed) hoặc ĐÃ hẹn phỏng vấn (Interviewing)
                // Nếu đơn còn Pending (HR chưa mở xem) thì rút êm để không gây nhiễu thông báo cho HR
                if (employerUserId > 0 && (prevStatus == "Reviewed" || prevStatus == "Interviewing" || hadScheduledInterview))
                {
                    string reasonNote = (prevStatus == "Interviewing" || hadScheduledInterview)
                        ? " (Lịch phỏng vấn dự kiến với ứng viên này đã được tự động hủy để Quý HR chủ động sắp xếp lại)."
                        : " sau khi hồ sơ đã được xem xét.";
                    await _notificationService.CreateNotificationAsync(
                        employerUserId,
                        "⚠️ Ứng viên đã rút hồ sơ ứng tuyển",
                        $"Ứng viên {candidateName} đã chủ động rút hồ sơ khỏi vị trí \"{jobTitle}\"{reasonNote}",
                        $"/Ats/Board/{jobId}"
                    );
                }
            }
            catch { }

            return Json(new { success = true, message = "Đã rút hồ sơ ứng tuyển thành công." });
        }

        // ==========================================
        // NHÀ TUYỂN DỤNG - Dashboard
        // ==========================================

        [HttpGet]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> Manage(int id)
        {
            var userId = GetCurrentUserId();
            var model = await _jobService.GetEmployerJobDetailAsync(id, userId);

            if (model == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy tin tuyển dụng hoặc bạn không có quyền truy cập.";
                return RedirectToAction("Posted");
            }

            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Employer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(int id, string status)
        {
            var userId = GetCurrentUserId();
            var result = await _jobService.UpdateJobStatusAsync(id, status, userId);

            if (result)
            {
                string msg = status switch
                {
                    "Active" => "Đã mở lại tin tuyển dụng thành công!",
                    "Closed" => "Đã đóng tin tuyển dụng (đã báo đủ người/dừng nhận hồ sơ)!",
                    "Hidden" => "Đã tạm ẩn tin tuyển dụng khỏi trang tìm kiếm!",
                    _ => "Đã cập nhật trạng thái tin tuyển dụng!"
                };
                TempData["SuccessMessage"] = msg;
            }
            else
            {
                TempData["ErrorMessage"] = "Không thể cập nhật trạng thái tin tuyển dụng.";
            }

            return RedirectToAction("Manage", new { id });
        }

        [HttpGet]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> Posted()
        {
            var userId = GetCurrentUserId();
            
            // Kiểm tra xem đã có hồ sơ công ty chưa
            var company = await _context.Companies.FirstOrDefaultAsync(c => c.UserID == userId);
            if (company == null)
            {
                return RedirectToAction("Setup", "Company");
            }

            var model = await _jobService.GetEmployerDashboardAsync(userId);
            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> Applicants(int id)
        {
            var userId = GetCurrentUserId();
            // Chỉ chủ sở hữu tin mới xem được danh sách ứng viên
            var owns = await _context.Jobs.AnyAsync(j => j.JobID == id && j.Company.UserID == userId);
            if (!owns)
            {
                TempData["ErrorMessage"] = "Không tìm thấy tin tuyển dụng hoặc bạn không có quyền truy cập.";
                return RedirectToAction("Posted");
            }
            var model = await _applicationService.GetApplicantsAsync(id, userId);
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Employer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateApplicationStatus(int applicationId, string status)
        {
            try
            {
                var validStatuses = new[] { "Pending", "Reviewed", "Interviewing", "Accepted", "Rejected" };
                if (!validStatuses.Contains(status))
                {
                    return Json(new { success = false, message = "Trạng thái không hợp lệ." });
                }

                var userId = GetCurrentUserId();
                var owns = await _context.Applications.AnyAsync(a => a.ApplicationID == applicationId && a.Job.Company.UserID == userId);
                if (!owns)
                {
                    return Json(new { success = false, message = "Bạn không có quyền với hồ sơ này." });
                }

                var success = await _applicationService.UpdateStatusAsync(applicationId, status);
                if (success)
                {
                    return Json(new { success = true, message = "Cập nhật trạng thái thành công và đã gửi email thông báo tới ứng viên!" });
                }
                
                return Json(new { success = false, message = "Không tìm thấy hồ sơ ứng tuyển." });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Không thể thực hiện thao tác lúc này. Vui lòng thử lại." });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Employer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ContactCandidate([FromBody] ContactCandidateViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return Json(new { success = false, message = "Vui lòng nhập đầy đủ tiêu đề và nội dung thư." });
                }

                var userId = GetCurrentUserId();
                var (success, message) = await _applicationService.SendEmployerContactEmailAsync(
                    model.ApplicationId, 
                    userId, 
                    model.Subject, 
                    model.Message,
                    model.Status
                );

                return Json(new { success, message });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Không thể gửi email lúc này. Vui lòng kiểm tra cấu hình hoặc thử lại sau." });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Employer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MatchCVs(int jobId)
        {
            var userId = GetCurrentUserId();
            // Chỉ chủ sở hữu tin mới được chấm điểm CV
            if (!await _context.Jobs.AnyAsync(j => j.JobID == jobId && j.Company.UserID == userId))
                return Json(new { success = false, message = "Không tìm thấy thông tin công việc." });
            var applicantModel = await _applicationService.GetApplicantsAsync(jobId, userId);

            if (!applicantModel.IsEmployerPremium)
            {
                return Json(new { success = false, requirePremium = true, message = "Tính năng AI Lọc & Chấm điểm CV chỉ dành cho gói Business Elite. Vui lòng nâng cấp để sử dụng." });
            }

            var job = await _jobService.GetJobForEditAsync(jobId, userId);
            if (job == null) return Json(new { success = false, message = "Không tìm thấy thông tin công việc." });

            var results = await _aiService.MatchCVsAsync(job, applicantModel.Applicants);
            
            if (results == null || !results.Any())
            {
                return Json(new { success = false, message = "Không thể phân tích dữ liệu AI lúc này." });
            }

            return Json(new { success = true, results });
        }

        // ==========================================
        // NHÀ TUYỂN DỤNG - CRUD Tin tuyển dụng
        // ==========================================

        private async Task LoadCategoriesAsync()
        {
            ViewBag.Categories = await _context.Categories.AsNoTracking().OrderBy(c => c.CategoryName).ToListAsync();
        }

        [HttpGet]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> Create()
        {
            await LoadCategoriesAsync();
            return View(new JobPostViewModel());
        }

        [HttpPost]
        [Authorize(Roles = "Employer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(JobPostViewModel model)
        {
            if (ModelState.IsValid)
            {
                var userId = GetCurrentUserId();
                var newJob = await _jobService.CreateJobAsync(model, userId);

                if (newJob != null)
                {
                    // === THÔNG BÁO NGƯỜI THEO DÕI CÔNG TY & ỨNG VIÊN PRO ===
                    try
                    {
                        var notifiedIds = new HashSet<int>();
                        var companyInfo = await _context.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.CompanyID == newJob.CompanyID);
                        var companyTitle = companyInfo?.CompanyName ?? "Doanh nghiệp bạn theo dõi";
                        var salaryInfo = !string.IsNullOrEmpty(newJob.SalaryText) ? $" (Mức lương: {newJob.SalaryText})" : "";

                        // 1. Bắn thông báo cho tất cả ứng viên đang Theo dõi công ty này
                        //    - Gói thường (tối đa 3 công ty): chỉ nhận thông báo chuông trên web
                        //    - Gói Pro (không giới hạn): nhận thông báo ưu tiên + gửi Email báo việc mới tức thì!
                        var followers = await _context.CompanyFollowers.AsNoTracking()
                            .Include(f => f.User)
                            .Where(f => f.CompanyID == newJob.CompanyID && !f.User.IsLocked)
                            .ToListAsync();
                        foreach (var f in followers)
                        {
                            if (notifiedIds.Add(f.UserID))
                            {
                                bool followerIsPro = f.User.HasActivePremium;
                                await _notificationService.CreateNotificationAsync(
                                    f.UserID,
                                    followerIsPro
                                        ? $"👑 [Pro · Theo dõi] {companyTitle} vừa đăng việc mới!"
                                        : $"🔔 {companyTitle} vừa đăng tuyển việc làm mới!",
                                    $"Vị trí mới: \"{newJob.Title}\"{salaryInfo} vừa được mở tuyển tại doanh nghiệp bạn đang theo dõi.",
                                    $"/Job/Detail/{newJob.JobID}"
                                );
                                if (followerIsPro && _emailService != null && !string.IsNullOrWhiteSpace(f.User.Email))
                                {
                                    var jobUrl = $"{Request.Scheme}://{Request.Host}/Job/Detail/{newJob.JobID}";
                                    _ = _emailService.SendEmailAsync(
                                        f.User.Email,
                                        $"[JobMarket Pro] {companyTitle} vừa đăng tuyển: {newJob.Title}",
                                        $"<p>Xin chào <strong>{System.Net.WebUtility.HtmlEncode(f.User.FullName)}</strong>,</p>" +
                                        $"<p>Doanh nghiệp bạn theo dõi <strong>{System.Net.WebUtility.HtmlEncode(companyTitle)}</strong> vừa mở tuyển vị trí mới: <strong>{System.Net.WebUtility.HtmlEncode(newJob.Title)}</strong>{System.Net.WebUtility.HtmlEncode(salaryInfo)}.</p>" +
                                        $"<p>Là hội viên <strong>JobMarket Pro</strong>, bạn nhận được thông báo Email tức thì để ứng tuyển sớm nhất: <a href=\"{jobUrl}\">Xem chi tiết công việc</a>.</p>");
                                }
                            }
                        }

                        // 1.5. Bắn thông báo cho các ứng viên có bộ lọc Job Alert đang bật khớp với tin mới đăng
                        newJob.Company ??= companyInfo!;
                        if (newJob.Category == null && newJob.CategoryID.HasValue)
                        {
                            newJob.Category = await _context.Categories.AsNoTracking()
                                .FirstOrDefaultAsync(c => c.CategoryID == newJob.CategoryID.Value);
                        }
                        var activeAlerts = await _context.JobAlerts.AsNoTracking()
                            .Include(a => a.User)
                            .Include(a => a.Category)
                            .Where(a => a.IsActive && a.User != null && !a.User.IsLocked)
                            .ToListAsync();
                        foreach (var alert in activeAlerts)
                        {
                            if (alert.User == null || notifiedIds.Contains(alert.UserID)) continue;
                            if (!JobAlertController.IsJobMatchingAlert(newJob, alert)) continue;

                            notifiedIds.Add(alert.UserID);
                            bool alertUserIsPro = alert.User.HasActivePremium;
                            var criteriaLabel = string.IsNullOrWhiteSpace(alert.Keyword)
                                ? (alert.Category?.CategoryName ?? alert.Location ?? "Mọi vị trí")
                                : alert.Keyword;

                            await _notificationService.CreateNotificationAsync(
                                alert.UserID,
                                alertUserIsPro
                                    ? $"👑 [Pro · Job Alert] Việc mới khớp bộ lọc \"{criteriaLabel}\"!"
                                    : $"🔔 [Job Alert] Có việc làm mới khớp bộ lọc \"{criteriaLabel}\"!",
                                $"Tin mới từ {companyTitle}: \"{newJob.Title}\"{salaryInfo}.",
                                $"/Job/Detail/{newJob.JobID}"
                            );

                            if (alertUserIsPro && _emailService != null && !string.IsNullOrWhiteSpace(alert.User.Email))
                            {
                                var jobUrl = $"{Request.Scheme}://{Request.Host}/Job/Detail/{newJob.JobID}";
                                _ = _emailService.SendEmailAsync(
                                    alert.User.Email,
                                    $"[JobMarket Pro · Job Alert] Việc mới khớp \"{criteriaLabel}\": {newJob.Title}",
                                    $"<p>Xin chào <strong>{System.Net.WebUtility.HtmlEncode(alert.User.FullName)}</strong>,</p>" +
                                    $"<p>Hệ thống <strong>Job Alert</strong> vừa tìm thấy công việc mới khớp tiêu chí <strong>{System.Net.WebUtility.HtmlEncode(criteriaLabel)}</strong> của bạn:</p>" +
                                    $"<p><strong>{System.Net.WebUtility.HtmlEncode(newJob.Title)}</strong> tại <strong>{System.Net.WebUtility.HtmlEncode(companyTitle)}</strong>{System.Net.WebUtility.HtmlEncode(salaryInfo)}.</p>" +
                                    $"<p><a href=\"{jobUrl}\">Xem chi tiết &amp; ứng tuyển ngay</a>.</p>");
                            }
                        }

                        // 2. Bắn thông báo đặc quyền cho các ứng viên có tài khoản Pro cùng nhóm ngành
                        var premiumCandidates = await _context.Users
                            .Where(u => u.Role == "Candidate" && !u.IsLocked && u.IsPremium && u.PremiumExpirationDate > DateTime.Now)
                            .ToListAsync();

                        foreach (var cand in premiumCandidates)
                        {
                            var candUserId = cand.UserID;
                            if (notifiedIds.Contains(candUserId)) continue;
                            // Kiểm tra xem ứng viên này có quan tâm ngành nghề của job này không (đã từng ứng tuyển hoặc lưu job cùng Category)
                            bool isInterested = false;
                            if (newJob.CategoryID.HasValue)
                            {
                                isInterested = await _context.Applications.AnyAsync(a => a.UserID == candUserId && a.Job.CategoryID == newJob.CategoryID)
                                            || await _context.SavedJobs.AnyAsync(s => s.UserID == candUserId && s.Job.CategoryID == newJob.CategoryID);
                            }

                            // Nếu quan tâm hoặc danh sách ứng tuyển rỗng (ứng viên mới)
                            var hasAnyHistory = await _context.Applications.AnyAsync(a => a.UserID == candUserId);
                            if (isInterested || !hasAnyHistory)
                            {
                                notifiedIds.Add(candUserId);
                                await _notificationService.CreateNotificationAsync(
                                    candUserId,
                                    "👑 [Đặc quyền Pro] Việc làm mới lương cao dành riêng cho bạn!",
                                    $"Công việc mới: \"{newJob.Title}\"{salaryInfo} vừa được đăng tuyển. Là thành viên Pro, bạn được ưu tiên tiếp cận sớm nhất!",
                                    $"/Job/Detail/{newJob.JobID}"
                                );
                            }
                        }
                    }
                    catch
                    {
                        // Không ngắt luồng đăng tin nếu có lỗi gửi thông báo nền
                    }

                    TempData["SuccessMessage"] = "Đăng tin tuyển dụng thành công!";
                    return RedirectToAction("Posted");
                }

                ModelState.AddModelError("", "Bạn cần tạo hồ sơ công ty trước khi đăng tin.");
            }
            await LoadCategoriesAsync();
            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = "Employer")]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = GetCurrentUserId();
            var model = await _jobService.GetJobForEditAsync(id, userId);

            if (model == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy tin tuyển dụng hoặc bạn không có quyền chỉnh sửa.";
                return RedirectToAction("Posted");
            }

            ViewBag.JobId = id;
            await LoadCategoriesAsync();
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Employer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, JobPostViewModel model)
        {
            if (ModelState.IsValid)
            {
                var userId = GetCurrentUserId();
                var result = await _jobService.UpdateJobAsync(id, model, userId);

                if (result)
                {
                    TempData["SuccessMessage"] = "Cập nhật tin tuyển dụng thành công!";
                    return RedirectToAction("Posted");
                }

                ModelState.AddModelError("", "Không thể cập nhật tin tuyển dụng.");
            }

            ViewBag.JobId = id;
            await LoadCategoriesAsync();
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Employer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = GetCurrentUserId();
            var result = await _jobService.DeleteJobAsync(id, userId);

            if (result)
                TempData["SuccessMessage"] = "Đã xóa tin tuyển dụng.";
            else
                TempData["ErrorMessage"] = "Không thể xóa tin tuyển dụng.";

            return RedirectToAction("Posted");
        }

        public async Task<IActionResult> Detail(int id)
        {
            int? userId = null;
            if (User.Identity?.IsAuthenticated == true)
            {
                userId = GetCurrentUserId();
            }

            var model = await _jobService.GetJobDetailAsync(id, userId);
            if (model == null)
            {
                Response.StatusCode = 404;
                return View("NotFound");
            }

            if (_context.Database.IsRelational())
            {
                await _context.Database.ExecuteSqlInterpolatedAsync($"UPDATE Jobs SET ViewCount = ViewCount + 1 WHERE JobID = {id}");
            }
            else
            {
                var trackedJob = await _context.Jobs.FindAsync(id);
                if (trackedJob != null)
                {
                    trackedJob.ViewCount += 1;
                    await _context.SaveChangesAsync();
                }
            }

            return View(model);
        }

        // ==========================================
        // BÁO CÁO CÔNG VIỆC (JOB REPORT)
        // ==========================================
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Report(int jobId, string reason, string? details)
        {
            var userId = GetCurrentUserId();
            if (userId == 0) return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["ErrorMessage"] = "Vui lòng chọn hoặc nhập lý do báo cáo!";
                return RedirectToAction(nameof(Detail), new { id = jobId });
            }

            var job = await _context.Jobs.FindAsync(jobId);
            if (job == null) return NotFound();

            var report = new JobMarket.Models.Entities.JobReport
            {
                JobID = jobId,
                UserID = userId,
                Reason = reason.Trim(),
                Details = details?.Trim(),
                Status = "Pending",
                CreatedAt = DateTime.Now
            };

            _context.JobReports.Add(report);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Cảm ơn bạn! Báo cáo của bạn đã được gửi tới Ban quản trị để xử lý.";
            return RedirectToAction(nameof(Detail), new { id = jobId });
        }
    }
}
