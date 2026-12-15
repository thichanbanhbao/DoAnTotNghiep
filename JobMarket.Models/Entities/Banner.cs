using System.ComponentModel.DataAnnotations;

namespace JobMarket.Models.Entities
{
    public class Banner
    {
        [Key]
        public int BannerID { get; set; }

        [Required, MaxLength(255)]
        public string ImageUrl { get; set; } = string.Empty;

        [MaxLength(150)]
        public string? Title { get; set; }

        [MaxLength(255)]
        public string? Subtitle { get; set; }

        [MaxLength(255)]
        public string? LinkUrl { get; set; }

        public int SortOrder { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
