using System.ComponentModel.DataAnnotations.Schema;

namespace JobMarket.Models.Entities
{
    /// <summary>
    /// Bảng SavedJobs - Việc làm đã lưu
    /// </summary>
    public class SavedJob
    {
        public int UserID { get; set; }
        public int JobID { get; set; }
        public DateTime SavedAt { get; set; } = DateTime.Now;

        // Navigation
        [ForeignKey("UserID")]
        public User User { get; set; } = null!;

        [ForeignKey("JobID")]
        public Job Job { get; set; } = null!;
    }
}
