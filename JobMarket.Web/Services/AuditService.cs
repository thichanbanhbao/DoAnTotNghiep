using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using Microsoft.AspNetCore.Http;

namespace JobMarket.Web.Services
{
    /// <summary>
    /// Ghi nhật ký hoạt động. Các controller khác gọi: await _audit.LogAsync("Khóa user", "User", "Email: ...");
    /// Không bao giờ ném lỗi ra ngoài (log thất bại không làm hỏng nghiệp vụ).
    /// </summary>
    public class AuditService
    {
        private readonly JobMarketDbContext _context;
        private readonly IHttpContextAccessor _http;

        public AuditService(JobMarketDbContext context, IHttpContextAccessor http)
        {
            _context = context;
            _http = http;
        }

        public async Task LogAsync(string action, string? entity = null, string? details = null)
        {
            try
            {
                var ctx = _http.HttpContext;
                int? userId = null;
                string? name = null;
                if (ctx?.User?.Identity?.IsAuthenticated == true)
                {
                    var idClaim = ctx.User.FindFirst("UserID")?.Value;
                    if (int.TryParse(idClaim, out var id)) userId = id;
                    name = ctx.User.Identity?.Name;
                }

                var log = new AuditLog
                {
                    UserID = userId,
                    UserName = Trunc(name, 150),
                    Action = Trunc(action, 100) ?? "N/A",
                    Entity = Trunc(entity, 100),
                    Details = Trunc(details, 1000),
                    IP = Trunc(ctx?.Connection.RemoteIpAddress?.ToString(), 64),
                    CreatedAt = DateTime.Now
                };
                _context.AuditLogs.Add(log);
                await _context.SaveChangesAsync();
            }
            catch
            {
                // nuốt lỗi có chủ đích
            }
        }

        private static string? Trunc(string? s, int max) =>
            s == null ? null : (s.Length <= max ? s : s.Substring(0, max));
    }
}
