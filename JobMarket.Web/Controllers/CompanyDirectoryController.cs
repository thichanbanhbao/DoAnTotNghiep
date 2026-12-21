using JobMarket.DAL.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Controllers
{
    public class CompanyCardVM
    {
        public int CompanyID { get; set; }
        public string CompanyName { get; set; } = "";
        public string? LogoUrl { get; set; }
        public string? Industry { get; set; }
        public string? Address { get; set; }
        public bool IsVerified { get; set; }
        public int OpenJobs { get; set; }
        public double AvgRating { get; set; }
        public int ReviewCount { get; set; }
    }

    public class ReviewItemVM
    {
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public string UserName { get; set; } = "";
        public DateTime CreatedAt { get; set; }
    }

    public class CompanyDirectoryController : Controller
    {
        private readonly JobMarketDbContext _db;
        public CompanyDirectoryController(JobMarketDbContext db) { _db = db; }

        [HttpGet]
        public async Task<IActionResult> Index(string? q, string? industry, bool verified = false, int page = 1)
        {
            if (User.IsInRole("Employer"))
            {
                return RedirectToAction("Profile", "Company");
            }
            const int pageSize = 12;
            var query = _db.Companies.AsNoTracking().Where(c => !c.User.IsLocked);
            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                if (q.Length > 100) q = q[..100];
                query = query.Where(c => c.CompanyName.Contains(q) || (c.Address != null && c.Address.Contains(q)));
            }
            if (!string.IsNullOrWhiteSpace(industry)) query = query.Where(c => c.Industry == industry);
            if (verified) query = query.Where(c => c.IsVerified);

            int total = await query.CountAsync();
            int pages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            page = Math.Clamp(page, 1, pages);

            var items = await query
                .OrderByDescending(c => c.IsVerified)
                .ThenByDescending(c => c.Jobs.Count(j => j.Status == "Active"))
                .ThenBy(c => c.CompanyName)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(c => new CompanyCardVM
                {
                    CompanyID = c.CompanyID, CompanyName = c.CompanyName, LogoUrl = c.LogoUrl,
                    Industry = c.Industry, Address = c.Address, IsVerified = c.IsVerified,
                    OpenJobs = c.Jobs.Count(j => j.Status == "Active"),
                    ReviewCount = _db.CompanyReviews.Count(r => r.CompanyID == c.CompanyID && r.Status == "Approved"),
                    AvgRating = _db.CompanyReviews.Where(r => r.CompanyID == c.CompanyID && r.Status == "Approved").Average(r => (double?)r.Rating) ?? 0
                }).ToListAsync();

            ViewBag.Industries = await _db.Companies.Where(c => c.Industry != null && c.Industry != "")
                .Select(c => c.Industry!).Distinct().OrderBy(x => x).ToListAsync();
            ViewBag.Q = q; ViewBag.Industry = industry; ViewBag.Verified = verified;
            ViewBag.Page = page; ViewBag.Pages = pages; ViewBag.Total = total;
            return View(items);
        }

        [HttpGet]
        public async Task<IActionResult> Detail(int id)
        {
            var company = await _db.Companies.AsNoTracking().Include(c => c.User)
                .FirstOrDefaultAsync(c => c.CompanyID == id && !c.User.IsLocked);
            if (company == null) return NotFound();

            ViewBag.Jobs = await _db.Jobs.AsNoTracking()
                .Where(j => j.CompanyID == id && j.Status == "Active")
                .OrderByDescending(j => j.CreatedAt).ToListAsync();

            var approved = _db.CompanyReviews.AsNoTracking().Where(r => r.CompanyID == id && r.Status == "Approved");
            ViewBag.Reviews = await (from r in approved
                                     join u in _db.Users on r.UserID equals u.UserID
                                     orderby r.CreatedAt descending
                                     select new ReviewItemVM { Rating = r.Rating, Comment = r.Comment, UserName = u.FullName, CreatedAt = r.CreatedAt })
                                    .Take(50).ToListAsync();
            ViewBag.ReviewCount = await approved.CountAsync();
            ViewBag.AvgRating = await approved.Select(r => (double?)r.Rating).AverageAsync() ?? 0.0;

            int me = JobMarket.Web.Services.ChatAccess.GetUserId(User);
            ViewBag.CanReview = User.IsInRole("Candidate") && await CompanyReviewController.CanReviewAsync(_db, me, id);
            ViewBag.MyReview = me > 0 ? await _db.CompanyReviews.AsNoTracking().FirstOrDefaultAsync(r => r.CompanyID == id && r.UserID == me) : null;
            ViewBag.FollowerCount = await _db.CompanyFollowers.AsNoTracking().CountAsync(f => f.CompanyID == id);
            ViewBag.IsFollowing = me > 0 && User.IsInRole("Candidate") && await _db.CompanyFollowers.AsNoTracking().AnyAsync(f => f.CompanyID == id && f.UserID == me);
            ViewBag.CanChat = me > 0 && User.IsInRole("Candidate") && await JobMarket.Web.Services.ChatAccess.CanChatAsync(_db, me, company.UserID);
            return View(company);
        }

        public const int FreeMaxFollowedCompanies = 3;

        [HttpPost]
        [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Candidate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleFollow(int companyId)
        {
            int me = JobMarket.Web.Services.ChatAccess.GetUserId(User);
            if (me <= 0) return Json(new { success = false, message = "Vui lòng đăng nhập tài khoản ứng viên." });

            var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserID == me);
            bool isPro = user?.HasActivePremium ?? false;

            var company = await _db.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.CompanyID == companyId && !c.User.IsLocked);
            if (company == null) return Json(new { success = false, message = "Không tìm thấy doanh nghiệp." });

            var existing = await _db.CompanyFollowers.FirstOrDefaultAsync(f => f.CompanyID == companyId && f.UserID == me);
            bool isFollowing;
            if (existing != null)
            {
                _db.CompanyFollowers.Remove(existing);
                isFollowing = false;
            }
            else
            {
                if (!isPro)
                {
                    int myFollowCount = await _db.CompanyFollowers.AsNoTracking().CountAsync(f => f.UserID == me);
                    if (myFollowCount >= FreeMaxFollowedCompanies)
                    {
                        return Json(new
                        {
                            success = false,
                            requirePremium = true,
                            message = $"Tài khoản miễn phí chỉ theo dõi được tối đa {FreeMaxFollowedCompanies} công ty. Nâng cấp JobMarket Pro để theo dõi không giới hạn và nhận Email báo việc mới tức thì!"
                        });
                    }
                }

                _db.CompanyFollowers.Add(new JobMarket.Models.Entities.CompanyFollower
                {
                    UserID = me,
                    CompanyID = companyId,
                    CreatedAt = DateTime.Now
                });
                isFollowing = true;
            }
            await _db.SaveChangesAsync();

            int count = await _db.CompanyFollowers.AsNoTracking().CountAsync(f => f.CompanyID == companyId);
            string msg = isFollowing
                ? (isPro
                    ? $"👑 Đã theo dõi {company.CompanyName} (Gói Pro: không giới hạn + nhận Email báo việc mới tức thì)!"
                    : $"Đã theo dõi {company.CompanyName} (nhận thông báo trên web; nâng cấp Pro để theo dõi không giới hạn & nhận thêm Email tức thì).")
                : $"Đã bỏ theo dõi {company.CompanyName}.";
            return Json(new { success = true, following = isFollowing, count, message = msg });
        }
    }
}
