using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobMarket.DAL.Data;
using JobMarket.Web.Services;
using JobMarket.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System.Linq;

namespace JobMarket.Web.Controllers
{
    [Authorize(Roles = JobMarket.Web.Services.AdminRbac.ContentRoles)]
    public class AdminBlogController : Controller
    {
        private readonly JobMarketDbContext _context;
        private readonly AuditService _audit;

        public AdminBlogController(JobMarketDbContext context, AuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        // List all posts
        public async Task<IActionResult> Index(string? category, string? q, string? status)
        {
            var query = _context.Posts.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(category)) query = query.Where(p => p.Category == category);
            if (!string.IsNullOrWhiteSpace(q)) { q = q.Trim(); query = query.Where(p => p.Title.Contains(q)); }
            if (status == "published") query = query.Where(p => p.IsPublished);
            else if (status == "hidden") query = query.Where(p => !p.IsPublished);

            ViewBag.Categories = await _context.Posts.AsNoTracking().Select(p => p.Category).Distinct().OrderBy(c => c).ToListAsync();
            ViewBag.Category = category; ViewBag.Q = q; ViewBag.Status = status;
            var posts = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();
            return View(posts);
        }

        // Xem trước bài viết (kể cả bài đang ẩn)
        public async Task<IActionResult> Preview(int id)
        {
            var post = await _context.Posts.AsNoTracking().FirstOrDefaultAsync(p => p.PostID == id);
            if (post == null) return NotFound();
            return View(post);
        }

        // Create GET
        public IActionResult Create()
        {
            return View();
        }

        // Create POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Post post)
        {
            if (ModelState.IsValid)
            {
                post.CreatedAt = System.DateTime.Now;
                _context.Posts.Add(post);
                await _context.SaveChangesAsync();
                await _audit.LogAsync("Đăng bài viết", "Post", $"PostID={post.PostID}, Tiêu đề={post.Title}");
                TempData["SuccessMessage"] = "Đăng bài viết mới thành công!";
                return RedirectToAction(nameof(Index));
            }
            return View(post);
        }

        // Edit GET
        public async Task<IActionResult> Edit(int id)
        {
            var post = await _context.Posts.FindAsync(id);
            if (post == null) return NotFound();
            return View(post);
        }

        // Edit POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Post post)
        {
            if (id != post.PostID) return BadRequest();

            if (ModelState.IsValid)
            {
                try
                {
                    var existing = await _context.Posts.FindAsync(id);
                    if (existing == null) return NotFound();
                    // Chỉ cập nhật các trường chỉnh sửa được (giữ nguyên CreatedAt, ViewCount)
                    existing.Title = post.Title;
                    existing.Content = post.Content;
                    existing.ImageUrl = post.ImageUrl;
                    existing.Category = post.Category;
                    existing.IsPublished = post.IsPublished;
                    existing.Summary = post.Summary;
                    existing.ExternalLink = post.ExternalLink;
                    await _context.SaveChangesAsync();
                    await _audit.LogAsync("Sửa bài viết", "Post", $"PostID={id}, Tiêu đề={post.Title}");
                    TempData["SuccessMessage"] = "Cập nhật bài viết thành công!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Posts.Any(e => e.PostID == post.PostID)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(post);
        }

        // Toggle Publish
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePublish(int id)
        {
            var post = await _context.Posts.FindAsync(id);
            if (post == null) return NotFound();

            post.IsPublished = !post.IsPublished;
            await _context.SaveChangesAsync();
            await _audit.LogAsync(post.IsPublished ? "Công khai bài viết" : "Ẩn bài viết", "Post", $"PostID={id}");
            return Ok(new { success = true, isPublished = post.IsPublished });
        }

        // Delete POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var post = await _context.Posts.FindAsync(id);
            if (post == null) return NotFound();

            _context.Posts.Remove(post);
            await _context.SaveChangesAsync();
            await _audit.LogAsync("Xóa bài viết", "Post", $"PostID={id}, Tiêu đề={post.Title}");
            TempData["SuccessMessage"] = "Đã xóa bài viết thành công!";
            return RedirectToAction(nameof(Index));
        }
    }
}
