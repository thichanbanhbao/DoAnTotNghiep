using System.Security.Claims;
using JobMarket.Web.Services;
using Xunit;

namespace JobMarket.Tests
{
    public class AdminRbacTests
    {
        private static ClaimsPrincipal MakeUser(string role) =>
            new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Name, $"{role.ToLowerInvariant()}@jobmarket.com"),
                new Claim(ClaimTypes.Role, role)
            }, "TestAuth"));

        [Theory]
        [InlineData("Admin", true)]
        [InlineData("Accountant", true)]
        [InlineData("Content", true)]
        [InlineData("Moderator", true)]
        [InlineData("Support", true)]
        [InlineData("Candidate", false)]
        [InlineData("Employer", false)]
        public void IsAdminPortalRole_MatchesExpected(string role, bool expected)
        {
            Assert.Equal(expected, AdminRbac.IsAdminPortalRole(role));
        }

        [Fact]
        public void SuperAdmin_CanAccessAllAdminControllers()
        {
            var admin = MakeUser(AdminRbac.SuperAdmin);
            foreach (var ctrl in new[]
            {
                "Admin", "AdminStaff", "AdminAudit", "AdminExport",
                "AdminRevenue", "AdminBlog", "AdminBanner", "AdminPartner",
                "AdminMarketing", "AdminReview", "AdminUser", "AdminJob",
                "AdminCompany", "AdminReport"
            })
            {
                Assert.True(AdminRbac.CanAccessController(admin, ctrl));
            }
        }

        [Fact]
        public void Accountant_OnlyAccessesFinanceAndDashboard()
        {
            var acc = MakeUser(AdminRbac.Accountant);
            Assert.True(AdminRbac.CanAccessController(acc, "Admin"));
            Assert.True(AdminRbac.CanAccessController(acc, "AdminRevenue"));
            Assert.True(AdminRbac.CanAccessController(acc, "AdminExport"));

            Assert.False(AdminRbac.CanAccessController(acc, "AdminStaff"));
            Assert.False(AdminRbac.CanAccessController(acc, "AdminAudit"));
            Assert.False(AdminRbac.CanAccessController(acc, "AdminBlog"));
            Assert.False(AdminRbac.CanAccessController(acc, "AdminUser"));
        }

        [Fact]
        public void Content_OnlyAccessesContentAndDashboard()
        {
            var content = MakeUser(AdminRbac.Content);
            Assert.True(AdminRbac.CanAccessController(content, "Admin"));
            Assert.True(AdminRbac.CanAccessController(content, "AdminBlog"));
            Assert.True(AdminRbac.CanAccessController(content, "AdminBanner"));
            Assert.True(AdminRbac.CanAccessController(content, "AdminPartner"));
            Assert.True(AdminRbac.CanAccessController(content, "AdminMarketing"));

            Assert.False(AdminRbac.CanAccessController(content, "AdminReview"));
            Assert.False(AdminRbac.CanAccessController(content, "AdminStaff"));
            Assert.False(AdminRbac.CanAccessController(content, "AdminRevenue"));
            Assert.False(AdminRbac.CanAccessController(content, "AdminUser"));
        }

        [Fact]
        public void Moderator_OnlyAccessesModerationAndDashboard()
        {
            var mod = MakeUser(AdminRbac.Moderator);
            Assert.True(AdminRbac.CanAccessController(mod, "Admin"));
            Assert.True(AdminRbac.CanAccessController(mod, "AdminUser"));
            Assert.True(AdminRbac.CanAccessController(mod, "AdminJob"));
            Assert.True(AdminRbac.CanAccessController(mod, "AdminCompany"));
            Assert.True(AdminRbac.CanAccessController(mod, "AdminReport"));
            Assert.True(AdminRbac.CanAccessController(mod, "AdminReview"));

            Assert.False(AdminRbac.CanAccessController(mod, "AdminStaff"));
            Assert.False(AdminRbac.CanAccessController(mod, "AdminRevenue"));
            Assert.False(AdminRbac.CanAccessController(mod, "AdminBlog"));
        }

        [Fact]
        public void Support_OnlyAccessesSupportAndDashboard()
        {
            var support = MakeUser(AdminRbac.Support);
            Assert.True(AdminRbac.CanAccessController(support, "Admin"));
            Assert.True(AdminRbac.CanAccessController(support, "AdminSupport"));

            Assert.False(AdminRbac.CanAccessController(support, "AdminStaff"));
            Assert.False(AdminRbac.CanAccessController(support, "AdminRevenue"));
            Assert.False(AdminRbac.CanAccessController(support, "AdminBlog"));
            Assert.False(AdminRbac.CanAccessController(support, "AdminUser"));
        }
    }
}
