using System.Net;
using System.Text;

namespace JobMarket.BLL.Services
{
    /// <summary>Mẫu email HTML và tệp lịch .ics cho luồng ATS.</summary>
    public static class AtsEmailTemplates
    {
        private static string E(string? s) => WebUtility.HtmlEncode(s ?? "");

        public static string InterviewEmail(string candidate, string company, string jobTitle,
            DateTime when, string mode, string placeOrLink, string? note)
        {
            var online = mode == "Online";
            var placeHtml = online && (placeOrLink.StartsWith("http://") || placeOrLink.StartsWith("https://"))
                ? $"<a href='{E(placeOrLink)}' style='color:#00b14f'>{E(placeOrLink)}</a>"
                : E(placeOrLink);
            var noteHtml = string.IsNullOrWhiteSpace(note) ? "" :
                $"<div style='background:#f8fafc;border-left:4px solid #00b14f;padding:12px 16px;margin:18px 0;border-radius:4px'><strong>Ghi chú:</strong><br/>{E(note).Replace("\n", "<br/>")}</div>";
            var body = $@"<p>Chào <strong>{E(candidate)}</strong>,</p>
<p>{E(company)} rất ấn tượng với hồ sơ của bạn và trân trọng mời bạn tham gia buổi phỏng vấn vị trí <strong>{E(jobTitle)}</strong>.</p>
<table style='width:100%;border-collapse:collapse;margin:16px 0'>
<tr><td style='padding:8px 0;color:#64748b;width:120px'>🕒 Thời gian</td><td><strong>{when:HH:mm} — {when:dd/MM/yyyy}</strong></td></tr>
<tr><td style='padding:8px 0;color:#64748b'>📌 Hình thức</td><td>{(online ? "Phỏng vấn Online" : "Phỏng vấn trực tiếp")}</td></tr>
<tr><td style='padding:8px 0;color:#64748b'>{(online ? "🔗 Link họp" : "📍 Địa điểm")}</td><td>{placeHtml}</td></tr>
</table>{noteHtml}
<p style='color:#64748b;font-size:13px'>Tệp lịch (.ics) được đính kèm — mở để thêm vào Google Calendar / Outlook.</p>";
            return Layout(company, "#722ed1", "📅 MỜI PHỎNG VẤN", body);
        }

        public static string AcceptedEmail(string candidate, string company, string jobTitle) =>
            Layout(company, "#00b14f", "🎉 ĐÃ TRÚNG TUYỂN",
                $"<p>Chào <strong>{E(candidate)}</strong>,</p><p>Chúc mừng bạn đã trúng tuyển vị trí <strong>{E(jobTitle)}</strong> tại <strong>{E(company)}</strong>! Bộ phận tuyển dụng sẽ liên hệ để trao đổi chi tiết về offer và ngày nhận việc.</p>");

        public static string RejectedEmail(string candidate, string company, string jobTitle) =>
            Layout(company, "#64748b", "THƯ CẢM ƠN",
                $"<p>Chào <strong>{E(candidate)}</strong>,</p><p>Cảm ơn bạn đã quan tâm đến vị trí <strong>{E(jobTitle)}</strong> tại <strong>{E(company)}</strong>. Rất tiếc hồ sơ của bạn chưa phù hợp ở đợt này; chúng tôi sẽ lưu hồ sơ để liên hệ khi có cơ hội phù hợp hơn.</p>");

        private static string Layout(string company, string color, string badge, string bodyHtml) => $@"<!DOCTYPE html><html><head><meta charset='utf-8'></head>
<body style='margin:0;padding:24px;background:#f4f6f8;font-family:Segoe UI,Arial,sans-serif'>
<div style='max-width:600px;margin:auto;background:#fff;border-radius:12px;overflow:hidden;box-shadow:0 4px 15px rgba(0,0,0,.06)'>
<div style='background:{color};color:#fff;padding:24px;text-align:center'><h1 style='margin:0;font-size:20px'>{E(company)}</h1></div>
<div style='padding:28px;color:#333;line-height:1.65;font-size:15px'>
<div style='text-align:center;margin-bottom:18px'><span style='background:#f1f5f9;color:{color};padding:6px 16px;border-radius:20px;font-weight:700'>{badge}</span></div>
{bodyHtml}
</div>
<div style='background:#f8f9fa;padding:16px;text-align:center;font-size:12px;color:#888;border-top:1px solid #eee'>Gửi qua nền tảng tuyển dụng JobMarket</div>
</div></body></html>";

        /// <summary>Tạo nội dung .ics (VEVENT, giờ địa phương dạng floating, kéo dài durationMinutes).</summary>
        public static string BuildIcs(string uid, string summary, DateTime start, int durationMinutes,
            string? location, string? description, string organizerName)
        {
            string Esc(string? s) => (s ?? "").Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,")
                .Replace("\r\n", "\\n").Replace("\n", "\\n").Replace("\r", "");
            var end = start.AddMinutes(durationMinutes);
            var sb = new StringBuilder();
            sb.Append("BEGIN:VCALENDAR\r\nVERSION:2.0\r\nPRODID:-//JobMarket//ATS//VI\r\nCALSCALE:GREGORIAN\r\nMETHOD:PUBLISH\r\n");
            sb.Append("BEGIN:VEVENT\r\n");
            sb.Append($"UID:{Esc(uid)}\r\n");
            sb.Append($"DTSTAMP:{DateTime.UtcNow:yyyyMMdd'T'HHmmss'Z'}\r\n");
            sb.Append($"DTSTART:{start:yyyyMMdd'T'HHmmss}\r\n");
            sb.Append($"DTEND:{end:yyyyMMdd'T'HHmmss}\r\n");
            sb.Append($"SUMMARY:{Esc(summary)}\r\n");
            if (!string.IsNullOrWhiteSpace(location)) sb.Append($"LOCATION:{Esc(location)}\r\n");
            if (!string.IsNullOrWhiteSpace(description)) sb.Append($"DESCRIPTION:{Esc(description)}\r\n");
            sb.Append($"ORGANIZER;CN={Esc(organizerName).Replace(":", "")}:mailto:noreply@jobmarket.vn\r\n");
            sb.Append("BEGIN:VALARM\r\nTRIGGER:-PT30M\r\nACTION:DISPLAY\r\nDESCRIPTION:Nhắc phỏng vấn\r\nEND:VALARM\r\n");
            sb.Append("END:VEVENT\r\nEND:VCALENDAR\r\n");
            return sb.ToString();
        }
    }
}
