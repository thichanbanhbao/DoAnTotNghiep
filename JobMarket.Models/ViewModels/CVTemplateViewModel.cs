using System.Collections.Generic;

namespace JobMarket.Models.ViewModels
{
    public class CVTemplateViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string ImageUrl { get; set; }
        public List<string> Colors { get; set; }
        public List<string> Languages { get; set; }
        public int UsesCount { get; set; }
        public List<string> Tags { get; set; } = new List<string>();
    }

    public class CVTemplateListViewModel
    {
        public List<CVTemplateViewModel> Templates { get; set; } = new List<CVTemplateViewModel>();
        public string SelectedCategory { get; set; } = "Tất cả";
    }
}
