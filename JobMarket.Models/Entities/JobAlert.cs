using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobMarket.Models.Entities
{
    public class JobAlert
    {
        [Key]
        public int AlertID { get; set; }

        public int UserID { get; set; }

        [MaxLength(150)]
        public string? Keyword { get; set; }

        [MaxLength(100)]
        public string? Location { get; set; }

        public int? CategoryID { get; set; }

        [MaxLength(60)]
        public string? SalaryRange { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("UserID")]
        public User? User { get; set; }

        [ForeignKey("CategoryID")]
        public Category? Category { get; set; }
    }
}
