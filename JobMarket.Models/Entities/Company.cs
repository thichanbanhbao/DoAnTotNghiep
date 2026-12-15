using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobMarket.Models.Entities
{
    /// <summary>
    /// Bảng Companies - Công ty / Nhà tuyển dụng
    /// </summary>
    public class Company
    {
        [Key]
        public int CompanyID { get; set; }

        public int UserID { get; set; }

        [Required, MaxLength(150)]
        public string CompanyName { get; set; } = string.Empty;

        [MaxLength(255)]
        public string? LogoUrl { get; set; }

        [MaxLength(100)]
        public string? Industry { get; set; }

        [MaxLength(255)]
        public string? Address { get; set; }

        public string? Website { get; set; }

        public string? Description { get; set; }

        [MaxLength(255)]
        public string? BusinessLicenseUrl { get; set; }
        
        public bool IsVerified { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation
        [ForeignKey("UserID")]
        public User User { get; set; } = null!;
        public ICollection<Job> Jobs { get; set; } = new List<Job>();
    }
}
