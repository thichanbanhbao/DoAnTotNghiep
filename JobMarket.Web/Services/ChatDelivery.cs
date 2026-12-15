using System.Collections.Concurrent;
using System.Net;
using JobMarket.BLL.Services;
using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Services
{
    /// <summary>Theo dõi số kết nối SignalR của mỗi user (online khi ≥ 1).</summary>
    public static class PresenceTracker
    {
        private static readonly ConcurrentDictionary<int, int> Counts = new();

        /// <summary>true nếu đây là kết nối đầu tiên (user vừa online).</summary>
        public static bool Connect(int userId) => Counts.AddOrUpdate(userId, 1, (_, c) => c + 1) == 1;

        /// <summary>true nếu đây là kết nối cuối cùng (user vừa offline).</summary>
        public static bool Disconnect(int userId)
        {
            int left = Counts.AddOrUpdate(userId, 0, (_, c) => Math.Max(0, c - 1));
            if (left == 0) { Counts.TryRemove(new KeyValuePair<int, int>(userId, 0)); return true; }
            return false;
        }

        public static bool IsOnline(int userId) => Counts.TryGetValue(userId, out var c) && c > 0;
    }

    /// <summary>Lưu + đẩy tin nhắn realtime + email thông báo (dùng chung cho Hub và upload).</summary>
    public static class ChatDelivery
    {
        public static string Group(int userId) => "user-" + userId;

        public static object ToPayload(ChatMessage m) => new
        {
            id = m.ChatMessageID,
            senderId = m.SenderID,
            receiverId = m.ReceiverID,
            content = m.Content,
            attachmentUrl = m.AttachmentUrl,
            attachmentName = m.AttachmentName,
            sentAt = m.SentAt.ToString("HH:mm dd/MM/yyyy")
        };

        /// <summary>Quyền đã được kiểm tra bởi người gọi. Trả về tin nhắn đã lưu.</summary>
        public static async Task<ChatMessage> DeliverAsync(JobMarketDbContext db, IHubClients<IClientProxy> clients, IServiceScopeFactory scopes,
            int senderId, int receiverId, string content, string? attachmentUrl, string? attachmentName, int? applicationId, string? baseUrl)
        {
            // Có tin chưa đọc từ người gửi trước đó chưa? (để chống spam email)
            bool hadUnread = await db.ChatMessages.AnyAsync(m => m.SenderID == senderId && m.ReceiverID == receiverId && !m.IsRead);

            var msg = new ChatMessage
            {
                SenderID = senderId, ReceiverID = receiverId, ApplicationID = applicationId,
                Content = content, AttachmentUrl = attachmentUrl, AttachmentName = attachmentName,
                SentAt = DateTime.Now, IsRead = false
            };
            db.ChatMessages.Add(msg);
            await db.SaveChangesAsync();

            var payload = ToPayload(msg);
            await clients.Group(Group(receiverId)).SendAsync("ReceiveMessage", payload);
            await clients.Group(Group(senderId)).SendAsync("ReceiveMessage", payload);

            if (!hadUnread && !PresenceTracker.IsOnline(receiverId))
                _ = Task.Run(() => SendEmailAsync(scopes, senderId, receiverId, content, attachmentName, baseUrl));
            return msg;
        }

        private static async Task SendEmailAsync(IServiceScopeFactory scopes, int senderId, int receiverId, string content, string? attachmentName, string? baseUrl)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<JobMarketDbContext>();
                var receiver = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserID == receiverId);
                if (receiver == null || !receiver.NotifyChatEmail || receiver.IsLocked) return;
                var sender = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserID == senderId);
                var email = scope.ServiceProvider.GetService<EmailService>();
                if (email == null) return;
                var (subject, body) = BuildEmail(sender?.FullName ?? "Một người dùng", receiver.FullName, content, attachmentName, baseUrl);
                await email.SendEmailAsync(receiver.Email, subject, body);
            }
            catch { /* email là tùy chọn, không làm hỏng luồng chat */ }
        }

        public static (string Subject, string Body) BuildEmail(string senderName, string receiverName, string content, string? attachmentName, string? baseUrl)
        {
            string snippet = content.Length > 200 ? content[..200] + "…" : content;
            if (string.IsNullOrWhiteSpace(snippet) && attachmentName != null) snippet = "[Tệp đính kèm] " + attachmentName;
            string link = (baseUrl ?? "").TrimEnd('/') + "/Chat";
            string body = $"<div style='font-family:Arial,sans-serif'><p>Xin chào <b>{WebUtility.HtmlEncode(receiverName)}</b>,</p>" +
                          $"<p><b>{WebUtility.HtmlEncode(senderName)}</b> vừa gửi cho bạn một tin nhắn trên JobMarket:</p>" +
                          $"<blockquote style='border-left:4px solid #00b14f;padding:8px 12px;background:#f8fafc;white-space:pre-wrap'>{WebUtility.HtmlEncode(snippet)}</blockquote>" +
                          $"<p><a href='{WebUtility.HtmlEncode(link)}'>Mở hộp thư</a></p>" +
                          "<p style='color:#888;font-size:12px'>Bạn có thể tắt email này trong Hồ sơ cá nhân.</p></div>";
            return ($"[JobMarket] Tin nhắn mới từ {senderName}", body);
        }
    }
}
