using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobMarket.Models.Entities
{
    public class Transaction
    {
        [Key]
        public int TransactionID { get; set; }

        public int UserID { get; set; }
        public int? PlanID { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = "Completed";

        [MaxLength(50)]
        public string? PaymentMethod { get; set; }

        [MaxLength(100)]
        public string? TxnRef { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation
        [ForeignKey("UserID")]
        public User User { get; set; } = null!;

        [ForeignKey("PlanID")]
        public SubscriptionPlan? Plan { get; set; }
    }
}
