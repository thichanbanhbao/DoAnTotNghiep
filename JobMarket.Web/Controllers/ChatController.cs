using JobMarket.DAL.Data;
using JobMarket.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Controllers
{
    [Authorize]
    public class ChatController : Controller
    {
        private readonly JobMarketDbContext _db;
        private readonly Microsoft.AspNetCore.SignalR.IHubContext<JobMarket.Web.Hubs.ChatHub>? _hub;
        private readonly IServiceScopeFactory? _scopes;
        private readonly IWebHostEnvironment? _env;

        public ChatController(JobMarketDbContext db,
            Microsoft.AspNetCore.SignalR.IHubContext<JobMarket.Web.Hubs.ChatHub>? hub = null,
            IServiceScopeFactory? scopes = null, IWebHostEnvironment? env = null)
        {
            _db = db; _hub = hub; _scopes = scopes; _env = env;
        }

        // POST /Chat/Upload  (multipart: receiverId, file, content?) — gửi ảnh/tệp
        [HttpPost]
        [RequestSizeLimit(11 * 1024 * 1024)]
        public async Task<IActionResult> Upload(int receiverId, IFormFile? file, string? content)
        {
            var me = Me;
            if (me == 0) return Unauthorized();
            if (_hub == null || _scopes == null || _env == null) return StatusCode(500);
            if (!await ChatAccess.CanChatAsync(_db, me, receiverId))
                return StatusCode(403, new { success = false, message = "Bạn chỉ có thể nhắn tin khi có quan hệ ứng tuyển." });
            if (await _db.Users.AnyAsync(u => u.UserID == receiverId && u.IsLocked))
                return BadRequest(new { success = false, message = "Người dùng này hiện không khả dụng." });

            var err = UploadSecurity.Validate(file, UploadKind.ImageOrDocument);
            if (err != null) return BadRequest(new { success = false, message = err });

            var dir = Path.Combine(_env.WebRootPath, "uploads", "chat");
            Directory.CreateDirectory(dir);
            var stored = UploadSecurity.SafeStoredName(file!);
            await using (var fs = new FileStream(Path.Combine(dir, stored), FileMode.Create))
                await file!.CopyToAsync(fs);

            content = (content ?? "").Trim();
            if (content.Length > ChatAccess.MaxLength) content = content[..ChatAccess.MaxLength];
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            await ChatDelivery.DeliverAsync(_db, _hub.Clients, _scopes, me, receiverId, content,
                "/uploads/chat/" + stored, UploadSecurity.SafeDisplayName(file!), null, baseUrl);
            return Json(new { success = true });
        }

        private int Me => ChatAccess.GetUserId(User);

        // GET /Chat?with=5
        [HttpGet]
        public async Task<IActionResult> Index(int? with)
        {
            if (Me == 0) return Challenge();
            int selected = 0;
            if (with.HasValue && await ChatAccess.CanChatAsync(_db, Me, with.Value)) selected = with.Value;
            ViewBag.SelectedId = selected;
            ViewBag.MeId = Me;
            return View();
        }

        // GET /Chat/Conversations
        [HttpGet]
        public async Task<IActionResult> Conversations()
        {
            var me = Me;
            if (me == 0) return Unauthorized();

            var asCandidate = _db.Applications.Where(a => a.UserID == me)
                .Select(a => new { Partner = a.Job.Company.UserID, a.Job.Title, a.AppliedAt });
            var asHr = _db.Applications.Where(a => a.Job.Company.UserID == me)
                .Select(a => new { Partner = a.UserID, a.Job.Title, a.AppliedAt });
            var rel = await asCandidate.Concat(asHr).ToListAsync();
            var partnerIds = rel.Select(r => r.Partner).Where(p => p != me).Distinct().ToList();

            var users = await _db.Users.Where(u => partnerIds.Contains(u.UserID))
                .Select(u => new { u.UserID, u.FullName, u.AvatarUrl, u.Role }).ToListAsync();

            var msgs = await _db.ChatMessages
                .Where(m => (m.SenderID == me && partnerIds.Contains(m.ReceiverID)) || (m.ReceiverID == me && partnerIds.Contains(m.SenderID)))
                .Select(m => new { m.SenderID, m.ReceiverID, m.Content, m.AttachmentName, m.SentAt, m.IsRead }).ToListAsync();

            var result = users.Select(u =>
            {
                var conv = msgs.Where(m => m.SenderID == u.UserID || m.ReceiverID == u.UserID).OrderByDescending(m => m.SentAt).ToList();
                var last = conv.FirstOrDefault();
                var job = rel.Where(r => r.Partner == u.UserID).OrderByDescending(r => r.AppliedAt).First().Title;
                return new
                {
                    userId = u.UserID,
                    name = u.FullName,
                    avatar = u.AvatarUrl,
                    role = u.Role,
                    job,
                    lastMessage = last == null ? null : (string.IsNullOrEmpty(last.Content) ? "📎 " + last.AttachmentName : last.Content),
                    lastTime = last?.SentAt.ToString("HH:mm dd/MM"),
                    sortKey = last?.SentAt ?? DateTime.MinValue,
                    unread = conv.Count(m => m.ReceiverID == me && !m.IsRead)
                };
            }).OrderByDescending(x => x.sortKey).ToList();

            return Json(result);
        }

        // GET /Chat/History?partnerId=5
        [HttpGet]
        public async Task<IActionResult> History(int partnerId, int take = 100)
        {
            var me = Me;
            if (me == 0) return Unauthorized();
            if (!await ChatAccess.CanChatAsync(_db, me, partnerId)) return Forbid();
            take = Math.Clamp(take, 1, 300);

            var list = await _db.ChatMessages
                .Where(m => (m.SenderID == me && m.ReceiverID == partnerId) || (m.SenderID == partnerId && m.ReceiverID == me))
                .OrderByDescending(m => m.SentAt).Take(take)
                .Select(m => new { id = m.ChatMessageID, senderId = m.SenderID, receiverId = m.ReceiverID, content = m.Content, attachmentUrl = m.AttachmentUrl, attachmentName = m.AttachmentName, sentAt = m.SentAt })
                .ToListAsync();

            var unread = await _db.ChatMessages.Where(m => m.SenderID == partnerId && m.ReceiverID == me && !m.IsRead).ToListAsync();
            foreach (var m in unread) m.IsRead = true;
            if (unread.Count > 0) await _db.SaveChangesAsync();

            return Json(list.OrderBy(m => m.sentAt).Select(m => new
            {
                m.id, m.senderId, m.receiverId, m.content, m.attachmentUrl, m.attachmentName,
                sentAt = m.sentAt.ToString("HH:mm dd/MM/yyyy")
            }));
        }

        // GET /Chat/UnreadCount  (navbar badge)
        [HttpGet]
        public async Task<IActionResult> UnreadCount()
        {
            var me = Me;
            if (me == 0) return Json(new { count = 0 });
            var count = await _db.ChatMessages.CountAsync(m => m.ReceiverID == me && !m.IsRead);
            return Json(new { count });
        }

        // GET /Chat/Start?userId=5  -> nút "Nhắn tin"
        [HttpGet]
        public async Task<IActionResult> Start(int userId)
        {
            if (!await ChatAccess.CanChatAsync(_db, Me, userId))
            {
                TempData["Error"] = "Bạn chỉ có thể nhắn tin khi có quan hệ ứng tuyển.";
                return RedirectToAction(nameof(Index));
            }
            return RedirectToAction(nameof(Index), new { with = userId });
        }
    }
}
