using System;
using System.ComponentModel.DataAnnotations;

namespace JobMarket.Models.Entities
{
    public class Post
    {
        [Key]
        public int PostID { get; set; }

        [Required]
        [StringLength(255)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        public string? ImageUrl { get; set; }

        [StringLength(100)]
        public string Category { get; set; } = "Kỹ năng"; // Kỹ năng, Xu hướng, Lương thưởng, Phỏng vấn, v.v.

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int ViewCount { get; set; } = 0;

        public bool IsPublished { get; set; } = true;
        
        public string? Summary { get; set; }

        public string? ExternalLink { get; set; }
    }
}
