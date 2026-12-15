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
    public class AdminCompanyController : Controller
    {
        private readonly JobMarketDbContext _context;
        private readonly AuditService _audit;

        public AdminCompanyController(JobMarketDbContext context, AuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        public async Task<IActionResult> Index()
        {
            var companies = await _context.Companies
                .Include(c => c.User)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
            return View(companies);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleVerify(int id)
        {
            var comp = await _context.Companies.FindAsync(id);
            if (comp == null)
            {
                TempData["ErrorMessage"] = "Công ty không tồn tại!";
                return RedirectToAction(nameof(Index));
            }

            comp.IsVerified = !comp.IsVerified;
            await _context.SaveChangesAsync();

            await _audit.LogAsync(comp.IsVerified ? "Duyệt công ty" : "Hủy xác thực công ty", "Company", $"CompanyID={comp.CompanyID}, Tên={comp.CompanyName}");
            TempData["SuccessMessage"] = $"Đã {(comp.IsVerified ? "xác thực (Verified)" : "hủy xác thực")} công ty: {comp.CompanyName}";
            return RedirectToAction(nameof(Index));
        }
    }
}
