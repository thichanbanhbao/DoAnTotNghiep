using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Threading.Tasks;
using JobMarket.BLL.Services;
using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using JobMarket.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Controllers
{
    [Authorize(Roles = AdminRbac.SupportRoles)]
    public class AdminSupportController : Controller
    {
        private readonly JobMarketDbContext _context;
        private readonly NotificationService _notif;
        private readonly AuditService _audit;
        private readonly EmailService? _emailService;

        public AdminSupportController(
            JobMarketDbContext context,
            NotificationService notif,
            AuditService audit,
            EmailService? emailService = null)
        {
            _context = context;
            _notif = notif;
            _audit = audit;
            _emailService = emailService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string status = "")
        {
            ViewBag.CurrentStatus = status;
            var query = _context.SupportTickets.AsNoTracking().Include(t => t.User).AsQueryable();
            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(t => t.Status == status);
            }
            var list = await query.OrderByDescending(t => t.CreatedAt).ToListAsync();

            // Tự động đối chiếu email của những phiếu khách gửi khi chưa đăng nhập để hiển thị trạng thái tài khoản thật
            var emailsNeedLookup = list
                .Where(t => t.User == null && !string.IsNullOrWhiteSpace(t.Email))
                .Select(t => t.Email.Trim().ToLower())
                .Distinct()
                .ToList();

            var usersByEmail = emailsNeedLookup.Count > 0
                ? await _context.Users.AsNoTracking()
                    .Where(u => emailsNeedLookup.Contains(u.Email.ToLower()))
                    .ToDictionaryAsync(u => u.Email.ToLower(), u => u)
                : new Dictionary<string, User>();

            var matchedUsers = new Dictionary<int, User>();
            foreach (var t in list)
            {
                if (t.User != null)
                {
                    matchedUsers[t.TicketID] = t.User;
                }
                else if (!string.IsNullOrWhiteSpace(t.Email) &&
                         usersByEmail.TryGetValue(t.Email.Trim().ToLower(), out var foundUser))
                {
                    matchedUsers[t.TicketID] = foundUser;
                }
            }

            ViewBag.MatchedUsers = matchedUsers;
            return View(list);
        }

        private async Task<User?> ResolveTicketUserAsync(SupportTicket ticket)
        {
            if (ticket.UserID.HasValue)
            {
                var byId = await _context.Users.FindAsync(ticket.UserID.Value);
                if (byId != null) return byId;
            }
            if (!string.IsNullOrWhiteSpace(ticket.Email))
            {
                var em = ticket.Email.Trim().ToLower();
                return await _context.Users.FirstOrDefaultAsync(x => x.Email.ToLower() == em);
            }
            return null;
        }

        /// <summary>
        /// Xử lý tự động 1-chạm (Mở khóa TK / Cấp mật khẩu mới / Thu hồi gói & Hoàn tiền) và tự đóng phiếu.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuickAction(int ticketId, string actionType, string? currentStatus = null)
        {
            var ticket = await _context.SupportTickets.FindAsync(ticketId);
            if (ticket == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy yêu cầu hỗ trợ.";
                return RedirectToAction(nameof(Index), new { status = currentStatus });
            }

            var user = await ResolveTicketUserAsync(ticket);
            if (user == null || AdminRbac.IsAdminPortalRole(user.Role))
            {
                TempData["ErrorMessage"] = $"Không tìm thấy tài khoản Ứng viên / Nhà tuyển dụng khớp với email '{ticket.Email}'.";
                return RedirectToAction(nameof(Index), new { status = currentStatus });
            }

            ticket.UserID ??= user.UserID;

            if (string.Equals(actionType, "unlock", StringComparison.OrdinalIgnoreCase))
            {
                user.IsLocked = false;
                ticket.Status = "Resolved";
                ticket.ResolvedAt = DateTime.Now;
                ticket.StaffReply = "Tài khoản của bạn đã được mở khóa thành công. Bạn có thể đăng nhập và sử dụng hệ thống bình thường.";
                await _context.SaveChangesAsync();

                await _audit.LogAsync("CSKH mở khóa 1-chạm", "User", $"Ticket #{ticket.TicketID}: Mở khóa {user.Email}");
                await _notif.CreateNotificationAsync(user.UserID, $"Đã mở khóa tài khoản (#{ticket.TicketID})", ticket.StaffReply, "/Support");
                if (_emailService != null && !string.IsNullOrWhiteSpace(user.Email))
                {
                    _ = _emailService.SendEmailAsync(
                        user.Email,
                        $"[JobMarket] Tài khoản của bạn đã được mở khóa (Phiếu #{ticket.TicketID})",
                        $"<p>Xin chào <strong>{WebUtility.HtmlEncode(user.FullName)}</strong>,</p><p>{WebUtility.HtmlEncode(ticket.StaffReply)}</p>");
                }

                TempData["SuccessMessage"] = $"Đã mở khóa ngay tài khoản {user.Email} và hoàn tất yêu cầu #{ticket.TicketID}.";
            }
            else if (string.Equals(actionType, "reset_password", StringComparison.OrdinalIgnoreCase))
            {
                string tempPassword = $"Jm@{RandomNumberGenerator.GetInt32(100000, 999999)}";
                user.PasswordHash = BCryptHelper.HashPassword(tempPassword);
                ticket.Status = "Resolved";
                ticket.ResolvedAt = DateTime.Now;
                ticket.StaffReply = "Bộ phận CSKH đã cấp lại mật khẩu khôi phục mới và gửi trực tiếp tới email đăng ký tài khoản của bạn. Vui lòng đổi lại mật khẩu cá nhân sau khi đăng nhập.";
                await _context.SaveChangesAsync();

                await _audit.LogAsync("CSKH cấp lại mật khẩu 1-chạm", "User", $"Ticket #{ticket.TicketID}: Cấp MK mới cho {user.Email}");
                await _notif.CreateNotificationAsync(user.UserID, $"Đã cấp lại mật khẩu (#{ticket.TicketID})", ticket.StaffReply, "/Profile");
                if (_emailService != null && !string.IsNullOrWhiteSpace(user.Email))
                {
                    _ = _emailService.SendEmailAsync(
                        user.Email,
                        $"[JobMarket] Mật khẩu khôi phục tài khoản (Phiếu #{ticket.TicketID})",
                        $"<p>Xin chào <strong>{WebUtility.HtmlEncode(user.FullName)}</strong>,</p>" +
                        $"<p>Theo yêu cầu hỗ trợ #{ticket.TicketID}, mật khẩu đăng nhập tạm thời mới của bạn là: <strong>{WebUtility.HtmlEncode(tempPassword)}</strong></p>" +
                        "<p>Vui lòng đăng nhập và đổi sang mật khẩu riêng tại mục Hồ sơ cá nhân.</p>");
                }

                TempData["SuccessMessage"] = $"Đã cấp mật khẩu mới [{tempPassword}] cho {user.Email} (đã gửi email) và hoàn tất phiếu #{ticket.TicketID}.";
            }
            else if (string.Equals(actionType, "refund_pro", StringComparison.OrdinalIgnoreCase))
            {
                if (!User.IsInRole(AdminRbac.SuperAdmin))
                {
                    TempData["ErrorMessage"] = "Chỉ Super Admin mới có quyền phê duyệt hoàn tiền gói Pro.";
                    return RedirectToAction(nameof(Index), new { status = currentStatus });
                }

                user.IsPremium = false;
                user.PremiumExpirationDate = null;
                var boosted = await _context.Resumes
                    .Where(r => r.UserID == user.UserID && r.BoostedUntil != null && r.BoostedUntil > DateTime.Now)
                    .ToListAsync();
                foreach (var r in boosted) r.BoostedUntil = null;

                var latestTx = await _context.Transactions
                    .Where(t => t.UserID == user.UserID && t.Status == "Completed")
                    .OrderByDescending(t => t.CreatedAt)
                    .FirstOrDefaultAsync();

                decimal refundedAmt = 0m;
                int? txId = null;
                if (latestTx != null)
                {
                    latestTx.Status = "Refunded";
                    refundedAmt = latestTx.Amount;
                    txId = latestTx.TransactionID;
                }

                ticket.Status = "Resolved";
                ticket.ResolvedAt = DateTime.Now;
                ticket.StaffReply = txId.HasValue
                    ? $"Đã hủy gói JobMarket Pro và hoàn tiền {refundedAmt:N0} VNĐ cho giao dịch #{txId.Value} theo yêu cầu của bạn."
                    : "Đã hủy hiệu lực gói JobMarket Pro trên tài khoản theo yêu cầu của bạn.";
                await _context.SaveChangesAsync();

                await _audit.LogAsync("CSKH hủy Pro & Hoàn tiền", "Transaction", $"Ticket #{ticket.TicketID}: {user.Email}, GD={(txId.HasValue ? "#" + txId.Value : "N/A")}, Hoàn={refundedAmt:N0} VNĐ");
                await _notif.CreateNotificationAsync(user.UserID, $"Hoàn tất xử lý gói Pro (#{ticket.TicketID})", ticket.StaffReply, "/Premium");

                TempData["SuccessMessage"] = txId.HasValue
                    ? $"Đã hủy Pro, hoàn tiền {refundedAmt:N0} VNĐ (GD #{txId.Value}) cho {user.Email} và hoàn tất phiếu #{ticket.TicketID}."
                    : $"Đã hủy Pro của {user.Email} và hoàn tất phiếu #{ticket.TicketID}.";
            }

            return RedirectToAction(nameof(Index), new { status = currentStatus });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reply(int ticketId, string status, string? staffReply, bool unlockAccount = false, string? currentStatus = null)
        {
            var ticket = await _context.SupportTickets.FindAsync(ticketId);
            if (ticket == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy yêu cầu hỗ trợ.";
                return RedirectToAction(nameof(Index), new { status = currentStatus });
            }

            ticket.Status = new[] { "Open", "InProgress", "Resolved" }.Contains(status) ? status : "Resolved";
            var trimmedReply = (staffReply ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(trimmedReply))
            {
                ticket.StaffReply = trimmedReply;
            }

            var u = await ResolveTicketUserAsync(ticket);
            if (u != null && !AdminRbac.IsAdminPortalRole(u.Role))
            {
                ticket.UserID ??= u.UserID;
            }

            // Nếu chuyển phiếu thuộc nhóm "Mở khóa tài khoản" sang "Đã xử lý" (hoặc có tích mở khóa) -> tự động mở khóa luôn để tránh bỏ sót thủ công
            bool isUnlockTicket =
                ticket.Category.Contains("Mở khóa", StringComparison.OrdinalIgnoreCase) ||
                ticket.Subject.Contains("mở khóa", StringComparison.OrdinalIgnoreCase);

            bool autoUnlocked = false;
            if (u != null && !AdminRbac.IsAdminPortalRole(u.Role) && u.IsLocked &&
                (unlockAccount || (ticket.Status == "Resolved" && isUnlockTicket)))
            {
                u.IsLocked = false;
                autoUnlocked = true;
                await _audit.LogAsync("CSKH mở khóa tài khoản", "User", $"Ticket #{ticket.TicketID}: {u.Email}");
            }

            if (ticket.Status == "Resolved")
            {
                ticket.ResolvedAt = DateTime.Now;
                if (string.IsNullOrWhiteSpace(ticket.StaffReply))
                {
                    ticket.StaffReply = autoUnlocked
                        ? "Tài khoản của bạn đã được mở khóa theo yêu cầu."
                        : "Yêu cầu của bạn đã được bộ phận CSKH tiếp nhận và xử lý hoàn tất.";
                }
            }

            await _context.SaveChangesAsync();

            if (ticket.UserID.HasValue && !string.IsNullOrWhiteSpace(ticket.StaffReply))
            {
                await _notif.CreateNotificationAsync(
                    ticket.UserID.Value,
                    $"Phản hồi hỗ trợ #{ticket.TicketID}",
                    ticket.StaffReply,
                    "/Support"
                );
            }

            await _audit.LogAsync("Xử lý yêu cầu CSKH", "SupportTicket", $"#{ticket.TicketID} -> {ticket.Status}");
            TempData["SuccessMessage"] = autoUnlocked
                ? $"Đã tự động mở khóa tài khoản {u!.Email} và cập nhật yêu cầu #{ticket.TicketID} sang Đã xử lý."
                : $"Đã tự động lưu trạng thái yêu cầu hỗ trợ #{ticket.TicketID}.";
            return RedirectToAction(nameof(Index), new { status = currentStatus });
        }
    }
}
