namespace JobMarket.Models.ViewModels
{
    public class PostedJobItemViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string Salary { get; set; } = string.Empty;
        public DateTime DatePosted { get; set; }
        public string Status { get; set; } = "Active"; // Active, Closed
        public int ApplicantCount { get; set; }
        public int NewApplicantCount { get; set; }
    }

    public class EmployerDashboardViewModel
    {
        public List<PostedJobItemViewModel> PostedJobs { get; set; } = new List<PostedJobItemViewModel>();
        public int TotalViews { get; set; }
        public int TotalApplications { get; set; }
        public int ActiveJobs { get; set; }
        public bool IsCompanyVerified { get; set; }
        public string CompanyName { get; set; } = string.Empty;
    }
}
