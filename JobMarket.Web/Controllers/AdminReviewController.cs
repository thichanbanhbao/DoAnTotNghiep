using JobMarket.DAL.Data;
using JobMarket.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Controllers
{
    /// <summary>Kiểm duyệt đánh giá công ty (Pending / Approved / Rejected).</summary>
    [Authorize(Roles = JobMarket.Web.Services.AdminRbac.ModerationRoles)]
    public class AdminReviewController : Controller
    {
        private readonly JobMarketDbContext _context;
        private readonly AuditService _audit;

        public AdminReviewController(JobMarketDbContext context, AuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        public async Task<IActionResult> Index(string? status = "Pending")
        {
            var q = _context.CompanyReviews.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(status)) q = q.Where(r => r.Status == status);
            var reviews = await q.OrderByDescending(r => r.CreatedAt).Take(500).ToListAsync();

            var companyIds = reviews.Select(r => r.CompanyID).Distinct().ToList();
            var userIds = reviews.Select(r => r.UserID).Distinct().ToList();
            ViewBag.Companies = await _context.Companies.AsNoTracking().Where(c => companyIds.Contains(c.CompanyID)).ToDictionaryAsync(c => c.CompanyID, c => c.CompanyName);
            ViewBag.Users = await _context.Users.AsNoTracking().Where(u => userIds.Contains(u.UserID)).ToDictionaryAsync(u => u.UserID, u => u.FullName);
            ViewBag.Status = status ?? "";
            return View(reviews);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Approve(int id) => SetStatus(id, "Approved", "Duyệt đánh giá công ty");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Reject(int id) => SetStatus(id, "Rejected", "Từ chối đánh giá công ty");

        private async Task<IActionResult> SetStatus(int id, string status, string action)
        {
            var r = await _context.CompanyReviews.FindAsync(id);
            if (r == null) return NotFound();
            r.Status = status;
            await _context.SaveChangesAsync();
            await _audit.LogAsync(action, "CompanyReview", $"ReviewID={id}, CompanyID={r.CompanyID}");
            TempData["SuccessMessage"] = action + " thành công.";
            return RedirectToAction(nameof(Index), new { status = "Pending" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var r = await _context.CompanyReviews.FindAsync(id);
            if (r == null) return NotFound();
            _context.CompanyReviews.Remove(r);
            await _context.SaveChangesAsync();
            await _audit.LogAsync("Xóa đánh giá công ty", "CompanyReview", $"ReviewID={id}, CompanyID={r.CompanyID}");
            TempData["SuccessMessage"] = "Đã xóa đánh giá.";
            return RedirectToAction(nameof(Index), new { status = "" });
        }
    }
}
