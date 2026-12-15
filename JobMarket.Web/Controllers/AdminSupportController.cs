using System;
using System.Linq;
using System.Threading.Tasks;
using JobMarket.BLL.Services;
using JobMarket.DAL.Data;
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

        public AdminSupportController(JobMarketDbContext context, NotificationService notif, AuditService audit)
        {
            _context = context;
            _notif = notif;
            _audit = audit;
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
            return View(list);
        }

        [HttpPost]
        public async Task<IActionResult> Reply(int ticketId, string status, string staffReply, bool unlockAccount = false)
        {
            var ticket = await _context.SupportTickets.FindAsync(ticketId);
            if (ticket == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy yêu cầu hỗ trợ.";
                return RedirectToAction(nameof(Index));
            }

            ticket.Status = new[] { "Open", "InProgress", "Resolved" }.Contains(status) ? status : "Resolved";
            ticket.StaffReply = (staffReply ?? "").Trim();
            if (ticket.Status == "Resolved") ticket.ResolvedAt = DateTime.Now;

            if (unlockAccount)
            {
                var u = ticket.UserID.HasValue
                    ? await _context.Users.FindAsync(ticket.UserID.Value)
                    : await _context.Users.FirstOrDefaultAsync(x => x.Email.ToLower() == ticket.Email.ToLower());
                if (u != null && u.IsLocked)
                {
                    u.IsLocked = false;
                    await _audit.LogAsync("CSKH mở khóa tài khoản", "User", $"Ticket #{ticket.TicketID}: {u.Email}");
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
            TempData["SuccessMessage"] = $"Đã cập nhật yêu cầu hỗ trợ #{ticket.TicketID}.";
            return RedirectToAction(nameof(Index));
        }
    }
}
