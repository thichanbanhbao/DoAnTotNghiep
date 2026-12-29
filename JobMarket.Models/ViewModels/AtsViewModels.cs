namespace JobMarket.Models.ViewModels
{
    public class AtsCardViewModel
    {
        public int ApplicationId { get; set; }
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public DateTime AppliedAt { get; set; }
        public string Status { get; set; } = "Pending";
        public string CoverLetter { get; set; } = string.Empty;
        public string? ResumeUrl { get; set; }
        public double? AiScore { get; set; }
        public bool IsAutoApplied { get; set; }
        public List<string> Skills { get; set; } = new();
        // Giải thích kết quả AI ngay trên thẻ Kanban để HR không cần mở CV
        public List<string> MissingSkills { get; set; } = new();
        public string? AiTier { get; set; }
        public double? SkillPct { get; set; }
        public double? ExpPct { get; set; }
        public double? EduPct { get; set; }
        public double? SemPct { get; set; }
        public DateTime? NextInterview { get; set; }
    }

    public class AtsBoardViewModel
    {
        public int JobId { get; set; }
        public string JobTitle { get; set; } = string.Empty;
        public bool IsPremium { get; set; }
        public List<AtsCardViewModel> Cards { get; set; } = new();
    }

    public class InterviewItemViewModel
    {
        public int JobId { get; set; }
        public string JobTitle { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public DateTime ScheduledAt { get; set; }
        public string Mode { get; set; } = "Online";
        public string LocationOrLink { get; set; } = string.Empty;
        public string Note { get; set; } = string.Empty;
    }
}

