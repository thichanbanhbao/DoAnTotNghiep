using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobMarket.DAL.Data;
using JobMarket.Web.Services;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System.Linq;

namespace JobMarket.Web.Controllers
{
    [Authorize(Roles = JobMarket.Web.Services.AdminRbac.ModerationRoles)]
    public class AdminJobController : Controller
    {
        private readonly JobMarketDbContext _context;
        private readonly AuditService _audit;
        private readonly JobMarket.BLL.Services.NotificationService _notificationService;

        public AdminJobController(JobMarketDbContext context, AuditService audit, JobMarket.BLL.Services.NotificationService notificationService)
        {
            _context = context;
            _audit = audit;
            _notificationService = notificationService;
        }

        public async Task<IActionResult> Index(string status = "")
        {
            ViewBag.CurrentStatus = status;
            var jobsQuery = _context.Jobs.Include(j => j.Company).AsQueryable();

            if (!string.IsNullOrEmpty(status))
            {
                jobsQuery = jobsQuery.Where(j => j.Status == status);
            }

            var jobs = await jobsQuery.OrderByDescending(j => j.CreatedAt).ToListAsync();
            return View(jobs);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var job = await _context.Jobs.FindAsync(id);
            if (job == null) return NotFound();

            var wasActive = job.Status == "Active";
            job.Status = "Active";
            await _context.SaveChangesAsync();

            if (!wasActive)
            {
                try
                {
                    var company = await _context.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.CompanyID == job.CompanyID);
                    var companyName = company?.CompanyName ?? "Doanh nghiệp bạn theo dõi";
                    var followerIds = await _context.CompanyFollowers.AsNoTracking()
                        .Where(f => f.CompanyID == job.CompanyID && !f.User.IsLocked)
                        .Select(f => f.UserID)
                        .ToListAsync();
                    foreach (var fid in followerIds)
                    {
                        await _notificationService.CreateNotificationAsync(
                            fid,
                            $"🔔 {companyName} vừa có việc làm mới được duyệt!",
                            $"Vị trí \"{job.Title}\" vừa được mở tuyển tại doanh nghiệp bạn đang theo dõi.",
                            $"/Job/Detail/{job.JobID}"
                        );
                    }
                }
                catch { }
            }

            await _audit.LogAsync("Duyệt tin", "Job", $"JobID={job.JobID}, Tiêu đề={job.Title}");
            TempData["SuccessMessage"] = $"Đã duyệt tin: {job.Title}";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var job = await _context.Jobs.FindAsync(id);
            if (job == null) return NotFound();

            job.Status = "Rejected";
            await _context.SaveChangesAsync();

            await _audit.LogAsync("Từ chối tin", "Job", $"JobID={job.JobID}, Tiêu đề={job.Title}");
            TempData["SuccessMessage"] = $"Đã từ chối tin: {job.Title}";
            return RedirectToAction(nameof(Index));
        }
    }
}
