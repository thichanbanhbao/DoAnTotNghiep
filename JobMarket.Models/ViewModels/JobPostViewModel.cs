using System.ComponentModel.DataAnnotations;

namespace JobMarket.Models.ViewModels
{
    public class JobPostViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tiêu đề công việc")]
        [Display(Name = "Tiêu đề công việc")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn ngành nghề")]
        [Display(Name = "Ngành nghề")]
        public string Industry { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn địa điểm")]
        [Display(Name = "Địa điểm làm việc")]
        public string Location { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mức lương")]
        [Display(Name = "Mức lương")]
        public string SalaryRange { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn loại hình công việc")]
        [Display(Name = "Loại hình làm việc")]
        public string JobType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn kinh nghiệm")]
        [Display(Name = "Kinh nghiệm")]
        public string Experience { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mô tả công việc")]
        [Display(Name = "Mô tả công việc")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập yêu cầu công việc")]
        [Display(Name = "Yêu cầu ứng viên")]
        public string Requirements { get; set; } = string.Empty;

        [Display(Name = "Quyền lợi")]
        public string Benefits { get; set; } = string.Empty;

        [Display(Name = "Số lượng tuyển")]
        public int Vacancies { get; set; } = 1;

        [Display(Name = "Hạn nộp hồ sơ")]
        [DataType(DataType.Date)]
        public DateTime ExpiryDate { get; set; } = DateTime.Now.AddDays(30);
    }
}
