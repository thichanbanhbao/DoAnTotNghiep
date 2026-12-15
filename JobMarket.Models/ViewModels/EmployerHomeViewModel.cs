using System;
using System.Collections.Generic;

namespace JobMarket.Models.ViewModels
{
    public class EmployerHomeViewModel
    {
        public string EmployerName { get; set; } = "Nhà tuyển dụng";
        public string CompanyName { get; set; } = "Doanh nghiệp của bạn";
        public string? CompanyLogoUrl { get; set; }
        public bool IsVerified { get; set; }
        public bool HasPremium { get; set; }
        public int ActiveJobsCount { get; set; }
        public int TotalJobsCount { get; set; }
        public int TotalApplicationsCount { get; set; }
        public int PendingApplicationsCount { get; set; }
        public int UpcomingInterviewsCount { get; set; }
        public List<EmployerHomeJobItem> ActiveJobs { get; set; } = new();
        public List<EmployerHomeApplicantItem> RecentApplicants { get; set; } = new();
    }

    public class EmployerHomeJobItem
    {
        public int JobId { get; set; }
        public string Title { get; set; } = "";
        public string Location { get; set; } = "";
        public string Salary { get; set; } = "";
        public string Status { get; set; } = "";
        public int ApplicantsCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class EmployerHomeApplicantItem
    {
        public int ApplicationId { get; set; }
        public int JobId { get; set; }
        public string CandidateName { get; set; } = "";
        public string JobTitle { get; set; } = "";
        public string Status { get; set; } = "";
        public DateTime AppliedAt { get; set; }
    }
}
