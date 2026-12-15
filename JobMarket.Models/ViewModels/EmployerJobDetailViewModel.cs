namespace JobMarket.Models.ViewModels
{
    public class EmployerJobDetailViewModel
    {
        public int JobId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Salary { get; set; } = "Thỏa thuận";
        public string Location { get; set; } = string.Empty;
        public string JobType { get; set; } = "Toàn thời gian";
        public string? Description { get; set; }
        public string? Requirements { get; set; }
        public string? Benefits { get; set; }
        public string Status { get; set; } = "Active"; // Active, Closed, Hidden
        public bool IsHot { get; set; }
        public bool IsNew { get; set; }
        public bool IsUrgent { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ExpirationDate { get; set; }
        public string CategoryName { get; set; } = string.Empty;

        // Thống kê nhanh ứng viên
        public int TotalApplicants { get; set; }
        public int NewApplicants { get; set; }
        public int InterviewingApplicants { get; set; }
        public int AcceptedApplicants { get; set; }
        public int RejectedApplicants { get; set; }

        // Danh sách ứng viên mới nhất
        public List<ApplicantViewModel> RecentApplicants { get; set; } = new List<ApplicantViewModel>();
    }
}
