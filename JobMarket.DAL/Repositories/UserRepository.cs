using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.DAL.Repositories
{
    /// <summary>
    /// Repository quản lý người dùng
    /// </summary>
    public class UserRepository
    {
        private readonly JobMarketDbContext _context;

        public UserRepository(JobMarketDbContext context)
        {
            _context = context;
        }

        // Lấy user theo email
        public async Task<User?> GetByEmailAsync(string email)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
        }

        // Lấy user theo Email hoặc Tên đăng nhập
        public async Task<User?> GetByUsernameOrEmailAsync(string identifier)
        {
            var key = identifier.Trim();
            return await _context.Users.FirstOrDefaultAsync(u =>
                u.Email == key || (u.Username != null && u.Username == key));
        }

        // Kiểm tra tên đăng nhập đã tồn tại chưa
        public async Task<bool> UsernameExistsAsync(string username)
        {
            var key = username.Trim();
            return await _context.Users.AnyAsync(u => u.Username != null && u.Username == key);
        }

        // Lấy user theo ID
        public async Task<User?> GetByIdAsync(int id)
        {
            return await _context.Users.FindAsync(id);
        }

        // Thêm user mới (đăng ký)
        public async Task<User> AddAsync(User user)
        {
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return user;
        }

        // Kiểm tra email đã tồn tại chưa
        public async Task<bool> EmailExistsAsync(string email)
        {
            return await _context.Users.AnyAsync(u => u.Email == email);
        }

        // Cập nhật thông tin user
        public async Task UpdateAsync(User user)
        {
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
        }
        // Lấy user theo ResetPasswordToken
        public async Task<User?> GetByResetTokenAsync(string token)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.ResetPasswordToken == token);
        }

        // Lấy danh sách user hết hạn Premium
        public async Task<List<User>> GetExpiredPremiumUsersAsync()
        {
            return await _context.Users
                .Where(u => u.IsPremium && u.PremiumExpirationDate < DateTime.Now)
                .ToListAsync();
        }
    }
}
