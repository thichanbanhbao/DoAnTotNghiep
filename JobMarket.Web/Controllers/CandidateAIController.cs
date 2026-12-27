using JobMarket.BLL.Services;
using JobMarket.DAL.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Controllers
{
    [Authorize(Roles = "Candidate")]
    public class CandidateAIController : Controller
    {
        private readonly CandidateAIService _ai;
        private readonly JobMarketDbContext _context;

        public CandidateAIController(CandidateAIService ai, JobMarketDbContext context)
        {
            _ai = ai;
            _context = context;
        }

        private int GetUserId()
        {
            var c = User.FindFirst("UserID");
            return c != null && int.TryParse(c.Value, out var id) ? id : 0;
        }

        private async Task<bool> HasActiveProAsync(int userId)
        {
            if (userId <= 0) return false;
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserID == userId);
            return user?.HasActivePremium ?? false;
        }

        // GET /CandidateAI
        [HttpGet]
        public async Task<IActionResult> Index(int? jobId, int? resumeId)
        {
            var uid = GetUserId();
            var isPro = await HasActiveProAsync(uid);
            ViewBag.IsPro = isPro;
            if (isPro)
            {
                var healthList = await _ai.GetCvHealthAsync(uid);
                ViewBag.Cvs = healthList.Select(x => x.Cv).ToList();
                ViewBag.CvHealthMap = healthList.ToDictionary(x => x.Cv.ResumeId, x => x.Health);
                ViewBag.Jobs = await _ai.GetActiveJobsAsync(null, 150);
            }
            else
            {
                ViewBag.Cvs = new List<CandidateCvItem>();
                ViewBag.CvHealthMap = new Dictionary<int, CvHealthResult>();
                ViewBag.Jobs = new List<CandidateJobItem>();
            }
            ViewBag.SelectedJobId = jobId;
            ViewBag.SelectedResumeId = resumeId;
            return View();
        }

        // GET /CandidateAI/Analyze?resumeId=...&jobId=...
        // Dùng GET (và PRG cho POST) để người dùng bấm Back / F5 từ trang Sửa CV không bị lỗi "Confirm Form Resubmission"
        [HttpGet]
        public async Task<IActionResult> Analyze(int resumeId, int jobId)
        {
            var uid = GetUserId();
            if (!await HasActiveProAsync(uid))
            {
                TempData["Error"] = "Tính năng AI Chấm điểm & Phân tích CV – JD chỉ dành cho tài khoản JobMarket Pro. Vui lòng nâng cấp để sử dụng.";
                return RedirectToAction(nameof(Index), new { jobId = jobId > 0 ? (int?)jobId : null, resumeId = resumeId > 0 ? (int?)resumeId : null });
            }

            if (resumeId <= 0 || jobId <= 0)
            {
                return RedirectToAction(nameof(Index), new { jobId = jobId > 0 ? (int?)jobId : null, resumeId = resumeId > 0 ? (int?)resumeId : null });
            }

            try
            {
                var result = await _ai.AnalyzeAsync(uid, resumeId, jobId);
                if (result == null)
                {
                    TempData["Error"] = "Không thể phân tích: CV hoặc tin tuyển dụng không hợp lệ, hoặc dịch vụ AI đang bận. Vui lòng thử lại.";
                    return RedirectToAction(nameof(Index), new { jobId, resumeId });
                }
                return View("Result", result);
            }
            catch (Exception ex)
            {
                Console.WriteLine("[CandidateAI] Analyze: " + ex);
                TempData["Error"] = "Đã có lỗi xảy ra khi phân tích. Vui lòng thử lại sau.";
                return RedirectToAction(nameof(Index), new { jobId, resumeId });
            }
        }

        // POST /CandidateAI/Analyze -> Redirect sang GET theo chuẩn PRG (Post-Redirect-Get)
        [HttpPost, ActionName("Analyze"), ValidateAntiForgeryToken]
        public IActionResult AnalyzePost(int resumeId, int jobId)
        {
            return RedirectToAction(nameof(Analyze), new { resumeId, jobId });
        }

        // GET /CandidateAI/Top
        [HttpGet]
        public async Task<IActionResult> Top(int? resumeId)
        {
            var uid = GetUserId();
            var isPro = await HasActiveProAsync(uid);
            ViewBag.IsPro = isPro;
            ViewBag.Cvs = isPro ? await _ai.GetCvsAsync(uid) : new List<CandidateCvItem>();
            ViewBag.SelectedResumeId = resumeId;
            return View();
        }

        // GET /CandidateAI/HealthJson — CV Health Score của tất cả CV của user (dùng ở CV/Manage)
        [HttpGet]
        public async Task<IActionResult> HealthJson()
        {
            try
            {
                var uid = GetUserId();
                if (!await HasActiveProAsync(uid))
                {
                    return Json(new { success = false, requirePremium = true, message = "Tính năng chấm Sức khỏe CV bằng AI dành riêng cho tài khoản JobMarket Pro." });
                }

                var list = await _ai.GetCvHealthAsync(uid);
                return Json(new
                {
                    success = true,
                    items = list.Select(x => new
                    {
                        id = x.Cv.ResumeId,
                        supported = x.Health.Supported,
                        score = x.Health.Score,
                        grade = x.Health.Grade,
                        note = x.Health.Note,
                        words = x.Health.WordCount,
                        criteria = x.Health.Criteria.Select(c => new { name = c.Name, score = c.Score, max = c.Max, tip = c.Tip })
                    })
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine("[CandidateAI] HealthJson: " + ex);
                return Json(new { success = false, message = "Không thể tính điểm CV lúc này." });
            }
        }

        // GET /CandidateAI/TopJson?resumeId=&take=  (dùng cho trang Top + widget)
        [HttpGet]
        public async Task<IActionResult> TopJson(int? resumeId, int take = 10)
        {
            try
            {
                var uid = GetUserId();
                if (!await HasActiveProAsync(uid))
                {
                    return Json(new { success = false, requirePremium = true, message = "Tính năng Gợi ý & Xếp hạng việc làm bằng AI dành riêng cho tài khoản JobMarket Pro." });
                }

                var r = await _ai.GetTopJobsAsync(uid, resumeId, take);
                return Json(new
                {
                    success = true,
                    hasCv = r.Cv != null,
                    aiAvailable = r.AiAvailable,
                    cv = r.Cv == null ? null : new { id = r.Cv.ResumeId, title = r.Cv.Title },
                    items = r.Items.Select(i => new
                    {
                        jobId = i.Job.JobId,
                        title = i.Job.Title,
                        company = i.Job.Company,
                        location = i.Job.Location,
                        salary = i.Job.Salary,
                        score = i.Score,
                        tier = i.Tier,
                        matched = i.MatchedSkills.Take(5),
                        missing = i.MissingSkills.Take(4),
                        cvId = r.Cv!.ResumeId
                    })
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine("[CandidateAI] TopJson: " + ex);
                return Json(new { success = false, message = "Không thể tải gợi ý lúc này." });
            }
        }
    }
}
