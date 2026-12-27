using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using JobMarket.DAL.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace JobMarket.BLL.Services
{
    // ===== DTO =====
    public class CandidateCvItem
    {
        public int ResumeId { get; set; }
        public string Title { get; set; } = "";
        public bool IsDefault { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class CandidateJobItem
    {
        public int JobId { get; set; }
        public string Title { get; set; } = "";
        public string Company { get; set; } = "";
        public string? Location { get; set; }
        public string? Salary { get; set; }
        public string? Category { get; set; }
        public string? JobType { get; set; }
    }

    public class RoadmapItem
    {
        [JsonPropertyName("skill")] public string Skill { get; set; } = "";
        [JsonPropertyName("group")] public string Group { get; set; } = "";
        [JsonPropertyName("priority")] public string Priority { get; set; } = "";
        [JsonPropertyName("estimate")] public string Estimate { get; set; } = "";
        [JsonPropertyName("plan")] public string Plan { get; set; } = "";
        [JsonPropertyName("resources")] public List<string> Resources { get; set; } = new();
    }

    public class CvTip
    {
        [JsonPropertyName("type")] public string Type { get; set; } = "";
        [JsonPropertyName("severity")] public string Severity { get; set; } = "";
        [JsonPropertyName("title")] public string Title { get; set; } = "";
        [JsonPropertyName("detail")] public string Detail { get; set; } = "";
    }

    public class CandidateMatchItem
    {
        [JsonPropertyName("id")] public int Id { get; set; }
        [JsonPropertyName("title")] public string Title { get; set; } = "";
        [JsonPropertyName("score")] public double Score { get; set; }
        [JsonPropertyName("tier")] public string Tier { get; set; } = "";
        [JsonPropertyName("matched_skills")] public List<string> MatchedSkills { get; set; } = new();
        [JsonPropertyName("missing_skills")] public List<string> MissingSkills { get; set; } = new();
        [JsonPropertyName("skill_coverage")] public double? SkillCoverage { get; set; }
        [JsonPropertyName("details")] public Dictionary<string, double>? Details { get; set; }
        [JsonPropertyName("cv_skills")] public List<string> CvSkills { get; set; } = new();
        [JsonPropertyName("jd_skills")] public List<string> JdSkills { get; set; } = new();
        [JsonPropertyName("roadmap")] public List<RoadmapItem> Roadmap { get; set; } = new();
        [JsonPropertyName("cv_tips")] public List<CvTip> CvTips { get; set; } = new();
        [JsonPropertyName("cv_exp_years")] public double CvExpYears { get; set; }
        [JsonPropertyName("jd_exp_years")] public double JdExpYears { get; set; }
        [JsonPropertyName("cv_edu_level")] public string CvEduLevel { get; set; } = "Chưa rõ";
        [JsonPropertyName("jd_edu_level")] public string JdEduLevel { get; set; } = "Chưa rõ";
    }

    internal class CandidatePyResponse
    {
        [JsonPropertyName("results")] public List<CandidateMatchItem> Results { get; set; } = new();
        [JsonPropertyName("error")] public string? Error { get; set; }
    }

    public class CandidateAnalysis
    {
        public CandidateMatchItem Match { get; set; } = new();
        public CandidateJobItem Job { get; set; } = new();
        public CandidateCvItem Cv { get; set; } = new();
    }

    public class TopJobResult
    {
        public CandidateJobItem Job { get; set; } = new();
        public double Score { get; set; }
        public string Tier { get; set; } = "";
        public List<string> MatchedSkills { get; set; } = new();
        public List<string> MissingSkills { get; set; } = new();
    }

    public class TopJobsResponse
    {
        public CandidateCvItem? Cv { get; set; }
        public List<TopJobResult> Items { get; set; } = new();
        public bool AiAvailable { get; set; } = true;
    }

    /// <summary>
    /// Dịch vụ AI cho ứng viên: chấm CV–JD, Skill Gap, gợi ý Top việc làm.
    /// Gọi ai_candidate.py (tái dùng cv_matcher) qua process, có cache.
    /// </summary>
    public class CandidateAIService
    {
        private static readonly SemaphoreSlim _gate = new(2, 2);
        private const int MaxJobsScanned = 60;

        private readonly JobMarketDbContext _db;
        private readonly IMemoryCache _cache;
        private readonly string _scriptPath;
        private readonly string _rootDir;

        public CandidateAIService(JobMarketDbContext db, IMemoryCache cache)
        {
            _db = db;
            _cache = cache;
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "ai_candidate.py")))
                dir = dir.Parent;
            _rootDir = dir?.FullName ?? Directory.GetCurrentDirectory();
            _scriptPath = Path.Combine(_rootDir, "ai_candidate.py");
        }

        // ===== Truy vấn dữ liệu =====
        public async Task<List<CandidateCvItem>> GetCvsAsync(int userId)
        {
            return await _db.Resumes.AsNoTracking()
                .Where(r => r.UserID == userId)
                .OrderByDescending(r => r.IsDefault).ThenByDescending(r => r.UpdatedAt)
                .Select(r => new CandidateCvItem
                {
                    ResumeId = r.ResumeID,
                    Title = r.ResumeTitle ?? "CV chưa đặt tên",
                    IsDefault = r.IsDefault,
                    UpdatedAt = r.UpdatedAt
                }).ToListAsync();
        }

        public async Task<List<CandidateJobItem>> GetActiveJobsAsync(string? keyword = null, int take = 100)
        {
            var q = _db.Jobs.AsNoTracking()
                .Include(j => j.Company)
                .Include(j => j.Category)
                .Where(j => j.Status == "Active" && (j.ExpirationDate == null || j.ExpirationDate >= DateTime.Now));
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var k = keyword.Trim();
                q = q.Where(j => j.Title.Contains(k) || j.Company.CompanyName.Contains(k));
            }
            var rawList = await q.OrderByDescending(j => j.CreatedAt).Take(take).ToListAsync();
            return rawList.Select(j => ToJobItem(j)).ToList();
        }

        // ===== CV Health Score (tức thì, thuần C#) =====
        public async Task<List<(CandidateCvItem Cv, CvHealthResult Health)>> GetCvHealthAsync(int userId)
        {
            var rs = await _db.Resumes.AsNoTracking().Where(r => r.UserID == userId)
                .OrderByDescending(r => r.IsDefault).ThenByDescending(r => r.UpdatedAt).ToListAsync();
            return rs.Select(r => (
                new CandidateCvItem { ResumeId = r.ResumeID, Title = r.ResumeTitle ?? "CV", IsDefault = r.IsDefault, UpdatedAt = r.UpdatedAt },
                CvHealthAnalyzer.Analyze(r.HtmlContent, r.FileUrl))).ToList();
        }

        // ===== Phân tích 1 CV – 1 JD =====
        /// <summary>Trả null nếu CV không thuộc user, hoặc job không hợp lệ, hoặc AI lỗi.</summary>
        public async Task<CandidateAnalysis?> AnalyzeAsync(int userId, int resumeId, int jobId)
        {
            var resume = await _db.Resumes.AsNoTracking()
                .FirstOrDefaultAsync(r => r.ResumeID == resumeId && r.UserID == userId);
            if (resume == null) return null;

            var job = await _db.Jobs.AsNoTracking().Include(j => j.Company)
                .FirstOrDefaultAsync(j => j.JobID == jobId && j.Status == "Active");
            if (job == null) return null;

            var cvInfo = new CandidateCvItem
            {
                ResumeId = resume.ResumeID, Title = resume.ResumeTitle ?? "CV", IsDefault = resume.IsDefault, UpdatedAt = resume.UpdatedAt
            };
            var jobInfo = ToJobItem(job);

            var key = $"cai:v3:an:{resume.ResumeID}:{resume.UpdatedAt.Ticks}:{job.JobID}";
            if (!_cache.TryGetValue(key, out CandidateMatchItem? match) || match == null)
            {
                var res = await RunPythonAsync("analyze", resume, new[] { job });
                match = res?.FirstOrDefault();
                if (match == null) return null;
                _cache.Set(key, match, TimeSpan.FromMinutes(30));
            }
            return new CandidateAnalysis { Match = match, Job = jobInfo, Cv = cvInfo };
        }

        // ===== Top việc làm phù hợp =====
        public async Task<TopJobsResponse> GetTopJobsAsync(int userId, int? resumeId, int take = 10)
        {
            var q = _db.Resumes.AsNoTracking().Where(r => r.UserID == userId);
            var resume = resumeId.HasValue
                ? await q.FirstOrDefaultAsync(r => r.ResumeID == resumeId.Value)
                : await q.OrderByDescending(r => r.IsDefault).ThenByDescending(r => r.UpdatedAt).FirstOrDefaultAsync();
            var response = new TopJobsResponse();
            if (resume == null) return response;

            // Nếu CV chưa có file PDF đính kèm và nội dung HTML chỉ là khung mẫu trắng chưa điền → không gắn điểm AI ảo lên thẻ việc làm
            if (string.IsNullOrWhiteSpace(resume.FileUrl) && CvHealthAnalyzer.IsEmptyOrPlaceholderCv(StripHtml(resume.HtmlContent)))
            {
                return response;
            }

            response.Cv = new CandidateCvItem
            {
                ResumeId = resume.ResumeID, Title = resume.ResumeTitle ?? "CV", IsDefault = resume.IsDefault, UpdatedAt = resume.UpdatedAt
            };

            var jobs = await _db.Jobs.AsNoTracking().Include(j => j.Company)
                .Where(j => j.Status == "Active" && (j.ExpirationDate == null || j.ExpirationDate >= DateTime.Now))
                .OrderByDescending(j => j.CreatedAt).Take(MaxJobsScanned).ToListAsync();
            if (jobs.Count == 0) return response;

            var sig = jobs.Max(j => j.CreatedAt).Ticks + jobs.Count;
            var key = $"cai:v3:top:{resume.ResumeID}:{resume.UpdatedAt.Ticks}:{sig}";
            if (!_cache.TryGetValue(key, out List<TopJobResult>? all) || all == null)
            {
                var res = await RunPythonAsync("rank", resume, jobs);
                if (res == null) { response.AiAvailable = false; return response; }
                var map = jobs.ToDictionary(j => j.JobID);
                all = res.Where(r => map.ContainsKey(r.Id)).Select(r => new TopJobResult
                {
                    Job = ToJobItem(map[r.Id]),
                    Score = r.Score,
                    Tier = r.Tier,
                    MatchedSkills = r.MatchedSkills,
                    MissingSkills = r.MissingSkills
                }).OrderByDescending(r => r.Score).ToList();
                _cache.Set(key, all, TimeSpan.FromMinutes(15));
            }
            response.Items = all.Take(Math.Clamp(take, 1, MaxJobsScanned)).ToList();
            return response;
        }

        // ===== Nội bộ =====
        private static CandidateJobItem ToJobItem(JobMarket.Models.Entities.Job j) => new()
        {
            JobId = j.JobID,
            Title = j.Title,
            Company = j.Company?.CompanyName ?? "",
            Location = j.Location,
            Salary = JobService.FormatSalary(j.SalaryText, j.SalaryMin, j.SalaryMax),
            Category = j.Category?.CategoryName ?? "",
            JobType = string.IsNullOrWhiteSpace(j.JobType) ? "Toàn thời gian" : j.JobType
        };

        private static string StripHtml(string? html)
        {
            if (string.IsNullOrWhiteSpace(html)) return "";
            var t = Regex.Replace(html, @"<(script|style)[^>]*>.*?</\1>", " ", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            t = Regex.Replace(t, @"<[^>]+>", " ");
            t = WebUtility.HtmlDecode(t);
            return Regex.Replace(t, @"\s+", " ").Trim();
        }

        private string? ResolvePdf(string? fileUrl)
        {
            if (string.IsNullOrWhiteSpace(fileUrl) || !fileUrl.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) return null;
            var wwwroot = Path.GetFullPath(Path.Combine(_rootDir, "JobMarket.Web", "wwwroot"));
            var full = Path.GetFullPath(Path.Combine(wwwroot, fileUrl.TrimStart('/', '\\')));
            if (!full.StartsWith(wwwroot, StringComparison.OrdinalIgnoreCase)) return null; // chống path traversal
            return File.Exists(full) ? full : null;
        }

        public static string FormatExperienceRequirementText(string? expCode)
        {
            if (string.IsNullOrWhiteSpace(expCode)) return "";
            return expCode.Trim() switch
            {
                "None" => "Không yêu cầu kinh nghiệm",
                "Junior" => "Kinh nghiệm: Dưới 1 năm",
                "1-2" => "Kinh nghiệm: 1 - 2 năm",
                "3-5" => "Kinh nghiệm: 3 - 5 năm",
                "Senior" => "Kinh nghiệm: Trên 5 năm",
                _ => $"Kinh nghiệm: {expCode.Trim()}"
            };
        }

        private async Task<List<CandidateMatchItem>?> RunPythonAsync(string mode, JobMarket.Models.Entities.Resume resume, IEnumerable<JobMarket.Models.Entities.Job> jobs)
        {
            var payload = new
            {
                mode,
                cv = new { text = StripHtml(resume.HtmlContent), pdf = ResolvePdf(resume.FileUrl) },
                jobs = jobs.Select(j => new
                {
                    id = j.JobID,
                    title = j.Title,
                    text = string.Join("\n", j.Title, StripHtml(j.Description), StripHtml(j.Requirements), FormatExperienceRequirementText(j.Experience))
                }).ToList()
            };
            var json = JsonSerializer.Serialize(payload);

            // 1) Ưu tiên dịch vụ thường trú (không phải nạp lại mô hình); 2) lỗi/không chạy → fallback process riêng
            var viaServer = await TryServerAsync(json);
            if (viaServer != null) return viaServer.Error != null ? null : viaServer.Results;
            return await RunPythonProcessAsync(json);
        }

        // ===== Dịch vụ AI thường trú (ai_server.py) =====
        private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(90) };
        private static readonly string _token = Environment.GetEnvironmentVariable("JM_AI_TOKEN") ?? Guid.NewGuid().ToString("N");
        private static readonly int _port = int.TryParse(Environment.GetEnvironmentVariable("JM_AI_PORT"), out var p) ? p : 8765;
        private static readonly bool _serverEnabled = Environment.GetEnvironmentVariable("JM_AI_SERVER") != "0";
        private static readonly object _startLock = new();
        private static Process? _serverProc;
        private static DateTime _lastStartAttempt = DateTime.MinValue;
        private static volatile bool _serverReady;

        private async Task<CandidatePyResponse?> TryServerAsync(string json)
        {
            if (!_serverEnabled) return null;
            EnsureServerStarted();
            if (!_serverReady)
            {
                try
                {
                    using var hc = new CancellationTokenSource(TimeSpan.FromSeconds(1));
                    var h = await _http.GetAsync($"http://127.0.0.1:{_port}/health", hc.Token);
                    _serverReady = h.IsSuccessStatusCode;
                }
                catch { return null; } // chưa sẵn sàng → dùng cách cũ
            }
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, $"http://127.0.0.1:{_port}/run")
                {
                    Content = new StringContent(json, new UTF8Encoding(false), "application/json")
                };
                req.Headers.Add("X-AI-Token", _token);
                using var resp = await _http.SendAsync(req);
                if (!resp.IsSuccessStatusCode) { _serverReady = false; return null; }
                return JsonSerializer.Deserialize<CandidatePyResponse>(await resp.Content.ReadAsStringAsync());
            }
            catch
            {
                _serverReady = false;
                return null;
            }
        }

        private void EnsureServerStarted()
        {
            if (_serverProc is { HasExited: false }) return;
            lock (_startLock)
            {
                if (_serverProc is { HasExited: false }) return;
                if (DateTime.UtcNow - _lastStartAttempt < TimeSpan.FromMinutes(2)) return; // tránh spawn liên tục
                _lastStartAttempt = DateTime.UtcNow;
                try
                {
                    var script = Path.Combine(_rootDir, "ai_server.py");
                    if (!File.Exists(script)) return;
                    var psi = new ProcessStartInfo
                    {
                        FileName = "python",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        WorkingDirectory = _rootDir
                    };
                    psi.ArgumentList.Add(script);
                    psi.ArgumentList.Add("--port");
                    psi.ArgumentList.Add(_port.ToString());
                    psi.Environment["JM_AI_TOKEN"] = _token;
                    psi.Environment["PYTHONIOENCODING"] = "utf-8";
                    var proc = Process.Start(psi);
                    if (proc == null) return;
                    proc.OutputDataReceived += (_, _) => { };
                    proc.ErrorDataReceived += (_, _) => { };
                    proc.BeginOutputReadLine();
                    proc.BeginErrorReadLine();
                    _serverProc = proc;
                    AppDomain.CurrentDomain.ProcessExit += (_, _) => { try { if (!proc.HasExited) proc.Kill(true); } catch { } };
                }
                catch (Exception ex)
                {
                    Console.WriteLine("[CandidateAI] cannot start ai_server: " + ex.GetType().Name);
                }
            }
        }

        private async Task<List<CandidateMatchItem>?> RunPythonProcessAsync(string json)
        {
            var tmp = Path.Combine(Path.GetTempPath(), $"jm_ai_{Guid.NewGuid():N}.json");
            await _gate.WaitAsync();
            try
            {
                await File.WriteAllTextAsync(tmp, json, new UTF8Encoding(false));

                var psi = new ProcessStartInfo
                {
                    FileName = "python",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    WorkingDirectory = _rootDir,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                psi.ArgumentList.Add(_scriptPath);
                psi.ArgumentList.Add(tmp);
                psi.Environment["PYTHONIOENCODING"] = "utf-8";

                using var proc = Process.Start(psi);
                if (proc == null) return null;
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(120));
                var outTask = proc.StandardOutput.ReadToEndAsync(cts.Token);
                var errTask = proc.StandardError.ReadToEndAsync(cts.Token);
                try { await proc.WaitForExitAsync(cts.Token); }
                catch (OperationCanceledException) { try { proc.Kill(true); } catch { } return null; }
                var stdout = await outTask;
                var stderr = await errTask;
                if (!string.IsNullOrWhiteSpace(stderr)) Console.WriteLine("[CandidateAI] stderr: " + stderr);

                var start = stdout.IndexOf('{');
                if (start < 0) return null;
                var parsed = JsonSerializer.Deserialize<CandidatePyResponse>(stdout[start..]);
                if (parsed == null || parsed.Error != null) return null;
                return parsed.Results;
            }
            catch (Exception ex)
            {
                Console.WriteLine("[CandidateAI] " + ex.GetType().Name + ": " + ex.Message);
                return null;
            }
            finally
            {
                _gate.Release();
                try { File.Delete(tmp); } catch { }
            }
        }
    }
}
