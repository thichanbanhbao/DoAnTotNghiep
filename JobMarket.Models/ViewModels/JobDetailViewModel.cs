namespace JobMarket.Models.ViewModels
{
    public class JobDetailViewModel
    {
        // Job info
        public int JobId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Salary { get; set; } = "Thỏa thuận";
        public string Location { get; set; } = string.Empty;
        public string JobType { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Requirements { get; set; }
        public string? Benefits { get; set; }
        public bool IsHot { get; set; }
        public bool IsNew { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ExpirationDate { get; set; }
        public string CategoryName { get; set; } = string.Empty;

        // Company info
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string CompanyLogo { get; set; } = string.Empty;
        public string CompanyIndustry { get; set; } = string.Empty;
        public string CompanyAddress { get; set; } = string.Empty;
        public string? CompanyDescription { get; set; }

        // Stats & Premium
        public int ApplicantsCount { get; set; }
        public bool IsCurrentUserPremium { get; set; }

        // User state
        public bool IsAuthenticated { get; set; }
        public bool IsSaved { get; set; }
        public bool HasApplied { get; set; }

        // Việc làm gợi ý cùng ngành / tương tự
        public List<JobItemViewModel> RecommendedJobs { get; set; } = new List<JobItemViewModel>();
    }
}
