using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace JobMarket.Models.Entities
{
    public class ResumeView
    {
        [Key]
        public int ResumeViewID { get; set; }

        public int ResumeID { get; set; }
        public int ViewerUserID { get; set; }

        [MaxLength(180)]
        public string CompanyName { get; set; } = string.Empty;

        public DateTime ViewedAt { get; set; } = DateTime.Now;

        [ForeignKey("ResumeID")]
        public Resume? Resume { get; set; }
    }
}
