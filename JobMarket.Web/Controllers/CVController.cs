using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobMarket.Models.ViewModels;
using System.Collections.Generic;
using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System.IO;
using Microsoft.AspNetCore.Hosting;

namespace JobMarket.Web.Controllers
{
    public class CVController : Controller
    {
        private readonly JobMarketDbContext _context;
        private readonly IWebHostEnvironment _env;

        public CVController(JobMarketDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst("UserID");
            return userIdClaim != null && int.TryParse(userIdClaim.Value, out int uid) ? uid : 0;
        }

        private static List<CVTemplateViewModel> GetAllTemplates()
        {
            return new List<CVTemplateViewModel>
            {
                new CVTemplateViewModel
                {
                    Id = 1,
                    Name = "Tiêu chuẩn ATS",
                    ImageUrl = "/images/cv/template1.png",
                    Colors = new List<string> { "#00b14f", "#1e293b", "#2563eb", "#7c3aed", "#b91c1c" },
                    Languages = new List<string> { "VN", "EN" },
                    UsesCount = 0,
                    Tags = new List<string> { "ATS Chuẩn", "Đơn giản", "Mọi ngành nghề" }
                },
                new CVTemplateViewModel
                {
                    Id = 2,
                    Name = "Sáng tạo Sidebar",
                    ImageUrl = "/images/cv/template2.png",
                    Colors = new List<string> { "#1e293b", "#0f766e", "#be123c", "#4338ca", "#0369a1" },
                    Languages = new List<string> { "VN", "EN" },
                    UsesCount = 0,
                    Tags = new List<string> { "2 Cột Sidebar", "Ấn tượng", "Marketing / Thiết kế" }
                },
                new CVTemplateViewModel
                {
                    Id = 3,
                    Name = "Chuyên nghiệp Executive",
                    ImageUrl = "/images/cv/template3.png",
                    Colors = new List<string> { "#1a4b6e", "#0f172a", "#15803d", "#7e22ce", "#9a3412" },
                    Languages = new List<string> { "VN", "EN" },
                    UsesCount = 0,
                    Tags = new List<string> { "Thanh lịch", "Quản lý / Senior", "ATS" }
                },
                new CVTemplateViewModel
                {
                    Id = 4,
                    Name = "Hiện đại Tech Timeline",
                    ImageUrl = "/images/cv/template4.png",
                    Colors = new List<string> { "#0284c7", "#00b14f", "#4f46e5", "#ea580c", "#0f172a" },
                    Languages = new List<string> { "VN", "EN" },
                    UsesCount = 0,
                    Tags = new List<string> { "IT / Công nghệ", "Timeline 2 Cột", "Trẻ trung" }
                },
                new CVTemplateViewModel
                {
                    Id = 5,
                    Name = "Premium Luxury",
                    ImageUrl = "/images/cv/template1.png",
                    Colors = new List<string> { "#0f172a", "#1e3a8a", "#064e3b", "#701a75", "#7c2d12" },
                    Languages = new List<string> { "VN", "EN" },
                    UsesCount = 0,
                    Tags = new List<string> { "Hạng sang", "Dark Header", "Chuyên gia" }
                },
                new CVTemplateViewModel
                {
                    Id = 6,
                    Name = "Premium Geometric",
                    ImageUrl = "/images/cv/template2.png",
                    Colors = new List<string> { "#dc2626", "#d97706", "#059669", "#2563eb", "#7c3aed" },
                    Languages = new List<string> { "VN", "EN" },
                    UsesCount = 0,
                    Tags = new List<string> { "Mạnh mẽ", "Kinh doanh / Sales", "Nổi bật" }
                },
                new CVTemplateViewModel
                {
                    Id = 7,
                    Name = "Modern Minimalist",
                    ImageUrl = "/images/cv/template3.png",
                    Colors = new List<string> { "#059669", "#2563eb", "#475569", "#d97706", "#9333ea" },
                    Languages = new List<string> { "VN", "EN" },
                    UsesCount = 0,
                    Tags = new List<string> { "Tối giản", "Sinh viên / Fresher", "Đơn giản" }
                },
                new CVTemplateViewModel
                {
                    Id = 8,
                    Name = "Corporate Global",
                    ImageUrl = "/images/cv/template4.png",
                    Colors = new List<string> { "#334155", "#1e3a8a", "#0f766e", "#854d0e", "#991b1b" },
                    Languages = new List<string> { "VN", "EN" },
                    UsesCount = 0,
                    Tags = new List<string> { "Corporate / FDI", "Tài chính / Kỹ thuật", "Thanh lịch" }
                }
            };
        }

        public async Task<IActionResult> Templates(string category = "Tất cả", string lang = "ALL", string sort = "popular")
        {
            var templates = GetAllTemplates();

            // Đếm số lượt tạo thực tế từ bảng Resumes trong CSDL (không dùng số ảo)
            var resumeHtmls = await _context.Resumes.AsNoTracking()
                .Where(r => r.HtmlContent != null && r.HtmlContent != "")
                .Select(r => r.HtmlContent!)
                .ToListAsync();
            foreach (var html in resumeHtmls)
            {
                int matchedId = 1;
                for (int tplId = 1; tplId <= 8; tplId++)
                {
                    if (html.Contains($"data-tpl=\"{tplId}\"", StringComparison.OrdinalIgnoreCase))
                    {
                        matchedId = tplId;
                        break;
                    }
                }
                var tpl = templates.FirstOrDefault(t => t.Id == matchedId);
                if (tpl != null) tpl.UsesCount++;
            }

            if (!string.IsNullOrWhiteSpace(category) && category != "Tất cả")
            {
                templates = category switch
                {
                    "Đơn giản" => templates.Where(t => t.Id == 1 || t.Id == 7 || t.Id == 8).ToList(),
                    "Thanh lịch" => templates.Where(t => t.Id == 3 || t.Id == 5 || t.Id == 8).ToList(),
                    "Sáng tạo" => templates.Where(t => t.Id == 2 || t.Id == 4 || t.Id == 6).ToList(),
                    "IT / Công nghệ" => templates.Where(t => t.Id == 4 || t.Id == 1 || t.Id == 7).ToList(),
                    "Kinh doanh" => templates.Where(t => t.Id == 2 || t.Id == 3 || t.Id == 6).ToList(),
                    "Sinh viên" => templates.Where(t => t.Id == 1 || t.Id == 2 || t.Id == 7).ToList(),
                    _ => templates
                };
            }

            if (!string.IsNullOrWhiteSpace(lang) && lang != "ALL")
            {
                templates = templates.Where(t => t.Languages.Contains(lang)).ToList();
            }

            templates = sort == "newest"
                ? templates.OrderByDescending(t => t.Id).ToList()
                : templates.OrderByDescending(t => t.UsesCount).ToList();

            var model = new CVTemplateListViewModel
            {
                Templates = templates,
                SelectedCategory = category
            };

            ViewBag.Categories = new List<string> { "Tất cả", "Đơn giản", "Thanh lịch", "Sáng tạo", "IT / Công nghệ", "Kinh doanh", "Sinh viên" };
            ViewBag.SelectedLang = lang;
            ViewBag.SelectedSort = sort;

            if (User.Identity?.IsAuthenticated == true && User.IsInRole("Candidate"))
            {
                int uid = GetCurrentUserId();
                if (uid > 0)
                {
                    ViewBag.UserResumes = await _context.Resumes.AsNoTracking()
                        .Where(r => r.UserID == uid && r.HtmlContent != null && r.HtmlContent != "")
                        .OrderByDescending(r => r.IsDefault)
                        .ThenByDescending(r => r.UpdatedAt)
                        .Select(r => new Resume
                        {
                            ResumeID = r.ResumeID,
                            ResumeTitle = r.ResumeTitle,
                            IsDefault = r.IsDefault,
                            UpdatedAt = r.UpdatedAt
                        })
                        .ToListAsync();
                }
            }

            return View(model);
        }

        [Authorize(Roles = "Candidate")]
        public async Task<IActionResult> Create(int? id, int? templateId, string? color, string? industry, string? lang, int? fromResumeId)
        {
            ViewBag.TemplateId = templateId ?? 1;
            ViewBag.ResumeId = id;
            ViewBag.ThemeColor = color ?? "";
            ViewBag.Industry = industry ?? "";
            ViewBag.InitialLang = string.Equals(lang, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "vi";
            ViewBag.IsCloned = false;

            int userId = GetCurrentUserId();

            if (id.HasValue)
            {
                var resume = await _context.Resumes.FirstOrDefaultAsync(r => r.ResumeID == id.Value && r.UserID == userId);
                if (resume != null)
                {
                    return View(resume);
                }
            }
            else if (fromResumeId.HasValue && fromResumeId.Value > 0)
            {
                var src = await _context.Resumes.AsNoTracking()
                    .FirstOrDefaultAsync(r => r.ResumeID == fromResumeId.Value && r.UserID == userId);
                if (src != null && !string.IsNullOrWhiteSpace(src.HtmlContent))
                {
                    ViewBag.IsCloned = true;
                    return View(new Resume
                    {
                        ResumeID = 0,
                        ResumeTitle = string.IsNullOrWhiteSpace(src.ResumeTitle) ? "CV Bản sao mới" : $"{src.ResumeTitle} (Mẫu mới)",
                        HtmlContent = src.HtmlContent
                    });
                }
            }

            return View();
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> View(int id)
        {
            var resume = await _context.Resumes
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.ResumeID == id);

            if (resume == null)
            {
                return NotFound("Không tìm thấy CV.");
            }

            int userId = GetCurrentUserId();
            var userRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

            if (resume.UserID != userId && userRole != "Employer" && userRole != "Admin")
            {
                return Forbid();
            }

            if (userRole == "Employer" && userId > 0)
            {
                var oneHourAgo = DateTime.Now.AddHours(-1);
                bool recent = await _context.ResumeViews.AnyAsync(v => v.ResumeID == id && v.ViewerUserID == userId && v.ViewedAt >= oneHourAgo);
                if (!recent)
                {
                    var companyName = await _context.Companies.AsNoTracking()
                        .Where(c => c.UserID == userId)
                        .Select(c => c.CompanyName)
                        .FirstOrDefaultAsync();
                    _context.ResumeViews.Add(new ResumeView
                    {
                        ResumeID = id,
                        ViewerUserID = userId,
                        CompanyName = string.IsNullOrWhiteSpace(companyName) ? (User.Identity?.Name ?? "Nhà tuyển dụng") : companyName,
                        ViewedAt = DateTime.Now
                    });
                    await _context.SaveChangesAsync();
                }
            }

            ViewBag.Achievements = await _context.CandidateAchievements.AsNoTracking()
                .Where(a => a.UserID == resume.UserID)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            return View(resume);
        }

        [HttpGet]
        [Authorize(Roles = "Candidate")]
        public IActionResult Builder() => RedirectToAction(nameof(Create));

        [HttpPost]
        [Authorize(Roles = "Candidate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save([FromBody] ResumeSaveModel model)
        {
            try
            {
                int userId = GetCurrentUserId();
                if (userId == 0) return Json(new { success = false, message = "Bạn cần đăng nhập để thực hiện" });

                Resume? resume = null;

                if (model.Id.HasValue && model.Id.Value > 0)
                {
                    resume = await _context.Resumes.FirstOrDefaultAsync(r => r.ResumeID == model.Id.Value && r.UserID == userId);
                }

                if (resume == null && !string.IsNullOrWhiteSpace(model.Title))
                {
                    resume = await _context.Resumes.FirstOrDefaultAsync(r => r.UserID == userId && r.ResumeTitle == model.Title);
                }

                if (resume == null)
                {
                    resume = new Resume
                    {
                        UserID = userId,
                        ResumeTitle = string.IsNullOrWhiteSpace(model.Title) ? "CV Chuyên nghiệp" : model.Title.Trim(),
                        HtmlContent = JobMarket.Web.Services.HtmlSafe.Sanitize(model.HtmlContent),
                        CreatedAt = DateTime.Now,
                        UpdatedAt = DateTime.Now
                    };
                    _context.Resumes.Add(resume);
                }
                else
                {
                    resume.ResumeTitle = string.IsNullOrWhiteSpace(model.Title) ? resume.ResumeTitle : model.Title.Trim();
                    resume.HtmlContent = JobMarket.Web.Services.HtmlSafe.Sanitize(model.HtmlContent);
                    resume.UpdatedAt = DateTime.Now;
                }

                await _context.SaveChangesAsync();
                return Json(new { success = true, id = resume.ResumeID, message = "Lưu CV vào hệ thống thành công!" });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Không thể lưu CV lúc này. Vui lòng thử lại." });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Candidate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(IFormFile cvFile)
        {
            try
            {
                int userId = GetCurrentUserId();
                if (userId == 0) return Json(new { success = false, message = "Bạn cần đăng nhập để thực hiện" });

                if (cvFile == null || cvFile.Length == 0)
                    return Json(new { success = false, message = "Vui lòng chọn file để tải lên." });

                var uploadErr = JobMarket.Web.Services.UploadSecurity.Validate(cvFile, JobMarket.Web.Services.UploadKind.Document);
                if (uploadErr != null) return Json(new { success = false, message = uploadErr });

                string uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "cvs");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                string uniqueFileName = JobMarket.Web.Services.UploadSecurity.SafeStoredName(cvFile);
                string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await cvFile.CopyToAsync(fileStream);
                }

                var resume = new Resume
                {
                    UserID = userId,
                    ResumeTitle = "CV Tải lên - " + Path.GetFileName(cvFile.FileName),
                    FileUrl = "/uploads/cvs/" + uniqueFileName,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };

                _context.Resumes.Add(resume);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Tải lên CV thành công!" });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Không thể tải tệp lên lúc này. Vui lòng thử lại." });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Candidate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadAvatar(IFormFile avatar)
        {
            try
            {
                if (avatar == null || avatar.Length == 0)
                    return Json(new { success = false, message = "Vui lòng chọn ảnh." });

                var uploadErr = JobMarket.Web.Services.UploadSecurity.Validate(avatar, JobMarket.Web.Services.UploadKind.Image);
                if (uploadErr != null) return Json(new { success = false, message = uploadErr });

                string uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "avatars");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                string uniqueFileName = JobMarket.Web.Services.UploadSecurity.SafeStoredName(avatar);
                string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await avatar.CopyToAsync(fileStream);
                }

                return Json(new { success = true, imageUrl = "/uploads/avatars/" + uniqueFileName });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Không thể tải ảnh đại diện lúc này." });
            }
        }

        [HttpGet]
        [Authorize(Roles = "Candidate")]
        public async Task<IActionResult> Manage()
        {
            int userId = GetCurrentUserId();
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserID == userId);
            var resumes = await _context.Resumes
                .Where(r => r.UserID == userId)
                .OrderByDescending(r => r.UpdatedAt)
                .ToListAsync();

            var resumeIds = resumes.Select(r => r.ResumeID).ToList();
            ViewBag.IsPro = user?.HasActivePremium ?? false;
            ViewBag.TotalViews = resumeIds.Count > 0
                ? await _context.ResumeViews.CountAsync(v => resumeIds.Contains(v.ResumeID))
                : 0;
            ViewBag.Categories = await _context.Categories.AsNoTracking().OrderBy(c => c.CategoryName).ToListAsync();

            return View(resumes);
        }

        [HttpPost]
        [Authorize(Roles = "Candidate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AutoApply(int resumeId, int? categoryId, string? keyword, decimal? minSalaryMillion, string? note)
        {
            int userId = GetCurrentUserId();
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserID == userId);
            if (user == null || !user.HasActivePremium)
            {
                return Json(new { success = false, requirePremium = true, message = "Tính năng Rải CV Tự động theo tiêu chí chỉ dành cho tài khoản JobMarket Pro." });
            }

            var resume = await _context.Resumes.FirstOrDefaultAsync(r => r.ResumeID == resumeId && r.UserID == userId);
            if (resume == null)
            {
                return Json(new { success = false, message = "Vui lòng chọn một CV hợp lệ của bạn." });
            }

            var appliedJobIds = await _context.Applications
                .Where(a => a.UserID == userId)
                .Select(a => a.JobID)
                .ToListAsync();

            var query = _context.Jobs
                .Include(j => j.Company)
                .Where(j => j.Status == "Active" && !appliedJobIds.Contains(j.JobID));

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(j => j.CategoryID == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim();
                query = query.Where(j => j.Title.Contains(kw) || (j.Description != null && j.Description.Contains(kw)));
            }

            var candidates = await query
                .OrderByDescending(j => j.IsHot)
                .ThenByDescending(j => j.CreatedAt)
                .ToListAsync();

            if (minSalaryMillion.HasValue && minSalaryMillion.Value > 0)
            {
                decimal minSal = minSalaryMillion.Value;
                candidates = candidates.Where(j =>
                {
                    decimal? sMax = j.SalaryMax.HasValue ? (j.SalaryMax.Value >= 100000 ? j.SalaryMax.Value / 1_000_000m : j.SalaryMax.Value) : null;
                    decimal? sMin = j.SalaryMin.HasValue ? (j.SalaryMin.Value >= 100000 ? j.SalaryMin.Value / 1_000_000m : j.SalaryMin.Value) : null;
                    if (sMax.HasValue || sMin.HasValue)
                    {
                        return (sMax ?? sMin ?? 0) >= minSal;
                    }
                    var matches = System.Text.RegularExpressions.Regex.Matches(j.SalaryText ?? "", @"\d+(?:[.,]\d+)?");
                    if (matches.Count > 0)
                    {
                        decimal parsedMax = matches
                            .Select(m => decimal.TryParse(m.Value.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0m)
                            .Max();
                        if (parsedMax >= 100000) parsedMax /= 1_000_000m;
                        return parsedMax >= minSal;
                    }
                    return false;
                }).ToList();
            }

            var matchedJobs = candidates.Take(10).ToList();

            if (matchedJobs.Count == 0)
            {
                return Json(new { success = false, message = "Không tìm thấy công việc nào mới phù hợp với tiêu chí lương và ngành nghề bạn chọn." });
            }

            string coverMsg = string.IsNullOrWhiteSpace(note)
                ? "Ứng tuyển nhanh qua tính năng Rải CV Tự động (JobMarket Pro) phù hợp tiêu chí vị trí & mức lương. Kính mời Quý HR xem thêm Portfolio cá nhân của tôi để hiểu rõ hơn về năng lực & thành tích."
                : note.Trim();
            if (coverMsg.Length > 1000) coverMsg = coverMsg[..1000];

            var now = DateTime.Now;
            foreach (var job in matchedJobs)
            {
                _context.Applications.Add(new Application
                {
                    JobID = job.JobID,
                    UserID = userId,
                    ResumeID = resume.ResumeID,
                    CoverLetter = coverMsg,
                    Status = "Pending",
                    IsAutoApplied = true,
                    AppliedAt = now
                });

                if (job.Company != null && job.Company.UserID > 0)
                {
                    _context.Notifications.Add(new Notification
                    {
                        UserID = job.Company.UserID,
                        Title = "Ứng viên Pro ứng tuyển nhanh",
                        Message = $"{user.FullName} đã gửi hồ sơ qua Rải CV Tự động vào vị trí \"{job.Title}\". Hãy xem CV và Portfolio của ứng viên!",
                        LinkUrl = $"/Job/Applicants/{job.JobID}",
                        IsRead = false,
                        CreatedAt = now
                    });
                }
            }

            var jobPreview = string.Join(", ", matchedJobs.Take(3).Select(j => j.Title)) + (matchedJobs.Count > 3 ? "..." : "");
            _context.Notifications.Add(new Notification
            {
                UserID = userId,
                Title = $"🚀 Rải CV Tự động thành công ({matchedJobs.Count} công việc)",
                Message = $"Hồ sơ \"{resume.ResumeTitle}\" của bạn đã được ứng tuyển thành công tới {matchedJobs.Count} vị trí phù hợp: {jobPreview}",
                LinkUrl = "/Job/Applied",
                IsRead = false,
                CreatedAt = now
            });

            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                count = matchedJobs.Count,
                jobs = matchedJobs.Select(j => new { id = j.JobID, title = j.Title, company = j.Company?.CompanyName ?? "" }).ToList()
            });
        }

        [HttpPost]
        [Authorize(Roles = "Candidate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePublic(int id)
        {
            int userId = GetCurrentUserId();
            var resume = await _context.Resumes.FirstOrDefaultAsync(r => r.ResumeID == id && r.UserID == userId);
            if (resume == null) return Json(new { success = false, message = "Không tìm thấy CV." });
            resume.IsPublic = !resume.IsPublic;
            resume.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();
            return Json(new { success = true, isPublic = resume.IsPublic });
        }

        [HttpPost]
        [Authorize(Roles = "Candidate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Boost(int id)
        {
            int userId = GetCurrentUserId();
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserID == userId);
            if (user == null || !user.HasActivePremium)
            {
                return Json(new { success = false, requirePremium = true, message = "Tính năng Đẩy Top CV (24h) chỉ dành cho tài khoản Pro." });
            }
            var resume = await _context.Resumes.FirstOrDefaultAsync(r => r.ResumeID == id && r.UserID == userId);
            if (resume == null) return Json(new { success = false, message = "Không tìm thấy CV." });
            resume.IsPublic = true;
            resume.BoostedUntil = DateTime.Now.AddHours(24);
            resume.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();
            return Json(new { success = true, boostedUntil = resume.BoostedUntil.Value.ToString("dd/MM/yyyy HH:mm") });
        }

        [HttpGet]
        [Authorize(Roles = "Candidate")]
        public async Task<IActionResult> WhoViewed()
        {
            int userId = GetCurrentUserId();
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserID == userId);
            bool isPro = user?.HasActivePremium ?? false;
            var views = await _context.ResumeViews.AsNoTracking()
                .Include(v => v.Resume)
                .Where(v => v.Resume != null && v.Resume.UserID == userId)
                .OrderByDescending(v => v.ViewedAt)
                .Take(50)
                .ToListAsync();
            ViewBag.IsPro = isPro;
            return View(views);
        }

        [HttpPost]
        [Authorize(Roles = "Candidate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete([FromRoute] int id)
        {
            try
            {
                int userId = GetCurrentUserId();
                var resume = await _context.Resumes.FirstOrDefaultAsync(r => r.ResumeID == id && r.UserID == userId);
                if (resume == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy CV hoặc không có quyền xóa." });
                }

                _context.Resumes.Remove(resume);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Xóa CV thành công!" });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Không thể xóa CV lúc này. Vui lòng thử lại." });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Candidate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetDefault(int id)
        {
            try
            {
                int userId = GetCurrentUserId();
                var resumes = await _context.Resumes.Where(r => r.UserID == userId).ToListAsync();

                foreach (var r in resumes)
                {
                    r.IsDefault = (r.ResumeID == id);
                }

                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "Đã đặt làm CV chính!" });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Không thể cập nhật CV chính lúc này." });
            }
        }

        [HttpGet]
        [Authorize(Roles = "Candidate")]
        public async Task<IActionResult> GetMyResumes()
        {
            try
            {
                int userId = GetCurrentUserId();
                var resumes = await _context.Resumes
                    .Where(r => r.UserID == userId)
                    .OrderByDescending(r => r.IsDefault)
                    .ThenByDescending(r => r.UpdatedAt)
                    .Select(r => new
                    {
                        Id = r.ResumeID,
                        Title = r.ResumeTitle ?? "CV chưa đặt tên",
                        IsDefault = r.IsDefault,
                        UpdatedAt = r.UpdatedAt.ToString("dd/MM/yyyy HH:mm")
                    })
                    .ToListAsync();

                return Json(new { success = true, resumes = resumes });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Không thể tải danh sách CV." });
            }
        }
    }

    public class ResumeSaveModel
    {
        public int? Id { get; set; }
        public string Title { get; set; } = "";
        public string HtmlContent { get; set; } = "";
    }
}
