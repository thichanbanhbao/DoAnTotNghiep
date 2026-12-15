using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobMarket.Models.Entities
{
    /// <summary>
    /// Bảng Resumes - Hồ sơ / CV
    /// </summary>
    public class Resume
    {
        [Key]
        public int ResumeID { get; set; }

        public int UserID { get; set; }

        [MaxLength(150)]
        public string? ResumeTitle { get; set; }

        [MaxLength(255)]
        public string? FileUrl { get; set; }

        public bool IsDefault { get; set; }
        public bool IsPublic { get; set; } = true;
        public DateTime? BoostedUntil { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
        
        public string? HtmlContent { get; set; }

        // Navigation
        [ForeignKey("UserID")]
        public User User { get; set; } = null!;
    }
}
