using System.ComponentModel.DataAnnotations;

namespace JobMarket.Models.Entities
{
    /// <summary>Nhật ký hoạt động quản trị (Audit Log)</summary>
    public class AuditLog
    {
        [Key]
        public int AuditLogID { get; set; }

        public int? UserID { get; set; }

        [MaxLength(150)]
        public string? UserName { get; set; }

        [Required, MaxLength(100)]
        public string Action { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? Entity { get; set; }

        [MaxLength(1000)]
        public string? Details { get; set; }

        [MaxLength(64)]
        public string? IP { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
