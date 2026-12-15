using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobMarket.BLL.Services;
using JobMarket.Models.Entities;
using JobMarket.Models.ViewModels;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System.IO;
using System;
using JobMarket.DAL.Data;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Controllers
{
    [Authorize(Roles = "Employer")]
    public class CompanyController : Controller
    {
        private readonly JobMarketDbContext _context;
        private readonly IWebHostEnvironment _hostEnvironment;

        public CompanyController(JobMarketDbContext context, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst("UserID")?.Value;
            return int.TryParse(userIdClaim, out int id) ? id : 0;
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var userId = GetCurrentUserId();
            var company = await _context.Companies.FirstOrDefaultAsync(c => c.UserID == userId);

            if (company == null)
            {
                return RedirectToAction(nameof(Setup));
            }

            var model = new CompanyProfileViewModel
            {
                CompanyName = company.CompanyName,
                Industry = company.Industry,
                Address = company.Address,
                Website = company.Website,
                Description = company.Description,
                CurrentLogoUrl = company.LogoUrl,
                CurrentLicenseUrl = company.BusinessLicenseUrl,
                IsVerified = company.IsVerified
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(CompanyProfileViewModel model)
        {
            if (ValidateCompanyUploads(model) && ModelState.IsValid)
            {
                var userId = GetCurrentUserId();
                var company = await _context.Companies.FirstOrDefaultAsync(c => c.UserID == userId);

                if (company == null) return NotFound();

                company.CompanyName = model.CompanyName;
                company.Industry = model.Industry;
                company.Address = model.Address;
                company.Website = model.Website;
                company.Description = model.Description;

                if (model.LogoFile != null && model.LogoFile.Length > 0)
                {
                    string uploadsFolder = Path.Combine(_hostEnvironment.WebRootPath, "uploads", "companies");
                    if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                    string uniqueFileName = JobMarket.Web.Services.UploadSecurity.SafeStoredName(model.LogoFile);
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.LogoFile.CopyToAsync(fileStream);
                    }

                    company.LogoUrl = "/uploads/companies/" + uniqueFileName;
                }
                else if (!string.IsNullOrWhiteSpace(model.CurrentLogoUrl))
                {
                    company.LogoUrl = model.CurrentLogoUrl.Trim();
                }

                if (model.BusinessLicenseFile != null && model.BusinessLicenseFile.Length > 0)
                {
                    string uploadsFolder = Path.Combine(_hostEnvironment.WebRootPath, "uploads", "certificates");
                    if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                    string uniqueFileName = JobMarket.Web.Services.UploadSecurity.SafeStoredName(model.BusinessLicenseFile);
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.BusinessLicenseFile.CopyToAsync(fileStream);
                    }

                    company.BusinessLicenseUrl = "/uploads/certificates/" + uniqueFileName;
                }
                else if (!string.IsNullOrWhiteSpace(model.CurrentLicenseUrl))
                {
                    company.BusinessLicenseUrl = model.CurrentLicenseUrl.Trim();
                }

                _context.Companies.Update(company);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Cập nhật hồ sơ công ty thành công!";
                return RedirectToAction(nameof(Profile));
            }
            return View(model);
        }

        // [quality-docs] Kiểm tra whitelist đuôi file / dung lượng / chữ ký file cho logo & giấy phép
        private bool ValidateCompanyUploads(CompanyProfileViewModel model)
        {
            bool ok = true;
            if (model.LogoFile != null && model.LogoFile.Length > 0)
            {
                var err = JobMarket.Web.Services.UploadSecurity.Validate(model.LogoFile, JobMarket.Web.Services.UploadKind.Image);
                if (err != null) { ModelState.AddModelError(nameof(model.LogoFile), "Logo: " + err); ok = false; }
            }
            if (model.BusinessLicenseFile != null && model.BusinessLicenseFile.Length > 0)
            {
                var err = JobMarket.Web.Services.UploadSecurity.Validate(model.BusinessLicenseFile, JobMarket.Web.Services.UploadKind.ImageOrDocument);
                if (err != null) { ModelState.AddModelError(nameof(model.BusinessLicenseFile), "Giấy phép: " + err); ok = false; }
            }
            return ok;
        }

        [HttpGet]
        public IActionResult Setup()
        {
            return View(new CompanyProfileViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Setup(CompanyProfileViewModel model)
        {
            if (ValidateCompanyUploads(model) && ModelState.IsValid)
            {
                var userId = GetCurrentUserId();
                var existing = await _context.Companies.FirstOrDefaultAsync(c => c.UserID == userId);
                if (existing != null) return RedirectToAction(nameof(Profile));

                var company = new Company
                {
                    UserID = userId,
                    CompanyName = model.CompanyName,
                    Industry = model.Industry,
                    Address = model.Address,
                    Website = model.Website,
                    Description = model.Description,
                    CreatedAt = DateTime.Now
                };

                if (model.LogoFile != null && model.LogoFile.Length > 0)
                {
                    string uploadsFolder = Path.Combine(_hostEnvironment.WebRootPath, "uploads", "companies");
                    if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                    string uniqueFileName = JobMarket.Web.Services.UploadSecurity.SafeStoredName(model.LogoFile);
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.LogoFile.CopyToAsync(fileStream);
                    }

                    company.LogoUrl = "/uploads/companies/" + uniqueFileName;
                }
                else if (!string.IsNullOrWhiteSpace(model.CurrentLogoUrl))
                {
                    company.LogoUrl = model.CurrentLogoUrl.Trim();
                }

                if (model.BusinessLicenseFile != null && model.BusinessLicenseFile.Length > 0)
                {
                    string uploadsFolder = Path.Combine(_hostEnvironment.WebRootPath, "uploads", "certificates");
                    if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                    string uniqueFileName = JobMarket.Web.Services.UploadSecurity.SafeStoredName(model.BusinessLicenseFile);
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.BusinessLicenseFile.CopyToAsync(fileStream);
                    }

                    company.BusinessLicenseUrl = "/uploads/certificates/" + uniqueFileName;
                }
                else if (!string.IsNullOrWhiteSpace(model.CurrentLicenseUrl))
                {
                    company.BusinessLicenseUrl = model.CurrentLicenseUrl.Trim();
                }

                _context.Companies.Add(company);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Khởi tạo hồ sơ công ty thành công! Bây giờ bạn đã có thể đăng tin tuyển dụng.";
                return RedirectToAction("Posted", "Job");
            }
            return View(model);
        }
    }
}
