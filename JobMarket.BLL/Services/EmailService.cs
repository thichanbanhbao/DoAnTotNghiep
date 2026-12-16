using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobMarket.BLL.Services
{
    public class EmailService
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IOptions<EmailSettings> options, ILogger<EmailService> logger)
        {
            _settings = options.Value;
            _logger = logger;
        }

        /// <summary>
        /// Gửi email HTML tổng quát
        /// </summary>
        public async Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody)
            => await SendEmailAsync(toEmail, subject, htmlBody, null, null, null);

        /// <summary>
        /// Gửi email HTML có thể đính kèm 1 tệp (ví dụ lịch .ics)
        /// </summary>
        public async Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody,
            string? attachmentName, byte[]? attachmentBytes, string? attachmentContentType)
        {
            try
            {
                // Nếu chưa cấu hình mật khẩu SMTP, ghi log giả lập (giúp dev/test mượt mà không crash)
                if (string.IsNullOrWhiteSpace(_settings.Password) || _settings.SenderEmail == "noreply@jobmarket.vn")
                {
                    _logger.LogInformation("================== [SIMULATED EMAIL] ==================");
                    _logger.LogInformation("To: {ToEmail}", toEmail);
                    _logger.LogInformation("Subject: {Subject}", subject);
                    _logger.LogInformation("Attachment: {Att}", attachmentName ?? "(none)");
                    _logger.LogInformation("Body:\n{HtmlBody}", htmlBody);
                    _logger.LogInformation("=======================================================");
                    return true;
                }

                using var message = new MailMessage();
                message.From = new MailAddress(_settings.SenderEmail, _settings.SenderName);
                message.To.Add(new MailAddress(toEmail));
                message.Subject = subject;
                message.Body = htmlBody;
                message.IsBodyHtml = true;
                using var attStream = attachmentBytes != null ? new MemoryStream(attachmentBytes) : null;
                if (attStream != null && !string.IsNullOrEmpty(attachmentName))
                    message.Attachments.Add(new Attachment(attStream, attachmentName, attachmentContentType ?? "application/octet-stream"));

                using var client = new SmtpClient(_settings.SmtpServer, _settings.SmtpPort);
                client.Credentials = new NetworkCredential(_settings.SenderEmail, _settings.Password);
                client.EnableSsl = _settings.EnableSsl;

                await client.SendMailAsync(message);
                _logger.LogInformation("Đã gửi email thành công tới {ToEmail} với tiêu đề '{Subject}'", toEmail, subject);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi gửi email tới {ToEmail}: {Message}", toEmail, ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Gửi email đặt lại mật khẩu
        /// </summary>
        public async Task<bool> SendPasswordResetEmailAsync(string toEmail, string fullName, string resetLink)
        {
            string subject = "[JobMarket] Yêu cầu đặt lại mật khẩu";
            string body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <style>
        body {{ font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; background:#f4f6f8; margin:0; padding:30px; }}
        .email-container {{ max-width:580px; margin:0 auto; background:#ffffff; border-radius:10px; overflow:hidden; box-shadow:0 4px 15px rgba(0,0,0,0.05); }}
        .header {{ background:#00b14f; padding:25px; text-align:center; color:#fff; }}
        .header h1 {{ margin:0; font-size:22px; font-weight:700; }}
        .content {{ padding:30px; color:#333; line-height:1.6; font-size:15px; }}
        .btn {{ display:inline-block; padding:12px 28px; background:#00b14f; color:#ffffff !important; text-decoration:none; border-radius:6px; font-weight:600; margin:20px 0; }}
        .footer {{ background:#f8f9fa; padding:20px; text-align:center; font-size:13px; color:#888; border-top:1px solid #eee; }}
        .alert {{ background:#fff8e6; border-left:4px solid #fa8c16; padding:10px 15px; margin:15px 0; font-size:13px; color:#d46b08; }}
    </style>
</head>
<body>
    <div class='email-container'>
        <div class='header'>
            <h1>JobMarket - Khôi phục mật khẩu</h1>
        </div>
        <div class='content'>
            <p>Xin chào <strong>{fullName}</strong>,</p>
            <p>Hệ thống nhận được yêu cầu đặt lại mật khẩu cho tài khoản liên kết với email <strong>{toEmail}</strong> trên hệ thống JobMarket.</p>
            <p>Vui lòng bấm vào nút bên dưới để tiến hành thiết lập lại mật khẩu mới:</p>
            <div style='text-align:center;'>
                <a href='{resetLink}' class='btn'>Đặt Lại Mật Khẩu</a>
            </div>
            <div class='alert'>
                Liên kết này chỉ có hiệu lực trong vòng <strong>30 phút</strong>. Nếu bạn không thực hiện yêu cầu này, vui lòng bỏ qua email hoặc đổi mật khẩu để bảo vệ tài khoản.
            </div>
            <p style='word-break:break-all; font-size:12px; color:#999;'>Nếu không bấm được nút trên, bạn có thể sao chép liên kết sau dán vào trình duyệt:<br/><a href='{resetLink}'>{resetLink}</a></p>
        </div>
        <div class='footer'>
            © 2026 JobMarket System. Mọi quyền được bảo lưu.
        </div>
    </div>
</body>
</html>";
            return await SendEmailAsync(toEmail, subject, body);
        }

        /// <summary>
        /// Gửi email thông báo cập nhật trạng thái ứng tuyển (Trúng tuyển / Từ chối / Hẹn PV)
        /// </summary>
        public async Task<bool> SendApplicationStatusEmailAsync(
            string toEmail, 
            string candidateName, 
            string jobTitle, 
            string companyName, 
            string status, 
            string? customNote = null)
        {
            string subject = "";
            string headerBg = "#00b14f";
            string statusBadge = "";
            string messageBody = "";

            switch (status)
            {
                case "Accepted":
                    subject = $"[JobMarket] Chúc mừng bạn đã trúng tuyển vị trí {jobTitle} tại {companyName}";
                    headerBg = "#00b14f";
                    statusBadge = "<span style='background:#e6f9ed; color:#00b14f; padding:6px 14px; border-radius:20px; font-weight:700;'>🎉 ĐÃ TRÚNG TUYỂN</span>";
                    messageBody = $@"
                        <p>Chúng tôi xin trân trọng chúc mừng bạn đã xuất sắc vượt qua các vòng đánh giá và chính thức được tiếp nhận vào vị trí <strong>{jobTitle}</strong> tại <strong>{companyName}</strong>!</p>
                        <p>Bộ phận tuyển dụng của công ty sẽ sớm liên hệ với bạn qua điện thoại hoặc email để hướng dẫn thủ tục nhận việc và trao đổi chi tiết về đãi ngộ.</p>";
                    break;

                case "Rejected":
                    subject = $"[JobMarket] Kết quả ứng tuyển vị trí {jobTitle} tại {companyName}";
                    headerBg = "#64748b";
                    statusBadge = "<span style='background:#f1f5f9; color:#64748b; padding:6px 14px; border-radius:20px; font-weight:700;'>THƯ CẢM ƠN</span>";
                    messageBody = $@"
                        <p>Cảm ơn bạn đã dành thời gian và sự quan tâm đối với vị trí <strong>{jobTitle}</strong> tại <strong>{companyName}</strong>.</p>
                        <p>Sau khi cân nhắc kỹ lưỡng, chúng tôi rất tiếc phải thông báo rằng hiện tại hồ sơ của bạn chưa hoàn toàn phù hợp với các tiêu chí ưu tiên cho đợt tuyển dụng lần này.</p>
                        <p>Dữ liệu hồ sơ của bạn đã được lưu lại trong mạng lưới tài năng của công ty để ưu tiên liên hệ cho các cơ hội nghề nghiệp phù hợp hơn trong tương lai. Chúc bạn luôn thành công trên con đường sự nghiệp!</p>";
                    break;

                case "Interviewing":
                    subject = $"[JobMarket] Lời mời tham gia phỏng vấn vị trí {jobTitle} tại {companyName}";
                    headerBg = "#1890ff";
                    statusBadge = "<span style='background:#e6f7ff; color:#1890ff; padding:6px 14px; border-radius:20px; font-weight:700;'>📅 MỜI PHỎNG VẤN</span>";
                    messageBody = $@"
                        <p>Sau khi xem xét hồ sơ ứng tuyển của bạn cho vị trí <strong>{jobTitle}</strong>, <strong>{companyName}</strong> rất ấn tượng và muốn mời bạn tham gia buổi phỏng vấn trực tiếp/online.</p>
                        <p>Bộ phận nhân sự sẽ liên hệ trực tiếp với bạn để thống nhất lịch trình chi tiết.</p>";
                    break;

                default:
                    subject = $"[JobMarket] Cập nhật hồ sơ ứng tuyển vị trí {jobTitle}";
                    headerBg = "#00b14f";
                    statusBadge = $"<span style='background:#f0fdf4; color:#00b14f; padding:6px 14px; border-radius:20px; font-weight:700;'>{status}</span>";
                    messageBody = $"<p>Hồ sơ ứng tuyển của bạn cho vị trí <strong>{jobTitle}</strong> tại <strong>{companyName}</strong> vừa được cập nhật trạng thái mới.</p>";
                    break;
            }

            string customNoteHtml = !string.IsNullOrWhiteSpace(customNote) 
                ? $"<div style='background:#f8fafc; border-left:4px solid #00b14f; padding:12px 16px; margin:20px 0; border-radius:4px;'><strong>Lời nhắn từ Nhà tuyển dụng:</strong><br/>{customNote}</div>" 
                : "";

            string body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <style>
        body {{ font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; background:#f4f6f8; margin:0; padding:30px; }}
        .email-container {{ max-width:600px; margin:0 auto; background:#ffffff; border-radius:10px; overflow:hidden; box-shadow:0 4px 15px rgba(0,0,0,0.05); }}
        .header {{ background:{headerBg}; padding:25px; text-align:center; color:#fff; }}
        .header h1 {{ margin:0; font-size:20px; font-weight:700; }}
        .content {{ padding:30px; color:#333; line-height:1.6; font-size:15px; }}
        .footer {{ background:#f8f9fa; padding:20px; text-align:center; font-size:13px; color:#888; border-top:1px solid #eee; }}
    </style>
</head>
<body>
    <div class='email-container'>
        <div class='header'>
            <h1>{companyName}</h1>
        </div>
        <div class='content'>
            <div style='text-align:center; margin-bottom:20px;'>
                {statusBadge}
            </div>
            <p>Chào <strong>{candidateName}</strong>,</p>
            {messageBody}
            {customNoteHtml}
            <div style='margin-top:25px; padding-top:15px; border-top:1px dashed #e2e8f0; font-size:13px; color:#64748b;'>
                Thông báo được gửi tự động qua hệ thống cổng tuyển dụng <strong>JobMarket</strong> đại diện cho <strong>{companyName}</strong>.
            </div>
        </div>
        <div class='footer'>
            © 2026 JobMarket System. Kết nối ứng viên & nhà tuyển dụng hàng đầu.
        </div>
    </div>
</body>
</html>";

            return await SendEmailAsync(toEmail, subject, body);
        }

        /// <summary>
        /// HR gửi thư trao đổi / liên hệ trực tiếp tới ứng viên
        /// </summary>
        public async Task<bool> SendDirectContactEmailAsync(
            string toEmail, 
            string candidateName, 
            string companyName, 
            string employerName, 
            string employerContactEmail, 
            string subject, 
            string messageContent)
        {
            string fullSubject = $"[{companyName}] {subject}";
            string body = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <style>
        body {{ font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; background:#f4f6f8; margin:0; padding:30px; }}
        .email-container {{ max-width:600px; margin:0 auto; background:#ffffff; border-radius:10px; overflow:hidden; box-shadow:0 4px 15px rgba(0,0,0,0.05); }}
        .header {{ background:#00b14f; padding:25px; text-align:center; color:#fff; }}
        .header h1 {{ margin:0; font-size:20px; font-weight:700; }}
        .content {{ padding:30px; color:#333; line-height:1.6; font-size:15px; }}
        .footer {{ background:#f8f9fa; padding:20px; text-align:center; font-size:13px; color:#888; border-top:1px solid #eee; }}
        .msg-box {{ background:#f8fafc; border:1px solid #e2e8f0; border-radius:8px; padding:20px; margin:20px 0; white-space:pre-wrap; }}
    </style>
</head>
<body>
    <div class='email-container'>
        <div class='header'>
            <h1>{companyName}</h1>
        </div>
        <div class='content'>
            <p>Chào bạn <strong>{candidateName}</strong>,</p>
            <p>Bạn nhận được thông điệp liên hệ từ <strong>{employerName}</strong> thuộc bộ phận nhân sự của <strong>{companyName}</strong> thông qua nền tảng tuyển dụng JobMarket:</p>
            <div class='msg-box'>{messageContent}</div>
            <p>Bạn có thể phản hồi trực tiếp tới nhà tuyển dụng qua địa chỉ email: <a href='mailto:{employerContactEmail}'><strong>{employerContactEmail}</strong></a>.</p>
        </div>
        <div class='footer'>
            © 2026 JobMarket System.
        </div>
    </div>
</body>
</html>";

            return await SendEmailAsync(toEmail, fullSubject, body);
        }

        private static string BuildBrandedHtml(string headerTitle, string headerBg, string contentHtml)
        {
            return $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <style>
        body {{ font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; background:#f4f6f8; margin:0; padding:30px; }}
        .email-container {{ max-width:600px; margin:0 auto; background:#ffffff; border-radius:10px; overflow:hidden; box-shadow:0 4px 15px rgba(0,0,0,0.05); }}
        .header {{ background:{headerBg}; padding:25px; text-align:center; color:#fff; }}
        .header h1 {{ margin:0; font-size:21px; font-weight:700; }}
        .content {{ padding:30px; color:#333; line-height:1.6; font-size:15px; }}
        .info-table {{ width:100%; border-collapse:collapse; margin:18px 0; background:#f8fafc; border-radius:8px; overflow:hidden; }}
        .info-table td {{ padding:10px 14px; border-bottom:1px solid #e2e8f0; font-size:14px; }}
        .info-table tr:last-child td {{ border-bottom:none; }}
        .info-label {{ color:#64748b; width:42%; }}
        .info-val {{ color:#0f172a; font-weight:600; text-align:right; }}
        .footer {{ background:#f8f9fa; padding:20px; text-align:center; font-size:13px; color:#888; border-top:1px solid #eee; }}
    </style>
</head>
<body>
    <div class='email-container'>
        <div class='header'>
            <h1>{headerTitle}</h1>
        </div>
        <div class='content'>
            {contentHtml}
        </div>
        <div class='footer'>
            © 2026 JobMarket System. Kết nối ứng viên &amp; nhà tuyển dụng hàng đầu.
        </div>
    </div>
</body>
</html>";
        }

        /// <summary>
        /// Gửi email chào mừng khi đăng ký tài khoản thành công
        /// </summary>
        public async Task<bool> SendWelcomeEmailAsync(string toEmail, string fullName, string role)
        {
            bool isEmployer = string.Equals(role, "Employer", StringComparison.OrdinalIgnoreCase);
            string roleText = isEmployer ? "Nhà tuyển dụng" : "Ứng viên";
            string safeName = WebUtility.HtmlEncode(fullName);
            string safeEmail = WebUtility.HtmlEncode(toEmail);

            string nextSteps = isEmployer
                ? "<li>Hoàn thiện thông tin doanh nghiệp và gửi hồ sơ xác thực KYC.</li><li>Đăng tin tuyển dụng để tiếp cận hàng nghìn ứng viên tiềm năng.</li><li>Sử dụng bảng Kanban ATS &amp; AI lọc CV để quản lý hồ sơ hiệu quả.</li>"
                : "<li>Hoàn thiện hồ sơ cá nhân (Portfolio) để gây ấn tượng với nhà tuyển dụng.</li><li>Tạo CV chuyên nghiệp từ bộ mẫu chuẩn ATS của JobMarket.</li><li>Khám phá và ứng tuyển ngay vào các việc làm phù hợp.</li>";

            string content = $@"
                <p>Xin chào <strong>{safeName}</strong>,</p>
                <p>Chúc mừng bạn đã đăng ký thành công tài khoản <strong>{roleText}</strong> trên hệ thống <strong>JobMarket</strong>!</p>
                <table class='info-table'>
                    <tr><td class='info-label'>Email đăng nhập</td><td class='info-val'>{safeEmail}</td></tr>
                    <tr><td class='info-label'>Vai trò tài khoản</td><td class='info-val'>{roleText}</td></tr>
                    <tr><td class='info-label'>Thời gian đăng ký</td><td class='info-val'>{DateTime.Now:dd/MM/yyyy HH:mm}</td></tr>
                </table>
                <p><strong>Gợi ý bắt đầu nhanh:</strong></p>
                <ul style='padding-left:20px; margin:8px 0 18px;'>{nextSteps}</ul>
                <p style='font-size:13px; color:#64748b;'>Nếu bạn cần hỗ trợ, hãy phản hồi lại email này hoặc truy cập mục Thông báo trong tài khoản JobMarket.</p>";

            string subject = "[JobMarket] Chào mừng bạn đăng ký tài khoản thành công!";
            string body = BuildBrandedHtml("Chào mừng đến với JobMarket", "#00b14f", content);
            return await SendEmailAsync(toEmail, subject, body);
        }

        /// <summary>
        /// Gửi email xác nhận thanh toán &amp; kích hoạt gói JobMarket Pro thành công
        /// </summary>
        public async Task<bool> SendPremiumReceiptEmailAsync(
            string toEmail,
            string fullName,
            string planName,
            decimal amount,
            int durationDays,
            DateTime? expirationDate,
            string? transactionNo,
            string? bankCode)
        {
            string safeName = WebUtility.HtmlEncode(fullName);
            string safePlan = WebUtility.HtmlEncode(planName);
            string safeTxn = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(transactionNo) ? "N/A" : transactionNo);
            string safeBank = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(bankCode) ? "VNPay" : bankCode);
            string expText = expirationDate?.ToString("dd/MM/yyyy HH:mm") ?? $"{durationDays} ngày kể từ hôm nay";

            string content = $@"
                <div style='text-align:center; margin-bottom:18px;'>
                    <span style='background:#fef3c7; color:#b45309; padding:6px 14px; border-radius:20px; font-weight:700;'>👑 KÍCH HOẠT JOBMARKET PRO THÀNH CÔNG</span>
                </div>
                <p>Xin chào <strong>{safeName}</strong>,</p>
                <p>Hệ thống đã ghi nhận thanh toán thành công qua cổng <strong>VNPay</strong> và kích hoạt quyền lợi <strong>JobMarket Pro</strong> cho tài khoản của bạn.</p>
                <table class='info-table'>
                    <tr><td class='info-label'>Gói dịch vụ</td><td class='info-val'>{safePlan}</td></tr>
                    <tr><td class='info-label'>Số tiền thanh toán</td><td class='info-val' style='color:#00b14f;'>{amount:N0} VNĐ</td></tr>
                    <tr><td class='info-label'>Thời hạn gói</td><td class='info-val'>{durationDays} ngày</td></tr>
                    <tr><td class='info-label'>Hiệu lực đến</td><td class='info-val'>{expText}</td></tr>
                    <tr><td class='info-label'>Mã giao dịch VNPay</td><td class='info-val'>{safeTxn}</td></tr>
                    <tr><td class='info-label'>Ngân hàng / Kênh</td><td class='info-val'>{safeBank}</td></tr>
                </table>
                <p>Tất cả đặc quyền của gói <strong>{safePlan}</strong> đã được mở khóa ngay lập tức. Chúc bạn sử dụng hiệu quả trên JobMarket!</p>";

            string subject = $"[JobMarket Pro] Xác nhận kích hoạt thành công gói {planName}";
            string body = BuildBrandedHtml("JobMarket Pro - Biên lai thanh toán", "#0f766e", content);
            return await SendEmailAsync(toEmail, subject, body);
        }
    }
}
