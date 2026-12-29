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
        private readonly JobMarket.BLL.Services.EmailService _emailService;

        public AdminJobController(
            JobMarketDbContext context,
            AuditService audit,
            JobMarket.BLL.Services.NotificationService notificationService,
            JobMarket.BLL.Services.EmailService emailService)
        {
            _context = context;
            _audit = audit;
            _notificationService = notificationService;
            _emailService = emailService;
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
                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                await JobPublishNotifier.NotifyCandidatesAsync(
                    _context, _notificationService, _emailService, job, baseUrl);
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
