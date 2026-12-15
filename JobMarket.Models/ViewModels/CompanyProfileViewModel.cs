using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace JobMarket.Models.ViewModels
{
    public class CompanyProfileViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tên công ty")]
        [Display(Name = "Tên công ty")]
        public string CompanyName { get; set; } = string.Empty;

        [Display(Name = "Lĩnh vực hoạt động")]
        public string? Industry { get; set; }

        [Display(Name = "Địa chỉ trụ sở")]
        public string? Address { get; set; }

        [Display(Name = "Website")]
        [Url(ErrorMessage = "Link website không hợp lệ")]
        public string? Website { get; set; }

        [Display(Name = "Mô tả công ty")]
        public string? Description { get; set; }

        [Display(Name = "Logo hiện tại")]
        public string? CurrentLogoUrl { get; set; }

        [Display(Name = "Thay đổi Logo")]
        public IFormFile? LogoFile { get; set; }

        [Display(Name = "Giấy phép kinh doanh / Chứng nhận")]
        public string? CurrentLicenseUrl { get; set; }

        [Display(Name = "Upload Giấy phép (PDF hoặc Hình ảnh)")]
        public IFormFile? BusinessLicenseFile { get; set; }

        public bool IsVerified { get; set; }
    }
}
