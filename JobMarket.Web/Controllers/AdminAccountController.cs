using Microsoft.AspNetCore.Mvc;
using JobMarket.Models.ViewModels;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using JobMarket.BLL.Services;
using JobMarket.Web.Services;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;

namespace JobMarket.Web.Controllers
{
    public class AdminAccountController : Controller
    {
        private readonly UserService _userService;

        public AdminAccountController(UserService userService)
        {
            _userService = userService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                if (AdminRbac.IsInAdminPortal(User))
                {
                    return RedirectToAction("Index", "Admin");
                }
                
                TempData["ErrorMessage"] = "Bạn đang đăng nhập với vai trò khác. Vui lòng đăng xuất để vào cổng Quản trị.";
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                var (success, message, user) = await _userService.LoginAsync(model.Username, model.Password);

                if (!success)
                {
                    ModelState.AddModelError("", "Thông tin đăng nhập không chính xác.");
                    return View(model);
                }

                if (!AdminRbac.IsAdminPortalRole(user!.Role))
                {
                    ModelState.AddModelError("", "Tài khoản của bạn không có quyền truy cập khu vực này.");
                    return View(model);
                }

                var displayName = !string.IsNullOrWhiteSpace(user.Username) ? user.Username : user.FullName;
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, displayName),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.Role),
                    new Claim("FullName", user.FullName),
                    new Claim("UserID", user.UserID.ToString())
                };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(4) // Admin session shorter for security
                };

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

                return RedirectToAction("Index", "Admin");
            }
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            TempData.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "AdminAccount");
        }
    }
}
