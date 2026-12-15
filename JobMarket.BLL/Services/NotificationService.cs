using JobMarket.DAL.Repositories;
using JobMarket.Models.Entities;

namespace JobMarket.BLL.Services
{
    public class NotificationService
    {
        private readonly NotificationRepository _notifRepo;

        public NotificationService(NotificationRepository notifRepo)
        {
            _notifRepo = notifRepo;
        }

        public async Task<List<Notification>> GetUserNotificationsAsync(int userId)
        {
            return await _notifRepo.GetByUserIdAsync(userId);
        }

        public async Task<int> GetUnreadCountAsync(int userId)
        {
            return await _notifRepo.GetUnreadCountAsync(userId);
        }

        public async Task MarkAsReadAsync(int notificationId, int userId)
        {
            await _notifRepo.MarkAsReadAsync(notificationId, userId);
        }

        public async Task MarkAllAsReadAsync(int userId)
        {
            await _notifRepo.MarkAllAsReadAsync(userId);
        }

        // Tạo thông báo mới
        public async Task CreateNotificationAsync(int userId, string title, string message, string? linkUrl = null)
        {
            var notification = new Notification
            {
                UserID = userId,
                Title = title,
                Message = message,
                LinkUrl = linkUrl,
                CreatedAt = DateTime.Now,
                IsRead = false
            };

            await _notifRepo.AddAsync(notification);
        }
    }
}
