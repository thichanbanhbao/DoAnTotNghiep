using System.Security.Claims;
using System.Text.RegularExpressions;
using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using JobMarket.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private const long MaxAvatarBytes = 2 * 1024 * 1024;
        private const long MaxProofBytes = 10 * 1024 * 1024;
        private static readonly string[] AvatarExts = { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".bmp" };
        private static readonly Regex PhoneRx = new(@"^[0-9+\-\s]{8,15}$", RegexOptions.Compiled);

        private readonly JobMarketDbContext _db;
        private readonly IWebHostEnvironment _env;

        public ProfileController(JobMarketDbContext db, IWebHostEnvironment env)
        {
            _db = db; _env = env;
        }

        private int Me => ChatAccess.GetUserId(User);

        private async Task<User?> GetMeAsync() => await _db.Users.FirstOrDefaultAsync(u => u.UserID == Me);

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await GetMeAsync();
            if (user == null) return RedirectToAction("Login", "Account");
            ViewBag.IsPro = user.HasActivePremium;
            ViewBag.Achievements = await _db.CandidateAchievements.AsNoTracking()
                .Where(a => a.UserID == user.UserID)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();
            return View(user);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Portfolio(int id)
        {
            var user = await _db.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserID == id && !u.IsLocked);
            if (user == null) return NotFound("Không tìm thấy hồ sơ ứng viên.");

            ViewBag.IsPro = user.HasActivePremium;
            ViewBag.Achievements = await _db.CandidateAchievements.AsNoTracking()
                .Where(a => a.UserID == id)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();
            ViewBag.PublicResumes = await _db.Resumes.AsNoTracking()
                .Where(r => r.UserID == id && r.IsPublic)
                .OrderByDescending(r => r.IsDefault)
                .ThenByDescending(r => r.UpdatedAt)
                .ToListAsync();
            return View(user);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAchievement(string title, string? issuer, string? year, string? badgeIcon, string? proofLink, List<IFormFile>? proofImages)
        {
            var user = await GetMeAsync();
            if (user == null) return Challenge();
            if (!user.HasActivePremium)
            {
                TempData["Error"] = "Chỉ tài khoản Pro mới có quyền thêm/chỉnh sửa Giải thưởng & Thành tích.";
                return RedirectToAction(nameof(Index));
            }
            title = (title ?? "").Trim();
            if (title.Length < 2 || title.Length > 150)
            {
                TempData["Error"] = "Tên giải thưởng / thành tích phải từ 2 đến 150 ký tự.";
                return RedirectToAction(nameof(Index));
            }

            string? cleanLink = null;
            if (!string.IsNullOrWhiteSpace(proofLink))
            {
                var trimmedLink = proofLink.Trim();
                if (Uri.TryCreate(trimmedLink, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                {
                    cleanLink = trimmedLink.Length > 400 ? trimmedLink[..400] : trimmedLink;
                }
                else
                {
                    TempData["Error"] = "Đường link minh chứng / GitHub phải bắt đầu bằng http:// hoặc https://.";
                    return RedirectToAction(nameof(Index));
                }
            }

            var savedUrls = new List<string>();
            if (proofImages != null && proofImages.Count > 0)
            {
                var dir = Path.Combine(_env.WebRootPath, "uploads", "achievements");
                Directory.CreateDirectory(dir);
                foreach (var img in proofImages.Where(f => f != null && f.Length > 0).Take(4))
                {
                    var ext = Path.GetExtension(img.FileName).ToLowerInvariant();
                    if (!AvatarExts.Contains(ext) || img.Length > MaxProofBytes)
                    {
                        TempData["Error"] = "Mỗi ảnh minh chứng chỉ hỗ trợ JPG, PNG, WEBP, GIF, BMP tối đa 10MB.";
                        return RedirectToAction(nameof(Index));
                    }
                    var safeName = UploadSecurity.SafeStoredName(img);
                    var fullPath = Path.Combine(dir, safeName);
                    await using (var fs = new FileStream(fullPath, FileMode.Create))
                    {
                        await img.CopyToAsync(fs);
                    }
                    savedUrls.Add("/uploads/achievements/" + safeName);
                }
            }

            var allowedIcons = new[] { "fa-trophy", "fa-medal", "fa-award", "fa-certificate", "fa-star", "fa-flask" };
            var icon = allowedIcons.Contains(badgeIcon) ? badgeIcon! : "fa-trophy";
            _db.CandidateAchievements.Add(new CandidateAchievement
            {
                UserID = user.UserID,
                Title = title,
                Issuer = (issuer ?? "").Trim() is var iss && iss.Length > 120 ? iss[..120] : iss,
                Year = (year ?? "").Trim() is var yr && yr.Length > 20 ? yr[..20] : yr,
                BadgeIcon = icon,
                ProofImageUrl = savedUrls.Count > 0 ? string.Join("|", savedUrls) : null,
                ProofLink = cleanLink,
                CreatedAt = DateTime.Now
            });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã thêm thành tích / giải thưởng mới vào hồ sơ.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAchievement(int id)
        {
            var user = await GetMeAsync();
            if (user == null) return Challenge();
            if (!user.HasActivePremium)
            {
                TempData["Error"] = "Chỉ tài khoản Pro mới có quyền chỉnh sửa Giải thưởng & Thành tích.";
                return RedirectToAction(nameof(Index));
            }
            var item = await _db.CandidateAchievements.FirstOrDefaultAsync(a => a.AchievementID == id && a.UserID == user.UserID);
            if (item != null)
            {
                _db.CandidateAchievements.Remove(item);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Đã xóa thành tích khỏi hồ sơ.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveAppearance(string cover, string avatarFrame, string cardBorder, string layoutMode, string sectionOrder)
        {
            var user = await GetMeAsync();
            if (user == null) return Unauthorized();
            if (!user.HasActivePremium)
            {
                return Json(new { success = false, requirePremium = true, message = "Chỉ tài khoản Pro mới có quyền chỉnh sửa & lưu giao diện Profile." });
            }

            var covers = new[] { "emerald", "midnight", "sunset", "minimal" };
            var frames = new[] { "none", "gold", "emerald", "royal", "fire" };
            var borders = new[] { "default", "gold", "glow", "glass" };
            var layouts = new[] { "single", "grid" };
            var validSecs = new[] { "info", "avatar", "achievements" };

            var order = (sectionOrder ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(s => validSecs.Contains(s))
                .Distinct()
                .ToList();
            foreach (var s in validSecs) if (!order.Contains(s)) order.Add(s);

            var payload = new
            {
                cover = covers.Contains(cover) ? cover : "emerald",
                avatarFrame = frames.Contains(avatarFrame) ? avatarFrame : "gold",
                cardBorder = borders.Contains(cardBorder) ? cardBorder : "default",
                layoutMode = layouts.Contains(layoutMode) ? layoutMode : "single",
                sectionOrder = order
            };

            user.ProfileThemeJson = System.Text.Json.JsonSerializer.Serialize(payload);
            await _db.SaveChangesAsync();
            return Json(new { success = true, message = "Đã lưu giao diện & bố cục Profile!" });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateInfo(string fullName, string? phone = null, string? contactEmail = null, string? contactPhone = null, string? bio = null)
        {
            var user = await GetMeAsync();
            if (user == null) return Challenge();

            fullName = (fullName ?? "").Trim();
            var rawPhone = !string.IsNullOrWhiteSpace(contactPhone) ? contactPhone : phone;
            var cleanPhone = string.IsNullOrWhiteSpace(rawPhone) ? null : rawPhone.Trim();
            var cleanEmail = string.IsNullOrWhiteSpace(contactEmail) ? null : contactEmail.Trim();
            var cleanBio = string.IsNullOrWhiteSpace(bio) ? null : bio.Trim();

            if (fullName.Length < 2 || fullName.Length > 100)
            {
                TempData["Error"] = "Họ tên phải từ 2 đến 100 ký tự.";
                return RedirectToAction(nameof(Index));
            }
            if (cleanPhone != null && !PhoneRx.IsMatch(cleanPhone))
            {
                TempData["Error"] = "Số điện thoại liên hệ không hợp lệ.";
                return RedirectToAction(nameof(Index));
            }
            if (cleanEmail != null && (!cleanEmail.Contains('@') || cleanEmail.Length > 150))
            {
                TempData["Error"] = "Email liên hệ không hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            user.FullName = fullName;
            user.Phone = cleanPhone;
            user.ContactEmail = cleanEmail;
            user.ContactPhone = cleanPhone;
            user.Bio = cleanBio != null && cleanBio.Length > 600 ? cleanBio[..600] : cleanBio;
            await _db.SaveChangesAsync();
            await RefreshSignInAsync(user);
            TempData["Success"] = "Đã cập nhật thông tin cá nhân.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Bật/tắt email thông báo khi có tin nhắn mới (lúc đang offline).</summary>
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SetChatEmail(bool enabled)
        {
            var user = await GetMeAsync();
            if (user == null) return Challenge();
            user.NotifyChatEmail = enabled;
            await _db.SaveChangesAsync();
            TempData["Success"] = enabled ? "Đã bật email thông báo tin nhắn mới." : "Đã tắt email thông báo tin nhắn mới.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        [RequestSizeLimit(3 * 1024 * 1024)]
        public async Task<IActionResult> UploadAvatar(IFormFile? avatar)
        {
            var user = await GetMeAsync();
            if (user == null) return Challenge();

            if (avatar == null || avatar.Length == 0)
            {
                TempData["Error"] = "Vui lòng chọn ảnh.";
                return RedirectToAction(nameof(Index));
            }
            var ext = Path.GetExtension(avatar.FileName).ToLowerInvariant();
            if (!AvatarExts.Contains(ext))
            {
                TempData["Error"] = "Chỉ chấp nhận ảnh JPG, PNG, WEBP, GIF.";
                return RedirectToAction(nameof(Index));
            }
            if (avatar.Length > MaxAvatarBytes)
            {
                TempData["Error"] = "Ảnh vượt quá 2MB.";
                return RedirectToAction(nameof(Index));
            }

            // Kiểm tra chữ ký tệp (magic bytes) để chặn tệp giả mạo đuôi
            var head = new byte[12];
            await using (var s = avatar.OpenReadStream()) { _ = await s.ReadAsync(head, 0, head.Length); }
            if (!LooksLikeImage(head))
            {
                TempData["Error"] = "Tệp không phải ảnh hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            var dir = Path.Combine(_env.WebRootPath, "uploads", "avatars");
            Directory.CreateDirectory(dir);
            var name = $"u{user.UserID}_{Guid.NewGuid():N}{ext}";
            await using (var fs = new FileStream(Path.Combine(dir, name), FileMode.Create))
            {
                await avatar.CopyToAsync(fs);
            }

            DeleteOldAvatar(user.AvatarUrl);
            user.AvatarUrl = "/uploads/avatars/" + name;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã cập nhật ảnh đại diện.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            var user = await GetMeAsync();
            if (user == null) return Challenge();

            if (string.IsNullOrEmpty(oldPassword) || !BCryptHelper.VerifyPassword(oldPassword, user.PasswordHash))
            {
                TempData["PwError"] = "Mật khẩu hiện tại không đúng.";
                return RedirectToAction(nameof(Index));
            }
            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6 || newPassword.Length > 100 ||
                !Regex.IsMatch(newPassword, @"^(?=.*[A-Z])(?=.*[^a-zA-Z0-9]).{6,100}$"))
            {
                TempData["PwError"] = "Mật khẩu mới phải từ 6–100 ký tự, có ít nhất 1 chữ viết hoa và 1 ký tự đặc biệt.";
                return RedirectToAction(nameof(Index));
            }
            if (newPassword != confirmPassword)
            {
                TempData["PwError"] = "Xác nhận mật khẩu không khớp.";
                return RedirectToAction(nameof(Index));
            }
            if (newPassword == oldPassword)
            {
                TempData["PwError"] = "Mật khẩu mới phải khác mật khẩu cũ.";
                return RedirectToAction(nameof(Index));
            }

            user.PasswordHash = BCryptHelper.HashPassword(newPassword);
            user.ResetPasswordToken = null;
            user.ResetPasswordExpiry = null;
            _db.Notifications.Add(new Notification
            {
                UserID = user.UserID,
                Title = "Mật khẩu đã được thay đổi",
                Message = "Mật khẩu tài khoản của bạn vừa được thay đổi. Nếu không phải bạn, hãy liên hệ quản trị viên ngay.",
                LinkUrl = "/Profile"
            });
            await _db.SaveChangesAsync();
            TempData["PwSuccess"] = "Đổi mật khẩu thành công.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Tự khóa (vô hiệu hóa) tài khoản. Cần nhập mật khẩu; Admin có thể mở khóa lại.</summary>
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateAccount(string password)
        {
            var user = await GetMeAsync();
            if (user == null) return Challenge();
            if (user.Role == "Admin")
            {
                TempData["Error"] = "Tài khoản Admin không thể tự khóa.";
                return RedirectToAction(nameof(Index));
            }
            if (string.IsNullOrEmpty(password) || !BCryptHelper.VerifyPassword(password, user.PasswordHash))
            {
                TempData["DelError"] = "Mật khẩu xác nhận không đúng.";
                return RedirectToAction(nameof(Index));
            }

            user.IsLocked = true;
            await _db.SaveChangesAsync();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Redirect("/");
        }

        private async Task RefreshSignInAsync(User user)
        {
            var displayName = !string.IsNullOrWhiteSpace(user.Username) ? user.Username : user.FullName;
            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, displayName),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Role, user.Role),
                new("FullName", user.FullName),
                new("UserID", user.UserID.ToString())
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
                new AuthenticationProperties { IsPersistent = true });
        }

        private void DeleteOldAvatar(string? url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith("/uploads/avatars/")) return;
            try
            {
                var file = Path.GetFileName(url);
                var path = Path.Combine(_env.WebRootPath, "uploads", "avatars", file);
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
            catch { }
        }

        private static bool LooksLikeImage(byte[] h)
        {
            if (h.Length < 12) return false;
            if (h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return true;                          // JPEG
            if (h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47) return true;          // PNG
            if (h[0] == 0x47 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x38) return true;          // GIF
            if (h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46 &&
                h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50) return true;        // WEBP
            return false;
        }
    }
}
