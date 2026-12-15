using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobMarket.Models.Entities
{
    public class CandidateAchievement
    {
        [Key]
        public int AchievementID { get; set; }

        public int UserID { get; set; }

        [Required, MaxLength(150)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(120)]
        public string Issuer { get; set; } = string.Empty;

        [MaxLength(20)]
        public string Year { get; set; } = string.Empty;

        [MaxLength(40)]
        public string BadgeIcon { get; set; } = "fa-trophy";

        [MaxLength(1200)]
        public string? ProofImageUrl { get; set; }

        [MaxLength(400)]
        public string? ProofLink { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("UserID")]
        public User? User { get; set; }
    }
}
