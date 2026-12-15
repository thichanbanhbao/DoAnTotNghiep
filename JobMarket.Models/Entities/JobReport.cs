using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobMarket.Models.Entities
{
    public class JobReport
    {
        [Key]
        public int ReportID { get; set; }

        public int JobID { get; set; }
        [ForeignKey("JobID")]
        public virtual Job? Job { get; set; }

        public int UserID { get; set; }
        [ForeignKey("UserID")]
        public virtual User? User { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn hoặc nhập lý do báo cáo")]
        [StringLength(255)]
        public string Reason { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Details { get; set; }

        [StringLength(50)]
        public string Status { get; set; } = "Pending"; // Pending, Resolved, Dismissed

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
