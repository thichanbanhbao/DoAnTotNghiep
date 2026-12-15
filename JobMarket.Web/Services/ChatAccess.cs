using JobMarket.DAL.Data;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Services
{
    /// <summary>Quy tắc quyền chat: chỉ HR (chủ công ty) và ứng viên có đơn ứng tuyển vào công ty đó.</summary>
    public static class ChatAccess
    {
        public const int MaxLength = 2000;

        public static Task<bool> CanChatAsync(JobMarketDbContext db, int userA, int userB)
        {
            if (userA <= 0 || userB <= 0 || userA == userB) return Task.FromResult(false);
            return db.Applications.AnyAsync(a =>
                (a.UserID == userA && a.Job.Company.UserID == userB) ||
                (a.UserID == userB && a.Job.Company.UserID == userA));
        }

        public static async Task<List<int>> PartnerIdsAsync(JobMarketDbContext db, int me)
        {
            if (me <= 0) return new List<int>();
            var a = db.Applications.Where(x => x.UserID == me).Select(x => x.Job.Company.UserID);
            var b = db.Applications.Where(x => x.Job.Company.UserID == me).Select(x => x.UserID);
            var ids = await a.Concat(b).Distinct().ToListAsync();
            ids.Remove(me);
            return ids;
        }

        public static int GetUserId(System.Security.Claims.ClaimsPrincipal? user)
        {
            var v = user?.FindFirst("UserID")?.Value;
            return int.TryParse(v, out var id) ? id : 0;
        }
    }
}
