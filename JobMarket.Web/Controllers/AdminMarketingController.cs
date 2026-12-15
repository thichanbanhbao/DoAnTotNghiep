using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobMarket.DAL.Data;
using JobMarket.Web.Services;
using JobMarket.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System.Linq;

namespace JobMarket.Web.Controllers
{
    [Authorize(Roles = JobMarket.Web.Services.AdminRbac.ContentRoles)]
    public class AdminMarketingController : Controller
    {
        private readonly JobMarketDbContext _context;
        private readonly AuditService _audit;

        public AdminMarketingController(JobMarketDbContext context, AuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.TotalCandidates = await _context.Users.CountAsync(u => u.Role == "Candidate");
            ViewBag.TotalEmployers = await _context.Users.CountAsync(u => u.Role == "Employer");
            ViewBag.TotalNotifications = await _context.Notifications.CountAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendGlobalNotification(string title, string message, string targetRole = "All")
        {
            if (string.IsNullOrEmpty(title) || string.IsNullOrEmpty(message))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập đầy đủ tiêu đề và nội dung!";
                return RedirectToAction(nameof(Index));
            }

            var usersQuery = _context.Users.AsQueryable();
            if (targetRole != "All")
            {
                usersQuery = usersQuery.Where(u => u.Role == targetRole);
            }

            var users = await usersQuery.ToListAsync();
            
            foreach (var user in users)
            {
                var notification = new Notification
                {
                    UserID = user.UserID,
                    Title = title,
                    Message = message,
                    IsRead = false,
                    CreatedAt = DateTime.Now
                };
                _context.Notifications.Add(notification);
            }

            await _context.SaveChangesAsync();

            await _audit.LogAsync("Gửi thông báo hàng loạt", "Notification", $"Đối tượng={targetRole}, Số người={users.Count}, Tiêu đề={title}");
        TempData["SuccessMessage"] = $"Đã gửi thông báo tới {users.Count} người dùng ({targetRole}).";
            return RedirectToAction(nameof(Index));
        }
    }
}
