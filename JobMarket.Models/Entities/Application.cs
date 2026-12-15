using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobMarket.Models.Entities
{
    /// <summary>
    /// Bảng Applications - Ứng tuyển việc làm
    /// </summary>
    public class Application
    {
        [Key]
        public int ApplicationID { get; set; }

        public int JobID { get; set; }
        public int UserID { get; set; }
        public int? ResumeID { get; set; }

        public string? CoverLetter { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = "Pending"; // Pending, Reviewed, Interviewing, Rejected, Accepted

        public bool IsAutoApplied { get; set; } = false;

        public DateTime AppliedAt { get; set; } = DateTime.Now;

        // Navigation
        [ForeignKey("JobID")]
        public Job Job { get; set; } = null!;

        [ForeignKey("UserID")]
        public User User { get; set; } = null!;

        [ForeignKey("ResumeID")]
        public Resume? Resume { get; set; }
    }
}
