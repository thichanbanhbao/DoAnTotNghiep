using System.Net;
using System.Text.RegularExpressions;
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

        // =========================================================================
        // HỆ THỐNG GIỚI THIỆU VIỆC LÀM CÁ NHÂN HÓA (CONTENT-BASED + BEHAVIORAL)
        // Chấm điểm tương đồng đa tiêu chí thang 100 dựa trên:
        //   1. Độ tương đồng Kỹ năng & Nội dung chuyên môn TF-IDF Cosine (0 - 45đ)
        //   2. Độ tương thích Ngành nghề - Category Affinity           (0 - 30đ)
        //   3. Độ tương thích Kinh nghiệm & Khu vực địa lý             (0 - 15đ)
        //   4. Độ mới của tin tuyển dụng - Time-Decay Freshness        (0 - 10đ)
        // =========================================================================
        private static readonly Regex _tokenRegex = new(
            @"(?:asp\.net|node\.js|react\.js|vue\.js|next\.js|nuxt\.js|c\+\+|c#|\.net|ci/cd|ui/ux|[\p{L}\p{N}]{2,})",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex _expYearsRegex = new(
            @"(\d+(?:[\.,]\d+)?)\s*(?:\+|-|\s*đến\s*\d+)?\s*(?:năm|years?|yrs?)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly HashSet<string> _stopWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "và", "của", "cho", "các", "những", "trong", "với", "được", "làm", "việc", "công", "ty",
            "nhân", "viên", "chuyên", "tuyển", "dụng", "yêu", "cầu", "mô", "tả", "kinh", "nghiệm",
            "năm", "trên", "dưới", "theo", "hoặc", "tại", "có", "là", "để", "từ", "đến", "về", "khi",
            "như", "một", "này", "đã", "sẽ", "đang", "không", "cần", "biết", "khả", "năng", "tốt",
            "cao", "mới", "ứng", "vị", "trí", "phòng", "ban", "tham", "gia", "phát", "triển", "thực",
            "hiện", "quản", "lý", "hỗ", "trợ", "đảm", "bảo", "xây", "dựng", "liên", "quan", "ưu", "tiên",
            "quyền", "lợi", "mức", "lương", "thưởng", "chế", "độ", "bảo", "hiểm", "thời", "gian", "toàn",
            "bán", "hà", "nội", "hồ", "chí", "minh", "đà", "nẵng", "cần", "thơ", "bình", "dương", "tỉnh",
            "thành", "phố", "khu", "vực", "nam", "bắc", "trung", "and", "the", "for", "with", "from",
            "this", "that", "have", "work", "year", "years", "job", "team", "company", "experience",
            "skills", "good", "strong", "working", "using", "able", "must", "plus", "full", "time"
        };

        private static readonly string[] _cvBoilerplatePhrases =
        {
            "tên trường học", "tên công ty", "tên kỹ năng", "mô tả ngắn gọn mục tiêu nghề nghiệp",
            "chức danh / vị trí ứng tuyển", "nhập mô tả công việc", "nguyenvana@email.com",
            "0123 456 789", "school / university name", "company name", "your job title",
            "chứng chỉ / giải thưởng", "tên dự án tiêu biểu", "vị trí công việc bạn muốn ứng tuyển"
        };

        private static readonly string[] _knownLocations =
        {
            "Hà Nội", "TP. Hồ Chí Minh", "Hồ Chí Minh", "Đà Nẵng", "Cần Thơ",
            "Bình Dương", "Đồng Nai", "Hải Phòng", "Bắc Ninh", "Bà Rịa - Vũng Tàu", "Khánh Hòa", "Thừa Thiên Huế"
        };

        private static string StripHtmlToCleanText(string? html)
        {
            if (string.IsNullOrWhiteSpace(html)) return string.Empty;
            var text = Regex.Replace(html, @"<(script|style)[^>]*>.*?</\1>", " ", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            text = Regex.Replace(text, @"<[^>]+>", " ");
            text = WebUtility.HtmlDecode(text);
            return Regex.Replace(text, @"\s+", " ").Trim();
        }

        private static string CleanResumeBoilerplate(string? rawHtml, out bool isPlaceholder)
        {
            var cleaned = StripHtmlToCleanText(rawHtml);
            if (string.IsNullOrWhiteSpace(cleaned))
            {
                isPlaceholder = true;
                return string.Empty;
            }

            int boilerplateHits = 0;
            foreach (var phrase in _cvBoilerplatePhrases)
            {
                if (cleaned.Contains(phrase, StringComparison.OrdinalIgnoreCase))
                {
                    boilerplateHits++;
                    cleaned = Regex.Replace(cleaned, Regex.Escape(phrase), " ", RegexOptions.IgnoreCase);
                }
            }

            var meaningfulTokens = ExtractTokens(cleaned);
            // Nếu dính nhiều cụm giữ chỗ mặc định và còn quá ít từ chuyên môn thật -> coi là CV khung trắng
            isPlaceholder = (boilerplateHits >= 2 && meaningfulTokens.Count < 12) || meaningfulTokens.Count < 5;
            return isPlaceholder ? string.Empty : cleaned;
        }

        private static List<string> ExtractTokens(string? text)
        {
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(text)) return result;

            foreach (Match m in _tokenRegex.Matches(text.ToLowerInvariant()))
            {
                var tok = m.Value.Trim();
                if (tok.Length < 2) continue;
                if (int.TryParse(tok, out _)) continue;
                if (_stopWords.Contains(tok)) continue;
                result.Add(tok);
            }
            return result;
        }

        private static void AddWeightedTokens(Dictionary<string, double> bag, string? text, double weight)
        {
            foreach (var tok in ExtractTokens(text))
            {
                bag[tok] = bag.TryGetValue(tok, out var cur) ? cur + weight : weight;
            }
        }

        private static double? ExtractYearsOfExperience(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            double maxYears = 0;
            bool found = false;
            foreach (Match m in _expYearsRegex.Matches(text))
            {
                var raw = m.Groups[1].Value.Replace(',', '.');
                if (double.TryParse(raw, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var y) && y >= 0 && y <= 25)
                {
                    found = true;
                    if (y > maxYears) maxYears = y;
                }
            }
            return found ? maxYears : null;
        }

        private static Dictionary<string, double> BuildIdfTable(IReadOnlyCollection<Job> jobs)
        {
            var df = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            int n = Math.Max(1, jobs.Count);
            foreach (var j in jobs)
            {
                var docText = $"{j.Title} {j.Category?.CategoryName} {StripHtmlToCleanText(j.Requirements)} {StripHtmlToCleanText(j.Description)}";
                var unique = new HashSet<string>(ExtractTokens(docText), StringComparer.OrdinalIgnoreCase);
                foreach (var t in unique)
                {
                    df[t] = df.TryGetValue(t, out var c) ? c + 1 : 1;
                }
            }

            var idf = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in df)
            {
                idf[kv.Key] = Math.Log((n + 1.0) / (kv.Value + 1.0)) + 1.0;
            }
            return idf;
        }

        private static (double Cosine, List<string> TopMatchedTerms) ComputeTfIdfCosine(
            Dictionary<string, double> profileBag,
            Dictionary<string, double> jobBag,
            Dictionary<string, double> idfTable)
        {
            if (profileBag.Count == 0 || jobBag.Count == 0)
                return (0.0, new List<string>());

            double dot = 0.0, normA = 0.0, normB = 0.0;
            var contributions = new List<(string Term, double Weight)>();

            foreach (var kv in profileBag)
            {
                double idf = idfTable.TryGetValue(kv.Key, out var w) ? w : 1.5;
                double va = (1.0 + Math.Log(1.0 + kv.Value)) * idf;
                normA += va * va;

                if (jobBag.TryGetValue(kv.Key, out var jFreq))
                {
                    double vb = (1.0 + Math.Log(1.0 + jFreq)) * idf;
                    double prod = va * vb;
                    dot += prod;
                    contributions.Add((kv.Key, prod));
                }
            }

            foreach (var kv in jobBag)
            {
                double idf = idfTable.TryGetValue(kv.Key, out var w) ? w : 1.5;
                double vb = (1.0 + Math.Log(1.0 + kv.Value)) * idf;
                normB += vb * vb;
            }

            if (normA <= 0 || normB <= 0) return (0.0, new List<string>());
            double cosine = dot / (Math.Sqrt(normA) * Math.Sqrt(normB));

            return (Math.Clamp(cosine, 0.0, 1.0), new List<string>());
        }

        // Bộ từ điển kỹ năng & nghiệp vụ chuẩn hóa đa ngành (dùng để hiển thị nhãn "Khớp: ..." chuẩn xác,
        // tuyệt đối không cắt lẻ từng âm tiết tiếng Việt vô nghĩa như "Sạn, Sao" hay "Tối, Máy").
        private static readonly (string Label, string[] Patterns)[] _canonicalSkills =
        {
            ("C#", new[] { "c#" }),
            (".NET", new[] { ".net", "dotnet" }),
            ("ASP.NET Core", new[] { "asp.net" }),
            ("Entity Framework", new[] { "entity framework", "ef core" }),
            ("SQL Server", new[] { "sql server", "mssql", "t-sql" }),
            ("SQL", new[] { "mysql", "postgresql", "postgres", "oracle", "truy vấn sql" }),
            ("ReactJS", new[] { "reactjs", "react.js", "react " }),
            ("TypeScript", new[] { "typescript" }),
            ("JavaScript", new[] { "javascript", "es6" }),
            ("Vue.js", new[] { "vue.js", "vuejs", "nuxt" }),
            ("Angular", new[] { "angular" }),
            ("Node.js", new[] { "node.js", "nodejs", "nestjs", "express.js" }),
            ("Python", new[] { "python", "fastapi", "django", "flask" }),
            ("Java", new[] { "java ", "spring boot", "hibernate" }),
            ("PHP / Laravel", new[] { "laravel", "php" }),
            ("Flutter / Mobile", new[] { "flutter", "react native", "kotlin", "swift" }),
            ("Docker", new[] { "docker" }),
            ("Kubernetes", new[] { "kubernetes", "k8s" }),
            ("Redis", new[] { "redis" }),
            ("Microservices", new[] { "microservices", "microservice" }),
            ("REST API", new[] { "rest api", "restful api", "web api" }),
            ("AWS / Cloud", new[] { "aws", "azure", "google cloud", "gcp" }),
            ("CI/CD", new[] { "ci/cd", "github actions", "gitlab ci", "jenkins" }),
            ("Git", new[] { " git ", "git,", "git.", "github", "gitlab" }),
            ("Power BI", new[] { "power bi", "powerbi", "tableau" }),
            ("Machine Learning", new[] { "machine learning", "deep learning", "pytorch", "tensorflow" }),
            ("UI/UX", new[] { "ui/ux", "ui-ux", "ux research", "design system" }),
            ("Figma", new[] { "figma" }),
            ("Photoshop / Thiết kế", new[] { "photoshop", "illustrator", "indesign" }),
            ("Canva", new[] { "canva", "capcut" }),
            ("SEO", new[] { " seo ", "seo,", "tối ưu seo", "onpage" }),
            ("Facebook Ads", new[] { "facebook ads", "meta ads" }),
            ("Google Ads", new[] { "google ads", "adwords", "sem " }),
            ("TikTok Ads", new[] { "tiktok ads" }),
            ("Content Marketing", new[] { "content marketing", "copywriting", "sáng tạo nội dung" }),
            ("Digital Marketing", new[] { "digital marketing", "performance marketing" }),
            ("Google Analytics", new[] { "google analytics", "ga4" }),
            ("Kế toán tổng hợp", new[] { "kế toán tổng hợp" }),
            ("Kế toán thuế", new[] { "kế toán thuế", "quyết toán thuế", "kê khai thuế" }),
            ("Báo cáo tài chính", new[] { "báo cáo tài chính", "chuẩn mực vas", "ifrs" }),
            ("Kiểm toán", new[] { "kiểm toán", "kiểm soát nội bộ" }),
            ("MISA / ERP", new[] { "misa", "fast accounting", "sap " }),
            ("Hóa đơn điện tử", new[] { "hóa đơn điện tử" }),
            ("Tín dụng ngân hàng", new[] { "tín dụng", "thẩm định tín dụng", "khách hàng doanh nghiệp" }),
            ("Kinh doanh B2B", new[] { "b2b", "account executive", "phát triển kinh doanh" }),
            ("CRM", new[] { " crm", "hubspot", "salesforce", "zendesk" }),
            ("Tuyển dụng", new[] { "tuyển dụng", "talent acquisition", "hrbp" }),
            ("C&B / Nhân sự", new[] { "c&b", "lương thưởng", "luật lao động", "bhxh" }),
            ("Xuất nhập khẩu", new[] { "xuất nhập khẩu", "chứng từ xnk", "bill of lading" }),
            ("Khai báo hải quan", new[] { "hải quan", "ecus", "vnaccs", "c/o" }),
            ("Incoterms", new[] { "incoterms" }),
            ("Chuỗi cung ứng", new[] { "supply chain", "chuỗi cung ứng", "logistics" }),
            ("AutoCAD / Kỹ thuật", new[] { "autocad", "revit", "solidworks" }),
            ("PLC / Tự động hóa", new[] { "plc", "scada", "tự động hóa" }),
            ("QA/QC", new[] { "qa/qc", "iso 9001", "7 qc tools", "kiểm soát chất lượng" }),
            ("Excel", new[] { "excel" }),
            ("Tiếng Anh", new[] { "tiếng anh", "ielts", "toeic" })
        };

        private static List<string> ExtractCanonicalSkills(string? text)
        {
            var found = new List<string>();
            if (string.IsNullOrWhiteSpace(text)) return found;
            var padded = $" {text.ToLowerInvariant()} ";
            foreach (var (label, patterns) in _canonicalSkills)
            {
                if (patterns.Any(p => padded.Contains(p, StringComparison.OrdinalIgnoreCase)))
                {
                    found.Add(label);
                }
            }
            return found;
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
                // hiển thị trọn vẹn ở danh sách chính "Việc làm phù hợp", ẩn hộp "Gợi ý dành riêng".
                if (hasActiveFilters && searchParams.Jobs.Count > 0)
                {
                    searchParams.RecommendedJobs = new List<JobItemViewModel>();
                    searchParams.RecommendationReason = null;
                    return;
                }

                var categoryAffinities = new Dictionary<int, double>();
                var profileTokenBag = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                var profileCanonicalSkills = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var preferredLocations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var userAppliedJobIds = new HashSet<int>();
                double? candidateExpYears = null;

                string? cvSourceTitle = null;
                int? primaryCvCategoryId = null;
                string? behaviorCategoryName = null;
                string reason = "Gợi ý các công việc phù hợp với hồ sơ và mối quan tâm của bạn";

                // 1. Xây dựng Hồ sơ người dùng (Ưu tiên CV mặc định/thực tế; chỉ lấy hành vi gần nhất khi chưa có CV để tránh nhiễu)
                if (currentUserId.HasValue && currentUserId.Value > 0)
                {
                    var user = await _appRepo.GetUserByIdAsync(currentUserId.Value);
                    if (!string.IsNullOrWhiteSpace(user?.Bio))
                    {
                        AddWeightedTokens(profileTokenBag, user.Bio, 1.5);
                        foreach (var sk in ExtractCanonicalSkills(user.Bio)) profileCanonicalSkills.Add(sk);
                        candidateExpYears ??= ExtractYearsOfExperience(user.Bio);
                        foreach (var loc in _knownLocations)
                        {
                            if (user.Bio.Contains(loc, StringComparison.OrdinalIgnoreCase))
                                preferredLocations.Add(loc);
                        }
                    }

                    // 1a. Tín hiệu chính từ CV mặc định của ứng viên (tự động bỏ qua CV khung mẫu trắng chưa điền)
                    var resumes = await _appRepo.GetResumesByUserIdAsync(currentUserId.Value);
                    foreach (var r in resumes)
                    {
                        var cleanedCv = CleanResumeBoilerplate(r.HtmlContent, out bool isPlaceholder);
                        if (!isPlaceholder && !string.IsNullOrWhiteSpace(cleanedCv))
                        {
                            cvSourceTitle = string.IsNullOrWhiteSpace(r.ResumeTitle) ? "CV cá nhân" : r.ResumeTitle.Trim();
                            var combinedCv = $"{r.ResumeTitle} {cleanedCv}";
                            AddWeightedTokens(profileTokenBag, r.ResumeTitle, 3.8);
                            AddWeightedTokens(profileTokenBag, cleanedCv, 2.4);
                            foreach (var sk in ExtractCanonicalSkills(combinedCv)) profileCanonicalSkills.Add(sk);
                            candidateExpYears ??= ExtractYearsOfExperience(cleanedCv);

                            foreach (var loc in _knownLocations)
                            {
                                if (cleanedCv.Contains(loc, StringComparison.OrdinalIgnoreCase))
                                    preferredLocations.Add(loc);
                            }

                            var cvGuessCat = GuessCategoryFromText(combinedCv, searchParams.Categories);
                            if (cvGuessCat != null)
                            {
                                primaryCvCategoryId = cvGuessCat.CategoryID;
                                categoryAffinities[cvGuessCat.CategoryID] = 1.0;
                            }
                            break; // Sử dụng CV chính hợp lệ đầu tiên (ưu tiên IsDefault, sau đó mới nhất)
                        }
                    }

                    // 1b. Tín hiệu từ lịch sử Ứng tuyển: luôn loại trừ mọi việc đã nộp;
                    // nếu đã có CV chuyên ngành rõ ràng thì KHÔNG trộn hàng loạt đơn rải CV trái ngành cũ vào hồ sơ gợi ý.
                    var userApplications = await _appRepo.GetByUserIdAsync(currentUserId.Value);
                    foreach (var app in userApplications)
                    {
                        userAppliedJobIds.Add(app.JobID);
                    }
                    if (!primaryCvCategoryId.HasValue)
                    {
                        foreach (var app in userApplications.Take(2))
                        {
                            if (app.Job != null)
                            {
                                if (app.Job.CategoryID.HasValue)
                                {
                                    int cid = app.Job.CategoryID.Value;
                                    categoryAffinities[cid] = Math.Max(categoryAffinities.GetValueOrDefault(cid), 0.9);
                                    behaviorCategoryName ??= app.Job.Category?.CategoryName;
                                }
                                if (!string.IsNullOrWhiteSpace(app.Job.Location))
                                    preferredLocations.Add(app.Job.Location);

                                var appText = $"{app.Job.Title} {StripHtmlToCleanText(app.Job.Requirements)}";
                                AddWeightedTokens(profileTokenBag, app.Job.Title, 2.4);
                                foreach (var sk in ExtractCanonicalSkills(appText)) profileCanonicalSkills.Add(sk);
                            }
                        }
                    }

                    // 1c. Tín hiệu từ Việc làm đã lưu (chỉ bổ sung khi chưa có CV chuyên ngành cố định)
                    if (!primaryCvCategoryId.HasValue)
                    {
                        var savedJobIds = await _savedJobRepo.GetSavedJobIdsAsync(currentUserId.Value);
                        foreach (var sId in savedJobIds.Take(2))
                        {
                            var savedJob = await _jobRepo.GetByIdAsync(sId);
                            if (savedJob != null)
                            {
                                if (savedJob.CategoryID.HasValue)
                                {
                                    int cid = savedJob.CategoryID.Value;
                                    categoryAffinities[cid] = Math.Max(categoryAffinities.GetValueOrDefault(cid), 0.85);
                                    behaviorCategoryName ??= savedJob.Category?.CategoryName;
                                }
                                if (!string.IsNullOrWhiteSpace(savedJob.Location))
                                    preferredLocations.Add(savedJob.Location);

                                var savedText = $"{savedJob.Title} {StripHtmlToCleanText(savedJob.Requirements)}";
                                AddWeightedTokens(profileTokenBag, savedJob.Title, 1.8);
                                foreach (var sk in ExtractCanonicalSkills(savedText)) profileCanonicalSkills.Add(sk);
                            }
                        }
                    }

                    if (cvSourceTitle != null)
                    {
                        reason = $"Phù hợp với hồ sơ \"{cvSourceTitle}\" của bạn";
                    }
                    else if (behaviorCategoryName != null)
                    {
                        reason = $"Dựa trên lĩnh vực công việc bạn đang quan tâm: {behaviorCategoryName}";
                    }
                }

                // 2. Xử lý tín hiệu từ khóa (khi lọc quá chặt ra 0 kết quả hoặc lịch sử tìm kiếm của phiên/user)
                string? rawSearchSignal = null;
                if (!string.IsNullOrWhiteSpace(searchParams.Keyword))
                {
                    rawSearchSignal = searchParams.Keyword.Trim();
                    categoryAffinities.Clear();
                    profileTokenBag.Clear();
                    profileCanonicalSkills.Clear();
                    primaryCvCategoryId = null;
                    AddWeightedTokens(profileTokenBag, rawSearchSignal, 4.0);
                    foreach (var sk in ExtractCanonicalSkills(rawSearchSignal)) profileCanonicalSkills.Add(sk);
                    var kwCat = GuessCategoryFromText(rawSearchSignal, searchParams.Categories);
                    if (kwCat != null) categoryAffinities[kwCat.CategoryID] = 1.0;
                    reason = $"Chưa có tin khớp đồng thời mọi bộ lọc phụ — gợi ý các việc làm liên quan đến \"{rawSearchSignal}\"";
                }
                else if (!string.IsNullOrWhiteSpace(lastSearchHistory) && !primaryCvCategoryId.HasValue)
                {
                    rawSearchSignal = lastSearchHistory.Trim();
                    AddWeightedTokens(profileTokenBag, rawSearchSignal, profileTokenBag.Count == 0 ? 4.0 : 2.0);
                    foreach (var sk in ExtractCanonicalSkills(rawSearchSignal)) profileCanonicalSkills.Add(sk);
                    var histCat = GuessCategoryFromText(rawSearchSignal, searchParams.Categories);
                    if (histCat != null)
                    {
                        categoryAffinities[histCat.CategoryID] = Math.Max(
                            categoryAffinities.GetValueOrDefault(histCat.CategoryID),
                            categoryAffinities.Count == 0 ? 1.0 : 0.75);
                    }
                    if (cvSourceTitle == null && behaviorCategoryName == null)
                    {
                        reason = $"Gợi ý các việc làm liên quan đến từ khóa bạn vừa tìm: \"{rawSearchSignal}\"";
                    }
                }

                // Khi lọc 1 ngành cụ thể kèm nhiều bộ lọc phụ dẫn đến 0 kết quả -> ưu tiên gợi ý các tin trong ngành đó
                if (searchParams.CategoryId.HasValue && searchParams.CategoryId.Value > 0)
                {
                    categoryAffinities.Clear();
                    primaryCvCategoryId = null;
                    categoryAffinities[searchParams.CategoryId.Value] = 1.0;
                    var catObj = searchParams.Categories.FirstOrDefault(c => c.CategoryID == searchParams.CategoryId.Value);
                    if (catObj != null)
                    {
                        AddWeightedTokens(profileTokenBag, catObj.CategoryName, 2.5);
                        reason = $"Chưa có tin khớp đồng thời mọi bộ lọc phụ — gợi ý các việc làm khác thuộc ngành {catObj.CategoryName}";
                    }
                }

                // Nếu hoàn toàn chưa có bất kỳ tín hiệu cá nhân hóa nào (khách mới tinh lần đầu vào sàn) -> ẩn sạch
                if (categoryAffinities.Count == 0 && profileTokenBag.Count == 0 && string.IsNullOrWhiteSpace(rawSearchSignal))
                {
                    searchParams.RecommendedJobs = new List<JobItemViewModel>();
                    searchParams.RecommendationReason = null;
                    return;
                }

                // 3. Chấm điểm tương đồng đa tiêu chí trên toàn bộ tin đang mở (trừ tin đã nộp đơn)
                var allActiveJobs = await _jobRepo.GetActiveJobsAsync();
                var candidateJobs = allActiveJobs.Where(j => !userAppliedJobIds.Contains(j.JobID)).ToList();
                var idfTable = BuildIdfTable(allActiveJobs);

                var scoredList = new List<(Job Job, double TotalScore, string Badge)>();
                foreach (var j in candidateJobs)
                {
                    var reqClean = StripHtmlToCleanText(j.Requirements);
                    var descClean = StripHtmlToCleanText(j.Description);
                    var jobFullText = $"{j.Title} {j.Category?.CategoryName} {reqClean} {descClean}";

                    var jobBag = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                    AddWeightedTokens(jobBag, j.Title, 3.2);
                    AddWeightedTokens(jobBag, j.Category?.CategoryName, 1.8);
                    AddWeightedTokens(jobBag, reqClean, 2.0);
                    AddWeightedTokens(jobBag, descClean, 1.0);

                    var (cosine, _) = ComputeTfIdfCosine(profileTokenBag, jobBag, idfTable);
                    double contentScore = cosine * 45.0;

                    var jobSkills = ExtractCanonicalSkills(jobFullText);
                    var matchedSkills = jobSkills.Where(s => profileCanonicalSkills.Contains(s)).Take(2).ToList();
                    if (matchedSkills.Count > 0)
                    {
                        contentScore = Math.Min(45.0, contentScore + matchedSkills.Count * 7.0);
                    }

                    bool exactPhraseHit = false;
                    if (!string.IsNullOrWhiteSpace(rawSearchSignal))
                    {
                        exactPhraseHit =
                            j.Title.Contains(rawSearchSignal, StringComparison.OrdinalIgnoreCase) ||
                            (j.Category?.CategoryName?.Contains(rawSearchSignal, StringComparison.OrdinalIgnoreCase) == true) ||
                            reqClean.Contains(rawSearchSignal, StringComparison.OrdinalIgnoreCase);
                        if (exactPhraseHit)
                            contentScore = Math.Min(45.0, Math.Max(contentScore, 24.0) + 8.0);
                    }

                    double catWeight = (j.CategoryID.HasValue && categoryAffinities.TryGetValue(j.CategoryID.Value, out var cw)) ? cw : 0.0;
                    double categoryScore = catWeight * 30.0;

                    // Chặn tuyệt đối việc trái ngành lọt vào do trùng chữ thông thường:
                    // Nếu đã xác định ngành của CV, tin gợi ý phải cùng ngành HOẶC khớp ít nhất 1 kỹ năng chuyên môn chuẩn hóa
                    if (primaryCvCategoryId.HasValue && j.CategoryID != primaryCvCategoryId.Value && matchedSkills.Count == 0)
                        continue;

                    if (categoryScore < 18.0 && matchedSkills.Count == 0 && !exactPhraseHit)
                        continue;

                    double locScore = 0.0;
                    if (!string.IsNullOrWhiteSpace(j.Location))
                    {
                        if (j.Location.Contains("Remote", StringComparison.OrdinalIgnoreCase) ||
                            j.Location.Contains("Toàn quốc", StringComparison.OrdinalIgnoreCase))
                        {
                            locScore = 6.0;
                        }
                        else if (preferredLocations.Any(pl =>
                            j.Location.Contains(pl, StringComparison.OrdinalIgnoreCase) ||
                            pl.Contains(j.Location, StringComparison.OrdinalIgnoreCase)))
                        {
                            locScore = 9.0;
                        }
                    }

                    double expScore = 4.0;
                    var jobReqYears = ExtractYearsOfExperience($"{j.Title} {reqClean}");
                    if (candidateExpYears.HasValue && jobReqYears.HasValue)
                    {
                        double gap = jobReqYears.Value - candidateExpYears.Value;
                        expScore = gap <= 0.5 ? 6.0 : (gap <= 1.5 ? 4.0 : (gap <= 3.0 ? 2.0 : 0.5));
                    }

                    double ageDays = Math.Max(0.0, (DateTime.Now - j.CreatedAt).TotalDays);
                    double freshnessScore = 10.0 * Math.Exp(-ageDays / 30.0);

                    double totalScore = contentScore + categoryScore + locScore + expScore + freshnessScore;

                    // Nhãn hiển thị tự nhiên: CHỈ hiện tên kỹ năng chuẩn hóa thật sự, tuyệt đối không hiện âm tiết rời
                    string badge = matchedSkills.Count > 0
                        ? $"Khớp: {string.Join(", ", matchedSkills)}"
                        : (categoryScore >= 22.0
                            ? (!string.IsNullOrWhiteSpace(j.Category?.CategoryName) ? j.Category.CategoryName.Split('/')[0].Trim() : "Cùng chuyên môn")
                            : (locScore >= 9.0 ? "Đúng khu vực" : "Phù hợp hồ sơ"));

                    scoredList.Add((j, totalScore, badge));
                }

                var sortedRecs = scoredList
                    .OrderByDescending(x => x.TotalScore)
                    .ThenByDescending(x => x.Job.CreatedAt)
                    .Take(4)
                    .Select(x =>
                    {
                        var item = MapToJobItem(x.Job);
                        item.RecommendationBadge = x.Badge;
                        return item;
                    })
                    .ToList();

                searchParams.RecommendedJobs = sortedRecs;
                searchParams.RecommendationReason = sortedRecs.Count > 0 ? reason : null;
            }
            catch
            {
                // Fallback im lặng nếu có ngoại lệ để không ngắt luồng tìm kiếm
            }
        }

        private static Category? GuessCategoryFromText(string? text, IEnumerable<Category>? categories)
        {
            if (string.IsNullOrWhiteSpace(text) || categories == null) return null;
            var t = text.ToLowerInvariant();
            foreach (var c in categories)
            {
                if (string.IsNullOrWhiteSpace(c.CategoryName)) continue;
                var parts = c.CategoryName.Split(new[] { '/', '-', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (parts.Any(p => p.Length >= 2 && t.Contains(p.ToLowerInvariant())))
                    return c;
            }
            return null;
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
                Experience = (job.Experience ?? "").Trim() switch
                {
                    "" or "None" => "Không yêu cầu kinh nghiệm",
                    "Junior" => "Dưới 1 năm",
                    "1-2" => "1 - 2 năm",
                    "3-5" => "3 - 5 năm",
                    "Senior" => "Trên 5 năm",
                    _ => job.Experience!.Trim()
                }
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

            // Giới thiệu "Việc làm tương tự" theo thuật toán Item-to-Item Content-Based Similarity:
            // Kết hợp TF-IDF Cosine (Tiêu đề + Yêu cầu + Mô tả: 60đ) + Cùng ngành (20đ) + Khu vực (10đ) + Cấp bậc lương/kinh nghiệm gần nhau (10đ)
            var relatedPool = await _jobRepo.GetRelatedJobsAsync(job.CategoryID, job.JobID, 25);
            if (relatedPool.Count < 4)
            {
                var extraPool = await _jobRepo.GetRelatedJobsAsync(null, job.JobID, 25);
                var existingIds = relatedPool.Select(r => r.JobID).ToHashSet();
                relatedPool.AddRange(extraPool.Where(e => !existingIds.Contains(e.JobID)));
            }

            var corpusForIdf = new List<Job>(relatedPool) { job };
            var detailIdf = BuildIdfTable(corpusForIdf);
            var targetBag = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            AddWeightedTokens(targetBag, job.Title, 3.2);
            AddWeightedTokens(targetBag, job.Category?.CategoryName, 1.5);
            AddWeightedTokens(targetBag, StripHtmlToCleanText(job.Requirements), 2.0);
            AddWeightedTokens(targetBag, StripHtmlToCleanText(job.Description), 1.0);
            decimal targetMaxSal = _jobRepo.GetJobMaxSalary(job);

            var targetSkills = new HashSet<string>(
                ExtractCanonicalSkills($"{job.Title} {StripHtmlToCleanText(job.Requirements)} {StripHtmlToCleanText(job.Description)}"),
                StringComparer.OrdinalIgnoreCase);

            var recommendedItems = relatedPool
                .Select(rj =>
                {
                    var rjReq = StripHtmlToCleanText(rj.Requirements);
                    var rjDesc = StripHtmlToCleanText(rj.Description);
                    var candBag = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
                    AddWeightedTokens(candBag, rj.Title, 3.2);
                    AddWeightedTokens(candBag, rj.Category?.CategoryName, 1.5);
                    AddWeightedTokens(candBag, rjReq, 2.0);
                    AddWeightedTokens(candBag, rjDesc, 1.0);

                    var (cos, _) = ComputeTfIdfCosine(targetBag, candBag, detailIdf);
                    var sharedSkills = ExtractCanonicalSkills($"{rj.Title} {rjReq} {rjDesc}")
                        .Where(s => targetSkills.Contains(s))
                        .Take(2)
                        .ToList();

                    double simScore = cos * 60.0 + sharedSkills.Count * 6.0;
                    if (job.CategoryID.HasValue && rj.CategoryID == job.CategoryID) simScore += 20.0;
                    if (!string.IsNullOrWhiteSpace(job.Location) && !string.IsNullOrWhiteSpace(rj.Location) &&
                        string.Equals(job.Location.Trim(), rj.Location.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        simScore += 10.0;
                    }
                    decimal candSal = _jobRepo.GetJobMaxSalary(rj);
                    if (targetMaxSal > 0 && candSal > 0)
                    {
                        double salDiffRatio = (double)Math.Abs(targetMaxSal - candSal) / (double)Math.Max(targetMaxSal, candSal);
                        simScore += Math.Max(0.0, (1.0 - salDiffRatio) * 10.0);
                    }

                    var vm = MapToJobItem(rj);
                    vm.RecommendationBadge = sharedSkills.Count > 0
                        ? $"Khớp: {string.Join(", ", sharedSkills)}"
                        : "Cùng nhóm ngành";
                    return (Vm: vm, Score: simScore, rj.CreatedAt);
                })
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => x.CreatedAt)
                .Take(4)
                .Select(x => x.Vm)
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
