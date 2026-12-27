using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobMarket.BLL.Services;
using JobMarket.DAL.Data;
using JobMarket.Web.Services;
using Microsoft.EntityFrameworkCore;
using System;
using System.Net;
using System.Security.Cryptography;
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
        private readonly EmailService? _emailService;

        public AdminUserController(
            JobMarketDbContext context,
            AuditService audit,
            NotificationService notifService,
            EmailService? emailService = null)
        {
            _context = context;
            _audit = audit;
            _notifService = notifService;
            _emailService = emailService;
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
        public async Task<IActionResult> RevokePremium(int id, bool refund = false, string? q = null, string? role = null)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null || (user.Role != "Candidate" && user.Role != "Employer"))
            {
                TempData["ErrorMessage"] = "Không tìm thấy tài khoản hợp lệ để hủy gói Pro.";
                return RedirectToAction(nameof(Index), new { role = role ?? "Candidate", q });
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

            decimal refundedAmount = 0m;
            int? refundedTxId = null;
            if (refund)
            {
                var latestCompletedTx = await _context.Transactions
                    .Where(t => t.UserID == id && t.Status == "Completed")
                    .OrderByDescending(t => t.CreatedAt)
                    .FirstOrDefaultAsync();

                if (latestCompletedTx != null)
                {
                    latestCompletedTx.Status = "Refunded";
                    refundedAmount = latestCompletedTx.Amount;
                    refundedTxId = latestCompletedTx.TransactionID;
                }
            }

            await _context.SaveChangesAsync();

            if (refundedTxId.HasValue)
            {
                await _audit.LogAsync(
                    "Thu hồi gói Pro & Hoàn tiền",
                    "Transaction",
                    $"UserID={user.UserID}, Email={user.Email}, GD=#{refundedTxId.Value}, Hoàn tiền={refundedAmount:N0} VNĐ, Hạn cũ={(prevExp.HasValue ? prevExp.Value.ToString("dd/MM/yyyy") : "N/A")}");

                await _notifService.CreateNotificationAsync(
                    user.UserID,
                    "Đã hủy gói JobMarket Pro & Hoàn tiền",
                    $"Quản trị viên đã hủy gói JobMarket Pro và ghi nhận hoàn tiền {refundedAmount:N0} VNĐ cho giao dịch #{refundedTxId.Value}.",
                    "/Premium"
                );

                TempData["SuccessMessage"] = $"Đã thu hồi gói Pro và hoàn tiền {refundedAmount:N0} VNĐ (GD #{refundedTxId.Value} đã trừ khỏi tổng doanh thu) cho {user.Email}.";
            }
            else
            {
                await _audit.LogAsync(
                    "Thu hồi gói Pro (Không hoàn tiền)",
                    "User",
                    $"UserID={user.UserID}, Email={user.Email}, Hạn cũ={(prevExp.HasValue ? prevExp.Value.ToString("dd/MM/yyyy") : "N/A")}");

                await _notifService.CreateNotificationAsync(
                    user.UserID,
                    "Gói JobMarket Pro đã bị thu hồi",
                    "Quản trị viên đã hủy hiệu lực gói JobMarket Pro trên tài khoản của bạn. Bạn có thể đăng ký lại tại trang Gói dịch vụ.",
                    "/Premium"
                );

                TempData["SuccessMessage"] = refund
                    ? $"Đã thu hồi gói Pro của {user.Email} (gói được cấp thủ công nên không có giao dịch thu tiền để hoàn)."
                    : $"Đã thu hồi gói Pro (không hoàn tiền) của tài khoản {user.Email}.";
            }

            return RedirectToAction(nameof(Index), new { role = user.Role, q });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetUserPassword(int id, string? q = null)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null || (user.Role != "Candidate" && user.Role != "Employer"))
            {
                TempData["ErrorMessage"] = "Không tìm thấy tài khoản người dùng hợp lệ để cấp lại mật khẩu.";
                return RedirectToAction(nameof(Index), new { q });
            }

            string tempPassword = $"Jm@{RandomNumberGenerator.GetInt32(100000, 999999)}";
            user.PasswordHash = BCryptHelper.HashPassword(tempPassword);
            await _context.SaveChangesAsync();

            await _audit.LogAsync("Cấp lại mật khẩu người dùng", "User", $"UserID={user.UserID}, Email={user.Email}");
            await _notifService.CreateNotificationAsync(
                user.UserID,
                "Mật khẩu tài khoản đã được đặt lại",
                "Quản trị viên vừa cấp mật khẩu khôi phục mới cho tài khoản của bạn. Vui lòng đổi lại mật khẩu cá nhân sau khi đăng nhập.",
                "/Profile"
            );

            if (_emailService != null && !string.IsNullOrWhiteSpace(user.Email))
            {
                _ = _emailService.SendEmailAsync(
                    user.Email,
                    "[JobMarket] Cấp lại mật khẩu đăng nhập tài khoản",
                    $"<p>Xin chào <strong>{WebUtility.HtmlEncode(user.FullName)}</strong>,</p>" +
                    $"<p>Mật khẩu đăng nhập tạm thời mới của bạn là: <strong>{WebUtility.HtmlEncode(tempPassword)}</strong></p>" +
                    "<p>Vui lòng đăng nhập và đổi sang mật khẩu riêng trong phần Hồ sơ cá nhân.</p>");
            }

            TempData["SuccessMessage"] = $"Đã cấp mật khẩu mới [{tempPassword}] cho {user.Email} (đồng thời gửi qua email đăng ký).";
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
