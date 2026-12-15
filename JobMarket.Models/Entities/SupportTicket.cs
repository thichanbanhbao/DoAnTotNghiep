using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobMarket.Models.Entities
{
    public class SupportTicket
    {
        [Key]
        public int TicketID { get; set; }

        public int? UserID { get; set; }

        [Required, MaxLength(120)]
        public string FullName { get; set; } = string.Empty;

        [Required, MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(40)]
        public string Category { get; set; } = "Hỗ trợ chung";

        [Required, MaxLength(200)]
        public string Subject { get; set; } = string.Empty;

        [Required, MaxLength(2000)]
        public string Message { get; set; } = string.Empty;

        [MaxLength(30)]
        public string Status { get; set; } = "Open"; // Open, InProgress, Resolved

        [MaxLength(2000)]
        public string? StaffReply { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? ResolvedAt { get; set; }

        [ForeignKey("UserID")]
        public User? User { get; set; }
    }
}
