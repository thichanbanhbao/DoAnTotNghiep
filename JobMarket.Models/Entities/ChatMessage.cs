using System.ComponentModel.DataAnnotations;

namespace JobMarket.Models.Entities
{
    /// <summary>
    /// Bảng ChatMessages - Tin nhắn giữa Nhà tuyển dụng và Ứng viên (chỉ khi có quan hệ ứng tuyển)
    /// </summary>
    public class ChatMessage
    {
        [Key]
        public int ChatMessageID { get; set; }

        public int SenderID { get; set; }
        public int ReceiverID { get; set; }

        public int? ApplicationID { get; set; }
        public int? JobID { get; set; }

        [Required, MaxLength(2000)]
        public string Content { get; set; } = string.Empty;

        public DateTime SentAt { get; set; } = DateTime.Now;

        public bool IsRead { get; set; } = false;

        [MaxLength(255)]
        public string? AttachmentUrl { get; set; }

        [MaxLength(100)]
        public string? AttachmentName { get; set; }
    }
}
