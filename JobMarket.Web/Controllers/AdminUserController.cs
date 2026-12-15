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
    public class AdminUserController : Controller
    {
        private readonly JobMarketDbContext _context;
        private readonly AuditService _audit;

        public AdminUserController(JobMarketDbContext context, AuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        public async Task<IActionResult> Index(string role = "Candidate", string? q = null)
        {
            ViewBag.CurrentRole = role;
            ViewBag.Q = q;
            var usersQuery = _context.Users.Where(u => u.Role == role);

            if (!string.IsNullOrWhiteSpace(q))
            {
                var kw = q.Trim().ToLower();
                usersQuery = usersQuery.Where(u =>
                    u.FullName.ToLower().Contains(kw) ||
                    u.Email.ToLower().Contains(kw) ||
                    (u.Phone != null && u.Phone.ToLower().Contains(kw)));
            }

            if (role == "Employer")
            {
                // Include Company check for employers (KYC check simplified)
                usersQuery = usersQuery.Include(u => u.Companies);
            }

            var users = await usersQuery.OrderByDescending(u => u.CreatedAt).ToListAsync();
            return View(users);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleLock(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null || user.Role == "Admin")
            {
                TempData["ErrorMessage"] = "Tài khoản không hợp lệ hoặc không thể khóa Admin!";
                return RedirectToAction(nameof(Index));
            }

            user.IsLocked = !user.IsLocked;
            await _context.SaveChangesAsync();

            await _audit.LogAsync(user.IsLocked ? "Khóa tài khoản" : "Mở khóa tài khoản", "User", $"UserID={user.UserID}, Email={user.Email}");
            TempData["SuccessMessage"] = $"Đã {(user.IsLocked ? "khóa" : "mở khóa")} tài khoản: {user.Email}";
            return RedirectToAction(nameof(Index), new { role = user.Role });
        }
    }
}
