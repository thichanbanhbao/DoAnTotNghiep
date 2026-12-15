using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using JobMarket.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Controllers
{
    /// <summary>Ứng viên gửi đánh giá công ty (chỉ khi đã ứng tuyển vào công ty, chờ Admin duyệt).</summary>
    [Authorize(Roles = "Candidate")]
    public class CompanyReviewController : Controller
    {
        public const int MaxComment = 1000;
        private readonly JobMarketDbContext _db;
        public CompanyReviewController(JobMarketDbContext db) { _db = db; }

        public static Task<bool> CanReviewAsync(JobMarketDbContext db, int userId, int companyId) =>
            userId <= 0 ? Task.FromResult(false)
                        : db.Applications.AnyAsync(a => a.UserID == userId && a.Job.CompanyID == companyId);

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(int companyId, int rating, string? comment)
        {
            var me = ChatAccess.GetUserId(User);
            if (me == 0) return Challenge();
            if (!await _db.Companies.AnyAsync(c => c.CompanyID == companyId)) return NotFound();

            if (!await CanReviewAsync(_db, me, companyId))
            {
                TempData["ReviewError"] = "Chỉ ứng viên đã ứng tuyển vào công ty này mới được đánh giá.";
                return RedirectToAction("Detail", "CompanyDirectory", new { id = companyId });
            }
            if (rating < 1 || rating > 5)
            {
                TempData["ReviewError"] = "Số sao phải từ 1 đến 5.";
                return RedirectToAction("Detail", "CompanyDirectory", new { id = companyId });
            }
            comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
            if (comment != null && comment.Length > MaxComment) comment = comment[..MaxComment];

            var existing = await _db.CompanyReviews.FirstOrDefaultAsync(r => r.CompanyID == companyId && r.UserID == me);
            if (existing == null)
                _db.CompanyReviews.Add(new CompanyReview { CompanyID = companyId, UserID = me, Rating = rating, Comment = comment, Status = "Pending" });
            else
            {
                existing.Rating = rating; existing.Comment = comment; existing.Status = "Pending"; existing.CreatedAt = DateTime.Now;
            }
            await _db.SaveChangesAsync();
            TempData["ReviewOk"] = "Cảm ơn bạn! Đánh giá sẽ hiển thị sau khi quản trị viên duyệt.";
            return RedirectToAction("Detail", "CompanyDirectory", new { id = companyId });
        }
    }
}
