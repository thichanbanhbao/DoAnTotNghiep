using System.ComponentModel.DataAnnotations;

namespace JobMarket.Models.Entities
{
    public class Partner
    {
        [Key]
        public int PartnerID { get; set; }

        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(255)]
        public string LogoUrl { get; set; } = string.Empty;

        public string? WebsiteUrl { get; set; }

        public int SortOrder { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
