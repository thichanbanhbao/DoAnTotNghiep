using JobMarket.DAL.Data;
using JobMarket.DAL.Repositories;
using JobMarket.Models.Entities;

namespace JobMarket.BLL.Services
{
    /// <summary>
    /// Service quản lý người dùng (Đăng ký, Đăng nhập)
    /// </summary>
    public class UserService
    {
        private readonly UserRepository _userRepo;
        private readonly NotificationService _notifService;

        public UserService(UserRepository userRepo, NotificationService notifService)
        {
            _userRepo = userRepo;
            _notifService = notifService;
        }

        private static readonly HashSet<string> ReservedImpersonationNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "admin", "superadmin", "super admin", "administrator",
            "quản trị viên", "quan tri vien", "quantrivien",
            "moderator", "kiểm duyệt viên", "kiem duyet vien",
            "system", "hệ thống", "he thong", "jobmarket admin"
        };

        // Đăng ký tài khoản mới
        public async Task<(bool Success, string Message, User? User)> RegisterAsync(string fullName, string email, string password, string role = "Candidate", string? username = null)
        {
            string cleanFullName = (fullName ?? string.Empty).Trim();
            string? cleanUsername = string.IsNullOrWhiteSpace(username) ? null : username.Trim();

            if ((role == "Candidate" || role == "Employer") &&
                (ReservedImpersonationNames.Contains(cleanFullName) ||
                 (cleanUsername != null && ReservedImpersonationNames.Contains(cleanUsername))))
            {
                return (false, "Họ tên hoặc Tên đăng nhập không được sử dụng danh xưng Quản trị viên hệ thống.", null);
            }

            // Kiểm tra email đã tồn tại
            if (await _userRepo.EmailExistsAsync(email))
                return (false, "Email đã được sử dụng", null);

            if (cleanUsername != null && await _userRepo.UsernameExistsAsync(cleanUsername))
                return (false, "Tên đăng nhập đã được sử dụng", null);

            var user = new User
            {
                FullName = cleanFullName,
                Email = email,
                Username = cleanUsername,
                PasswordHash = BCryptHelper.HashPassword(password),
                Role = role
            };

            await _userRepo.AddAsync(user);
            return (true, "Đăng ký thành công", user);
        }

        // Đăng nhập (hỗ trợ cả Email và Tên đăng nhập)
        public async Task<(bool Success, string Message, User? User)> LoginAsync(string identifier, string password)
        {
            var user = await _userRepo.GetByUsernameOrEmailAsync(identifier);
            if (user == null)
                return (false, "Tên đăng nhập hoặc Email không tồn tại", null);

            if (!BCryptHelper.VerifyPassword(password, user.PasswordHash))
                return (false, "Mật khẩu không đúng", null);

            // [quality-docs] Chặn tài khoản bị khóa (admin khóa / tự khóa ở /Profile)
            if (user.IsLocked)
                return (false, "Tài khoản của bạn đã bị khóa. Vui lòng gửi yêu cầu mở khóa tại Trung tâm Hỗ trợ (/Support).", null);

            return (true, "Đăng nhập thành công", user);
        }

        // Lấy user theo ID
        public async Task<User?> GetByIdAsync(int id)
        {
            return await _userRepo.GetByIdAsync(id);
        }

        // Tìm hoặc tạo tài khoản ứng viên từ đăng nhập OAuth (Google / Facebook)
        public async Task<(User User, bool IsNewUser)> GetOrCreateExternalUserAsync(string email, string fullName)
        {
            var existing = await _userRepo.GetByEmailAsync(email);
            if (existing != null)
                return (existing, false);

            var user = new User
            {
                FullName = string.IsNullOrWhiteSpace(fullName) ? email.Split('@')[0] : fullName.Trim(),
                Email = email.Trim(),
                PasswordHash = BCryptHelper.HashPassword(Guid.NewGuid().ToString("N")),
                Role = "Candidate"
            };
            await _userRepo.AddAsync(user);
            return (user, true);
        }

        // Nâng cấp tài khoản Premium
        public async Task<bool> UpgradeToPremiumAsync(int userId, int durationDays = 30)
        {
            var user = await _userRepo.GetByIdAsync(userId);
            if (user == null) return false;

            user.IsPremium = true;
            user.PremiumExpirationDate = DateTime.Now.AddDays(durationDays);

            await _userRepo.UpdateAsync(user);

            // Gửi thông báo thành công
            await _notifService.CreateNotificationAsync(
                userId, 
                "Nâng cấp Premium thành công!", 
                $"Chào {user.FullName}, bạn đã nâng cấp thành công gói Premium. Thời hạn sử dụng đến ngày {user.PremiumExpirationDate?.ToString("dd/MM/yyyy")}. Cảm ơn bạn đã tin dùng!",
                "/Premium"
            );

            return true;
        }

        // Kiểm tra và xử lý hết hạn Premium cho tất cả người dùng (Dùng cho Background Job)
        public async Task ProcessPremiumExpirationsAsync()
        {
            var expiredUsers = await _userRepo.GetExpiredPremiumUsersAsync();
            foreach (var user in expiredUsers)
            {
                user.IsPremium = false;
                user.PremiumExpirationDate = null;
                await _userRepo.UpdateAsync(user);

                // Gửi thông báo hết hạn
                await _notifService.CreateNotificationAsync(
                    user.UserID,
                    "Gói Premium đã hết hạn",
                    $"Gói Premium của bạn đã hết hạn vào ngày {DateTime.Now.ToString("dd/MM/yyyy")}. Hãy gia hạn để tiếp tục sử dụng các tính năng đặc biệt!",
                    "/Premium"
                );
            }
        }

        // Kiểm tra và sửa trạng thái Premium cho 1 user cụ thể
        public async Task CheckAndFixUserPremiumStatusAsync(int userId)
        {
            var user = await _userRepo.GetByIdAsync(userId);
            if (user == null || !user.IsPremium) return;

            bool shouldRevoke =
                // Trường hợp 1: Có ExpirationDate nhưng đã hết hạn
                (user.PremiumExpirationDate.HasValue && user.PremiumExpirationDate.Value < DateTime.Now)
                // Trường hợp 2: IsPremium=true nhưng không có ExpirationDate (seed/legacy data)
                || (!user.PremiumExpirationDate.HasValue);

            if (shouldRevoke)
            {
                user.IsPremium = false;
                user.PremiumExpirationDate = null;
                await _userRepo.UpdateAsync(user);

                await _notifService.CreateNotificationAsync(
                    userId,
                    "Gói Premium đã hết hạn",
                    "Gói Premium của bạn đã hết hạn. Hãy gia hạn ngay!",
                    "/Premium"
                );
            }
        }

        // Tạo token đặt lại mật khẩu và lưu vào user
        public async Task<(bool Success, string Message, string? Token, User? User)> GeneratePasswordResetTokenAsync(string email)
        {
            var user = await _userRepo.GetByEmailAsync(email.Trim());
            if (user == null)
            {
                // Để bảo mật, không tiết lộ email có tồn tại hay không ra ngoài
                return (false, "Nếu email tồn tại trong hệ thống, chúng tôi đã gửi liên kết khôi phục tới hòm thư của bạn.", null, null);
            }

            if (user.IsLocked)
            {
                return (false, "Tài khoản của bạn hiện đang bị khóa. Vui lòng liên hệ quản trị viên.", null, null);
            }

            // Tạo token ngẫu nhiên bảo mật
            string token = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
            user.ResetPasswordToken = token;
            user.ResetPasswordExpiry = DateTime.Now.AddMinutes(30); // Hiệu lực 30 phút

            await _userRepo.UpdateAsync(user);
            return (true, "Đã tạo yêu cầu đặt lại mật khẩu thành công.", token, user);
        }

        // Kiểm tra tính hợp lệ của token
        public async Task<(bool IsValid, string Message, User? User)> ValidateResetTokenAsync(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return (false, "Mã xác thực không hợp lệ.", null);

            var user = await _userRepo.GetByResetTokenAsync(token);
            if (user == null)
                return (false, "Liên kết đặt lại mật khẩu không tồn tại hoặc đã được sử dụng.", null);

            if (!user.ResetPasswordExpiry.HasValue || user.ResetPasswordExpiry.Value < DateTime.Now)
                return (false, "Liên kết đặt lại mật khẩu đã hết hạn (chỉ có hiệu lực trong 30 phút). Vui lòng yêu cầu lại.", null);

            return (true, "Mã hợp lệ.", user);
        }

        // Đặt lại mật khẩu mới
        public async Task<(bool Success, string Message)> ResetPasswordAsync(string token, string newPassword)
        {
            var (isValid, message, user) = await ValidateResetTokenAsync(token);
            if (!isValid || user == null)
                return (false, message);

            user.PasswordHash = BCryptHelper.HashPassword(newPassword);
            user.ResetPasswordToken = null; // Hủy token sau khi dùng
            user.ResetPasswordExpiry = null;

            await _userRepo.UpdateAsync(user);

            // Gửi thông báo bảo mật
            await _notifService.CreateNotificationAsync(
                user.UserID,
                "Mật khẩu đã được thay đổi",
                "Mật khẩu tài khoản của bạn vừa được thay đổi thành công. Nếu không phải bạn thực hiện, hãy liên hệ ngay với chúng tôi.",
                "/Account/Login"
            );

            return (true, "Đặt lại mật khẩu thành công! Vui lòng đăng nhập bằng mật khẩu mới.");
        }
    }
}
