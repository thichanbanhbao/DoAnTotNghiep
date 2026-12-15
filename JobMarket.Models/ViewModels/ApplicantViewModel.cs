namespace JobMarket.Models.ViewModels
{
    public class ApplicantViewModel
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int JobId { get; set; }
        public string JobTitle { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public DateTime AppliedDate { get; set; }
        public string ResumeUrl { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending"; // Pending, Reviewed, Interviewing, Rejected, Accepted
        public string Message { get; set; } = string.Empty;
        public string? ResumeHtmlContent { get; set; }
        public bool IsPremium { get; set; }
        public bool IsAutoApplied { get; set; }
    }

    public class JobApplicantsViewModel
    {
        public int JobId { get; set; }
        public string JobTitle { get; set; } = string.Empty;
        public bool IsEmployerPremium { get; set; }
        public List<ApplicantViewModel> Applicants { get; set; } = new List<ApplicantViewModel>();
    }
}
