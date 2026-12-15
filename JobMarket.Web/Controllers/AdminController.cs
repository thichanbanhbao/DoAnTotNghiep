using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobMarket.DAL.Data;
using JobMarket.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JobMarket.Web.Controllers
{
    [Authorize(Roles = JobMarket.Web.Services.AdminRbac.AllRoles)]
    public class AdminController : Controller
    {
        private readonly JobMarketDbContext _context;

        public AdminController(JobMarketDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Calculate basic dashboard analytics
            int totalUsers = await _context.Users.CountAsync();
            int totalEmployers = await _context.Users.CountAsync(u => u.Role == "Employer");
            int totalCandidates = await _context.Users.CountAsync(u => u.Role == "Candidate");
            
            int totalJobs = await _context.Jobs.CountAsync();
            int totalApplications = await _context.Applications.CountAsync();
            int totalCompanies = await _context.Companies.CountAsync();
            
            var now = DateTime.Now;
            var from30 = now.Date.AddDays(-29);
            var prev30 = from30.AddDays(-30);

            int usersNow = await _context.Users.CountAsync(u => u.CreatedAt >= from30);
            int usersPrev = await _context.Users.CountAsync(u => u.CreatedAt >= prev30 && u.CreatedAt < from30);
            int jobsNow = await _context.Jobs.CountAsync(j => j.CreatedAt >= from30);
            int jobsPrev = await _context.Jobs.CountAsync(j => j.CreatedAt >= prev30 && j.CreatedAt < from30);
            int appsNow = await _context.Applications.CountAsync(a => a.AppliedAt >= from30);
            int appsPrev = await _context.Applications.CountAsync(a => a.AppliedAt >= prev30 && a.AppliedAt < from30);
            decimal revNow = await _context.Transactions.Where(t => t.Status == "Completed" && t.CreatedAt >= from30).SumAsync(t => (decimal?)t.Amount) ?? 0;
            decimal revPrev = await _context.Transactions.Where(t => t.Status == "Completed" && t.CreatedAt >= prev30 && t.CreatedAt < from30).SumAsync(t => (decimal?)t.Amount) ?? 0;
            decimal revTotal = await _context.Transactions.Where(t => t.Status == "Completed").SumAsync(t => (decimal?)t.Amount) ?? 0;

            ViewBag.UsersNow = usersNow; ViewBag.UsersDelta = Delta(usersNow, usersPrev);
            ViewBag.JobsNow = jobsNow; ViewBag.JobsDelta = Delta(jobsNow, jobsPrev);
            ViewBag.AppsNow = appsNow; ViewBag.AppsDelta = Delta(appsNow, appsPrev);
            ViewBag.RevNow = revNow; ViewBag.RevDelta = Delta((double)revNow, (double)revPrev);
            ViewBag.RevTotal = revTotal;

            ViewBag.GrowthRate = $"{Delta(usersNow, usersPrev):+0.#;-0.#;0}% so với 30 ngày trước";
            ViewBag.ConversionRate = totalJobs > 0 ? $"{(totalApplications * 100.0 / totalJobs):F1}% Apply/Job" : "0%";
            ViewBag.ActiveJobs = await _context.Jobs.CountAsync(j => j.Status == "Active");
            ViewBag.PendingJobs = await _context.Jobs.CountAsync(j => j.Status == "Pending");
            ViewBag.PendingCompanies = await _context.Companies.CountAsync(c => !c.IsVerified);
            ViewBag.PendingReports = await _context.JobReports.CountAsync(r => r.Status == "Pending");
            ViewBag.PendingReviews = await _context.CompanyReviews.CountAsync(r => r.Status == "Pending");
            ViewBag.PublishedPosts = await _context.Posts.CountAsync(p => p.IsPublished);
            ViewBag.ActiveBanners = await _context.Banners.CountAsync(b => b.IsActive);

            // Tăng trưởng 30 ngày
            var userDays = await _context.Users.Where(u => u.CreatedAt >= from30).Select(u => u.CreatedAt.Date).ToListAsync();
            var jobDays = await _context.Jobs.Where(j => j.CreatedAt >= from30).Select(j => j.CreatedAt.Date).ToListAsync();
            var appDays = await _context.Applications.Where(a => a.AppliedAt >= from30).Select(a => a.AppliedAt.Date).ToListAsync();
            var days = Enumerable.Range(0, 30).Select(i => from30.AddDays(i)).ToList();
            var growth = new
            {
                labels = days.Select(d => d.ToString("dd/MM")).ToList(),
                users = days.Select(d => userDays.Count(x => x == d)).ToList(),
                jobs = days.Select(d => jobDays.Count(x => x == d)).ToList(),
                apps = days.Select(d => appDays.Count(x => x == d)).ToList()
            };

            // Doanh thu theo gói
            var revByPlan = await _context.Transactions
                .Where(t => t.Status == "Completed")
                .GroupBy(t => t.Plan != null ? t.Plan.Name : "Khác")
                .Select(g => new { name = g.Key, total = g.Sum(x => x.Amount) })
                .ToListAsync();

            // Top ngành
            var topCats = await _context.Jobs
                .Where(j => j.Category != null)
                .GroupBy(j => j.Category!.CategoryName)
                .Select(g => new { name = g.Key, count = g.Count() })
                .OrderByDescending(x => x.count).Take(8).ToListAsync();

            ViewBag.ChartData = System.Text.Json.JsonSerializer.Serialize(new
            {
                growth,
                revenueByPlan = new { labels = revByPlan.Select(x => x.name), values = revByPlan.Select(x => x.total) },
                topCategories = new { labels = topCats.Select(x => x.name), values = topCats.Select(x => x.count) },
                roles = new { labels = new[] { "Ứng viên", "Nhà tuyển dụng" }, values = new[] { totalCandidates, totalEmployers } }
            });
            ViewBag.TotalUsers = totalUsers;
            ViewBag.TotalEmployers = totalEmployers;
            ViewBag.TotalCandidates = totalCandidates;
            ViewBag.TotalJobs = totalJobs;
            ViewBag.TotalApplications = totalApplications;
            ViewBag.TotalCompanies = totalCompanies;

            // Lấy danh sách hoạt động và cảnh báo thực tế gần đây
            var activities = new List<RecentActivityViewModel>();

            // 1. Công ty mới đăng ký
            var recentCompanies = await _context.Companies
                .OrderByDescending(c => c.CreatedAt)
                .Take(3)
                .ToListAsync();
            foreach (var c in recentCompanies)
            {
                activities.Add(new RecentActivityViewModel
                {
                    ActivityType = "Đăng ký mới",
                    Title = c.CompanyName,
                    Description = $"Công ty {c.CompanyName} vừa đăng ký",
                    IconClass = "fas fa-user-plus text-primary",
                    BadgeClass = c.IsVerified ? "badge bg-success" : "badge bg-warning text-dark",
                    StatusText = c.IsVerified ? "Đã KYC" : "Chờ duyệt KYC",
                    Time = c.CreatedAt,
                    LinkUrl = "/AdminCompany"
                });
            }

            // 2. Tin tuyển dụng gần đây
            var recentJobs = await _context.Jobs
                .Include(j => j.Company)
                .OrderByDescending(j => j.CreatedAt)
                .Take(3)
                .ToListAsync();
            foreach (var j in recentJobs)
            {
                activities.Add(new RecentActivityViewModel
                {
                    ActivityType = "Tin tuyển dụng mới",
                    Title = j.Title,
                    Description = $"Tin: {j.Title} từ công ty {j.Company?.CompanyName ?? "N/A"}",
                    IconClass = "fas fa-briefcase text-success",
                    BadgeClass = j.Status == "Active" ? "badge bg-success" : (j.Status == "Pending" ? "badge bg-warning text-dark" : "badge bg-secondary"),
                    StatusText = j.Status == "Active" ? "Đã duyệt" : (j.Status == "Pending" ? "Chờ duyệt" : j.Status),
                    Time = j.CreatedAt,
                    LinkUrl = "/AdminJob"
                });
            }

            // 3. Báo cáo từ ứng viên (Job Reports)
            var recentReports = await _context.JobReports
                .Include(r => r.Job)
                .OrderByDescending(r => r.CreatedAt)
                .Take(4)
                .ToListAsync();
            foreach (var r in recentReports)
            {
                activities.Add(new RecentActivityViewModel
                {
                    ActivityType = "Có Báo cáo (Report)",
                    Title = r.Reason,
                    Description = $"Báo cáo tin: \"{r.Job?.Title ?? "Tin đã xóa"}\" - Lý do: {r.Reason}",
                    IconClass = "fas fa-flag text-danger",
                    BadgeClass = r.Status == "Pending" ? "badge bg-danger" : "badge bg-secondary",
                    StatusText = r.Status == "Pending" ? "Cần xử lý" : "Đã xử lý",
                    Time = r.CreatedAt,
                    LinkUrl = "/AdminReport"
                });
            }

            // Sắp xếp theo thời gian mới nhất
            var sortedActivities = activities.OrderByDescending(a => a.Time).Take(8).ToList();
            ViewBag.RecentActivities = sortedActivities;

            return View();
        }

        private static double Delta(double now, double prev) => prev <= 0 ? (now > 0 ? 100 : 0) : Math.Round((now - prev) * 100.0 / prev, 1);
    }
}
