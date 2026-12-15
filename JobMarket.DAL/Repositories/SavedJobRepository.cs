using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.DAL.Repositories
{
    /// <summary>
    /// Repository quản lý việc làm đã lưu
    /// </summary>
    public class SavedJobRepository
    {
        private readonly JobMarketDbContext _context;

        public SavedJobRepository(JobMarketDbContext context)
        {
            _context = context;
        }

        // Lấy danh sách job đã lưu bởi 1 user
        public async Task<List<SavedJob>> GetByUserIdAsync(int userId)
        {
            return await _context.SavedJobs
                .Include(s => s.Job)
                    .ThenInclude(j => j.Company)
                .Where(s => s.UserID == userId)
                .OrderByDescending(s => s.SavedAt)
                .ToListAsync();
        }

        // Lưu / bỏ lưu job
        public async Task<bool> ToggleSaveAsync(int userId, int jobId)
        {
            var existing = await _context.SavedJobs
                .FirstOrDefaultAsync(s => s.UserID == userId && s.JobID == jobId);

            if (existing != null)
            {
                _context.SavedJobs.Remove(existing);
                await _context.SaveChangesAsync();
                return false; // Đã bỏ lưu
            }
            else
            {
                _context.SavedJobs.Add(new SavedJob { UserID = userId, JobID = jobId });
                await _context.SaveChangesAsync();
                return true; // Đã lưu
            }
        }

        // Kiểm tra job đã được lưu chưa
        public async Task<bool> IsSavedAsync(int userId, int jobId)
        {
            return await _context.SavedJobs.AnyAsync(s => s.UserID == userId && s.JobID == jobId);
        }

        // Lấy danh sách jobIds đã lưu bởi user
        public async Task<List<int>> GetSavedJobIdsAsync(int userId)
        {
            return await _context.SavedJobs
                .Where(s => s.UserID == userId)
                .Select(s => s.JobID)
                .ToListAsync();
        }
    }
}
