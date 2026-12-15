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
using System.Linq;

namespace JobMarket.Web.Controllers
{
    [Authorize(Roles = JobMarket.Web.Services.AdminRbac.ContentRoles)]
    public class AdminPartnerController : Controller
    {
        private readonly JobMarketDbContext _context;
        private readonly AuditService _audit;
        private readonly IWebHostEnvironment _hostEnvironment;

        public AdminPartnerController(JobMarketDbContext context, IWebHostEnvironment hostEnvironment, AuditService audit)
        {
            _context = context;
            _audit = audit;
            _hostEnvironment = hostEnvironment;
        }

        public async Task<IActionResult> Index()
        {
            var partners = await _context.Partners.OrderBy(p => p.SortOrder).ToListAsync();
            return View(partners);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Partner partner, IFormFile imageFile)
        {
            if (imageFile != null && imageFile.Length > 0)
            {
                string uploadsFolder = Path.Combine(_hostEnvironment.WebRootPath, "uploads", "partners");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                string uniqueFileName = Guid.NewGuid().ToString() + "_" + imageFile.FileName;
                string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(fileStream);
                }

                partner.LogoUrl = "/uploads/partners/" + uniqueFileName;
                partner.CreatedAt = DateTime.Now;
                
                _context.Partners.Add(partner);
                await _context.SaveChangesAsync();
                
                await _audit.LogAsync("Thêm đối tác", "Partner", "Upload ảnh");
                TempData["SuccessMessage"] = "Đã thêm đối tác mới thành công!";
            }
            else if (!string.IsNullOrEmpty(partner.LogoUrl))
            {
                partner.CreatedAt = DateTime.Now;
                _context.Partners.Add(partner);
                await _context.SaveChangesAsync();
                await _audit.LogAsync("Thêm đối tác", "Partner", "Từ link");
                TempData["SuccessMessage"] = "Đã thêm đối tác từ link thành công!";
            }
            else
            {
                TempData["ErrorMessage"] = "Vui lòng chọn logo hoặc nhập link ảnh!";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var partner = await _context.Partners.FindAsync(id);
            if (partner == null) return NotFound();

            if (partner.LogoUrl.StartsWith("/uploads/partners/"))
            {
                string filePath = Path.Combine(_hostEnvironment.WebRootPath, partner.LogoUrl.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }

            _context.Partners.Remove(partner);
            await _context.SaveChangesAsync();

            await _audit.LogAsync("Xóa đối tác", "Partner", $"PartnerID={id}");
            TempData["SuccessMessage"] = "Đã xóa đối tác thành công!";
            return RedirectToAction(nameof(Index));
        }
    }
}
