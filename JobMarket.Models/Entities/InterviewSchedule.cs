using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobMarket.Models.Entities
{
    /// <summary>
    /// Bảng InterviewSchedules - Lịch phỏng vấn do nhà tuyển dụng đặt cho một đơn ứng tuyển
    /// </summary>
    public class InterviewSchedule
    {
        [Key]
        public int InterviewScheduleID { get; set; }

        public int ApplicationID { get; set; }

        public DateTime ScheduledAt { get; set; }

        [MaxLength(20)]
        public string Mode { get; set; } = "Online"; // Online, Offline

        /// <summary>Link họp online hoặc địa điểm phỏng vấn trực tiếp</summary>
        [MaxLength(500)]
        public string? LocationOrLink { get; set; }

        [MaxLength(1000)]
        public string? Note { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = "Scheduled"; // Scheduled, Completed, Cancelled

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("ApplicationID")]
        public Application Application { get; set; } = null!;
    }
}
