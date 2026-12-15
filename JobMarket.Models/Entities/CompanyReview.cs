using System.ComponentModel.DataAnnotations;

namespace JobMarket.Models.Entities
{
    /// <summary>Đánh giá công ty bởi ứng viên đã ứng tuyển. Status: Pending / Approved / Rejected.</summary>
    public class CompanyReview
    {
        [Key]
        public int ReviewID { get; set; }
        public int CompanyID { get; set; }
        public int UserID { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }

        [MaxLength(1000)]
        public string? Comment { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
