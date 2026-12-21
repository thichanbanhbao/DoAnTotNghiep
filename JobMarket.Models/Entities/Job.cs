using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobMarket.Models.Entities
{
    /// <summary>
    /// Bảng Jobs - Việc làm
    /// </summary>
    public class Job
    {
        [Key]
        public int JobID { get; set; }

        public int CompanyID { get; set; }
        public int? CategoryID { get; set; }

        [Required, MaxLength(150)]
        public string Title { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal? SalaryMin { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? SalaryMax { get; set; }

        [MaxLength(100)]
        public string? SalaryText { get; set; }

        [MaxLength(100)]
        public string? Location { get; set; }

        [MaxLength(50)]
        public string? JobType { get; set; }

        [MaxLength(50)]
        public string? Experience { get; set; }

        public string? Description { get; set; }
        public string? Requirements { get; set; }
        public string? Benefits { get; set; }

        public bool IsHot { get; set; }
        public bool IsNew { get; set; }
        public bool IsUrgent { get; set; }

        public DateTime? ExpirationDate { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = "Active";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int ViewCount { get; set; } = 0;

        // Navigation
        [ForeignKey("CompanyID")]
        public Company Company { get; set; } = null!;

        [ForeignKey("CategoryID")]
        public Category? Category { get; set; }

        public ICollection<Application> Applications { get; set; } = new List<Application>();
        public ICollection<SavedJob> SavedJobs { get; set; } = new List<SavedJob>();
    }
}
