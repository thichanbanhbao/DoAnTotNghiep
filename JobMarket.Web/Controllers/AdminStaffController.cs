using System;
using System.Linq;
using System.Threading.Tasks;
using JobMarket.BLL.Services;
using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using JobMarket.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Controllers
{
    [Authorize(Roles = AdminRbac.SuperAdmin)]
    public class AdminStaffController : Controller
    {
        private readonly JobMarketDbContext _context;
        private readonly AuditService _audit;

        public AdminStaffController(JobMarketDbContext context, AuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var staffRoles = new[] { AdminRbac.SuperAdmin, AdminRbac.Accountant, AdminRbac.Content, AdminRbac.Moderator, AdminRbac.Support };
            var staff = await _context.Users.AsNoTracking()
                .Where(u => staffRoles.Contains(u.Role))
                .OrderBy(u => u.Role == AdminRbac.SuperAdmin ? 0 : 1)
                .ThenByDescending(u => u.CreatedAt)
                .ToListAsync();

            return View(staff);
        }

        [HttpPost]
        public async Task<IActionResult> Create(string fullName, string email, string password, string role)
        {
            fullName = (fullName ?? "").Trim();
            email = (email ?? "").Trim().ToLowerInvariant();
            password = password ?? "";

            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || password.Length < 6)
            {
                TempData["ErrorMessage"] = "Vui lòng nhập đầy đủ họ tên, email hợp lệ và mật khẩu tối thiểu 6 ký tự.";
                return RedirectToAction(nameof(Index));
            }

            if (!AdminRbac.StaffAssignableRoles.Contains(role))
            {
                TempData["ErrorMessage"] = "Chức vụ không hợp lệ (hệ thống chỉ duy trì 1 tài khoản Super Admin duy nhất).";
                return RedirectToAction(nameof(Index));
            }

            if (await _context.Users.AnyAsync(u => u.Email.ToLower() == email))
            {
                TempData["ErrorMessage"] = "Email này đã tồn tại trong hệ thống.";
                return RedirectToAction(nameof(Index));
            }

            var user = new User
            {
                FullName = fullName,
                Email = email,
                PasswordHash = BCryptHelper.HashPassword(password),
                Role = role,
                IsLocked = false,
                CreatedAt = DateTime.Now
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            await _audit.LogAsync("Tạo nhân sự Admin", "User",
                $"Tạo tài khoản {email} ({AdminRbac.GetRoleDisplayName(role)})");

            TempData["SuccessMessage"] = $"Đã tạo tài khoản {AdminRbac.GetRoleDisplayName(role)}: {email}";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ChangeRole(int userId, string role)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null || user.Role == AdminRbac.SuperAdmin)
            {
                TempData["ErrorMessage"] = "Không thể thay đổi quyền của tài khoản Super Admin.";
                return RedirectToAction(nameof(Index));
            }

            if (!AdminRbac.StaffAssignableRoles.Contains(role))
            {
                TempData["ErrorMessage"] = "Chức vụ không hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            string oldRole = user.Role;
            user.Role = role;
            await _context.SaveChangesAsync();

            await _audit.LogAsync("Đổi chức vụ nhân sự", "User",
                $"Đổi chức vụ {user.Email}: {oldRole} -> {role}");

            TempData["SuccessMessage"] = $"Đã cập nhật chức vụ cho {user.Email} thành {AdminRbac.GetRoleDisplayName(role)}.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ToggleLock(int userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null || user.Role == AdminRbac.SuperAdmin)
            {
                TempData["ErrorMessage"] = "Không thể khóa tài khoản Super Admin.";
                return RedirectToAction(nameof(Index));
            }

            user.IsLocked = !user.IsLocked;
            await _context.SaveChangesAsync();

            await _audit.LogAsync("Khóa/mở nhân sự Admin", "User",
                $"{(user.IsLocked ? "Khóa" : "Mở khóa")} tài khoản nhân sự {user.Email}");

            TempData["SuccessMessage"] = $"Đã {(user.IsLocked ? "khóa" : "mở khóa")} tài khoản {user.Email}.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ResetPassword(int userId, string newPassword)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null || user.Role == AdminRbac.SuperAdmin)
            {
                TempData["ErrorMessage"] = "Không thể đặt lại mật khẩu tài khoản này tại đây.";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            {
                TempData["ErrorMessage"] = "Mật khẩu mới phải từ 6 ký tự trở lên.";
                return RedirectToAction(nameof(Index));
            }

            user.PasswordHash = BCryptHelper.HashPassword(newPassword);
            await _context.SaveChangesAsync();

            await _audit.LogAsync("Đặt lại mật khẩu nhân sự", "User",
                $"Đặt lại mật khẩu cho nhân sự {user.Email}");

            TempData["SuccessMessage"] = $"Đã đặt lại mật khẩu cho {user.Email}.";
            return RedirectToAction(nameof(Index));
        }
    }
}
