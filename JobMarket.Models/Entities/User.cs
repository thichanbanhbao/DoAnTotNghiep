using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobMarket.Models.Entities
{
    /// <summary>
    /// Bảng Users - Người dùng (Ứng viên, Nhà tuyển dụng, Admin)
    /// </summary>
    public class User
    {
        [Key]
        public int UserID { get; set; }

        [Required, MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? Username { get; set; }

        [Required, MaxLength(255)]
        public string PasswordHash { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? Phone { get; set; }

        [MaxLength(20)]
        public string Role { get; set; } = "Candidate"; // Candidate, Employer, Admin

        [MaxLength(255)]
        public string? AvatarUrl { get; set; }

        public bool IsPremium { get; set; } = false;
        public DateTime? PremiumExpirationDate { get; set; }

        /// <summary>
        /// Chỉ trả về true khi user thực sự có cờ IsPremium VÀ còn hạn sử dụng hợp lệ
        /// </summary>
        [NotMapped]
        public bool HasActivePremium => IsPremium && PremiumExpirationDate.HasValue && PremiumExpirationDate.Value > DateTime.Now;

        public bool IsLocked { get; set; } = false;

        /// <summary>Gửi email khi có tin nhắn mới (khi đang offline). Mặc định tắt.</summary>
        public bool NotifyChatEmail { get; set; } = false;

        /// <summary>Cấu hình trang trí Profile Pro (cover, khung avatar, viền thẻ, thứ tự kéo thả).</summary>
        [MaxLength(1000)]
        public string? ProfileThemeJson { get; set; }

        [MaxLength(150)]
        public string? ContactEmail { get; set; }

        [MaxLength(20)]
        public string? ContactPhone { get; set; }

        [MaxLength(600)]
        public string? Bio { get; set; }

        [MaxLength(255)]
        public string? ResetPasswordToken { get; set; }
        public DateTime? ResetPasswordExpiry { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation properties
        public ICollection<Company> Companies { get; set; } = new List<Company>();
        public ICollection<Resume> Resumes { get; set; } = new List<Resume>();
        public ICollection<Application> Applications { get; set; } = new List<Application>();
        public ICollection<SavedJob> SavedJobs { get; set; } = new List<SavedJob>();
    }
}
