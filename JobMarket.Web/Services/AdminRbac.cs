using System;
using System.Collections.Generic;
using System.Security.Claims;

namespace JobMarket.Web.Services
{
    public static class AdminRbac
    {
        public const string SuperAdmin = "Admin";
        public const string Accountant = "Accountant";
        public const string Content = "Content";
        public const string Moderator = "Moderator";
        public const string Support = "Support";

        public const string AllRoles = "Admin,Accountant,Content,Moderator,Support";
        public const string FinanceRoles = "Admin,Accountant";
        public const string ContentRoles = "Admin,Content";
        public const string ModerationRoles = "Admin,Moderator";
        public const string SupportRoles = "Admin,Support";

        public static readonly string[] StaffAssignableRoles = { Accountant, Content, Moderator, Support };

        public static bool IsAdminPortalRole(string? role) =>
            string.Equals(role, SuperAdmin, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role, Accountant, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role, Content, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role, Moderator, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role, Support, StringComparison.OrdinalIgnoreCase);

        public static bool IsInAdminPortal(ClaimsPrincipal? user) =>
            user?.Identity?.IsAuthenticated == true &&
            (user.IsInRole(SuperAdmin) || user.IsInRole(Accountant) || user.IsInRole(Content) || user.IsInRole(Moderator) || user.IsInRole(Support));

        public static string GetRoleDisplayName(string? role) => role switch
        {
            SuperAdmin => "Super Admin",
            Accountant => "Kế toán",
            Content => "Content / Biên tập",
            Moderator => "Kiểm duyệt viên",
            Support => "CSKH / Hỗ trợ",
            _ => role ?? "Nhân sự"
        };

        public static string GetUserRoleLabel(ClaimsPrincipal? user)
        {
            if (user == null) return "";
            if (user.IsInRole(SuperAdmin)) return GetRoleDisplayName(SuperAdmin);
            if (user.IsInRole(Accountant)) return GetRoleDisplayName(Accountant);
            if (user.IsInRole(Content)) return GetRoleDisplayName(Content);
            if (user.IsInRole(Moderator)) return GetRoleDisplayName(Moderator);
            if (user.IsInRole(Support)) return GetRoleDisplayName(Support);
            return "";
        }

        public static bool CanAccessController(ClaimsPrincipal? user, string controllerName)
        {
            if (user == null || user.Identity?.IsAuthenticated != true) return false;
            if (user.IsInRole(SuperAdmin)) return true;

            return controllerName switch
            {
                "Admin" => IsInAdminPortal(user),
                "AdminRevenue" or "AdminExport" => user.IsInRole(Accountant),
                "AdminBlog" or "AdminBanner" or "AdminPartner" or "AdminMarketing" => user.IsInRole(Content),
                "AdminUser" or "AdminJob" or "AdminCompany" or "AdminReport" or "AdminReview" => user.IsInRole(Moderator),
                "AdminSupport" => user.IsInRole(Support),
                "AdminAudit" or "AdminStaff" => false,
                _ => false
            };
        }
    }
}
