using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobMarket.DAL.Data;
using JobMarket.Web.Services;
using JobMarket.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;
using System.Linq;

namespace JobMarket.Web.Controllers
{
    [Authorize(Roles = JobMarket.Web.Services.AdminRbac.ModerationRoles)]
    public class AdminReportController : Controller
    {
        private readonly JobMarketDbContext _context;
        private readonly AuditService _audit;

        public AdminReportController(JobMarketDbContext context, AuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        // GET: /AdminReport
        public async Task<IActionResult> Index(string status = "")
        {
            ViewBag.CurrentStatus = status;
            var query = _context.JobReports
                .Include(r => r.Job)
                    .ThenInclude(j => j!.Company)
                        .ThenInclude(c => c!.User)
                .Include(r => r.User)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(r => r.Status == status);
            }

            var reports = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
            return View(reports);
        }

        // Xử lý: Bác bỏ báo cáo (Báo cáo không đúng sự thật / Tin hợp lệ)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Dismiss(int id)
        {
            var report = await _context.JobReports.FindAsync(id);
            if (report == null) return NotFound();

            report.Status = "Dismissed";
            await _context.SaveChangesAsync();

            await _audit.LogAsync("Bác bỏ báo cáo", "JobReport", $"ReportID={id}");
            TempData["SuccessMessage"] = "Đã bác bỏ báo cáo.";
            return RedirectToAction(nameof(Index));
        }

        // Xử lý: Đóng / Gỡ tin tuyển dụng vi phạm
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveJob(int reportId, int jobId)
        {
            var report = await _context.JobReports.FindAsync(reportId);
            var job = await _context.Jobs.Include(j => j.Company).FirstOrDefaultAsync(j => j.JobID == jobId);

            if (job != null)
            {
                job.Status = "Closed"; // Gỡ/đóng tin vi phạm
            }

            if (report != null)
            {
                report.Status = "Resolved";
            }

            // Gửi thông báo đến NTD sở hữu tin bị gỡ
            if (job?.Company != null)
            {
                _context.Notifications.Add(new Notification
                {
                    UserID = job.Company.UserID,
                    Title = "Tin tuyển dụng bị gỡ bỏ do vi phạm",
                    Message = $"Tin tuyển dụng \"{job.Title}\" của bạn đã bị Ban quản trị gỡ bỏ do vi phạm chính sách (Báo cáo: {report?.Reason ?? "Nội dung không hợp lệ"}).",
                    LinkUrl = "/Job/Posted",
                    CreatedAt = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();

            await _audit.LogAsync("Gỡ tin vi phạm", "Job", $"JobID={jobId}, ReportID={reportId}");
            TempData["SuccessMessage"] = $"Đã gỡ bỏ tin tuyển dụng #{jobId} và đánh dấu xử lý thành công!";
            return RedirectToAction(nameof(Index));
        }

        // Xử lý biện pháp mạnh: Khóa tài khoản Nhà tuyển dụng vi phạm
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BanEmployer(int reportId, int userId)
        {
            var report = await _context.JobReports.FindAsync(reportId);
            var employer = await _context.Users.FindAsync(userId);

            if (employer != null)
            {
                // Vô hiệu hóa tài khoản NTD
                employer.Role = "Banned";

                // Đóng tất cả các tin tuyển dụng đang mở của NTD này
                var company = await _context.Companies.FirstOrDefaultAsync(c => c.UserID == userId);
                if (company != null)
                {
                    var activeJobs = await _context.Jobs.Where(j => j.CompanyID == company.CompanyID).ToListAsync();
                    foreach (var j in activeJobs)
                    {
                        j.Status = "Closed";
                    }
                }
            }

            if (report != null)
            {
                report.Status = "Resolved";
            }

            await _context.SaveChangesAsync();

            await _audit.LogAsync("Khóa nhà tuyển dụng vi phạm", "User", $"UserID={userId}, ReportID={reportId}");
            TempData["SuccessMessage"] = $"Đã xử lý nghiêm: Khóa tài khoản Nhà tuyển dụng vi phạm và đóng tất cả tin liên quan!";
            return RedirectToAction(nameof(Index));
        }
    }
}
