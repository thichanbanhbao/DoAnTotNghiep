using System.Net;
using System.Text.RegularExpressions;

namespace JobMarket.BLL.Services
{
    public class CvHealthCriterion
    {
        public string Name { get; set; } = "";
        public int Score { get; set; }
        public int Max { get; set; }
        public string? Tip { get; set; }
    }

    public class CvHealthResult
    {
        public int Score { get; set; }
        public string Grade { get; set; } = "";      // Tốt / Khá / Cần cải thiện / Yếu
        public bool Supported { get; set; } = true;  // false: CV tải lên (PDF), chưa chấm được
        public string? Note { get; set; }
        public int WordCount { get; set; }
        public List<CvHealthCriterion> Criteria { get; set; } = new();
    }

    /// <summary>
    /// CV Health Score: chấm độ đầy đủ & thân thiện ATS của CV (thuần C#, không cần Python → tức thì).
    /// Tổng 100 điểm: mục (30) + liên hệ (10) + số liệu (20) + độ dài (15) + động từ hành động (10) + ATS (15).
    /// </summary>
    public static class CvHealthAnalyzer
    {
        private static readonly (string Name, int Pts, string[] Keys)[] Sections =
        {
            ("Mục tiêu nghề nghiệp", 5, new[] { "mục tiêu", "objective", "summary", "giới thiệu", "về tôi", "about me" }),
            ("Kinh nghiệm làm việc", 8, new[] { "kinh nghiệm", "experience", "work history", "quá trình làm việc" }),
            ("Học vấn", 6, new[] { "học vấn", "education", "đại học", "cao đẳng", "trường" }),
            ("Kỹ năng", 6, new[] { "kỹ năng", "skills", "công nghệ" }),
            ("Dự án", 3, new[] { "dự án", "project" }),
            ("Chứng chỉ / Giải thưởng", 2, new[] { "chứng chỉ", "certificate", "toeic", "ielts", "giải thưởng", "award" }),
        };

        private static readonly string[] ActionVerbs =
        {
            "phát triển", "xây dựng", "triển khai", "tối ưu", "quản lý", "thiết kế", "dẫn dắt", "tăng", "giảm", "cải thiện",
            "developed", "built", "led", "optimized", "implemented", "designed", "managed", "improved", "created"
        };

        private static readonly Regex Metric = new(
            @"\d+(?:[.,]\d+)?\s*(%|\+|k\b|tr\b|triệu|users?|người dùng|khách hàng|dự án|project|ms\b|giây|tháng|năm|người|thành viên)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Email = new(@"[\w.+-]+@[\w-]+\.[\w.-]+", RegexOptions.Compiled);
        private static readonly Regex Phone = new(@"(?<!\d)(?:\+?84|0)[\s.\-]?\d{2,3}[\s.\-]?\d{3}[\s.\-]?\d{3,4}(?!\d)", RegexOptions.Compiled);

        private static readonly Regex TemplatePlaceholders = new(
            @"vị trí ứng tuyển|dd/mm/yy(?:yy)?|0123\s*456\s*789|email@student\.tdmu\.edu\.vn|quận a,\s*thành phố hà nội|facebook\.com/cvprofile|nam\s*/\s*nữ|mục tiêu nghề nghiệp của bạn,?\s*bao gồm mục tiêu ngắn hạn và dài hạn|bắt đầu\s*-\s*kết thúc|tên trường học|ngành học\s*/\s*môn học|mô tả quá trình học tập hoặc thành tích của bạn|tên tổ chức|vị trí của bạn|mô tả hoạt động|tên công ty|vị trí công việc|mô tả kinh nghiệm làm việc của bạn|tên kỹ năng|kỹ năng mới|nhập nội dung tại đây",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex SectionHeaderOnly = new(
            @"\b(mục tiêu nghề nghiệp|kinh nghiệm làm việc|học vấn|hoạt động|kỹ năng|dự án nổi bật|chứng chỉ|giải thưởng|thông tin thêm)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string CleanTemplatePlaceholders(string? rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText)) return "";
            var cleaned = TemplatePlaceholders.Replace(rawText, " ");
            if (TemplatePlaceholders.Matches(rawText).Count >= 3)
            {
                cleaned = SectionHeaderOnly.Replace(cleaned, " ");
            }
            return Regex.Replace(cleaned, @"\s+", " ").Trim();
        }

        public static bool IsEmptyOrPlaceholderCv(string? rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText)) return true;
            var cleaned = SectionHeaderOnly.Replace(CleanTemplatePlaceholders(rawText), " ");
            var meaningfulWords = Regex.Matches(cleaned.ToLowerInvariant(), @"\w+")
                .Select(m => m.Value)
                .Count(w => w.Length > 1 && w is not ("test" or "cv" or "demo" or "mẫu" or "untitled"));
            return meaningfulWords < 6;
        }

        public static CvHealthResult Analyze(string? html, string? fileUrl = null)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                var uploaded = !string.IsNullOrWhiteSpace(fileUrl);
                return new CvHealthResult
                {
                    Supported = false,
                    Grade = "Chưa chấm",
                    Note = uploaded
                        ? "CV tải lên dạng file — hãy dùng 'Chấm điểm CV – JD' để AI đọc file, hoặc tạo CV trực tuyến để xem điểm sức khỏe."
                        : "CV chưa có nội dung."
                };
            }

            var rawStripped = StripHtml(html);
            if (IsEmptyOrPlaceholderCv(rawStripped))
            {
                return new CvHealthResult
                {
                    Score = 0,
                    WordCount = 0,
                    Grade = "Chưa điền nội dung",
                    Note = "CV hiện chỉ chứa khung mẫu giữ chỗ mặc định (Tên trường học, Tên công ty, Tên kỹ năng...). Hãy điền thông tin thực tế để chấm điểm."
                };
            }

            var text = CleanTemplatePlaceholders(rawStripped);
            var lower = text.ToLowerInvariant();
            var words = Regex.Matches(text, @"\w+").Count;
            var res = new CvHealthResult { WordCount = words };

            // 1. Các mục (30)
            int secScore = 0; var missing = new List<string>();
            foreach (var s in Sections)
            {
                if (s.Keys.Any(k => lower.Contains(k))) secScore += s.Pts; else missing.Add(s.Name);
            }
            res.Criteria.Add(new CvHealthCriterion
            {
                Name = "Đầy đủ các mục", Score = secScore, Max = 30,
                Tip = missing.Count > 0 ? "Thiếu mục: " + string.Join(", ", missing) : null
            });

            // 2. Liên hệ (10)
            int contact = (Email.IsMatch(text) ? 5 : 0) + (Phone.IsMatch(text) ? 5 : 0);
            res.Criteria.Add(new CvHealthCriterion
            {
                Name = "Thông tin liên hệ", Score = contact, Max = 10,
                Tip = contact < 10 ? "Thêm " + (!Email.IsMatch(text) ? "email" : "") +
                      (!Email.IsMatch(text) && !Phone.IsMatch(text) ? " và " : "") + (!Phone.IsMatch(text) ? "số điện thoại" : "") + " để nhà tuyển dụng liên hệ" : null
            });

            // 3. Số liệu định lượng (20): 5 số liệu trở lên = đủ điểm
            int metrics = Metric.Matches(text).Count;
            int metricScore = Math.Min(20, metrics * 4);
            res.Criteria.Add(new CvHealthCriterion
            {
                Name = "Số liệu định lượng", Score = metricScore, Max = 20,
                Tip = metrics < 5 ? $"Mới có {metrics} số liệu. Lượng hóa thành tựu (vd: 'giảm 40% thời gian tải', 'phục vụ 5.000 người dùng')" : null
            });

            // 4. Độ dài (15): lý tưởng 200–900 từ
            int lenScore; string? lenTip = null;
            if (words >= 200 && words <= 900) lenScore = 15;
            else if (words < 200) { lenScore = (int)Math.Round(15.0 * words / 200); lenTip = $"CV khá ngắn ({words} từ). Nên 200–900 từ"; }
            else { lenScore = Math.Max(5, 15 - (words - 900) / 100); lenTip = $"CV khá dài ({words} từ). Nên gói gọn 1–2 trang"; }
            res.Criteria.Add(new CvHealthCriterion { Name = "Độ dài hợp lý", Score = Math.Clamp(lenScore, 0, 15), Max = 15, Tip = lenTip });

            // 5. Động từ hành động (10): >=5 động từ khác nhau đủ điểm
            int verbs = ActionVerbs.Count(v => lower.Contains(v));
            int verbScore = Math.Min(10, verbs * 2);
            res.Criteria.Add(new CvHealthCriterion
            {
                Name = "Động từ hành động", Score = verbScore, Max = 10,
                Tip = verbs < 5 ? "Bắt đầu mô tả bằng động từ mạnh: Phát triển, Xây dựng, Tối ưu, Triển khai…" : null
            });

            // 6. ATS-friendly (15): hạn chế bảng, ảnh; có tiêu đề rõ ràng
            int tables = Regex.Matches(html, "<table", RegexOptions.IgnoreCase).Count;
            int imgs = Regex.Matches(html, "<img", RegexOptions.IgnoreCase).Count;
            int heads = Regex.Matches(html, @"<h[1-4][\s>]", RegexOptions.IgnoreCase).Count;
            int ats = 15; var atsTips = new List<string>();
            if (tables > 2) { ats -= Math.Min(6, tables); atsTips.Add("Hạn chế bảng biểu (ATS khó đọc)"); }
            if (imgs > 2) { ats -= Math.Min(4, imgs - 1); atsTips.Add("Hạn chế ảnh/biểu tượng dạng ảnh"); }
            if (heads == 0) { ats -= 5; atsTips.Add("Dùng thẻ tiêu đề rõ ràng cho từng mục"); }
            res.Criteria.Add(new CvHealthCriterion
            {
                Name = "Thân thiện ATS", Score = Math.Clamp(ats, 0, 15), Max = 15,
                Tip = atsTips.Count > 0 ? string.Join("; ", atsTips) : null
            });

            res.Score = res.Criteria.Sum(c => c.Score);
            res.Grade = res.Score >= 80 ? "Tốt" : res.Score >= 60 ? "Khá" : res.Score >= 40 ? "Cần cải thiện" : "Yếu";
            return res;
        }

        private static string StripHtml(string html)
        {
            var t = Regex.Replace(html, @"<(script|style)[^>]*>.*?</\1>", " ", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            t = Regex.Replace(t, @"<[^>]+>", " ");
            t = WebUtility.HtmlDecode(t);
            return Regex.Replace(t, @"\s+", " ").Trim();
        }
    }
}
