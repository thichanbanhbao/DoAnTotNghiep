using JobMarket.BLL.Services;
using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using JobMarket.Web.Controllers;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Services
{
    /// <summary>
    /// Helper dùng chung để bắn thông báo cho ứng viên (Theo dõi công ty, Job Alert, Đặc quyền Pro)
    /// CHỈ khi tin tuyển dụng đã được duyệt công khai (Status == "Active").
    /// </summary>
    public static class JobPublishNotifier
    {
        public static async Task NotifyCandidatesAsync(
            JobMarketDbContext context,
            NotificationService notificationService,
            EmailService? emailService,
            Job job,
            string? baseUrl = null)
        {
            if (job == null || !string.Equals(job.Status, "Active", StringComparison.OrdinalIgnoreCase))
                return;

            try
            {
                var notifiedIds = new HashSet<int>();
                var companyInfo = job.Company
                    ?? await context.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.CompanyID == job.CompanyID);
                var companyTitle = companyInfo?.CompanyName ?? "Doanh nghiệp bạn theo dõi";
                var salaryInfo = !string.IsNullOrEmpty(job.SalaryText) ? $" (Mức lương: {job.SalaryText})" : "";
                var jobLink = $"/Job/Detail/{job.JobID}";
                var fullUrl = !string.IsNullOrWhiteSpace(baseUrl) ? $"{baseUrl.TrimEnd('/')}{jobLink}" : null;

                // 1. Ứng viên đang Theo dõi công ty này
                var followers = await context.CompanyFollowers.AsNoTracking()
                    .Include(f => f.User)
                    .Where(f => f.CompanyID == job.CompanyID && !f.User.IsLocked)
                    .ToListAsync();
                foreach (var f in followers)
                {
                    if (!notifiedIds.Add(f.UserID)) continue;
                    bool followerIsPro = f.User.HasActivePremium;
                    await notificationService.CreateNotificationAsync(
                        f.UserID,
                        followerIsPro
                            ? $"👑 [Pro · Theo dõi] {companyTitle} vừa đăng việc mới!"
                            : $"🔔 {companyTitle} vừa đăng tuyển việc làm mới!",
                        $"Vị trí mới: \"{job.Title}\"{salaryInfo} vừa được mở tuyển tại doanh nghiệp bạn đang theo dõi.",
                        jobLink
                    );
                    if (followerIsPro && emailService != null && fullUrl != null && !string.IsNullOrWhiteSpace(f.User.Email))
                    {
                        _ = emailService.SendEmailAsync(
                            f.User.Email,
                            $"[JobMarket Pro] {companyTitle} vừa đăng tuyển: {job.Title}",
                            $"<p>Xin chào <strong>{System.Net.WebUtility.HtmlEncode(f.User.FullName)}</strong>,</p>" +
                            $"<p>Doanh nghiệp bạn theo dõi <strong>{System.Net.WebUtility.HtmlEncode(companyTitle)}</strong> vừa mở tuyển vị trí mới: <strong>{System.Net.WebUtility.HtmlEncode(job.Title)}</strong>{System.Net.WebUtility.HtmlEncode(salaryInfo)}.</p>" +
                            $"<p>Là hội viên <strong>JobMarket Pro</strong>, bạn nhận được thông báo Email tức thì để ứng tuyển sớm nhất: <a href=\"{fullUrl}\">Xem chi tiết công việc</a>.</p>");
                    }
                }

                // 2. Ứng viên có bộ lọc Job Alert đang bật khớp với tin mới duyệt
                job.Company ??= companyInfo!;
                if (job.Category == null && job.CategoryID.HasValue)
                {
                    job.Category = await context.Categories.AsNoTracking()
                        .FirstOrDefaultAsync(c => c.CategoryID == job.CategoryID.Value);
                }

                var activeAlerts = await context.JobAlerts.AsNoTracking()
                    .Include(a => a.User)
                    .Include(a => a.Category)
                    .Where(a => a.IsActive && a.User != null && !a.User.IsLocked)
                    .ToListAsync();
                foreach (var alert in activeAlerts)
                {
                    if (alert.User == null || notifiedIds.Contains(alert.UserID)) continue;
                    if (!JobAlertController.IsJobMatchingAlert(job, alert)) continue;

                    notifiedIds.Add(alert.UserID);
                    bool alertUserIsPro = alert.User.HasActivePremium;
                    var criteriaLabel = string.IsNullOrWhiteSpace(alert.Keyword)
                        ? (alert.Category?.CategoryName ?? alert.Location ?? "Mọi vị trí")
                        : alert.Keyword;

                    await notificationService.CreateNotificationAsync(
                        alert.UserID,
                        alertUserIsPro
                            ? $"👑 [Pro · Job Alert] Việc mới khớp bộ lọc \"{criteriaLabel}\"!"
                            : $"🔔 [Job Alert] Có việc làm mới khớp bộ lọc \"{criteriaLabel}\"!",
                        $"Tin mới từ {companyTitle}: \"{job.Title}\"{salaryInfo}.",
                        jobLink
                    );

                    if (alertUserIsPro && emailService != null && fullUrl != null && !string.IsNullOrWhiteSpace(alert.User.Email))
                    {
                        _ = emailService.SendEmailAsync(
                            alert.User.Email,
                            $"[JobMarket Pro · Job Alert] Việc mới khớp \"{criteriaLabel}\": {job.Title}",
                            $"<p>Xin chào <strong>{System.Net.WebUtility.HtmlEncode(alert.User.FullName)}</strong>,</p>" +
                            $"<p>Hệ thống <strong>Job Alert</strong> vừa tìm thấy công việc mới khớp tiêu chí <strong>{System.Net.WebUtility.HtmlEncode(criteriaLabel)}</strong> của bạn:</p>" +
                            $"<p><strong>{System.Net.WebUtility.HtmlEncode(job.Title)}</strong> tại <strong>{System.Net.WebUtility.HtmlEncode(companyTitle)}</strong>{System.Net.WebUtility.HtmlEncode(salaryInfo)}.</p>" +
                            $"<p><a href=\"{fullUrl}\">Xem chi tiết &amp; ứng tuyển ngay</a>.</p>");
                    }
                }

                // 3. Đặc quyền thông báo cho ứng viên Pro cùng nhóm ngành quan tâm
                var premiumCandidates = await context.Users.AsNoTracking()
                    .Where(u => u.Role == "Candidate" && !u.IsLocked && u.IsPremium && u.PremiumExpirationDate > DateTime.Now)
                    .ToListAsync();

                foreach (var cand in premiumCandidates)
                {
                    var candUserId = cand.UserID;
                    if (notifiedIds.Contains(candUserId)) continue;

                    bool isInterested = false;
                    if (job.CategoryID.HasValue)
                    {
                        isInterested = await context.Applications.AnyAsync(a => a.UserID == candUserId && a.Job.CategoryID == job.CategoryID)
                                    || await context.SavedJobs.AnyAsync(s => s.UserID == candUserId && s.Job.CategoryID == job.CategoryID);
                    }

                    var hasAnyHistory = await context.Applications.AnyAsync(a => a.UserID == candUserId);
                    if (isInterested || !hasAnyHistory)
                    {
                        notifiedIds.Add(candUserId);
                        await notificationService.CreateNotificationAsync(
                            candUserId,
                            "👑 [Đặc quyền Pro] Việc làm mới phù hợp dành riêng cho bạn!",
                            $"Công việc mới: \"{job.Title}\"{salaryInfo} vừa được duyệt đăng tuyển. Là thành viên Pro, bạn được ưu tiên tiếp cận sớm nhất!",
                            jobLink
                        );
                    }
                }
            }
            catch
            {
                // Không ngắt luồng chính nếu có lỗi gửi thông báo nền
            }
        }
    }
}
