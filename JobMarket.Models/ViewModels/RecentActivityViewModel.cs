using System;

namespace JobMarket.Models.ViewModels
{
    public class RecentActivityViewModel
    {
        public string ActivityType { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string IconClass { get; set; } = string.Empty;
        public string BadgeClass { get; set; } = string.Empty;
        public string StatusText { get; set; } = string.Empty;
        public DateTime Time { get; set; }
        public string? LinkUrl { get; set; }
    }
}
