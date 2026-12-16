using Microsoft.AspNetCore.Mvc;
using JobMarket.Models.ViewModels;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using JobMarket.BLL.Services;

namespace JobMarket.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserService _userService;
        private readonly EmailService _emailService;
        private readonly NotificationService _notificationService;
        private readonly IAuthenticationSchemeProvider _schemeProvider;

        public AccountController(
            UserService userService,
            EmailService emailService,
            NotificationService notificationService,
            IAuthenticationSchemeProvider schemeProvider)
        {
            _userService = userService;
            _emailService = emailService;
            _notificationService = notificationService;
            _schemeProvider = schemeProvider;
        }

        private async Task NotifyNewRegistrationAsync(JobMarket.Models.Entities.User user, string roleLabel, string linkUrl)
        {
            try
            {
                await _notificationService.CreateNotificationAsync(
                    user.UserID,
                    "🎉 Chào mừng gia nhập JobMarket!",
                    $"Tài khoản {roleLabel} ({user.Email}) đã được đăng ký thành công. Chúc bạn có trải nghiệm tuyệt vời trên JobMarket!",
                    linkUrl);
            }
            catch { }

            await _emailService.SendWelcomeEmailAsync(user.Email, user.FullName, user.Role);
        }

        [HttpGet]
        public async Task<IActionResult> ExternalLogin(string provider, string? returnUrl = null)
        {
            var scheme = await _schemeProvider.GetSchemeAsync(provider);
            if (scheme == null)
            {
                TempData["ErrorMessage"] = $"Đăng nhập qua {provider} chưa được cấu hình.";
                return RedirectToAction("Login");
            }

            var redirectUrl = Url.Action(nameof(ExternalLoginCallback), "Account", new { returnUrl });
            var properties = new AuthenticationProperties { RedirectUri = redirectUrl };
            return Challenge(properties, provider);
        }

        [HttpGet]
        public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? remoteError = null)
        {
            if (!string.IsNullOrEmpty(remoteError))
            {
                TempData["ErrorMessage"] = "Đăng nhập mạng xã hội thất bại hoặc đã bị hủy.";
                return RedirectToAction("Login");
            }

            var authResult = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            if (!authResult.Succeeded || authResult.Principal == null)
            {
                TempData["ErrorMessage"] = "Không thể xác thực thông tin từ nhà cung cấp.";
                return RedirectToAction("Login");
            }

            var email = authResult.Principal.FindFirstValue(ClaimTypes.Email);
            var fullName = authResult.Principal.FindFirstValue(ClaimTypes.Name) ?? "";

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            if (string.IsNullOrWhiteSpace(email))
            {
                TempData["ErrorMessage"] = "Tài khoản mạng xã hội không cung cấp địa chỉ Email.";
                return RedirectToAction("Login");
            }

            var (user, isNewUser) = await _userService.GetOrCreateExternalUserAsync(email, fullName);

            if (user.IsLocked)
            {
                TempData["ErrorMessage"] = "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên.";
                return RedirectToAction("Login");
            }

            if (JobMarket.Web.Services.AdminRbac.IsAdminPortalRole(user.Role))
            {
                TempData["ErrorMessage"] = "Tài khoản nội bộ không được phép đăng nhập tại cổng công khai.";
                return RedirectToAction("Login");
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Email),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim("FullName", user.FullName),
                new Claim("UserID", user.UserID.ToString())
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7) });

            if (isNewUser)
            {
                await NotifyNewRegistrationAsync(user, "Ứng viên", "/Profile");
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            if (user.Role == "Employer")
                return RedirectToAction("Index", "Employer");

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Profile() => Redirect("/Profile");

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                if (JobMarket.Web.Services.AdminRbac.IsInAdminPortal(User))
                {
                    return RedirectToAction("Index", "Admin");
                }
                if (User.IsInRole("Employer"))
                {
                    TempData["ErrorMessage"] = "Bạn đang đăng nhập với vai trò khác. Vui lòng đăng xuất để chuyển đổi tài khoản.";
                    return RedirectToAction("Index", "Home");
                }
                return RedirectToAction("Index", "Home");
            }
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Kiểm tra đăng nhập từ DB
                var (success, message, user) = await _userService.LoginAsync(model.Username, model.Password);

                if (!success)
                {
                    ModelState.AddModelError("", message);
                    return View(model);
                }

                if (JobMarket.Web.Services.AdminRbac.IsAdminPortalRole(user!.Role))
                {
                    ModelState.AddModelError("", "Tài khoản nội bộ không được phép đăng nhập tại cổng công khai.");
                    return View(model);
                }

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user!.Email),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.Role),
                    new Claim("FullName", user.FullName),
                    new Claim("UserID", user.UserID.ToString())
                };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
                };

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

                if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                {
                    return Redirect(model.ReturnUrl);
                }

                if (user.Role == "Employer")
                {
                    return RedirectToAction("Posted", "Job");
                }

                return RedirectToAction("Index", "Home");
            }
            return View(model);
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Đăng ký vào DB
                var (success, message, user) = await _userService.RegisterAsync(
                    model.FullName, model.Email, model.Password, "Candidate", model.Username);

                if (!success)
                {
                    ModelState.AddModelError("", message);
                    return View(model);
                }

                // Tự động đăng nhập sau đăng ký
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user!.Email),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.Role),
                    new Claim("FullName", user.FullName),
                    new Claim("UserID", user.UserID.ToString())
                };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(claimsIdentity));

                await NotifyNewRegistrationAsync(user, "Ứng viên", "/Profile");

                return RedirectToAction("Index", "Home");
            }
            return View(model);
        }

        [HttpGet]
        public IActionResult EmployerRegister()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated && User.IsInRole("Employer"))
            {
                return RedirectToAction("Index", "Employer");
            }
            return View();
        }

        [HttpPost]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
        public async Task<IActionResult> EmployerRegister(EmployerRegisterViewModel model)
        {
            if (!model.AcceptTerms)
            {
                ModelState.AddModelError(nameof(model.AcceptTerms), "Bạn phải đồng ý với Điều khoản và Chính sách.");
            }

            if (ModelState.IsValid)
            {
                // Gọi UserService để tạo tài khoản, bắt buộc role = "Employer"
                var (success, message, user) = await _userService.RegisterAsync(
                    model.FullName, model.Email, model.Password, "Employer", model.Username);

                if (!success)
                {
                    ModelState.AddModelError("", message);
                    return View(model);
                }

                // Tự động đăng nhập
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user!.Email),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.Role),
                    new Claim("FullName", user.FullName),
                    new Claim("UserID", user.UserID.ToString())
                };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(claimsIdentity));

                await NotifyNewRegistrationAsync(user, "Nhà tuyển dụng", "/Employer/Company");

                return RedirectToAction("Index", "Employer");
            }
            return View(model);
        }

        [HttpGet]
        public IActionResult EmployerLogin()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                if (User.IsInRole("Employer"))
                {
                    return RedirectToAction("Index", "Employer");
                }
                
                TempData["ErrorMessage"] = "Bạn đang đăng nhập với vai trò khác. Vui lòng đăng xuất để truy cập khu vực Nhà tuyển dụng.";
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth")]
        public async Task<IActionResult> EmployerLogin(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Gọi UserService để đăng nhập
                var (success, message, user) = await _userService.LoginAsync(model.Username, model.Password);

                if (!success)
                {
                    ModelState.AddModelError("", message);
                    return View(model);
                }
                
                // Chỉ cho phép Employer đăng nhập qua kênh này
                if (user!.Role != "Employer")
                {
                    ModelState.AddModelError("", "Chỉ tài khoản Nhà tuyển dụng mới có thể đăng nhập tại cổng này.");
                    return View(model);
                }

                // Tự động đăng nhập (ghi đè cookie hiện hành nếu có)
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user.Email),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.Role),
                    new Claim("FullName", user.FullName),
                    new Claim("UserID", user.UserID.ToString())
                };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
                };

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

                return RedirectToAction("Index", "Employer");
            }
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            if (JobMarket.Web.Services.AdminRbac.IsInAdminPortal(User))
            {
                return Redirect("/Admin?denied=1");
            }
            return View();
        }

        // ==========================================
        // QUÊN MẬT KHẨU & ĐẶT LẠI MẬT KHẨU
        // ==========================================

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("reset")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var (success, message, token, user) = await _userService.GeneratePasswordResetTokenAsync(model.Email);
            if (success && token != null && user != null)
            {
                // Tạo link đặt lại mật khẩu tuyệt đối
                var resetLink = Url.Action("ResetPassword", "Account", new { token, email = user.Email }, Request.Scheme);
                
                if (!string.IsNullOrEmpty(resetLink))
                {
                    await _emailService.SendPasswordResetEmailAsync(user.Email, user.FullName, resetLink);
                }
            }

            // Luôn hiển thị thông báo đã gửi để bảo vệ quyền riêng tư người dùng
            ViewBag.SuccessMessage = "Nếu địa chỉ email tồn tại trên hệ thống, chúng tôi đã gửi hướng dẫn đặt lại mật khẩu tới hòm thư của bạn. Vui lòng kiểm tra hộp thư đến (hoặc hòm thư Spam/Rác).";
            return View("ForgotPasswordConfirmation");
        }

        [HttpGet]
        public async Task<IActionResult> ResetPassword(string? token, string? email)
        {
            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(email))
            {
                TempData["ErrorMessage"] = "Yêu cầu đặt lại mật khẩu không hợp lệ hoặc thiếu thông tin.";
                return RedirectToAction("Login");
            }

            var (isValid, message, user) = await _userService.ValidateResetTokenAsync(token);
            if (!isValid)
            {
                ViewBag.ErrorMessage = message;
                return View("ResetPasswordError");
            }

            var model = new ResetPasswordViewModel
            {
                Token = token,
                Email = email
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("reset")]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var (success, message) = await _userService.ResetPasswordAsync(model.Token, model.NewPassword);
            if (!success)
            {
                ModelState.AddModelError("", message);
                return View(model);
            }

            TempData["SuccessMessage"] = message;
            return RedirectToAction("Login");
        }
    }
}
