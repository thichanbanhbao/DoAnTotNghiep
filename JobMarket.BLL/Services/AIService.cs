using System.Diagnostics;
using System.Text.Json;
using JobMarket.Models.ViewModels;

namespace JobMarket.BLL.Services
{
    public class AIService
    {
        private readonly string _pythonPath = "python"; // Hoặc đường dẫn tuyệt đối đến python.exe
        private readonly string _scriptPath;

        public AIService()
        {
            // Tìm file python script một cách an toàn bằng cách leo lên các thư mục cha
            var currentDir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (currentDir != null && !File.Exists(Path.Combine(currentDir.FullName, "cv_matcher.py")))
            {
                currentDir = currentDir.Parent;
            }

            _scriptPath = currentDir != null
                ? Path.Combine(currentDir.FullName, "cv_matcher.py")
                : "cv_matcher.py";
        }

        public async Task<List<MatchingResult>> MatchCVsAsync(JobPostViewModel job, List<ApplicantViewModel> cvs)
        {
            var tempPath = Path.Combine(Path.GetTempPath(), $"jm_ai_match_{Guid.NewGuid():N}.json");
            try
            {
                var data = new
                {
                    job = new
                    {
                        title = job.Title,
                        description = job.Description,
                        requirements = string.Join("\n", job.Requirements, CandidateAIService.FormatExperienceRequirementText(job.Experience))
                    },
                    cvs = cvs.Select(c => new
                    {
                        id = c.Id,
                        title = c.FullName,
                        content = !string.IsNullOrEmpty(c.ResumeHtmlContent) ? c.ResumeHtmlContent : (!string.IsNullOrEmpty(c.ResumeUrl) ? c.ResumeUrl : c.Message)
                    }).ToList()
                };

                string jsonInput = JsonSerializer.Serialize(data);
                await File.WriteAllTextAsync(tempPath, jsonInput);

                ProcessStartInfo start = new ProcessStartInfo
                {
                    FileName = _pythonPath,
                    Arguments = $"\"{_scriptPath}\" \"{tempPath}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = System.Text.Encoding.UTF8,
                    StandardErrorEncoding = System.Text.Encoding.UTF8
                };

                using (Process process = Process.Start(start)!)
                {
                    using var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(18));
                    var outTask = process.StandardOutput.ReadToEndAsync(cts.Token);
                    var errTask = process.StandardError.ReadToEndAsync(cts.Token);
                    await process.WaitForExitAsync(cts.Token);
                    string result = await outTask;
                    string stderr = await errTask;

                    if (!string.IsNullOrEmpty(stderr) && !result.Contains("results"))
                    {
                        Console.WriteLine("AI Logic Error: " + stderr);
                        return ComputeHeuristicMatch(job, cvs);
                    }

                    var matchResponse = JsonSerializer.Deserialize<MatchResponse>(result);
                    var list = matchResponse?.results ?? new List<MatchingResult>();
                    return list.Count > 0 ? list : ComputeHeuristicMatch(job, cvs);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CRITICAL] AI Match fallback: {ex.Message}");
                return ComputeHeuristicMatch(job, cvs);
            }
            finally
            {
                try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
            }
        }

        private static readonly string[] KnownSkills = new[]
        {
            "c#", ".net", "asp.net", "entity framework", "ef core", "python", "django", "flask", "fastapi",
            "java", "spring", "spring boot", "javascript", "typescript", "react", "reactjs", "vue", "vuejs", "nuxt",
            "angular", "node", "nodejs", "express", "php", "laravel", "go", "golang", "rust", "c++",
            "sql", "sql server", "mysql", "postgresql", "mongodb", "redis", "elasticsearch",
            "docker", "kubernetes", "k8s", "aws", "azure", "gcp", "linux", "git", "gitlab", "github", "ci/cd",
            "jenkins", "terraform", "ansible", "devops", "microservices", "rest api", "graphql", "signalr",
            "html", "css", "tailwind", "bootstrap", "figma", "ui/ux", "photoshop", "illustrator",
            "playwright", "selenium", "cypress", "qa", "automation", "postman", "jmeter",
            "seo", "google ads", "facebook ads", "content", "marketing", "b2b", "crm", "excel", "power bi", "tableau"
        };

        private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "kinh", "nghiệm", "thiết", "lập", "trình", "viên", "làm", "việc", "các", "cho", "trong", "với",
            "yêu", "cầu", "mô", "tả", "quyền", "lợi", "ứng", "tuyển", "công", "ty", "năm", "tháng", "từ",
            "đến", "trên", "dưới", "hoặc", "như", "được", "phát", "triển", "hệ", "thống", "dự", "án", "nhóm",
            "kỹ", "năng", "tốt", "biết", "sử", "dụng", "tham", "gia", "xây", "dựng", "quản", "lý", "hỗ", "trợ",
            "and", "the", "for", "with", "from", "that", "this", "have", "will", "your", "our", "are", "you"
        };

        private static List<MatchingResult> ComputeHeuristicMatch(JobPostViewModel job, List<ApplicantViewModel> cvs)
        {
            string jobText = System.Text.RegularExpressions.Regex.Replace(
                $"{job.Title} {job.Requirements} {job.Description}", "<[^>]+>", " ").ToLowerInvariant();
            var matchedKnown = KnownSkills.Where(s => jobText.Contains(s)).ToList();
            var fallbackTokens = System.Text.RegularExpressions.Regex.Matches(jobText, @"[\p{L}0-9\+\.#]{3,}")
                .Select(m => m.Value.TrimEnd('.'))
                .Where(t => t.Length >= 3 && !StopWords.Contains(t))
                .Distinct()
                .ToList();
            var tokens = matchedKnown.Concat(fallbackTokens).Distinct().Take(25).ToList();

            var results = new List<MatchingResult>();
            foreach (var cv in cvs)
            {
                string rawBody = System.Text.RegularExpressions.Regex.Replace(
                    $"{cv.ResumeHtmlContent} {cv.Message}", "<[^>]+>", " ");
                if (CvHealthAnalyzer.IsEmptyOrPlaceholderCv(rawBody))
                {
                    results.Add(new MatchingResult
                    {
                        id = cv.Id,
                        title = cv.FullName,
                        score = 0,
                        tier = "CV chưa điền nội dung",
                        matched_skills = new List<string>(),
                        missing_skills = tokens.Take(4).ToList(),
                        suggestions = "CV ứng viên chỉ chứa khung mẫu giữ chỗ mặc định, chưa có dữ liệu thực tế để chấm điểm."
                    });
                    continue;
                }

                string cvText = CvHealthAnalyzer.CleanTemplatePlaceholders(rawBody).ToLowerInvariant();
                var matched = tokens.Where(t => cvText.Contains(t)).Take(6).ToList();
                var missing = tokens.Where(t => !cvText.Contains(t)).Take(4).ToList();
                double ratio = tokens.Count == 0 ? 0.0 : (double)matched.Count / Math.Min(tokens.Count, 12);
                double score = matched.Count == 0 ? 0 : Math.Round(Math.Clamp(15 + ratio * 80, 5, 95));
                results.Add(new MatchingResult
                {
                    id = cv.Id,
                    title = cv.FullName,
                    score = score,
                    tier = score >= 75 ? "Phù hợp cao" : score >= 50 ? "Tiềm năng" : "Cần xem thêm",
                    matched_skills = matched,
                    missing_skills = missing
                });
            }
            return results;
        }
    }

    public class MatchResponse
    {
        public List<MatchingResult> results { get; set; } = new();
    }

    public class MatchingResult
    {
        public int id { get; set; }
        public string title { get; set; } = string.Empty;
        public double score { get; set; }
        public string tier { get; set; } = string.Empty;
        public List<string> matched_skills { get; set; } = new();
        public List<string> missing_skills { get; set; } = new();
        public string suggestions { get; set; } = string.Empty;
        public Dictionary<string, double>? details { get; set; }
    }
}
