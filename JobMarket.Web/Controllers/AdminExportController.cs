using JobMarket.DAL.Data;
using JobMarket.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Controllers
{
    /// <summary>Xuất báo cáo doanh thu / người dùng (CSV UTF-8 BOM, mở trực tiếp bằng Excel).</summary>
    [Authorize(Roles = JobMarket.Web.Services.AdminRbac.FinanceRoles)]
    public class AdminExportController : Controller
    {
        private readonly JobMarketDbContext _context;
        private readonly AuditService _audit;

        public AdminExportController(JobMarketDbContext context, AuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        public IActionResult Index() => View();

        public async Task<IActionResult> Revenue(DateTime? from, DateTime? to)
        {
            var q = _context.Transactions.AsNoTracking().Include(t => t.User).Include(t => t.Plan).AsQueryable();
            if (from.HasValue) q = q.Where(t => t.CreatedAt >= from.Value.Date);
            if (to.HasValue) q = q.Where(t => t.CreatedAt < to.Value.Date.AddDays(1));
            var list = await q.OrderByDescending(t => t.CreatedAt).Take(50000).ToListAsync();

            var rows = list.Select(t => new object?[] { t.TransactionID, t.CreatedAt, t.User?.FullName, t.User?.Email, t.Plan?.Name, t.Amount, t.PaymentMethod, t.Status }).ToList();
            rows.Add(new object?[] { "", "", "", "", "TỔNG THỰC THU (Completed)", list.Where(t => t.Status == "Completed").Sum(t => t.Amount), "", "" });
            var refundedSum = list.Where(t => t.Status == "Refunded").Sum(t => t.Amount);
            if (refundedSum > 0)
            {
                rows.Add(new object?[] { "", "", "", "", "TỔNG ĐÃ HOÀN TIỀN (Refunded)", refundedSum, "", "" });
            }
            var rangeText = (from.HasValue || to.HasValue)
                ? $", {(from.HasValue ? $"từ {from:dd/MM/yyyy}" : "")}{(from.HasValue && to.HasValue ? " " : "")}{(to.HasValue ? $"đến {to:dd/MM/yyyy}" : "")}"
                : "";
            await _audit.LogAsync("Xuất báo cáo doanh thu", "Transaction", $"{list.Count} giao dịch{rangeText}");
            return File(CsvUtil.Build(new[] { "Mã GD", "Thời gian", "Khách hàng", "Email", "Gói", "Số tiền (VND)", "Phương thức", "Trạng thái" }, rows),
                "text/csv; charset=utf-8", $"bao-cao-doanh-thu-{DateTime.Now:yyyyMMdd}.csv");
        }

        public async Task<IActionResult> Users(string? role, DateTime? from, DateTime? to)
        {
            var q = _context.Users.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(role)) q = q.Where(u => u.Role == role);
            if (from.HasValue) q = q.Where(u => u.CreatedAt >= from.Value.Date);
            if (to.HasValue) q = q.Where(u => u.CreatedAt < to.Value.Date.AddDays(1));
            var list = await q.OrderByDescending(u => u.CreatedAt).Take(50000).ToListAsync();

            await _audit.LogAsync("Xuất báo cáo người dùng", "User", $"{list.Count} người dùng, vai trò: {(string.IsNullOrWhiteSpace(role) ? "tất cả" : role)}");
            return File(CsvUtil.Build(new[] { "ID", "Họ tên", "Email", "SĐT", "Vai trò", "Premium", "Bị khóa", "Ngày tạo" },
                list.Select(u => new object?[] { u.UserID, u.FullName, u.Email, u.Phone, u.Role, u.HasActivePremium ? "Có" : "Không", u.IsLocked ? "Có" : "Không", u.CreatedAt })),
                "text/csv; charset=utf-8", $"bao-cao-nguoi-dung-{DateTime.Now:yyyyMMdd}.csv");
        }
    }
}
