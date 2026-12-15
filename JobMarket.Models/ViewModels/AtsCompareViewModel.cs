namespace JobMarket.Models.ViewModels
{
    public class AtsCompareItem
    {
        public int ApplicationId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public DateTime AppliedAt { get; set; }
        public string Status { get; set; } = "Pending";
        public string CoverLetter { get; set; } = string.Empty;
        public string? ResumeUrl { get; set; }
        public double? AiScore { get; set; }
        public List<string> Matched { get; set; } = new();
        public List<string> Missing { get; set; } = new();
        public DateTime? NextInterview { get; set; }
    }

    public class AtsCompareViewModel
    {
        public int JobId { get; set; }
        public string JobTitle { get; set; } = string.Empty;
        public List<AtsCompareItem> Candidates { get; set; } = new();
    }
}
