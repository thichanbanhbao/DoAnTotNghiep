using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobMarket.DAL.Data;
using JobMarket.Web.Services;
using JobMarket.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System.IO;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System;

namespace JobMarket.Web.Controllers
{
    [Authorize(Roles = JobMarket.Web.Services.AdminRbac.ContentRoles)]
    public class AdminBannerController : Controller
    {
        private readonly JobMarketDbContext _context;
        private readonly AuditService _audit;
        private readonly IWebHostEnvironment _hostEnvironment;

        public AdminBannerController(JobMarketDbContext context, IWebHostEnvironment hostEnvironment, AuditService audit)
        {
            _context = context;
            _audit = audit;
            _hostEnvironment = hostEnvironment;
        }

        public async Task<IActionResult> Index()
        {
            var banners = await _context.Banners.OrderBy(b => b.SortOrder).ToListAsync();
            return View(banners);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Banner banner, IFormFile imageFile)
        {
            if (imageFile != null && imageFile.Length > 0)
            {
                string uploadsFolder = Path.Combine(_hostEnvironment.WebRootPath, "uploads", "banners");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                string uniqueFileName = Guid.NewGuid().ToString() + "_" + imageFile.FileName;
                string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(fileStream);
                }

                banner.ImageUrl = "/uploads/banners/" + uniqueFileName;
                banner.CreatedAt = DateTime.Now;
                
                _context.Banners.Add(banner);
                await _context.SaveChangesAsync();
                
                await _audit.LogAsync("Thêm banner", "Banner", "Upload ảnh");
                TempData["SuccessMessage"] = "Đã thêm banner mới thành công!";
            }
            else if (!string.IsNullOrEmpty(banner.ImageUrl))
            {
                // Support external URLs
                banner.CreatedAt = DateTime.Now;
                _context.Banners.Add(banner);
                await _context.SaveChangesAsync();
                await _audit.LogAsync("Thêm banner", "Banner", "Từ link");
                TempData["SuccessMessage"] = "Đã thêm banner từ link thành công!";
            }
            else
            {
                TempData["ErrorMessage"] = "Vui lòng chọn hình ảnh hoặc nhập link ảnh!";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var banner = await _context.Banners.FindAsync(id);
            if (banner == null) return NotFound();

            banner.IsActive = !banner.IsActive;
            await _context.SaveChangesAsync();

            await _audit.LogAsync(banner.IsActive ? "Kích hoạt banner" : "Ẩn banner", "Banner", $"BannerID={id}");
            TempData["SuccessMessage"] = $"Đã {(banner.IsActive ? "kích hoạt" : "ẩn")} banner.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var banner = await _context.Banners.FindAsync(id);
            if (banner == null) return NotFound();

            // Optional: Delete physical file if it exists in local storage
            if (banner.ImageUrl.StartsWith("/uploads/banners/"))
            {
                string filePath = Path.Combine(_hostEnvironment.WebRootPath, banner.ImageUrl.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }

            _context.Banners.Remove(banner);
            await _context.SaveChangesAsync();

            await _audit.LogAsync("Xóa banner", "Banner", $"BannerID={id}");
            TempData["SuccessMessage"] = "Đã xóa banner thành công!";
            return RedirectToAction(nameof(Index));
        }
    }
}
