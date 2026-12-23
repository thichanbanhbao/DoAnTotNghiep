using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.DAL.Repositories
{
    /// <summary>
    /// Repository quản lý ứng tuyển
    /// </summary>
    public class ApplicationRepository
    {
        private readonly JobMarketDbContext _context;

        public ApplicationRepository(JobMarketDbContext context)
        {
            _context = context;
        }

        // Lấy danh sách ứng viên cho 1 job
        public async Task<List<Application>> GetByJobIdAsync(int jobId)
        {
            return await _context.Applications
                .Include(a => a.User)
                .Include(a => a.Resume)
                .Include(a => a.Job)
                .Where(a => a.JobID == jobId)
                .OrderByDescending(a => a.AppliedAt)
                .ToListAsync();
        }

        // Lấy danh sách job đã ứng tuyển bởi 1 user
        public async Task<List<Application>> GetByUserIdAsync(int userId)
        {
            return await _context.Applications
                .Include(a => a.Job)
                    .ThenInclude(j => j.Company)
                .Include(a => a.Job)
                    .ThenInclude(j => j.Category)
                .Where(a => a.UserID == userId)
                .OrderByDescending(a => a.AppliedAt)
                .ToListAsync();
        }

        // Lấy danh sách CV của ứng viên (ưu tiên CV mặc định, sau đó mới nhất) để phục vụ gợi ý Content-Based
        public async Task<List<Resume>> GetResumesByUserIdAsync(int userId)
        {
            return await _context.Resumes
                .AsNoTracking()
                .Where(r => r.UserID == userId)
                .OrderByDescending(r => r.IsDefault)
                .ThenByDescending(r => r.UpdatedAt)
                .ToListAsync();
        }

        // Thêm ứng tuyển mới
        public async Task<Application> AddAsync(Application application)
        {
            _context.Applications.Add(application);
            await _context.SaveChangesAsync();
            return application;
        }

        // Kiểm tra đã ứng tuyển chưa
        public async Task<bool> HasAppliedAsync(int userId, int jobId)
        {
            return await _context.Applications.AnyAsync(a => a.UserID == userId && a.JobID == jobId);
        }

        // Lấy danh sách JobID đã ứng tuyển bởi 1 user (dùng cho hiển thị trạng thái)
        public async Task<List<int>> GetJobIdsByUserIdAsync(int userId)
        {
            return await _context.Applications
                .Where(a => a.UserID == userId)
                .Select(a => a.JobID)
                .ToListAsync();
        }

        // Cập nhật trạng thái ứng tuyển và trả về thông tin ứng tuyển
        public async Task<Application?> UpdateStatusAsync(int applicationId, string newStatus)
        {
            var application = await _context.Applications
                .Include(a => a.User)
                .Include(a => a.Job)
                    .ThenInclude(j => j.Company)
                .FirstOrDefaultAsync(a => a.ApplicationID == applicationId);
                
            if (application == null)
            {
                return null;
            }

            application.Status = newStatus;
            await _context.SaveChangesAsync();
            return application;
        }

        // Lấy chi tiết đơn ứng tuyển theo ID (kèm User, Job, Company)
        public async Task<Application?> GetByIdWithDetailsAsync(int applicationId)
        {
            return await _context.Applications
                .Include(a => a.User)
                .Include(a => a.Job)
                    .ThenInclude(j => j.Company)
                .FirstOrDefaultAsync(a => a.ApplicationID == applicationId);
        }
 
        // Lấy thông tin user (để kiểm tra premium)
        public async Task<User?> GetUserByIdAsync(int userId)
        {
            return await _context.Users.FindAsync(userId);
        }
    }
}
