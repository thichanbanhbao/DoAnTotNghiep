using JobMarket.BLL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Controllers
{
    [Authorize]
    [Route("[controller]")]
    public class NotificationController : Controller
    {
        private readonly NotificationService _notificationService;

        private readonly JobMarket.DAL.Data.JobMarketDbContext _db;

        public NotificationController(NotificationService notificationService, JobMarket.DAL.Data.JobMarketDbContext db)
        {
            _notificationService = notificationService;
            _db = db;
        }

        // Trung tâm thông báo: /Notification  hoặc /Notification/Index?filter=unread&page=1
        [HttpGet("")]
        [HttpGet("Index")]
        public async Task<IActionResult> Index(string filter = "all", int page = 1)
        {
            var userId = GetCurrentUserId();
            if (userId == 0) return Challenge();
            const int pageSize = 15;
            var q = _db.Notifications.AsNoTracking().Where(n => n.UserID == userId);
            if (filter == "unread") q = q.Where(n => !n.IsRead);
            else if (filter == "read") q = q.Where(n => n.IsRead);
            else filter = "all";

            int total = await q.CountAsync();
            int pages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            page = Math.Clamp(page, 1, pages);
            var items = await q.OrderByDescending(n => n.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            ViewBag.Filter = filter;
            ViewBag.Page = page;
            ViewBag.Pages = pages;
            ViewBag.Total = total;
            ViewBag.Unread = await _db.Notifications.CountAsync(n => n.UserID == userId && !n.IsRead);
            return View(items);
        }

        [HttpPost("ReadAllForm")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReadAllForm(string filter = "all")
        {
            var userId = GetCurrentUserId();
            if (userId == 0) return Challenge();
            await _notificationService.MarkAllAsReadAsync(userId);
            return RedirectToAction(nameof(Index), new { filter });
        }

        [HttpPost("ReadForm/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReadForm(int id, string filter = "all", string? go = null)
        {
            var userId = GetCurrentUserId();
            if (userId == 0) return Challenge();
            await _notificationService.MarkAsReadAsync(id, userId);
            if (!string.IsNullOrEmpty(go) && Url.IsLocalUrl(go)) return LocalRedirect(go);
            return RedirectToAction(nameof(Index), new { filter });
        }

        [HttpPost("Delete/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string filter = "all")
        {
            var userId = GetCurrentUserId();
            if (userId == 0) return Challenge();
            await _db.Notifications.Where(n => n.NotificationID == id && n.UserID == userId).ExecuteDeleteAsync();
            return RedirectToAction(nameof(Index), new { filter });
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst("UserID");
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
            {
                return userId;
            }
            return 0;
        }

        // API Endpoint: Get user recent notifications
        [HttpGet]
        [Route("GetNotifications")]
        public async Task<IActionResult> GetNotifications()
        {
            var userId = GetCurrentUserId();
            if (userId == 0) return Unauthorized();

            var notifications = await _notificationService.GetUserNotificationsAsync(userId);
            var unreadCount = await _notificationService.GetUnreadCountAsync(userId);

            return Json(new { success = true, notifications, unreadCount });
        }

        // API Endpoint: Mark notification as read
        [HttpPost]
        [Route("MarkAsRead/{id}")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var userId = GetCurrentUserId();
            if (userId == 0) return Unauthorized();

            await _notificationService.MarkAsReadAsync(id, userId);
            
            return Json(new { success = true });
        }

        // API Endpoint: Mark all as read
        [HttpPost]
        [Route("MarkAllAsRead")]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var userId = GetCurrentUserId();
            if (userId == 0) return Unauthorized();

            await _notificationService.MarkAllAsReadAsync(userId);

            return Json(new { success = true });
        }
    }
}
