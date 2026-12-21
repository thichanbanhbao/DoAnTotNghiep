using JobMarket.DAL.Repositories;
using JobMarket.Models.ViewModels;

namespace JobMarket.BLL.Services
{
    /// <summary>
    /// Service quản lý ứng tuyển
    /// </summary>
    public class ApplicationService
    {
        private readonly ApplicationRepository _appRepo;
        private readonly NotificationService _notificationService;
        private readonly EmailService _emailService;

        public ApplicationService(ApplicationRepository appRepo, NotificationService notificationService, EmailService emailService)
        {
            _appRepo = appRepo;
            _notificationService = notificationService;
            _emailService = emailService;
        }

        // Lấy danh sách ứng viên cho 1 job (dành cho NTD)
        public async Task<JobApplicantsViewModel> GetApplicantsAsync(int jobId, int employerUserId)
        {
            var applications = await _appRepo.GetByJobIdAsync(jobId);
            var isPremiumEmployer = false;
            
            // Lấy thông tin employer để kiểm tra gói premium
            var employer = await _appRepo.GetUserByIdAsync(employerUserId);
            if (employer != null) isPremiumEmployer = employer.HasActivePremium;

            return new JobApplicantsViewModel
            {
                JobId = jobId,
                JobTitle = applications.FirstOrDefault()?.Job?.Title ?? "Không tìm thấy",
                IsEmployerPremium = isPremiumEmployer,
                Applicants = applications.Select(a => new ApplicantViewModel
                {
                    Id = a.ApplicationID,
                    UserId = a.UserID,
                    JobId = a.JobID,
                    FullName = a.User.FullName,
                    Email = a.User.Email,
                    Phone = a.User.Phone ?? "",
                    AppliedDate = a.AppliedAt,
                    Status = a.Status,
                    IsPremium = a.User.HasActivePremium,
                    IsAutoApplied = a.IsAutoApplied,
                    ResumeUrl = a.Resume != null 
                                ? (string.IsNullOrEmpty(a.Resume.FileUrl) ? $"/CV/View/{a.Resume.ResumeID}?jobId={a.JobID}" : a.Resume.FileUrl) 
                                : "#",
                    Message = a.CoverLetter ?? "",
                    ResumeHtmlContent = a.Resume != null ? a.Resume.HtmlContent : null
                }).ToList()
            };
        }

        // Lấy danh sách job đã ứng tuyển bởi 1 user (dành cho ứng viên)
        public async Task<List<JobItemViewModel>> GetAppliedJobsAsync(int userId)
        {
            var applications = await _appRepo.GetByUserIdAsync(userId);

            return applications.Select(a => new JobItemViewModel
            {
                Id = a.JobID,
                Title = a.Job.Title,
                CompanyName = a.Job.Company.CompanyName,
                CompanyLogo = a.Job.Company.LogoUrl ?? "",
                Location = a.Job.Location ?? "",
                Salary = JobService.FormatSalary(a.Job.SalaryText, a.Job.SalaryMin, a.Job.SalaryMax),
                TimePosted = $"Đã ứng tuyển {(int)(DateTime.Now - a.AppliedAt).TotalDays} ngày trước",
                IsHot = a.Job.IsHot,
                Tags = new List<string>
                {
                    a.Status switch
                    {
                        "Pending" => "Chờ duyệt",
                        "Reviewed" => "Đã xem",
                        "Interviewing" => "Phỏng vấn",
                        "Accepted" => "Trúng tuyển",
                        "Rejected" => "Từ chối",
                        _ => a.Status
                    }
                }
            }).ToList();
        }

        // Ứng tuyển việc làm
        public async Task<(bool Success, string Message)> ApplyAsync(int userId, int jobId, string? coverLetter, int? resumeId = null)
        {
            // Kiểm tra đã ứng tuyển chưa
            if (await _appRepo.HasAppliedAsync(userId, jobId))
                return (false, "Bạn đã ứng tuyển việc làm này rồi");

            // TODO: Validate resumeId belongs to userId here if strict security is needed

            var application = new Models.Entities.Application
            {
                JobID = jobId,
                UserID = userId,
                CoverLetter = coverLetter,
                ResumeID = resumeId > 0 ? resumeId : null,
                Status = "Pending"
            };

            var saved = await _appRepo.AddAsync(application);

            try
            {
                var full = await _appRepo.GetByIdWithDetailsAsync(saved.ApplicationID);
                if (full?.Job != null)
                {
                    var companyName = full.Job.Company?.CompanyName ?? "Doanh nghiệp";
                    await _notificationService.CreateNotificationAsync(
                        userId,
                        "✅ Ứng tuyển thành công!",
                        $"Hồ sơ của bạn cho vị trí \"{full.Job.Title}\" tại {companyName} đã được gửi tới Nhà tuyển dụng.",
                        "/Job/Applied"
                    );

                    if (full.Job.Company != null && full.Job.Company.UserID > 0)
                    {
                        var candName = full.User?.FullName ?? "Ứng viên mới";
                        await _notificationService.CreateNotificationAsync(
                            full.Job.Company.UserID,
                            "📩 Hồ sơ ứng tuyển mới",
                            $"{candName} vừa nộp hồ sơ ứng tuyển vào vị trí \"{full.Job.Title}\".",
                            $"/Job/Applicants/{jobId}"
                        );
                    }
                }
            }
            catch { }

            return (true, "Ứng tuyển thành công!");
        }

        // Lấy danh sách JobID đã ứng tuyển (dùng cho hiển thị trạng thái ở trang chủ / tìm kiếm)
        public async Task<List<int>> GetAppliedJobIdsAsync(int userId)
        {
            return await _appRepo.GetJobIdsByUserIdAsync(userId);
        }

        // Cập nhật trạng thái ứng tuyển (Dành cho nhà tuyển dụng)
        public async Task<bool> UpdateStatusAsync(int applicationId, string newStatus)
        {
            var application = await _appRepo.UpdateStatusAsync(applicationId, newStatus);
            
            if (application != null)
            {
                // Tạo thông báo cho ứng viên
                string title = "Cập nhật hồ sơ ứng tuyển";
                string message = $"Hồ sơ ứng tuyển của bạn cho vị trí <strong>{System.Net.WebUtility.HtmlEncode(application.Job.Title)}</strong> tại <strong>{System.Net.WebUtility.HtmlEncode(application.Job.Company.CompanyName)}</strong> đã được chuyển sang trạng thái: ";
                
                switch (newStatus)
                {
                    case "Reviewed":
                        message += "<strong>Đã xem</strong>.";
                        break;
                    case "Interviewing":
                        message += "<strong class='text-primary'>Hẹn phỏng vấn</strong>. Vui lòng kiểm tra email để biết thêm chi tiết.";
                        break;
                    case "Accepted":
                        message += "<strong class='text-success'>Đã trúng tuyển</strong>! Chúc mừng bạn.";
                        break;
                    case "Rejected":
                        message += "<strong class='text-danger'>Từ chối</strong>. Chúc bạn may mắn lần sau.";
                        break;
                    default:
                        message += $"<strong>{System.Net.WebUtility.HtmlEncode(newStatus)}</strong>.";
                        break;
                }

                await _notificationService.CreateNotificationAsync(
                    application.UserID, 
                    title, 
                    message, 
                    $"/Job/Detail/{application.JobID}"
                );

                // Gửi email tự động về hòm thư của ứng viên nếu trạng thái là Accepted, Rejected hoặc Interviewing
                if (application.User != null && !string.IsNullOrEmpty(application.User.Email))
                {
                    if (newStatus == "Accepted" || newStatus == "Rejected" || newStatus == "Interviewing")
                    {
                        await _emailService.SendApplicationStatusEmailAsync(
                            application.User.Email,
                            application.User.FullName,
                            application.Job.Title,
                            application.Job.Company.CompanyName,
                            newStatus
                        );
                    }
                }

                return true;
            }

            return false;
        }

        // HR gửi thư trao đổi / quyết định kết quả trực tiếp tới ứng viên
        public async Task<(bool Success, string Message)> SendEmployerContactEmailAsync(int applicationId, int employerUserId, string subject, string messageContent, string? newStatus = null)
        {
            var application = await _appRepo.GetByIdWithDetailsAsync(applicationId);
            if (application == null)
                return (false, "Không tìm thấy hồ sơ ứng tuyển.");

            // Kiểm tra quyền: Nhà tuyển dụng này phải là chủ sở hữu công việc này
            var employer = await _appRepo.GetUserByIdAsync(employerUserId);
            if (employer == null || application.Job.Company.UserID != employerUserId)
                return (false, "Bạn không có quyền liên hệ ứng viên của công việc này.");

            if (application.User == null || string.IsNullOrWhiteSpace(application.User.Email))
                return (false, "Ứng viên chưa cung cấp địa chỉ email hợp lệ.");

            // Cập nhật trạng thái hồ sơ nếu có yêu cầu (Accepted / Rejected)
            if (!string.IsNullOrEmpty(newStatus))
            {
                await _appRepo.UpdateStatusAsync(applicationId, newStatus);
            }

            // Gửi email qua EmailService
            var emailSent = await _emailService.SendDirectContactEmailAsync(
                application.User.Email,
                application.User.FullName,
                application.Job.Company.CompanyName,
                employer.FullName,
                employer.Email,
                subject,
                messageContent
            );

            // Gửi thông báo nội bộ trên website
            string notifTitle = newStatus == "Accepted" 
                ? $"🎉 Chúc mừng! Bạn đã trúng tuyển tại {System.Net.WebUtility.HtmlEncode(application.Job.Company.CompanyName)}" 
                : (newStatus == "Rejected" 
                    ? $"Kết quả ứng tuyển từ {System.Net.WebUtility.HtmlEncode(application.Job.Company.CompanyName)}" 
                    : $"Tin nhắn từ {System.Net.WebUtility.HtmlEncode(application.Job.Company.CompanyName)}");

            string notifBody = newStatus == "Accepted"
                ? $"Hồ sơ ứng tuyển vị trí <strong>{System.Net.WebUtility.HtmlEncode(application.Job.Title)}</strong> của bạn đã được <strong>Chấp nhận trúng tuyển</strong>. Nhà tuyển dụng đã gửi email thông báo chi tiết tới bạn."
                : (newStatus == "Rejected"
                    ? $"Nhà tuyển dụng đã cập nhật kết quả ứng tuyển vị trí <strong>{System.Net.WebUtility.HtmlEncode(application.Job.Title)}</strong>: <strong>Từ chối</strong>. Thư cảm ơn đã được gửi tới email của bạn."
                    : $"Nhà tuyển dụng đã gửi thư liên hệ cho vị trí <strong>{System.Net.WebUtility.HtmlEncode(application.Job.Title)}</strong>: <em>{System.Net.WebUtility.HtmlEncode(subject)}</em>. Vui lòng kiểm tra email của bạn.");

            await _notificationService.CreateNotificationAsync(
                application.UserID,
                notifTitle,
                notifBody,
                $"/Job/Detail/{application.JobID}"
            );

            return (true, "Đã cập nhật trạng thái và gửi email thông báo thành công tới ứng viên!");
        }
    }
}
