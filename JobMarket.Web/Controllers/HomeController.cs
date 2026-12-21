using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using JobMarket.Web.Models;
using JobMarket.Models.ViewModels;
using JobMarket.BLL.Services;
using Microsoft.EntityFrameworkCore;
using JobMarket.DAL.Data;

namespace JobMarket.Web.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly JobService _jobService;
    private readonly SavedJobService _savedJobService;
    private readonly ApplicationService _applicationService;
    private readonly JobMarketDbContext _context;

    public HomeController(ILogger<HomeController> logger, JobService jobService, SavedJobService savedJobService, ApplicationService applicationService, JobMarketDbContext context)
    {
        _logger = logger;
        _jobService = jobService;
        _savedJobService = savedJobService;
        _applicationService = applicationService;
        _context = context;
    }

    private async Task<EmployerHomeViewModel> BuildEmployerHomeAsync(int userId)
    {
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserID == userId);
        var company = await _context.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.UserID == userId);

        var vm = new EmployerHomeViewModel
        {
            EmployerName = user?.FullName ?? User.Identity?.Name ?? "Nhà tuyển dụng",
            CompanyName = company?.CompanyName ?? "Doanh nghiệp của bạn",
            CompanyLogoUrl = company?.LogoUrl,
            IsVerified = company?.IsVerified ?? false,
            HasPremium = user?.HasActivePremium ?? false
        };

        if (company == null) return vm;

        var jobs = await _context.Jobs.AsNoTracking()
            .Where(j => j.CompanyID == company.CompanyID)
            .OrderByDescending(j => j.CreatedAt)
            .ToListAsync();

        var jobIds = jobs.Select(j => j.JobID).ToList();
        var apps = jobIds.Count == 0
            ? new List<JobMarket.Models.Entities.Application>()
            : await _context.Applications.AsNoTracking()
                .Include(a => a.User)
                .Include(a => a.Job)
                .Where(a => jobIds.Contains(a.JobID))
                .OrderByDescending(a => a.AppliedAt)
                .ToListAsync();

        vm.TotalJobsCount = jobs.Count;
        vm.ActiveJobsCount = jobs.Count(j => j.Status == "Active");
        vm.TotalApplicationsCount = apps.Count;
        vm.PendingApplicationsCount = apps.Count(a => a.Status == "Pending");
        vm.UpcomingInterviewsCount = jobIds.Count == 0
            ? 0
            : await _context.InterviewSchedules.AsNoTracking()
                .CountAsync(i => jobIds.Contains(i.Application.JobID) && i.ScheduledAt >= DateTime.Now && i.Status != "Cancelled");

        vm.ActiveJobs = jobs.Take(5).Select(j => new EmployerHomeJobItem
        {
            JobId = j.JobID,
            Title = j.Title,
            Location = j.Location ?? "Toàn quốc",
            Salary = !string.IsNullOrWhiteSpace(j.SalaryText) ? j.SalaryText : "Thỏa thuận",
            Status = j.Status,
            ApplicantsCount = apps.Count(a => a.JobID == j.JobID),
            CreatedAt = j.CreatedAt
        }).ToList();

        vm.RecentApplicants = apps.Take(6).Select(a => new EmployerHomeApplicantItem
        {
            ApplicationId = a.ApplicationID,
            JobId = a.JobID,
            CandidateName = a.User?.FullName ?? "Ứng viên",
            JobTitle = a.Job?.Title ?? "",
            Status = a.Status,
            AppliedAt = a.AppliedAt
        }).ToList();

        return vm;
    }

    private int GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst("UserID");
        return userIdClaim != null ? int.Parse(userIdClaim.Value) : 0;
    }

    public async Task<IActionResult> Index()
    {
        if (JobMarket.Web.Services.AdminRbac.IsInAdminPortal(User))
        {
            return RedirectToAction("Index", "Admin");
        }
        if (User.Identity?.IsAuthenticated == true && User.IsInRole("Employer"))
        {
            return View("EmployerHome", await BuildEmployerHomeAsync(GetCurrentUserId()));
        }

        // Lấy danh sách banner active
        ViewBag.Banners = await _context.Banners
            .Where(b => b.IsActive)
            .OrderBy(b => b.SortOrder)
            .ToListAsync();

        // Lấy 6 việc làm nổi bật nhất
        var featuredJobs = await _jobService.GetFeaturedJobsAsync(6);

        // Lấy danh mục ngành nghề cho thanh tìm kiếm
        ViewBag.Categories = await _jobService.GetCategoriesAsync();

        // Kèm theo thông tin các việc làm đã lưu và đã ứng tuyển nếu người dùng đăng nhập
        if (User.Identity?.IsAuthenticated == true)
        {
            var userId = GetCurrentUserId();
            ViewBag.SavedJobIds = await _savedJobService.GetSavedJobIdsAsync(userId);
            ViewBag.AppliedJobIds = await _applicationService.GetAppliedJobIdsAsync(userId);
        }

        // Số lượng thực tế toàn hệ thống (đồng bộ 100% với trang /Job và /CompanyDirectory)
        ViewBag.TotalActiveJobs = await _context.Jobs.AsNoTracking()
            .CountAsync(j => j.Status == "Active");
        ViewBag.TotalCompanies = await _context.Companies.AsNoTracking()
            .CountAsync(c => !c.User.IsLocked);

        // Lấy danh sách công ty hàng đầu (Top Companies)
        ViewBag.TopCompanies = await _context.Companies
            .Where(c => c.IsVerified && !c.User.IsLocked)
            .OrderByDescending(c => c.Jobs.Count(j => j.Status == "Active"))
            .Take(8)
            .Select(c => new {
                c.CompanyID,
                c.CompanyName,
                c.LogoUrl,
                c.Industry,
                JobCount = c.Jobs.Count(j => j.Status == "Active")
            })
            .ToListAsync();

        // Lấy danh sách ngành nghề nổi bật (Top Industries)
        ViewBag.TopIndustries = await _context.Categories
            .Select(c => new {
                c.CategoryID,
                c.CategoryName,
                JobCount = c.Jobs.Count(j => j.Status == "Active")
            })
            .OrderByDescending(x => x.JobCount)
            .Take(8)
            .ToListAsync();

        // Lấy danh sách đối tác (Partners)
        ViewBag.Partners = await _context.Partners
            .Where(p => p.IsActive)
            .OrderBy(p => p.SortOrder)
            .ToListAsync();

        // Lấy 3 bài viết blog mới nhất
        ViewBag.LatestPosts = await _context.Posts
            .Where(p => p.IsPublished)
            .OrderByDescending(p => p.CreatedAt)
            .Take(3)
            .ToListAsync();

        return View(featuredJobs);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
