using JobMarket.DAL.Data;
using JobMarket.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly JobMarketDbContext _db;
        private readonly IServiceScopeFactory _scopes;
        public ChatHub(JobMarketDbContext db, IServiceScopeFactory scopes) { _db = db; _scopes = scopes; }

        public static string Group(int userId) => ChatDelivery.Group(userId);

        public override async Task OnConnectedAsync()
        {
            var uid = ChatAccess.GetUserId(Context.User);
            if (uid > 0)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, Group(uid));
                if (PresenceTracker.Connect(uid)) await NotifyPresence(uid, true);
            }
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var uid = ChatAccess.GetUserId(Context.User);
            if (uid > 0 && PresenceTracker.Disconnect(uid)) await NotifyPresence(uid, false);
            await base.OnDisconnectedAsync(exception);
        }

        private async Task NotifyPresence(int uid, bool online)
        {
            foreach (var p in await ChatAccess.PartnerIdsAsync(_db, uid))
                await Clients.Group(Group(p)).SendAsync("Presence", uid, online);
        }

        /// <summary>Danh sách đối tác (có quan hệ ứng tuyển) đang online.</summary>
        public async Task<List<int>> GetOnline()
        {
            var me = ChatAccess.GetUserId(Context.User);
            var partners = await ChatAccess.PartnerIdsAsync(_db, me);
            return partners.Where(PresenceTracker.IsOnline).ToList();
        }

        /// <summary>Báo "đang gõ" tới đối tác (chỉ khi có quyền chat).</summary>
        public async Task Typing(int receiverId)
        {
            var me = ChatAccess.GetUserId(Context.User);
            if (me <= 0 || !await ChatAccess.CanChatAsync(_db, me, receiverId)) return;
            await Clients.Group(Group(receiverId)).SendAsync("Typing", me);
        }

        /// <summary>Gửi tin nhắn. Nội dung lưu thô, client luôn hiển thị bằng textContent (chống XSS).</summary>
        public async Task SendMessage(int receiverId, string content, int? applicationId)
        {
            var senderId = ChatAccess.GetUserId(Context.User);
            content = (content ?? "").Trim();
            if (senderId <= 0 || content.Length == 0) return;
            if (content.Length > ChatAccess.MaxLength) content = content[..ChatAccess.MaxLength];
            if (!await ChatAccess.CanChatAsync(_db, senderId, receiverId))
                throw new HubException("Bạn chỉ có thể nhắn tin khi có quan hệ ứng tuyển.");

            if (await _db.Users.AnyAsync(u => u.UserID == receiverId && u.IsLocked))
                throw new HubException("Người dùng này hiện không khả dụng.");

            var http = Context.GetHttpContext();
            var baseUrl = http == null ? null : $"{http.Request.Scheme}://{http.Request.Host}";
            await ChatDelivery.DeliverAsync(_db, Clients, _scopes, senderId, receiverId, content, null, null, applicationId, baseUrl);
        }

        public async Task MarkRead(int partnerId)
        {
            var me = ChatAccess.GetUserId(Context.User);
            if (me <= 0) return;
            var unread = await _db.ChatMessages.Where(m => m.SenderID == partnerId && m.ReceiverID == me && !m.IsRead).ToListAsync();
            foreach (var m in unread) m.IsRead = true;
            if (unread.Count > 0) await _db.SaveChangesAsync();
            await Clients.Group(Group(partnerId)).SendAsync("MessagesRead", me);
        }
    }
}
