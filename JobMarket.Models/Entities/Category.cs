using System.ComponentModel.DataAnnotations;

namespace JobMarket.Models.Entities
{
    /// <summary>
    /// Bảng Categories - Ngành nghề
    /// </summary>
    public class Category
    {
        [Key]
        public int CategoryID { get; set; }

        [Required, MaxLength(100)]
        public string CategoryName { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? IconClass { get; set; }

        public ICollection<Job> Jobs { get; set; } = new List<Job>();
    }
}
