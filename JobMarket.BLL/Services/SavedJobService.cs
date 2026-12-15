using JobMarket.DAL.Repositories;
using JobMarket.Models.ViewModels;

namespace JobMarket.BLL.Services
{
    /// <summary>
    /// Service quản lý việc làm đã lưu
    /// </summary>
    public class SavedJobService
    {
        private readonly SavedJobRepository _savedJobRepo;

        public SavedJobService(SavedJobRepository savedJobRepo)
        {
            _savedJobRepo = savedJobRepo;
        }

        // Lấy danh sách job đã lưu
        public async Task<List<JobItemViewModel>> GetSavedJobsAsync(int userId)
        {
            var savedJobs = await _savedJobRepo.GetByUserIdAsync(userId);

            return savedJobs.Select(s => new JobItemViewModel
            {
                Id = s.JobID,
                Title = s.Job.Title,
                CompanyName = s.Job.Company.CompanyName,
                CompanyLogo = s.Job.Company.LogoUrl ?? "",
                Location = s.Job.Location ?? "",
                Salary = JobService.FormatSalary(s.Job.SalaryText, s.Job.SalaryMin, s.Job.SalaryMax),
                TimePosted = $"Đã lưu {(int)(DateTime.Now - s.SavedAt).TotalDays} ngày trước",
                IsHot = s.Job.IsHot,
                Tags = new List<string> { s.Job.JobType ?? "Full-time" }
            }).ToList();
        }

        // Lưu / Bỏ lưu job (trả về true nếu đã lưu, false nếu đã bỏ lưu)
        public async Task<bool> ToggleSaveAsync(int userId, int jobId)
        {
            return await _savedJobRepo.ToggleSaveAsync(userId, jobId);
        }

        // Lấy danh sách job IDs đã lưu
        public async Task<List<int>> GetSavedJobIdsAsync(int userId)
        {
            return await _savedJobRepo.GetSavedJobIdsAsync(userId);
        }
    }
}
