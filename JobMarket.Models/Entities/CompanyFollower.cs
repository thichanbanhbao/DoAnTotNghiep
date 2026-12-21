using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobMarket.Models.Entities
{
    /// <summary>
    /// Bảng CompanyFollowers — Ứng viên theo dõi doanh nghiệp để nhận thông báo khi có tin tuyển dụng mới
    /// </summary>
    public class CompanyFollower
    {
        [Key]
        public int FollowerID { get; set; }

        public int UserID { get; set; }
        public int CompanyID { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("UserID")]
        public User User { get; set; } = null!;

        [ForeignKey("CompanyID")]
        public Company Company { get; set; } = null!;
    }
}
