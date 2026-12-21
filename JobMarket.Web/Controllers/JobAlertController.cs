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
                .Where(j => j.Status == "Active")
                .OrderByDescending(j => j.CreatedAt)
                .ToListAsync();

            var matches = new Dictionary<int, List<Job>>();
            foreach (var a in alerts)
            {
                var q = activeJobs.AsEnumerable();
                if (!string.IsNullOrWhiteSpace(a.Keyword))
                {
                    var kw = a.Keyword.Trim();
                    q = q.Where(j => j.Title.Contains(kw, StringComparison.OrdinalIgnoreCase)
                        || (j.Description != null && j.Description.Contains(kw, StringComparison.OrdinalIgnoreCase)));
                }
                if (!string.IsNullOrWhiteSpace(a.Location) && a.Location != "Tất cả địa điểm" && a.Location != "Toàn quốc")
                {
                    if (a.Location == "Khác" || a.Location == "Other")
                    {
                        var mainCities = new[] { "Hà Nội", "Hanoi", "TP. Hồ Chí Minh", "Hồ Chí Minh", "TP.HCM", "TP. HCM", "HCM", "Đà Nẵng", "Danang", "Cần Thơ", "Bình Dương", "Đồng Nai", "Hải Phòng", "Bắc Ninh", "Bà Rịa", "Vũng Tàu" };
                        q = q.Where(j => j.Location != null && !mainCities.Any(c => j.Location.Contains(c, StringComparison.OrdinalIgnoreCase)));
                    }
                    else if (a.Location == "TP. Hồ Chí Minh")
                    {
                        q = q.Where(j => j.Location != null && (j.Location.Contains("Hồ Chí Minh", StringComparison.OrdinalIgnoreCase) || j.Location.Contains("HCM", StringComparison.OrdinalIgnoreCase) || j.Location.Contains("Sài Gòn", StringComparison.OrdinalIgnoreCase)));
                    }
                    else
                    {
                        q = q.Where(j => j.Location != null && j.Location.Contains(a.Location, StringComparison.OrdinalIgnoreCase));
                    }
                }
                if (a.CategoryID.HasValue && a.CategoryID.Value > 0)
                {
                    q = q.Where(j => j.CategoryID == a.CategoryID.Value);
                }
                matches[a.AlertID] = q.Take(4).ToList();
            }

            ViewBag.Matches = matches;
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

            var alert = new JobAlert
            {
                UserID = uid,
                Keyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim(),
                Location = string.IsNullOrWhiteSpace(location) ? null : location.Trim(),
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
