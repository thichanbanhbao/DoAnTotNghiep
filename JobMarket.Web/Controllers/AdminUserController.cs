using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobMarket.BLL.Services;
using JobMarket.DAL.Data;
using JobMarket.Web.Services;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;
using System.Linq;

namespace JobMarket.Web.Controllers
{
    [Authorize(Roles = JobMarket.Web.Services.AdminRbac.ModerationRoles)]
    public class AdminUserController : Controller
    {
        private readonly JobMarketDbContext _context;
        private readonly AuditService _audit;
        private readonly NotificationService _notifService;

        public AdminUserController(JobMarketDbContext context, AuditService audit, NotificationService notifService)
        {
            _context = context;
            _audit = audit;
            _notifService = notifService;
        }

        public async Task<IActionResult> Index(string role = "Candidate", string? q = null)
        {
            string targetRole = string.Equals(role, "Employer", StringComparison.OrdinalIgnoreCase)
                ? "Employer"
                : "Candidate";

            ViewBag.CurrentRole = targetRole;
            ViewBag.Q = q;
            var usersQuery = _context.Users.Where(u => u.Role == targetRole);

            if (!string.IsNullOrWhiteSpace(q))
            {
                var kw = q.Trim().ToLower();
                usersQuery = usersQuery.Where(u =>
                    u.FullName.ToLower().Contains(kw) ||
                    u.Email.ToLower().Contains(kw) ||
                    (u.Phone != null && u.Phone.ToLower().Contains(kw)));
            }

            if (targetRole == "Employer")
            {
                usersQuery = usersQuery.Include(u => u.Companies);
            }

            var users = await usersQuery.OrderByDescending(u => u.CreatedAt).ToListAsync();
            return View(users);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleLock(int id, string? q = null)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null || user.Role == "Admin")
            {
                TempData["ErrorMessage"] = "Tài khoản không hợp lệ hoặc không thể khóa Admin!";
                return RedirectToAction(nameof(Index), new { q });
            }

            user.IsLocked = !user.IsLocked;
            await _context.SaveChangesAsync();

            await _audit.LogAsync(user.IsLocked ? "Khóa tài khoản" : "Mở khóa tài khoản", "User", $"UserID={user.UserID}, Email={user.Email}");
            TempData["SuccessMessage"] = $"Đã {(user.IsLocked ? "khóa" : "mở khóa")} tài khoản: {user.Email}";
            return RedirectToAction(nameof(Index), new { role = user.Role, q });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AdminRbac.SuperAdmin)]
        public async Task<IActionResult> RevokePremium(int id, string? q = null)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null || (user.Role != "Candidate" && user.Role != "Employer"))
            {
                TempData["ErrorMessage"] = "Không tìm thấy tài khoản hợp lệ để hủy gói Pro.";
                return RedirectToAction(nameof(Index), new { q });
            }

            var prevExp = user.PremiumExpirationDate;
            user.IsPremium = false;
            user.PremiumExpirationDate = null;

            var boostedResumes = await _context.Resumes
                .Where(r => r.UserID == id && r.BoostedUntil != null && r.BoostedUntil > DateTime.Now)
                .ToListAsync();
            foreach (var r in boostedResumes)
            {
                r.BoostedUntil = null;
            }

            await _context.SaveChangesAsync();

            await _audit.LogAsync("Thu hồi gói Pro", "User", $"UserID={user.UserID}, Email={user.Email}, Hạn cũ={(prevExp.HasValue ? prevExp.Value.ToString("dd/MM/yyyy") : "N/A")}");
            await _notifService.CreateNotificationAsync(
                user.UserID,
                "Gói JobMarket Pro đã bị thu hồi",
                "Quản trị viên đã hủy hiệu lực gói JobMarket Pro trên tài khoản của bạn. Bạn có thể đăng ký lại tại trang Gói dịch vụ.",
                "/Premium"
            );

            TempData["SuccessMessage"] = $"Đã hủy gói Pro của tài khoản {user.Email} (tài khoản đã về Free, có thể thanh toán lại).";
            return RedirectToAction(nameof(Index), new { role = user.Role, q });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AdminRbac.SuperAdmin)]
        public async Task<IActionResult> GrantPremium(int id, int days = 30, string? q = null)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null || (user.Role != "Candidate" && user.Role != "Employer"))
            {
                TempData["ErrorMessage"] = "Không tìm thấy tài khoản hợp lệ để cấp gói Pro.";
                return RedirectToAction(nameof(Index), new { q });
            }

            int safeDays = Math.Clamp(days, 1, 365);
            var baseDate = (user.HasActivePremium && user.PremiumExpirationDate.HasValue)
                ? user.PremiumExpirationDate.Value
                : DateTime.Now;

            user.IsPremium = true;
            user.PremiumExpirationDate = baseDate.AddDays(safeDays);
            await _context.SaveChangesAsync();

            await _audit.LogAsync("Cấp gói Pro thủ công", "User", $"UserID={user.UserID}, Email={user.Email}, Hết hạn={user.PremiumExpirationDate:dd/MM/yyyy}");
            await _notifService.CreateNotificationAsync(
                user.UserID,
                "Tài khoản đã được kích hoạt JobMarket Pro",
                $"Quản trị viên đã kích hoạt gói JobMarket Pro ({safeDays} ngày) cho tài khoản của bạn. Hiệu lực đến {user.PremiumExpirationDate:dd/MM/yyyy}.",
                "/Premium"
            );

            TempData["SuccessMessage"] = $"Đã cấp gói Pro ({safeDays} ngày) cho tài khoản: {user.Email}";
            return RedirectToAction(nameof(Index), new { role = user.Role, q });
        }
    }
}
