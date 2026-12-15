using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.DAL.Repositories
{
    /// <summary>
    /// Repository quản lý việc làm
    /// </summary>
    public class JobRepository
    {
        private readonly JobMarketDbContext _context;

        public JobRepository(JobMarketDbContext context)
        {
            _context = context;
        }

        // Lấy tất cả job đang active (có include Company)
        public async Task<List<Job>> GetActiveJobsAsync(
            string? keyword = null, 
            string? location = null, 
            int? categoryId = null,
            string[]? jobTypes = null,
            string[]? salaries = null,
            string[]? experiences = null,
            string? sortOrder = null,
            string? badge = null,
            string[]? badges = null)
        {
            var query = _context.Jobs
                .Include(j => j.Company)
                .Include(j => j.Category)
                .Include(j => j.Applications)
                .Where(j => j.Status == "Active");

            // Filter keyword (tiêu đề, địa điểm, công ty, mô tả và kỹ năng/yêu cầu)
            if (!string.IsNullOrEmpty(keyword))
            {
                var kw = keyword.Trim();
                query = query.Where(j => j.Title.Contains(kw) 
                    || (j.Location != null && j.Location.Contains(kw))
                    || (j.Company != null && j.Company.CompanyName.Contains(kw))
                    || (j.Description != null && j.Description.Contains(kw)) 
                    || (j.Requirements != null && j.Requirements.Contains(kw)));
            }

            // Filter badges (IsHot, IsUrgent, IsNew)
            if (!string.IsNullOrEmpty(badge))
            {
                var b = badge.ToLower();
                if (b == "hot") query = query.Where(j => j.IsHot);
                else if (b == "urgent") query = query.Where(j => j.IsUrgent);
                else if (b == "new") query = query.Where(j => j.IsNew);
            }
            if (badges != null && badges.Any())
            {
                if (badges.Contains("Hot") || badges.Contains("hot")) query = query.Where(j => j.IsHot);
                if (badges.Contains("Urgent") || badges.Contains("urgent") || badges.Contains("Tuyển gấp")) query = query.Where(j => j.IsUrgent);
                if (badges.Contains("New") || badges.Contains("new") || badges.Contains("Mới nhất")) query = query.Where(j => j.IsNew);
            }

            // Filter location
            if (!string.IsNullOrEmpty(location) && location != "Tất cả địa điểm")
            {
                if (location == "Khác" || location == "Other")
                {
                    var mainCities = new[] { "Hà Nội", "Hanoi", "TP. Hồ Chí Minh", "TP.HCM", "HCM", "Đà Nẵng", "Danang", "Cần Thơ", "Cauth", "Bình Dương", "Đồng Nai", "Hải Phòng", "Bắc Ninh", "Bà Rịa", "Vũng Tàu" };
                    foreach (var city in mainCities)
                    {
                        query = query.Where(j => j.Location != null && !j.Location.Contains(city));
                    }
                }
                else
                {
                    query = query.Where(j => j.Location != null && (
                        j.Location.Contains(location) ||
                        (location == "Hà Nội" && j.Location.Contains("Hanoi")) ||
                        (location == "TP. Hồ Chí Minh" && (j.Location.Contains("HCM") || j.Location.Contains("TP.HCM") || j.Location.Contains("Sài Gòn"))) ||
                        (location == "Đà Nẵng" && j.Location.Contains("Danang")) ||
                        (location == "Cần Thơ" && j.Location.Contains("Cauth")) ||
                        (location == "Bình Dương" && j.Location.Contains("Binh Duong")) ||
                        (location == "Đồng Nai" && j.Location.Contains("Dong Nai")) ||
                        (location == "Hải Phòng" && j.Location.Contains("Hai Phong")) ||
                        (location == "Bắc Ninh" && j.Location.Contains("Bac Ninh")) ||
                        (location == "Bà Rịa - Vũng Tàu" && (j.Location.Contains("Vũng Tàu") || j.Location.Contains("Bà Rịa")))
                    ));
                }
            }

            // Filter category
            if (categoryId.HasValue && categoryId.Value > 0)
                query = query.Where(j => j.CategoryID == categoryId.Value);

            // Filter job types (hỗ trợ thêm Remote / Từ xa)
            if (jobTypes != null && jobTypes.Any())
            {
                var expandedJobTypes = new List<string>(jobTypes);
                if (jobTypes.Contains("Toàn thời gian")) expandedJobTypes.Add("FullTime");
                if (jobTypes.Contains("Bán thời gian")) expandedJobTypes.Add("PartTime");
                if (jobTypes.Contains("Thực tập")) { expandedJobTypes.Add("Intern"); expandedJobTypes.Add("Internship"); }
                if (jobTypes.Contains("Remote") || jobTypes.Contains("Làm việc từ xa")) { expandedJobTypes.Add("Remote"); expandedJobTypes.Add("Làm việc từ xa"); }
                
                query = query.Where(j => j.JobType != null && (expandedJobTypes.Contains(j.JobType) || (jobTypes.Contains("Remote") && j.JobType.Contains("Remote"))));
            }

            // Sorting (Database level where possible)
            if (sortOrder == "newest" || string.IsNullOrEmpty(sortOrder))
            {
                query = query.OrderByDescending(j => j.CreatedAt);
            }
            // Salary sorting must be done later if we rely on GetMaxSalary function
            
            var jobs = await query.ToListAsync();

            // Filter by salaries (in-memory)
            if (salaries != null && salaries.Any())
            {
                jobs = jobs.Where(j => 
                {
                    decimal maxSalary = GetMaxSalary(j);
                    if (salaries.Contains("Thỏa thuận") && (string.IsNullOrEmpty(j.SalaryText) || j.SalaryText.ToLower().Contains("thỏa thuận"))) return true;
                    if (salaries.Contains("Dưới 10 triệu") && maxSalary > 0 && maxSalary < 10) return true;
                    if (salaries.Contains("10 - 15 triệu") && maxSalary >= 10 && maxSalary <= 15) return true;
                    if (salaries.Contains("15 - 25 triệu") && maxSalary > 15 && maxSalary <= 25) return true;
                    if (salaries.Contains("Trên 25 triệu") && maxSalary > 25) return true;
                    return false;
                }).ToList();
            }

            // Filter by experiences (in-memory)
            if (experiences != null && experiences.Any())
            {
                jobs = jobs.Where(j => 
                {
                    var req = (j.Requirements ?? "").ToLower();
                    if (experiences.Contains("Chưa có kinh nghiệm") && (string.IsNullOrEmpty(req) || req.Contains("không yêu cầu") || req.Contains("chưa có"))) return true;
                    if (experiences.Contains("Dưới 1 năm") && (req.Contains("dưới 1 năm") || req.Contains("< 1 năm") || req.Contains("6 tháng"))) return true;
                    if (experiences.Contains("1 - 2 năm") && (req.Contains("1 năm") || req.Contains("2 năm") || req.Contains("1-2 năm"))) return true;
                    if (experiences.Contains("3 - 5 năm") && (req.Contains("3 năm") || req.Contains("4 năm") || req.Contains("5 năm") || req.Contains("3-5 năm"))) return true;
                    if (experiences.Contains("Trên 5 năm") && (req.Contains("trên 5 năm") || req.Contains("> 5 năm"))) return true;
                    return false; 
                }).ToList();
            }

            // Sort by salary DESC after in-memory filtering if requested
            if (sortOrder == "salary_desc")
            {
                jobs = jobs.OrderByDescending(j => GetMaxSalary(j)).ToList();
            }

            return jobs;
        }

        // Lấy danh sách ngành nghề
        public async Task<List<Category>> GetCategoriesAsync()
        {
            return await _context.Categories.OrderBy(c => c.CategoryName).ToListAsync();
        }

        // Hàm parse lương từ SalaryText (VD: "25 - 45 Triệu" -> 45)
        private decimal GetMaxSalary(Job j)
        {
            if (j.SalaryMax.HasValue && j.SalaryMax > 0) return j.SalaryMax.Value;
            if (string.IsNullOrEmpty(j.SalaryText)) return 0;
            
            var text = j.SalaryText.ToLower();
            if (text.Contains("thỏa thuận")) return 10; // Mặc định 10 triệu cho thỏa thuận
            
            // Thử tìm các con số trong chuỗi
            var numbers = System.Text.RegularExpressions.Regex.Matches(text, @"\d+")
                .Cast<System.Text.RegularExpressions.Match>()
                .Select(m => decimal.Parse(m.Value))
                .ToList();
                
            if (numbers.Any())
            {
                var maxNum = numbers.Max();
                if (text.Contains("usd")) maxNum *= 25m; // Quy đổi USD -> Triệu VND
                else if (text.Contains("nghìn") || text.Contains("k")) maxNum /= 1000m;
                return maxNum;
            }
            return 0;
        }

        // Lấy việc làm nổi bật dựa trên tiêu chí: Lương cao, nhiều người ứng tuyển, hoặc từ công ty hay đăng lương cao
        public async Task<List<Job>> GetFeaturedJobsAsync(int limit = 6)
        {
            // Lấy danh sách job active trước, include sau để tối ưu query và tránh lỗi IntelliSense
            var activeJobs = await _context.Jobs
                .Where(j => j.Status == "Active")
                .Include(j => j.Company)
                .Include(j => j.Category)
                .Include(j => j.Applications)
                .ToListAsync();

            // Tính mức lương tối đa trung bình của mỗi công ty
            var companyAvgSalary = activeJobs
                .GroupBy(j => j.CompanyID)
                .ToDictionary(g => g.Key, g => g.Average(j => GetMaxSalary(j)));


            // Điểm (Score) = Lương (1đ/triệu) + (Ứng viên * 10đ) + (Lương TB Công ty * 0.5đ) + (Nổi bật * 20đ)
            var featuredJobs = activeJobs
                .OrderByDescending(j => 
                    GetMaxSalary(j) + 
                    (j.Applications.Count * 10m) + 
                    (companyAvgSalary.ContainsKey(j.CompanyID) ? companyAvgSalary[j.CompanyID] * 0.5m : 0m) +
                    (j.IsHot ? 20m : 0m)
                )
                .Take(limit)
                .ToList();

            return featuredJobs;
        }

        // Lấy job theo ID
        public async Task<Job?> GetByIdAsync(int id)
        {
            return await _context.Jobs
                .Include(j => j.Company)
                .Include(j => j.Category)
                .Include(j => j.Applications)
                .FirstOrDefaultAsync(j => j.JobID == id);
        }

        // Lấy jobs đã đăng bởi một employer (thông qua CompanyID)
        public async Task<List<Job>> GetJobsByCompanyUserIdAsync(int userId)
        {
            return await _context.Jobs
                .Include(j => j.Company)
                .Include(j => j.Category)
                .Include(j => j.Applications)
                .Where(j => j.Company.UserID == userId)
                .OrderByDescending(j => j.CreatedAt)
                .ToListAsync();
        }

        // Thêm job mới
        public async Task<Job> AddAsync(Job job)
        {
            _context.Jobs.Add(job);
            await _context.SaveChangesAsync();
            return job;
        }

        // Lấy job theo ID chỉ khi thuộc user (employer)
        public async Task<Job?> GetByIdForEditAsync(int jobId, int userId)
        {
            return await _context.Jobs
                .Include(j => j.Company)
                .FirstOrDefaultAsync(j => j.JobID == jobId && j.Company.UserID == userId);
        }

        // Cập nhật job
        public async Task UpdateAsync(Job job)
        {
            _context.Jobs.Update(job);
            await _context.SaveChangesAsync();
        }

        // Xóa job
        public async Task DeleteAsync(Job job)
        {
            var savedJobs = await _context.SavedJobs.Where(s => s.JobID == job.JobID).ToListAsync();
            _context.SavedJobs.RemoveRange(savedJobs);

            var applications = await _context.Applications.Where(a => a.JobID == job.JobID).ToListAsync();
            _context.Applications.RemoveRange(applications);

            _context.Jobs.Remove(job);
            await _context.SaveChangesAsync();
        }

        // Lấy việc làm cùng ngành nghề hoặc tương tự
        public async Task<List<Job>> GetRelatedJobsAsync(int? categoryId, int excludeJobId, int limit = 4)
        {
            var query = _context.Jobs
                .Include(j => j.Company)
                .Include(j => j.Category)
                .Include(j => j.Applications)
                .Where(j => j.Status == "Active" && j.JobID != excludeJobId);

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(j => j.CategoryID == categoryId.Value);
            }

            return await query
                .OrderByDescending(j => j.CreatedAt)
                .Take(limit)
                .ToListAsync();
        }

        // Helper lấy mức lương tối đa công khai để sắp xếp
        public decimal GetJobMaxSalary(Job j)
        {
            return GetMaxSalary(j);
        }
    }
}
