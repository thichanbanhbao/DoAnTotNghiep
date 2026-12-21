using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Controllers
{
    [Authorize(Roles = "Candidate")]
    public class JobAlertController : Controller
    {
        private readonly JobMarketDbContext _context;

        public JobAlertController(JobMarketDbContext context)
        {
            _context = context;
        }

        private int GetUserId() => int.TryParse(User.FindFirstValue("UserID"), out int id) ? id : 0;

        public const int FreeMaxAlerts = 2;

        /// <summary>
        /// Kiểm tra 1 tin tuyển dụng có khớp với bộ lọc JobAlert hay không
        /// (đồng bộ 100% tiêu chí với JobRepository.GetActiveJobsAsync trên trang /Job).
        /// </summary>
        public static bool IsJobMatchingAlert(Job j, JobAlert a)
        {
            if (!string.IsNullOrWhiteSpace(a.Keyword))
            {
                var kw = a.Keyword.Trim();
                bool kwMatch =
                    (j.Title != null && j.Title.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                    (j.Category?.CategoryName != null && j.Category.CategoryName.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                    (j.Location != null && j.Location.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                    (j.Company?.CompanyName != null && j.Company.CompanyName.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                    (j.Description != null && j.Description.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                    (j.Requirements != null && j.Requirements.Contains(kw, StringComparison.OrdinalIgnoreCase));
                if (!kwMatch) return false;
            }

            if (!string.IsNullOrWhiteSpace(a.Location) &&
                !string.Equals(a.Location, "Tất cả địa điểm", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(a.Location, "Toàn quốc", StringComparison.OrdinalIgnoreCase))
            {
                var loc = a.Location.Trim();
                if (string.IsNullOrWhiteSpace(j.Location)) return false;

                if (loc == "Khác" || loc == "Other")
                {
                    var mainCities = new[] { "Hà Nội", "Hanoi", "TP. Hồ Chí Minh", "Hồ Chí Minh", "TP.HCM", "TP. HCM", "HCM", "Đà Nẵng", "Danang", "Cần Thơ", "Bình Dương", "Đồng Nai", "Hải Phòng", "Bắc Ninh", "Bà Rịa", "Vũng Tàu" };
                    if (mainCities.Any(c => j.Location.Contains(c, StringComparison.OrdinalIgnoreCase)))
                        return false;
                }
                else
                {
                    bool locMatch =
                        j.Location.Contains(loc, StringComparison.OrdinalIgnoreCase) ||
                        (loc == "Hà Nội" && j.Location.Contains("Hanoi", StringComparison.OrdinalIgnoreCase)) ||
                        (loc == "TP. Hồ Chí Minh" && (j.Location.Contains("Hồ Chí Minh", StringComparison.OrdinalIgnoreCase) || j.Location.Contains("HCM", StringComparison.OrdinalIgnoreCase) || j.Location.Contains("Sài Gòn", StringComparison.OrdinalIgnoreCase))) ||
                        (loc == "Đà Nẵng" && j.Location.Contains("Danang", StringComparison.OrdinalIgnoreCase)) ||
                        (loc == "Cần Thơ" && j.Location.Contains("Can Tho", StringComparison.OrdinalIgnoreCase)) ||
                        (loc == "Bình Dương" && j.Location.Contains("Binh Duong", StringComparison.OrdinalIgnoreCase)) ||
                        (loc == "Đồng Nai" && j.Location.Contains("Dong Nai", StringComparison.OrdinalIgnoreCase)) ||
                        (loc == "Hải Phòng" && j.Location.Contains("Hai Phong", StringComparison.OrdinalIgnoreCase)) ||
                        (loc == "Bắc Ninh" && j.Location.Contains("Bac Ninh", StringComparison.OrdinalIgnoreCase)) ||
                        (loc == "Bà Rịa - Vũng Tàu" && (j.Location.Contains("Vũng Tàu", StringComparison.OrdinalIgnoreCase) || j.Location.Contains("Bà Rịa", StringComparison.OrdinalIgnoreCase)));
                    if (!locMatch) return false;
                }
            }

            if (a.CategoryID.HasValue && a.CategoryID.Value > 0)
            {
                if (j.CategoryID != a.CategoryID.Value) return false;
            }

            return true;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            int uid = GetUserId();
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserID == uid);
            bool isPro = user?.HasActivePremium ?? false;
            ViewBag.IsPro = isPro;
            ViewBag.MaxFreeAlerts = FreeMaxAlerts;
            var alerts = await _context.JobAlerts.AsNoTracking()
                .Include(a => a.Category)
                .Where(a => a.UserID == uid)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            var activeJobs = await _context.Jobs.AsNoTracking()
                .Include(j => j.Company)
                .Include(j => j.Category)
                .Where(j => j.Status == "Active")
                .OrderByDescending(j => j.CreatedAt)
                .ToListAsync();

            var matches = new Dictionary<int, List<Job>>();
            var matchCounts = new Dictionary<int, int>();
            foreach (var a in alerts)
            {
                var allMatched = activeJobs.Where(j => IsJobMatchingAlert(j, a)).ToList();
                matchCounts[a.AlertID] = allMatched.Count;
                matches[a.AlertID] = allMatched.Take(6).ToList();
            }

            ViewBag.Matches = matches;
            ViewBag.MatchCounts = matchCounts;
            ViewBag.Categories = await _context.Categories.AsNoTracking().OrderBy(c => c.CategoryName).ToListAsync();
            return View(alerts);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string? keyword, string? location, int? categoryId, string? salaryRange)
        {
            int uid = GetUserId();
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserID == uid);
            bool isPro = user?.HasActivePremium ?? false;
            if (!isPro)
            {
                int count = await _context.JobAlerts.AsNoTracking().CountAsync(a => a.UserID == uid);
                if (count >= FreeMaxAlerts)
                {
                    TempData["ErrorMessage"] = $"Tài khoản miễn phí chỉ tạo được tối đa {FreeMaxAlerts} bộ lọc Job Alert. Nâng cấp JobMarket Pro để tạo không giới hạn và nhận Email báo việc mới tức thì!";
                    return RedirectToAction(nameof(Index));
                }
            }

            string? cleanLocation = string.IsNullOrWhiteSpace(location) ? null : location.Trim();
            if (string.Equals(cleanLocation, "Tất cả địa điểm", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(cleanLocation, "Toàn quốc", StringComparison.OrdinalIgnoreCase))
            {
                cleanLocation = null;
            }

            var alert = new JobAlert
            {
                UserID = uid,
                Keyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim(),
                Location = cleanLocation,
                CategoryID = categoryId.HasValue && categoryId.Value > 0 ? categoryId : null,
                SalaryRange = string.IsNullOrWhiteSpace(salaryRange) ? null : salaryRange.Trim(),
                IsActive = true,
                CreatedAt = DateTime.Now
            };
            _context.JobAlerts.Add(alert);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đã tạo Thông báo việc làm (Job Alert) thành công!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int id)
        {
            int uid = GetUserId();
            var alert = await _context.JobAlerts.FirstOrDefaultAsync(a => a.AlertID == id && a.UserID == uid);
            if (alert != null)
            {
                alert.IsActive = !alert.IsActive;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            int uid = GetUserId();
            var alert = await _context.JobAlerts.FirstOrDefaultAsync(a => a.AlertID == id && a.UserID == uid);
            if (alert != null)
            {
                _context.JobAlerts.Remove(alert);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Đã xóa thông báo việc làm.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
