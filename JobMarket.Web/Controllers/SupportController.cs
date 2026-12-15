using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Controllers
{
    public class SupportController : Controller
    {
        private readonly JobMarketDbContext _context;

        public SupportController(JobMarketDbContext context)
        {
            _context = context;
        }

        private int GetUserId() => int.TryParse(User.FindFirstValue("UserID"), out int id) ? id : 0;

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            int uid = GetUserId();
            var myTickets = uid > 0
                ? await _context.SupportTickets.AsNoTracking()
                    .Where(t => t.UserID == uid)
                    .OrderByDescending(t => t.CreatedAt)
                    .ToListAsync()
                : new System.Collections.Generic.List<SupportTicket>();

            ViewBag.MyTickets = myTickets;
            ViewBag.DefaultName = User.FindFirstValue("FullName") ?? "";
            ViewBag.DefaultEmail = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "";
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(string fullName, string email, string category, string subject, string message)
        {
            fullName = (fullName ?? "").Trim();
            email = (email ?? "").Trim();
            subject = (subject ?? "").Trim();
            message = (message ?? "").Trim();
            category = string.IsNullOrWhiteSpace(category) ? "Hỗ trợ chung" : category.Trim();

            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(message))
            {
                TempData["ErrorMessage"] = "Vui lòng điền đầy đủ Họ tên, Email, Tiêu đề và Nội dung cần hỗ trợ.";
                return RedirectToAction(nameof(Index));
            }

            int uid = GetUserId();
            var ticket = new SupportTicket
            {
                UserID = uid > 0 ? uid : null,
                FullName = fullName.Length > 120 ? fullName[..120] : fullName,
                Email = email.Length > 150 ? email[..150] : email,
                Category = category.Length > 40 ? category[..40] : category,
                Subject = subject.Length > 200 ? subject[..200] : subject,
                Message = message.Length > 2000 ? message[..2000] : message,
                Status = "Open",
                CreatedAt = DateTime.Now
            };
            _context.SupportTickets.Add(ticket);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đã tiếp nhận yêu cầu hỗ trợ #{ticket.TicketID}. Bộ phận CSKH sẽ phản hồi sớm nhất.";
            return RedirectToAction(nameof(Index));
        }
    }
}
