using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobMarket.DAL.Data;
using JobMarket.Web.Services;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using JobMarket.Models.Entities;

namespace JobMarket.Web.Controllers
{
    [Authorize(Roles = JobMarket.Web.Services.AdminRbac.FinanceRoles)]
    public class AdminRevenueController : Controller
    {
        private readonly JobMarketDbContext _context;
        private readonly AuditService _audit;

        public AdminRevenueController(JobMarketDbContext context, AuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        public async Task<IActionResult> Index()
        {
            await PrepareRevenueData();
            // Lấy 8 giao dịch thành công mới nhất để hiển thị tổng quan ở Dashboard doanh thu
            var recentTransactions = await _context.Transactions
                .Include(t => t.User)
                .Include(t => t.Plan)
                .Where(t => t.Status == "Completed")
                .OrderByDescending(t => t.CreatedAt)
                .Take(8)
                .ToListAsync();
            return View(recentTransactions);
        }

        public async Task<IActionResult> Transactions()
        {
            await PrepareRevenueData();
            var allTransactions = await GetTransactionsAsync();
            return View("Transactions", allTransactions);
        }

        private async Task<List<Transaction>> GetTransactionsAsync()
        {
            return await _context.Transactions
                .Include(t => t.User)
                .Include(t => t.Plan)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();
        }

        private async Task PrepareRevenueData()
        {
            var completedTransactions = await _context.Transactions
                .Include(t => t.Plan)
                .Where(t => t.Status == "Completed")
                .ToListAsync();

            ViewBag.TotalRevenue = completedTransactions.Sum(t => t.Amount);
            ViewBag.TotalTransactions = completedTransactions.Count;
            ViewBag.PremiumUsers = await _context.Users.CountAsync(u => u.IsPremium && u.PremiumExpirationDate != null && u.PremiumExpirationDate > DateTime.Now);

            // 1. Dữ liệu Doanh thu 6 tháng gần nhất (Line/Bar Chart)
            var monthlyData = new List<object>();
            var now = DateTime.Now;
            for (int i = 5; i >= 0; i--)
            {
                var targetMonth = now.AddMonths(-i);
                var monthRevenue = completedTransactions
                    .Where(t => t.CreatedAt.Year == targetMonth.Year && t.CreatedAt.Month == targetMonth.Month)
                    .Sum(t => t.Amount);

                monthlyData.Add(new
                {
                    Month = $"T{targetMonth.Month}/{targetMonth.Year}",
                    Revenue = monthRevenue
                });
            }
            ViewBag.MonthlyRevenueJson = System.Text.Json.JsonSerializer.Serialize(monthlyData);

            // 2. Dữ liệu Tỷ trọng Doanh thu theo gói (Doughnut / Pie Chart)
            var planDistribution = completedTransactions
                .GroupBy(t => t.Plan?.Name ?? "Khác")
                .Select(g => new
                {
                    PlanName = g.Key,
                    TotalAmount = g.Sum(x => x.Amount),
                    Count = g.Count()
                })
                .ToList();

            ViewBag.PlanDistributionJson = System.Text.Json.JsonSerializer.Serialize(planDistribution);
        }

        public async Task<IActionResult> Plans()
        {
            var plans = await _context.SubscriptionPlans.ToListAsync();
            return View(plans);
        }

        [HttpGet]
        public IActionResult CreatePlan()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePlan(SubscriptionPlan plan)
        {
            if (ModelState.IsValid)
            {
                _context.SubscriptionPlans.Add(plan);
                await _context.SaveChangesAsync();
                await _audit.LogAsync("Thêm gói dịch vụ", "SubscriptionPlan", $"Tên={plan.Name}, Giá={plan.Price:N0}");
                TempData["SuccessMessage"] = "Thêm gói dịch vụ mới thành công!";
                return RedirectToAction(nameof(Plans));
            }
            return View(plan);
        }

        [HttpGet]
        public async Task<IActionResult> EditPlan(int? id)
        {
            if (id == null) return NotFound();
            var plan = await _context.SubscriptionPlans.FindAsync(id);
            if (plan == null) return NotFound();
            return View(plan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditPlan(int id, SubscriptionPlan plan)
        {
            if (id != plan.PlanID) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(plan);
                    await _context.SaveChangesAsync();
                    await _audit.LogAsync("Đổi gói dịch vụ", "SubscriptionPlan", $"PlanID={plan.PlanID}, Tên={plan.Name}, Giá={plan.Price:N0}, Số ngày={plan.DurationDays}");
                    TempData["SuccessMessage"] = "Cập nhật gói dịch vụ thành công!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PlanExists(plan.PlanID)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Plans));
            }
            return View(plan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePlan(int id)
        {
            var plan = await _context.SubscriptionPlans.FindAsync(id);
            if (plan == null) return NotFound();

            try
            {
                _context.SubscriptionPlans.Remove(plan);
                await _context.SaveChangesAsync();
                await _audit.LogAsync("Xóa gói dịch vụ", "SubscriptionPlan", $"PlanID={id}, Tên={plan.Name}");
                TempData["SuccessMessage"] = "Xóa gói dịch vụ thành công!";
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "Không thể xóa gói này vì đã có giao dịch liên quan.";
            }

            return RedirectToAction(nameof(Plans));
        }

        private bool PlanExists(int id)
        {
            return _context.SubscriptionPlans.Any(e => e.PlanID == id);
        }
    }
}
