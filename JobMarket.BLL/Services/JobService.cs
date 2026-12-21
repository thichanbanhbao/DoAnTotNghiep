using JobMarket.DAL.Repositories;
using JobMarket.Models.Entities;
using JobMarket.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.BLL.Services
{
    /// <summary>
    /// Service quản lý việc làm
    /// </summary>
    public class JobService
    {
        private readonly JobRepository _jobRepo;
        private readonly CompanyRepository _companyRepo;
        private readonly ApplicationRepository _appRepo;
        private readonly SavedJobRepository _savedJobRepo;

        public JobService(JobRepository jobRepo, CompanyRepository companyRepo, ApplicationRepository appRepo, SavedJobRepository savedJobRepo)
        {
            _jobRepo = jobRepo;
            _companyRepo = companyRepo;
            _appRepo = appRepo;
            _savedJobRepo = savedJobRepo;
        }

        // Tìm kiếm việc làm (kèm gợi ý cá nhân hóa dựa trên lịch sử tìm kiếm & ngành nghề quan tâm)
        public async Task<JobSearchViewModel> SearchJobsAsync(JobSearchViewModel searchParams, int? currentUserId = null, string? lastSearchHistory = null)
        {
            var jobs = await _jobRepo.GetActiveJobsAsync(
                searchParams.Keyword, 
                searchParams.Location,
                searchParams.CategoryId,
                searchParams.SelectedJobTypes,
                searchParams.SelectedSalaries,
                searchParams.SelectedExperiences,
                searchParams.SortOrder,
                searchParams.Badge,
                searchParams.SelectedBadges);

            var categories = await _jobRepo.GetCategoriesAsync();

            searchParams.Categories = categories;
            searchParams.Jobs = jobs.Select(j => MapToJobItem(j)).ToList();

            // Gợi ý việc làm theo lịch sử tìm kiếm hoặc công việc ứng viên đang quan tâm (ngành nghề đã ứng tuyển/đã lưu)
            await PopulateRecommendedJobsAsync(searchParams, currentUserId, lastSearchHistory);

            return searchParams;
        }

        private async Task PopulateRecommendedJobsAsync(JobSearchViewModel searchParams, int? currentUserId, string? lastSearchHistory)
        {
            try
            {
                bool hasActiveFilters =
                    !string.IsNullOrWhiteSpace(searchParams.Keyword) ||
                    (searchParams.CategoryId.HasValue && searchParams.CategoryId.Value > 0) ||
                    (!string.IsNullOrWhiteSpace(searchParams.Location) &&
                        !string.Equals(searchParams.Location, "Tất cả địa điểm", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(searchParams.Location, "Toàn quốc", StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(searchParams.Badge) &&
                        !string.Equals(searchParams.Badge, "all", StringComparison.OrdinalIgnoreCase)) ||
                    (searchParams.SelectedBadges?.Any(x => !string.IsNullOrWhiteSpace(x) && !string.Equals(x, "all", StringComparison.OrdinalIgnoreCase)) == true) ||
                    (searchParams.SelectedJobTypes?.Any(x => !string.IsNullOrWhiteSpace(x)) == true) ||
                    (searchParams.SelectedSalaries?.Any(x => !string.IsNullOrWhiteSpace(x)) == true) ||
                    (searchParams.SelectedExperiences?.Any(x => !string.IsNullOrWhiteSpace(x)) == true);

                // Khi người dùng đang chủ động tìm kiếm / bật bộ lọc và ĐÃ CÓ việc làm phù hợp:
                // dồn toàn bộ việc khớp xuống danh sách chính "Việc làm phù hợp", ẩn hộp "Gợi ý dành riêng"
                // để không tách lẻ kết quả hay gây rối mắt khi đang xem kết quả tìm kiếm.
                // Hộp "Gợi ý dành riêng" chỉ hiện ở 2 ngữ cảnh hợp lý:
                // 1) Mở trang /Job tổng quan (chưa bật bộ lọc) khi người dùng đã có lịch sử cá nhân hóa (ứng tuyển / lưu việc / từ khóa vừa tìm).
                // 2) Khi lọc kết hợp quá chặt dẫn đến 0 kết quả (gợi ý các việc liên quan để trang không bị trống).
                if (hasActiveFilters && searchParams.Jobs.Count > 0)
                {
                    searchParams.RecommendedJobs = new List<JobItemViewModel>();
                    searchParams.RecommendationReason = null;
                    return;
                }

                var targetCategoryIds = new HashSet<int>();
                var targetKeywords = new List<string>();
                var userAppliedJobIds = new HashSet<int>();
                string reason = "Việc làm gợi ý phù hợp nhất với bạn";

                // 1. Phân tích lịch sử ứng tuyển & lưu việc của User nếu đã đăng nhập
                if (currentUserId.HasValue && currentUserId.Value > 0)
                {
                    var userApplications = await _appRepo.GetByUserIdAsync(currentUserId.Value);
                    foreach (var app in userApplications)
                    {
                        userAppliedJobIds.Add(app.JobID);
                    }
                    if (userApplications.Any())
                    {
                        var recentApp = userApplications.First();
                        if (recentApp.Job?.CategoryID.HasValue == true)
                        {
                            targetCategoryIds.Add(recentApp.Job.CategoryID.Value);
                            reason = $"Gợi ý dựa trên công việc bạn vừa ứng tuyển: {recentApp.Job.Category?.CategoryName ?? recentApp.Job.Title}";
                        }
                    }

                    if (!targetCategoryIds.Any())
                    {
                        var savedJobIds = await _savedJobRepo.GetSavedJobIdsAsync(currentUserId.Value);
                        if (savedJobIds.Any())
                        {
                            var firstSaved = await _jobRepo.GetByIdAsync(savedJobIds.First());
                            if (firstSaved?.CategoryID.HasValue == true)
                            {
                                targetCategoryIds.Add(firstSaved.CategoryID.Value);
                                reason = $"Gợi ý từ danh sách việc làm bạn đang quan tâm: {firstSaved.Category?.CategoryName ?? firstSaved.Title}";
                            }
                        }
                    }
                }

                // 2. Xử lý từ khóa: nếu lọc nhiều tiêu chí ra 0 kết quả thì ưu tiên từ khóa đang gõ; nếu đang xem trang /Job tổng quan thì dùng lịch sử từ khóa vừa tìm
                if (!string.IsNullOrWhiteSpace(searchParams.Keyword))
                {
                    var activeKw = searchParams.Keyword.Trim();
                    targetCategoryIds.Clear();
                    targetKeywords.Clear();
                    targetKeywords.Add(activeKw);
                    reason = $"Chưa có tin khớp đồng thời mọi bộ lọc phụ — gợi ý các việc làm liên quan đến \"{activeKw}\"";
                }
                else if (!string.IsNullOrEmpty(lastSearchHistory))
                {
                    targetKeywords.Add(lastSearchHistory.Trim());
                    if (!targetCategoryIds.Any())
                    {
                        reason = $"Gợi ý việc làm liên quan đến từ khóa bạn vừa tìm: \"{lastSearchHistory}\"";
                    }
                }

                // Nếu người dùng đang chọn 1 ngành nghề cụ thể nhưng lọc phụ quá chặt ra 0 kết quả -> gợi ý các việc khác cùng ngành đó
                if (searchParams.CategoryId.HasValue && searchParams.CategoryId.Value > 0)
                {
                    targetCategoryIds.Clear();
                    targetCategoryIds.Add(searchParams.CategoryId.Value);
                    var catObj = searchParams.Categories.FirstOrDefault(c => c.CategoryID == searchParams.CategoryId.Value);
                    if (catObj != null)
                    {
                        reason = $"Chưa có tin khớp đồng thời mọi bộ lọc phụ — gợi ý các việc làm khác thuộc nhóm ngành {catObj.CategoryName}";
                    }
                }

                // Chỉ hiển thị khung "Gợi ý dành riêng cho bạn" khi thực sự đã có tín hiệu cá nhân hóa.
                // Nếu khách mới vào chưa đăng nhập và chưa tìm gì -> ẩn hoàn toàn để không gợi ý chung chung.
                if (!targetCategoryIds.Any() && !targetKeywords.Any())
                {
                    searchParams.RecommendedJobs = new List<JobItemViewModel>();
                    searchParams.RecommendationReason = null;
                    return;
                }

                var allActiveJobs = await _jobRepo.GetActiveJobsAsync();
                var recommendedQuery = allActiveJobs.Where(j => !userAppliedJobIds.Contains(j.JobID));

                if (targetCategoryIds.Any())
                {
                    recommendedQuery = recommendedQuery.Where(j => j.CategoryID.HasValue && targetCategoryIds.Contains(j.CategoryID.Value));
                }
                else if (targetKeywords.Any())
                {
                    var kw = targetKeywords.First().ToLower();
                    recommendedQuery = recommendedQuery.Where(j => 
                        j.Title.ToLower().Contains(kw) || 
                        (j.Category != null && j.Category.CategoryName.ToLower().Contains(kw)) ||
                        (j.Location != null && j.Location.ToLower().Contains(kw)) ||
                        (j.Company != null && j.Company.CompanyName.ToLower().Contains(kw)) ||
                        (j.Description != null && j.Description.ToLower().Contains(kw)) ||
                        (j.Requirements != null && j.Requirements.ToLower().Contains(kw)));
                }

                // Sắp xếp các việc làm gợi ý: Ưu tiên lương cao nhất (xếp từ cao tới thấp theo mức lương)
                var sortedRecs = recommendedQuery
                    .OrderByDescending(j => _jobRepo.GetJobMaxSalary(j))
                    .ThenByDescending(j => j.CreatedAt)
                    .Take(4)
                    .Select(j => MapToJobItem(j))
                    .ToList();

                searchParams.RecommendedJobs = sortedRecs;
                searchParams.RecommendationReason = reason;
            }
            catch
            {
                // Fallback im lặng nếu có ngoại lệ để không ngắt luồng tìm kiếm
            }
        }

        private JobItemViewModel MapToJobItem(Job j)
        {
            return new JobItemViewModel
            {
                Id = j.JobID,
                Title = j.Title,
                CompanyName = j.Company?.CompanyName ?? "Doanh nghiệp tuyển dụng",
                CompanyLogo = j.Company?.LogoUrl ?? "",
                Location = j.Location ?? "",
                Salary = FormatSalary(j.SalaryText, j.SalaryMin, j.SalaryMax),
                TimePosted = GetTimeAgo(j.CreatedAt),
                IsHot = j.IsHot,
                IsNew = j.IsNew,
                IsUrgent = j.IsUrgent,
                ApplicantsCount = j.Applications?.Count ?? 0,
                Tags = new List<string> { j.JobType ?? "Toàn thời gian", j.Category?.CategoryName ?? "" }
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .ToList()
            };
        }

        public async Task<List<Category>> GetCategoriesAsync()
        {
            return await _jobRepo.GetCategoriesAsync();
        }

        // Lấy danh sách việc làm nổi bật cho trang chủ
        public async Task<List<JobItemViewModel>> GetFeaturedJobsAsync(int limit = 6)
        {
            var jobs = await _jobRepo.GetFeaturedJobsAsync(limit);

            return jobs.Select(j => new JobItemViewModel
            {
                Id = j.JobID,
                Title = j.Title,
                CompanyName = j.Company.CompanyName,
                CompanyLogo = j.Company.LogoUrl ?? "",
                Location = j.Location ?? "Thỏa thuận",
                Salary = FormatSalary(j.SalaryText, j.SalaryMin, j.SalaryMax),
                TimePosted = GetTimeAgo(j.CreatedAt),
                IsHot = j.IsHot,
                Tags = new List<string> { j.JobType ?? "Full-time", j.Category?.CategoryName ?? "" }.Where(t => !string.IsNullOrEmpty(t)).ToList()
            }).ToList();
        }

        // Lấy danh sách job đã đăng bởi employer
        public async Task<EmployerDashboardViewModel> GetEmployerDashboardAsync(int userId)
        {
            var jobs = await _jobRepo.GetJobsByCompanyUserIdAsync(userId);

            var company = await _companyRepo.GetByUserIdAsync(userId);

            var dashboard = new EmployerDashboardViewModel
            {
                ActiveJobs = jobs.Count(j => j.Status == "Active"),
                TotalApplications = jobs.Sum(j => j.Applications.Count),
                TotalViews = jobs.Sum(j => j.ViewCount),
                IsCompanyVerified = company?.IsVerified ?? false,
                CompanyName = company?.CompanyName ?? "",
                PostedJobs = jobs.Select(j => new PostedJobItemViewModel
                {
                    Id = j.JobID,
                    Title = j.Title,
                    Category = j.Category?.CategoryName ?? "",
                    Location = j.Location ?? "",
                    Salary = FormatSalary(j.SalaryText, j.SalaryMin, j.SalaryMax),
                    DatePosted = j.CreatedAt,
                    Status = j.Status,
                    ApplicantCount = j.Applications.Count,
                    NewApplicantCount = j.Applications.Count(a => a.Status == "Pending")
                }).ToList()
            };

            return dashboard;
        }

        private static int? ResolveCategoryId(List<Category> categories, string? industry, string? title = null, int? fallbackCategoryId = null)
        {
            if (categories == null || categories.Count == 0)
                return fallbackCategoryId;

            Category? FindByName(string keyword) =>
                categories.FirstOrDefault(c => c.CategoryName.Contains(keyword, StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(industry))
            {
                var ind = industry.Trim();

                // 1. Khớp chính xác theo CategoryName hoặc CategoryID nếu truyền dạng số
                if (int.TryParse(ind, out var parsedId))
                {
                    var byId = categories.FirstOrDefault(c => c.CategoryID == parsedId);
                    if (byId != null) return byId.CategoryID;
                }

                var exact = categories.FirstOrDefault(c => string.Equals(c.CategoryName.Trim(), ind, StringComparison.OrdinalIgnoreCase));
                if (exact != null) return exact.CategoryID;

                // 2. Khớp theo bảng từ khóa chuẩn hóa (tránh nhầm Tài chính/Ngân hàng với Kế toán hay BA/DA với Bán hàng)
                Category? aliasMatch = ind.ToLowerInvariant() switch
                {
                    "it" or "software" or "công nghệ thông tin" or "phần mềm" => FindByName("IT - Phần mềm"),
                    "design" or "ui/ux" or "ui-ux" or "thiết kế" => FindByName("Thiết kế đồ họa"),
                    "marketing" => FindByName("Marketing"),
                    "sales" or "kinh doanh" or "bán hàng" => FindByName("Kinh doanh / Bán hàng"),
                    "accounting" or "kế toán" or "kiểm toán" => FindByName("Kế toán / Kiểm toán"),
                    "finance" or "banking" or "tài chính" or "ngân hàng" => FindByName("Tài chính / Ngân hàng") ?? FindByName("Kế toán"),
                    "hr" or "nhân sự" or "hành chính" => FindByName("Hành chính / Nhân sự"),
                    "logistics" or "xuất nhập khẩu" => FindByName("Logistics"),
                    "cskh" or "customer service" or "chăm sóc khách hàng" => FindByName("Chăm sóc khách hàng"),
                    "education" or "giáo dục" or "đào tạo" => FindByName("Giáo dục"),
                    "healthcare" or "y tế" or "dược" => FindByName("Y tế"),
                    "construction" or "xây dựng" or "kiến trúc" => FindByName("Xây dựng"),
                    "manufacturing" or "sản xuất" or "vận hành" => FindByName("Sản xuất"),
                    "hospitality" or "du lịch" or "nhà hàng" or "khách sạn" => FindByName("Du lịch"),
                    "legal" or "luật" or "pháp lý" => FindByName("Luật"),
                    "real estate" or "bất động sản" => FindByName("Bất động sản"),
                    _ => categories.FirstOrDefault(c => c.CategoryName.Contains(ind, StringComparison.OrdinalIgnoreCase))
                };

                if (aliasMatch != null) return aliasMatch.CategoryID;
            }

            // 3. Suy luận an toàn theo tiêu đề công việc nếu Industry bị rỗng hoặc giá trị cũ
            if (!string.IsNullOrWhiteSpace(title))
            {
                var t = title.ToLowerInvariant();
                Category? inferred = null;
                if (t.Contains("ui/ux") || t.Contains("ui-ux") || t.Contains("product designer") || t.Contains("graphic design") || t.Contains("thiết kế đồ họa"))
                    inferred = FindByName("Thiết kế đồ họa");
                else if (t.Contains("developer") || t.Contains("engineer") || t.Contains("tester") || t.Contains("qa") || t.Contains("qc") || t.Contains("devops") || t.Contains("data analyst") || t.Contains("business analyst") || t.Contains("business intelligence") || t.Contains(".net") || t.Contains("python") || t.Contains("java") || t.Contains("an toàn thông tin"))
                    inferred = FindByName("IT - Phần mềm");
                else if (t.Contains("kế toán") || t.Contains("kiểm toán") || t.Contains("tax") || t.Contains("auditor"))
                    inferred = FindByName("Kế toán / Kiểm toán");
                else if (t.Contains("ngân hàng") || t.Contains("tín dụng") || t.Contains("corporate rm") || t.Contains("relationship manager") || t.Contains("tài chính") || t.Contains("đầu tư"))
                    inferred = FindByName("Tài chính / Ngân hàng");
                else if (t.Contains("marketing") || t.Contains("seo") || t.Contains("content") || t.Contains("social media"))
                    inferred = FindByName("Marketing");
                else if (t.Contains("nhân sự") || t.Contains("tuyển dụng") || t.Contains("c&b") || t.Contains("hành chính"))
                    inferred = FindByName("Hành chính / Nhân sự");
                else if (t.Contains("logistics") || t.Contains("xuất nhập khẩu") || t.Contains("supply chain"))
                    inferred = FindByName("Logistics");
                else if (t.Contains("chăm sóc khách hàng") || t.Contains("cskh") || t.Contains("tổng đài"))
                    inferred = FindByName("Chăm sóc khách hàng");
                else if (t.Contains("kinh doanh") || t.Contains("sales") || t.Contains("bán hàng"))
                    inferred = FindByName("Kinh doanh / Bán hàng");

                if (inferred != null) return inferred.CategoryID;
            }

            return fallbackCategoryId ?? FindByName("IT - Phần mềm")?.CategoryID ?? categories[0].CategoryID;
        }

        // Đăng tin tuyển dụng mới
        public async Task<Job?> CreateJobAsync(JobPostViewModel model, int userId)
        {
            var company = await _companyRepo.GetByUserIdAsync(userId);
            if (company == null) return null;

            var formattedSalary = FormatSalary(model.SalaryRange);
            var (minSalary, maxSalary) = ParseMinMaxSalary(formattedSalary);

            var categories = await _jobRepo.GetCategoriesAsync();
            int? categoryId = ResolveCategoryId(categories, model.Industry, model.Title);

            var job = new Job
            {
                CompanyID = company.CompanyID,
                CategoryID = categoryId,
                Title = model.Title,
                Location = model.Location,
                SalaryText = formattedSalary,
                SalaryMin = minSalary,
                SalaryMax = maxSalary,
                JobType = model.JobType,
                Experience = model.Experience,
                Description = model.Description,
                Requirements = model.Requirements,
                Benefits = model.Benefits,
                ExpirationDate = model.ExpiryDate,
                IsNew = true,
                Status = "Pending"
            };

            await _jobRepo.AddAsync(job);
            return job;
        }

        // Lấy job để chỉnh sửa (chỉ employer sở hữu)
        public async Task<JobPostViewModel?> GetJobForEditAsync(int jobId, int userId)
        {
            var job = await _jobRepo.GetByIdForEditAsync(jobId, userId);
            if (job == null) return null;

            // Map legacy values to new standardized values for UI consistency
            var location = job.Location ?? "";
            if (location == "Hanoi") location = "Hà Nội";
            else if (location == "HCM" || location == "TP.HCM" || location == "TP. HCM") location = "TP. Hồ Chí Minh";
            else if (location == "Danang") location = "Đà Nẵng";
            else if (location == "Cauth") location = "Cần Thơ";
            else if (location == "Other") location = "Khác";

            var jobType = job.JobType ?? "Toàn thời gian";
            if (jobType == "FullTime" || jobType == "Full-time") jobType = "Toàn thời gian";
            else if (jobType == "PartTime" || jobType == "Part-time") jobType = "Bán thời gian";
            else if (jobType == "Intern" || jobType == "Internship") jobType = "Thực tập";

            return new JobPostViewModel
            {
                Title = job.Title,
                Location = location,
                SalaryRange = job.SalaryText ?? "",
                JobType = jobType,
                Description = job.Description ?? "",
                Requirements = job.Requirements ?? "",
                Benefits = job.Benefits ?? "",
                ExpiryDate = job.ExpirationDate ?? DateTime.Now.AddDays(30),
                Industry = job.Category?.CategoryName ?? "IT - Phần mềm",
                Experience = string.IsNullOrWhiteSpace(job.Experience) ? "None" : job.Experience
            };
        }

        // Cập nhật tin tuyển dụng
        public async Task<bool> UpdateJobAsync(int jobId, JobPostViewModel model, int userId)
        {
            var job = await _jobRepo.GetByIdForEditAsync(jobId, userId);
            if (job == null) return false;

            var formattedSalary = FormatSalary(model.SalaryRange);
            var (minSalary, maxSalary) = ParseMinMaxSalary(formattedSalary);

            var categories = await _jobRepo.GetCategoriesAsync();
            int? categoryId = ResolveCategoryId(categories, model.Industry, model.Title, job.CategoryID);

            job.Title = model.Title;
            job.CategoryID = categoryId;
            job.Location = model.Location;
            job.SalaryText = formattedSalary;
            job.SalaryMin = minSalary;
            job.SalaryMax = maxSalary;
            job.JobType = model.JobType;
            job.Experience = model.Experience;
            job.Description = model.Description;
            job.Requirements = model.Requirements;
            job.Benefits = model.Benefits;
            job.ExpirationDate = model.ExpiryDate;

            await _jobRepo.UpdateAsync(job);
            return true;
        }

        // Lấy chi tiết job dành riêng cho nhà tuyển dụng (Dashboard View)
        public async Task<EmployerJobDetailViewModel?> GetEmployerJobDetailAsync(int jobId, int userId)
        {
            var job = await _jobRepo.GetByIdForEditAsync(jobId, userId);
            if (job == null) return null;

            var apps = await _appRepo.GetByJobIdAsync(jobId);

            return new EmployerJobDetailViewModel
            {
                JobId = job.JobID,
                Title = job.Title,
                Salary = FormatSalary(job.SalaryText, job.SalaryMin, job.SalaryMax),
                Location = job.Location ?? "",
                JobType = job.JobType ?? "Toàn thời gian",
                Description = job.Description,
                Requirements = job.Requirements,
                Benefits = job.Benefits,
                Status = job.Status ?? "Active",
                IsHot = job.IsHot,
                IsNew = job.IsNew,
                IsUrgent = job.IsUrgent,
                CreatedAt = job.CreatedAt,
                ExpirationDate = job.ExpirationDate,
                CategoryName = job.Category?.CategoryName ?? "",
                TotalApplicants = apps.Count,
                NewApplicants = apps.Count(a => a.Status == "Pending"),
                InterviewingApplicants = apps.Count(a => a.Status == "Interviewing"),
                AcceptedApplicants = apps.Count(a => a.Status == "Accepted"),
                RejectedApplicants = apps.Count(a => a.Status == "Rejected"),
                RecentApplicants = apps.Take(5).Select(a => new ApplicantViewModel
                {
                    Id = a.ApplicationID,
                    FullName = a.User?.FullName ?? "Ứng viên ẩn danh",
                    Email = a.User?.Email ?? "",
                    Phone = a.User?.Phone ?? "",
                    AppliedDate = a.AppliedAt,
                    Status = a.Status ?? "Pending",
                    ResumeUrl = a.Resume != null ? (string.IsNullOrEmpty(a.Resume.FileUrl) ? $"/CV/View/{a.Resume.ResumeID}?jobId={a.JobID}" : a.Resume.FileUrl) : "#"
                }).ToList()
            };
        }

        // Cập nhật trạng thái tin tuyển dụng (Active, Closed, Hidden)
        public async Task<bool> UpdateJobStatusAsync(int jobId, string status, int userId)
        {
            var job = await _jobRepo.GetByIdForEditAsync(jobId, userId);
            if (job == null) return false;

            job.Status = status;
            await _jobRepo.UpdateAsync(job);
            return true;
        }

        // Xóa tin tuyển dụng
        public async Task<bool> DeleteJobAsync(int jobId, int userId)
        {
            var job = await _jobRepo.GetByIdForEditAsync(jobId, userId);
            if (job == null) return false;

            await _jobRepo.DeleteAsync(job);
            return true;
        }

        // Lấy chi tiết 1 job (cho trang Detail)
        public async Task<JobDetailViewModel?> GetJobDetailAsync(int jobId, int? userId)
        {
            var job = await _jobRepo.GetByIdAsync(jobId);
            if (job == null) return null;

            bool isPremium = false;
            bool isSaved = false;
            bool hasApplied = false;
            bool isAuthenticated = userId.HasValue && userId.Value > 0;

            if (isAuthenticated)
            {
                var user = await _appRepo.GetUserByIdAsync(userId!.Value);
                isPremium = user?.HasActivePremium ?? false;
                isSaved = (await _savedJobRepo.GetSavedJobIdsAsync(userId.Value)).Contains(jobId);
                hasApplied = await _appRepo.HasAppliedAsync(userId.Value, jobId);
            }

            var relatedJobs = await _jobRepo.GetRelatedJobsAsync(job.CategoryID, job.JobID, 4);
            var recommendedItems = relatedJobs
                .OrderByDescending(rj => _jobRepo.GetJobMaxSalary(rj))
                .Select(rj => MapToJobItem(rj))
                .ToList();

            return new JobDetailViewModel
            {
                JobId = job.JobID,
                Title = job.Title,
                Salary = FormatSalary(job.SalaryText, job.SalaryMin, job.SalaryMax),
                Location = job.Location ?? "",
                JobType = job.JobType ?? "Full-time",
                Description = job.Description,
                Requirements = job.Requirements,
                Benefits = job.Benefits,
                IsHot = job.IsHot,
                IsNew = job.IsNew,
                CreatedAt = job.CreatedAt,
                ExpirationDate = job.ExpirationDate,
                CategoryName = job.Category?.CategoryName ?? "",
                CompanyId = job.CompanyID,
                CompanyName = job.Company.CompanyName,
                CompanyLogo = job.Company.LogoUrl ?? "",
                CompanyIndustry = job.Company.Industry ?? "",
                CompanyAddress = job.Company.Address ?? "",
                CompanyDescription = job.Company.Description,
                ApplicantsCount = job.Applications?.Count ?? 0,
                IsCurrentUserPremium = isPremium,
                IsAuthenticated = isAuthenticated,
                IsSaved = isSaved,
                HasApplied = hasApplied,
                RecommendedJobs = recommendedItems
            };
        }

        /// <summary>
        /// Chuẩn hóa định dạng hiển thị mức lương đồng nhất trên toàn hệ thống
        /// Tự động chuyển đổi các dạng: "20.000.000 - 30.000.000 VND", "20 million", "20M" -> "20 - 30 Triệu"
        /// </summary>
        public static string FormatSalary(string? salaryText, decimal? min = null, decimal? max = null)
        {
            if (string.IsNullOrWhiteSpace(salaryText) || salaryText.Trim() == "0")
            {
                if (min.HasValue && max.HasValue && min > 0 && max > 0)
                    return $"{min:G29} - {max:G29} Triệu";
                if (min.HasValue && min > 0) return $"Từ {min:G29} Triệu";
                if (max.HasValue && max > 0) return $"Lên tới {max:G29} Triệu";
                return "Thỏa thuận";
            }

            var text = salaryText.Trim();
            var lower = text.ToLower();

            if (lower.Contains("thỏa thuận") || lower.Contains("thoa thuan") || lower.Contains("negotiable") || lower == "thoathuan")
                return "Thỏa thuận";

            // Giữ chuẩn USD nếu NTD chọn trả bằng USD
            if (lower.Contains("usd") || lower.Contains("$"))
            {
                var numOnly = System.Text.RegularExpressions.Regex.Replace(text, @"(?i)(usd|\$)", "").Trim();
                return $"{numOnly} USD";
            }

            // Thay million / tr / trieu -> Triệu
            text = System.Text.RegularExpressions.Regex.Replace(text, @"(?i)\b(million|triệu|trieu|tr)\b", "Triệu");

            // Quy đổi số lớn dạng 15.000.000 - 25.000.000 hoặc 15000000 - 25000000 VND
            var matchRange = System.Text.RegularExpressions.Regex.Match(text, @"(\d+[\d\.,]*)\s*[-–—tođến]+\s*(\d+[\d\.,]*)");
            if (matchRange.Success)
            {
                var num1Str = matchRange.Groups[1].Value.Replace(".", "").Replace(",", "").Trim();
                var num2Str = matchRange.Groups[2].Value.Replace(".", "").Replace(",", "").Trim();
                if (decimal.TryParse(num1Str, out decimal n1) && decimal.TryParse(num2Str, out decimal n2))
                {
                    if (n1 >= 1000000) n1 /= 1000000m;
                    if (n2 >= 1000000) n2 /= 1000000m;
                    return $"{n1:0.#} - {n2:0.#} Triệu";
                }
            }

            // Quy đổi số đơn lẻ dạng 15.000.000 VND -> 15 Triệu
            var singleMatch = System.Text.RegularExpressions.Regex.Match(text, @"(\d+[\d\.,]*)");
            if (singleMatch.Success)
            {
                var numStr = singleMatch.Groups[1].Value.Replace(".", "").Replace(",", "").Trim();
                if (decimal.TryParse(numStr, out decimal singleNum))
                {
                    if (singleNum >= 1000000) singleNum /= 1000000m;
                    if (lower.Contains("trên") || lower.Contains("từ") || lower.Contains(">"))
                        return $"Từ {singleNum:0.#} Triệu";
                    if (lower.Contains("dưới") || lower.Contains("tới") || lower.Contains("<"))
                        return $"Lên tới {singleNum:0.#} Triệu";
                    if (!text.Contains("Triệu", StringComparison.OrdinalIgnoreCase))
                        return $"{singleNum:0.#} Triệu";
                }
            }

            // Xóa chữ VND, VNĐ dư thừa nếu đã có chữ Triệu
            text = System.Text.RegularExpressions.Regex.Replace(text, @"(?i)\s*(vnd|vnđ)\b", "").Trim();

            return text;
        }

        private static (decimal? Min, decimal? Max) ParseMinMaxSalary(string salaryFormatted)
        {
            var matchRange = System.Text.RegularExpressions.Regex.Match(salaryFormatted, @"(\d+[\d\.]*)\s*[-–—tođến]+\s*(\d+[\d\.]*)");
            if (matchRange.Success)
            {
                if (decimal.TryParse(matchRange.Groups[1].Value, out decimal min) &&
                    decimal.TryParse(matchRange.Groups[2].Value, out decimal max))
                {
                    return (min, max);
                }
            }
            var singleMatch = System.Text.RegularExpressions.Regex.Match(salaryFormatted, @"(\d+[\d\.]*)");
            if (singleMatch.Success && decimal.TryParse(singleMatch.Groups[1].Value, out decimal val))
            {
                return (val, val);
            }
            return (null, null);
        }

        // Helper: Tính thời gian đã đăng
        private string GetTimeAgo(DateTime date)
        {
            var diff = DateTime.Now - date;
            if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes} phút trước";
            if (diff.TotalHours < 24) return $"{(int)diff.TotalHours} giờ trước";
            if (diff.TotalDays < 30) return $"{(int)diff.TotalDays} ngày trước";
            return date.ToString("dd/MM/yyyy");
        }
    }
}
