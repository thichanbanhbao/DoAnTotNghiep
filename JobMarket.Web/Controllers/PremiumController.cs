using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobMarket.BLL.Services;
using JobMarket.DAL.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Threading.Tasks;

namespace JobMarket.Web.Controllers
{
    public class PremiumController : Controller
    {
        private readonly UserService _userService;
        private readonly JobMarketDbContext _context;

        public PremiumController(UserService userService, JobMarketDbContext context)
        {
            _userService = userService;
            _context = context;
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst("UserID");
            return userIdClaim != null ? int.Parse(userIdClaim.Value) : 0;
        }

        // GET /Premium — Trang JobMarket Pro (?for=employer để khách xem bảng giá doanh nghiệp)
        [HttpGet]
        public async Task<IActionResult> Index(string? @for = null)
        {
            bool isPremium = false;
            string role = "";

            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = GetCurrentUserId();
                // Tự động kiểm tra hết hạn khi user truy cập trang
                await _userService.CheckAndFixUserPremiumStatusAsync(userId);
                
                var user = await _userService.GetByIdAsync(userId);
                isPremium = user?.HasActivePremium ?? false;
                role = user?.Role ?? "";
                ViewBag.ExpirationDate = user?.PremiumExpirationDate;
            }
            else if (string.Equals(@for, "employer", StringComparison.OrdinalIgnoreCase))
            {
                // Khách vãng lai từ trang Nhà tuyển dụng: hiển thị bảng giá doanh nghiệp
                role = "Employer";
            }

            ViewBag.IsPremium = isPremium;
            ViewBag.UserRole = role;

            // Tìm gói dịch vụ gần nhất mà tài khoản này đã kích hoạt/thanh toán thành công
            int? activePlanId = null;
            decimal activePlanPrice = 0;
            if (isPremium && User.Identity?.IsAuthenticated == true)
            {
                var userId = GetCurrentUserId();
                var latestTransaction = await _context.Transactions
                    .Include(t => t.Plan)
                    .Where(t => t.UserID == userId && t.Status == "Completed")
                    .OrderByDescending(t => t.CreatedAt)
                    .FirstOrDefaultAsync();

                if (latestTransaction != null)
                {
                    activePlanId = latestTransaction.PlanID;
                    activePlanPrice = latestTransaction.Plan?.Price ?? 0;
                }
                else
                {
                    // Trường hợp được cấp Premium trực tiếp hoặc chưa có lịch sử giao dịch:
                    // Ứng viên -> Gán theo Basic Pro (PlanID = 1), NTD -> Business Elite (PlanID = 2)
                    activePlanId = (role == "Employer") ? 2 : 1;
                    var defaultPlan = await _context.SubscriptionPlans.FindAsync(activePlanId.Value);
                    activePlanPrice = defaultPlan?.Price ?? 0;
                }
            }
            ViewBag.ActivePlanId = activePlanId;
            ViewBag.ActivePlanPrice = activePlanPrice;

            var plansQuery = _context.SubscriptionPlans.AsQueryable();

            if (role == "Employer")
            {
                // Nhà tuyển dụng: Chỉ lấy gói dành cho doanh nghiệp tuyển dụng
                plansQuery = plansQuery.Where(p => p.Name.Contains("Business") || p.PlanID == 2 || p.Price >= 500000);
            }
            else
            {
                // Ứng viên (hoặc khách vãng lai): Chỉ lấy gói dành cho cá nhân tìm việc
                plansQuery = plansQuery.Where(p => p.Name.Contains("Basic") || p.Name.Contains("Pro") || p.PlanID == 1 || p.Price < 500000);
            }

            var plans = await plansQuery.OrderBy(p => p.Price).ToListAsync();
            return View(plans);
        }

        // POST /Premium/Upgrade — Nâng cấp lên Premium
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upgrade()
        {
            var userId = GetCurrentUserId();
            if (userId == 0) return Json(new { success = false, message = "Bạn cần đăng nhập." });

            var result = await _userService.UpgradeToPremiumAsync(userId);
            if (result)
            {
                return Json(new { success = true, message = "Nâng cấp Premium thành công! Hãy đăng nhập lại để trải nghiệm." });
            }

            return Json(new { success = false, message = "Không thể nâng cấp lúc này." });
        }
    }
}
