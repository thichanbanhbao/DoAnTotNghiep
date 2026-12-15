using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using JobMarket.DAL.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Controllers
{
    public class TalentItemViewModel
    {
        public int ResumeId { get; set; }
        public int UserId { get; set; }
        public string CandidateName { get; set; } = "";
        public string? AvatarUrl { get; set; }
        public string ResumeTitle { get; set; } = "";
        public string Snippet { get; set; } = "";
        public bool IsDefault { get; set; }
        public bool IsBoosted { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    [Authorize(Roles = "Employer")]
    public class TalentController : Controller
    {
        private readonly JobMarketDbContext _context;

        public TalentController(JobMarketDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? q = null)
        {
            string query = (q ?? "").Trim();
            ViewBag.Query = query;

            var now = DateTime.Now;
            var resumes = await _context.Resumes.AsNoTracking()
                .Include(r => r.User)
                .Where(r => r.User != null && r.User.Role == "Candidate" && !r.User.IsLocked && r.IsPublic)
                .OrderByDescending(r => r.BoostedUntil != null && r.BoostedUntil > now)
                .ThenByDescending(r => r.IsDefault)
                .ThenByDescending(r => r.UpdatedAt)
                .ToListAsync();

            var list = resumes.Select(r =>
            {
                string plain = Regex.Replace(r.HtmlContent ?? "", "<[^>]+>", " ");
                plain = System.Net.WebUtility.HtmlDecode(plain);
                plain = Regex.Replace(plain, @"\s+", " ").Trim();
                return new TalentItemViewModel
                {
                    ResumeId = r.ResumeID,
                    UserId = r.UserID,
                    CandidateName = r.User?.FullName ?? "Ứng viên",
                    AvatarUrl = r.User?.AvatarUrl,
                    ResumeTitle = r.ResumeTitle ?? "Hồ sơ ứng viên",
                    Snippet = plain.Length > 180 ? plain[..180] + "..." : plain,
                    IsDefault = r.IsDefault,
                    IsBoosted = r.BoostedUntil.HasValue && r.BoostedUntil.Value > now,
                    UpdatedAt = r.CreatedAt
                };
            }).Where(x => string.IsNullOrEmpty(query)
                || x.CandidateName.Contains(query, StringComparison.OrdinalIgnoreCase)
                || x.ResumeTitle.Contains(query, StringComparison.OrdinalIgnoreCase)
                || x.Snippet.Contains(query, StringComparison.OrdinalIgnoreCase))
              .ToList();

            return View(list);
        }
    }
}
