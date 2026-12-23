namespace JobMarket.Models.ViewModels
{
    public class JobItemViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string CompanyLogo { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string Salary { get; set; } = string.Empty;
        public string TimePosted { get; set; } = string.Empty;
        public bool IsHot { get; set; }
        public bool IsNew { get; set; }
        public bool IsUrgent { get; set; }
        public int ApplicantsCount { get; set; }
        public List<string> Tags { get; set; } = new List<string>();
        public string? RecommendationBadge { get; set; }
    }

    public class JobSearchViewModel
    {
        public string? Keyword { get; set; }
        public string? Location { get; set; }
        public int? CategoryId { get; set; }
        public string? Badge { get; set; }
        
        // Arrays for multi-checkbox filters
        public string[]? SelectedBadges { get; set; }
        public string[]? SelectedJobTypes { get; set; }
        public string[]? SelectedSalaries { get; set; }
        public string[]? SelectedExperiences { get; set; }

        public List<JobItemViewModel> Jobs { get; set; } = new List<JobItemViewModel>();
        
        // Filter options
        public List<JobMarket.Models.Entities.Category> Categories { get; set; } = new();
        public List<string> Locations { get; set; } = new List<string> { 
            "Tất cả địa điểm", 
            "Hà Nội", 
            "TP. Hồ Chí Minh", 
            "Đà Nẵng", 
            "Bình Dương", 
            "Đồng Nai", 
            "Hải Phòng", 
            "Cần Thơ", 
            "Bắc Ninh", 
            "Bà Rịa - Vũng Tàu", 
            "Khác" 
        };
        public string? SortOrder { get; set; }

        // Danh sách công việc gợi ý dựa trên lịch sử tìm kiếm & ngành nghề quan tâm (đã ứng tuyển/đã lưu)
        public List<JobItemViewModel> RecommendedJobs { get; set; } = new List<JobItemViewModel>();
        public string? RecommendationReason { get; set; }
    }
}
