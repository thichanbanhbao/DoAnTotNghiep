using System.ComponentModel.DataAnnotations;

namespace JobMarket.Models.ViewModels
{
    public class EmployerRegisterViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        public string FullName { get; set; } = null!;

        [MaxLength(50, ErrorMessage = "Tên đăng nhập tối đa 50 ký tự")]
        public string? Username { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập Email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải từ 6-100 ký tự")]
        [RegularExpression(@"^(?=.*[A-Z])(?=.*[^a-zA-Z0-9]).{6,100}$", ErrorMessage = "Mật khẩu phải có ít nhất 1 chữ viết hoa và 1 ký tự đặc biệt (VD: @, #, !, $...)")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = null!;

        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Mật khẩu nhập lại không khớp")]
        public string ConfirmPassword { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng chọn giới tính")]
        public string Gender { get; set; } = "Nam"; // Nam / Nữ

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại cá nhân")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        public string Phone { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng nhập tên công ty")]
        public string CompanyName { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng chọn địa điểm làm việc")]
        public string WorkLocation { get; set; } = null!; // Ví dụ: Hồ Chí Minh, Hà Nội...

        public string? Ward { get; set; }

        [Required(ErrorMessage = "Bạn phải đồng ý với Điều khoản và Chính sách.")]
        public bool AcceptTerms { get; set; }
    }
}
