using System.Reflection;
using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using JobMarket.Web.Controllers;
using JobMarket.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Tests.AdminAnalytics;

public class AdminCmsTests
{
    static JobMarketDbContext NewDb() =>
        new(new DbContextOptionsBuilder<JobMarketDbContext>().UseInMemoryDatabase("cms_" + Guid.NewGuid()).Options);

    static AuditService Audit(JobMarketDbContext db) =>
        new(db, new HttpContextAccessor { HttpContext = new DefaultHttpContext() });

    static async Task<(JobMarketDbContext db, AdminBlogController c)> BlogEnv()
    {
        var db = NewDb();
        db.Posts.AddRange(
            new Post { Title = "Kỹ năng phỏng vấn", Content = "<p>a</p>", Category = "Phỏng vấn", IsPublished = true, ViewCount = 50, CreatedAt = new DateTime(2026, 1, 1) },
            new Post { Title = "Lương IT 2026", Content = "<p>b</p>", Category = "Lương thưởng", IsPublished = false, ViewCount = 7, CreatedAt = new DateTime(2026, 2, 1) },
            new Post { Title = "Xu hướng AI", Content = "<p>c</p>", Category = "Xu hướng", IsPublished = true, CreatedAt = new DateTime(2026, 3, 1) });
        await db.SaveChangesAsync();
        return (db, new AdminBlogController(db, Audit(db)));
    }

    static List<Post> Model(IActionResult r) => ((IEnumerable<Post>)((ViewResult)r).Model!).ToList();

    [Theory]
    [InlineData(typeof(AdminBlogController))]
    [InlineData(typeof(AdminReviewController))]
    [InlineData(typeof(AdminBannerController))]
    [InlineData(typeof(AdminPartnerController))]
    [InlineData(typeof(AdminMarketingController))]
    [InlineData(typeof(AdminUserController))]
    [InlineData(typeof(AdminJobController))]
    [InlineData(typeof(AdminCompanyController))]
    [InlineData(typeof(AdminReportController))]
    [InlineData(typeof(AdminRevenueController))]
    public void AllAdminControllers_RequireAdmin(Type t)
    {
        var roles = (t.GetCustomAttribute<AuthorizeAttribute>()!.Roles ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Contains("Admin", roles);
        Assert.All(roles, r => Assert.True(JobMarket.Web.Services.AdminRbac.IsAdminPortalRole(r)));
    }

    [Theory]
    [InlineData(typeof(AdminBlogController), "Delete")]
    [InlineData(typeof(AdminBlogController), "TogglePublish")]
    [InlineData(typeof(AdminReviewController), "Approve")]
    [InlineData(typeof(AdminReviewController), "Reject")]
    [InlineData(typeof(AdminReviewController), "Delete")]
    public void PostActions_HaveAntiForgery(Type t, string method)
    {
        var m = t.GetMethod(method)!;
        Assert.NotNull(m.GetCustomAttribute<HttpPostAttribute>());
        Assert.NotNull(m.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
    }

    // ---- Blog ----
    [Fact]
    public async Task Blog_Index_NoFilter_All_NewestFirst()
    {
        var (_, c) = await BlogEnv();
        var m = Model(await c.Index(null, null, null));
        Assert.Equal(3, m.Count);
        Assert.Equal("Xu hướng AI", m[0].Title);
    }

    [Fact]
    public async Task Blog_Index_FilterCategory()
    {
        var (_, c) = await BlogEnv();
        Assert.Single(Model(await c.Index("Lương thưởng", null, null)));
        Assert.Empty(Model(await c.Index("Không có", null, null)));
    }

    [Fact]
    public async Task Blog_Index_FilterStatusAndQuery()
    {
        var (_, c) = await BlogEnv();
        Assert.Single(Model(await c.Index(null, null, "hidden")));
        Assert.Equal(2, Model(await c.Index(null, null, "published")).Count);
        Assert.Single(Model(await c.Index(null, "AI", null)));
    }

    [Fact]
    public async Task Blog_Index_ExposesDistinctCategories()
    {
        var (_, c) = await BlogEnv();
        var r = (ViewResult)await c.Index(null, null, null);
        Assert.Equal(3, ((List<string>)r.ViewData["Categories"]!).Count);
    }

    [Fact]
    public async Task Blog_Preview_HiddenPostStillViewable_AndMissingIs404()
    {
        var (db, c) = await BlogEnv();
        var hidden = db.Posts.Single(p => !p.IsPublished);
        Assert.IsType<ViewResult>(await c.Preview(hidden.PostID));
        Assert.IsType<NotFoundResult>(await c.Preview(9999));
    }

    [Fact]
    public async Task Blog_Edit_KeepsCreatedAtAndViewCount()
    {
        var (db, c) = await BlogEnv();
        var p = db.Posts.Single(x => x.ViewCount == 50);
        var created = p.CreatedAt;
        c.TempData = new Microsoft.AspNetCore.Mvc.ViewFeatures.TempDataDictionary(new DefaultHttpContext(), new FakeTempData());
        var res = await c.Edit(p.PostID, new Post { PostID = p.PostID, Title = "Mới", Content = "x", Category = "Phỏng vấn", IsPublished = true });
        Assert.IsType<RedirectToActionResult>(res);
        var after = db.Posts.Single(x => x.PostID == p.PostID);
        Assert.Equal("Mới", after.Title);
        Assert.Equal(50, after.ViewCount);
        Assert.Equal(created, after.CreatedAt);
    }

    [Fact]
    public async Task Blog_Edit_IdMismatch_BadRequest_NotFound_ForMissing()
    {
        var (_, c) = await BlogEnv();
        Assert.IsType<BadRequestResult>(await c.Edit(1, new Post { PostID = 2 }));
        Assert.IsType<NotFoundResult>(await c.Edit(9999, new Post { PostID = 9999, Title = "t", Content = "c" }));
    }

    [Fact]
    public async Task Blog_Delete_RemovesAndLogs_MissingIs404()
    {
        var (db, c) = await BlogEnv();
        var id = db.Posts.First().PostID;
        c.TempData = new Microsoft.AspNetCore.Mvc.ViewFeatures.TempDataDictionary(new DefaultHttpContext(), new FakeTempData());
        await c.Delete(id);
        Assert.Equal(2, db.Posts.Count());
        Assert.Contains(db.AuditLogs, l => l.Action == "Xóa bài viết");
        Assert.IsType<NotFoundResult>(await c.Delete(9999));
    }

    [Fact]
    public async Task Blog_TogglePublish_FlipsAndLogs()
    {
        var (db, c) = await BlogEnv();
        var p = db.Posts.First(x => x.IsPublished);
        var r = Assert.IsType<OkObjectResult>(await c.TogglePublish(p.PostID));
        Assert.False(db.Posts.Find(p.PostID)!.IsPublished);
        Assert.Contains(db.AuditLogs, l => l.Action == "Ẩn bài viết");
        Assert.IsType<NotFoundResult>(await c.TogglePublish(9999));
    }

    // ---- Reviews ----
    static async Task<(JobMarketDbContext db, AdminReviewController c)> ReviewEnv()
    {
        var db = NewDb();
        db.CompanyReviews.AddRange(
            new CompanyReview { CompanyID = 1, UserID = 1, Rating = 5, Comment = "tốt", Status = "Pending" },
            new CompanyReview { CompanyID = 1, UserID = 2, Rating = 1, Comment = "tệ", Status = "Approved" });
        await db.SaveChangesAsync();
        var c = new AdminReviewController(db, Audit(db));
        c.TempData = new Microsoft.AspNetCore.Mvc.ViewFeatures.TempDataDictionary(new DefaultHttpContext(), new FakeTempData());
        return (db, c);
    }

    [Fact]
    public async Task Review_Index_DefaultsToPending_AndAllWhenEmptyStatus()
    {
        var (_, c) = await ReviewEnv();
        Assert.Single((List<CompanyReview>)((ViewResult)await c.Index()).Model!);
        Assert.Equal(2, ((List<CompanyReview>)((ViewResult)await c.Index("")).Model!).Count);
    }

    [Fact]
    public async Task Review_Approve_ChangesStatusAndLogs()
    {
        var (db, c) = await ReviewEnv();
        var id = db.CompanyReviews.First(r => r.Status == "Pending").ReviewID;
        await c.Approve(id);
        Assert.Equal("Approved", db.CompanyReviews.Find(id)!.Status);
        Assert.Contains(db.AuditLogs, l => l.Action == "Duyệt đánh giá công ty");
    }

    [Fact]
    public async Task Review_Reject_AndMissingIds()
    {
        var (db, c) = await ReviewEnv();
        var id = db.CompanyReviews.First().ReviewID;
        await c.Reject(id);
        Assert.Equal("Rejected", db.CompanyReviews.Find(id)!.Status);
        Assert.IsType<NotFoundResult>(await c.Approve(9999));
        Assert.IsType<NotFoundResult>(await c.Reject(9999));
        Assert.IsType<NotFoundResult>(await c.Delete(9999));
    }

    [Fact]
    public async Task Review_Delete_Removes()
    {
        var (db, c) = await ReviewEnv();
        await c.Delete(db.CompanyReviews.First().ReviewID);
        Assert.Single(db.CompanyReviews);
        Assert.Contains(db.AuditLogs, l => l.Action == "Xóa đánh giá công ty");
    }

    // ---- Banner/Partner/Marketing/Others log audit ----
    [Fact]
    public async Task Marketing_SendNotification_LogsAudit()
    {
        var db = NewDb();
        db.Users.Add(new User { FullName = "u", Email = "u@t", PasswordHash = "x", Role = "Candidate" });
        await db.SaveChangesAsync();
        var c = new AdminMarketingController(db, Audit(db));
        c.TempData = new Microsoft.AspNetCore.Mvc.ViewFeatures.TempDataDictionary(new DefaultHttpContext(), new FakeTempData());
        await c.SendGlobalNotification("Tiêu đề", "Nội dung", "Candidate");
        Assert.Contains(db.AuditLogs, l => l.Action == "Gửi thông báo hàng loạt");
        Assert.Single(db.Notifications);
    }

    [Fact]
    public async Task AdminJob_Approve_LogsAndMissingIs404()
    {
        var db = NewDb();
        var u = new User { FullName = "h", Email = "h@t", PasswordHash = "x", Role = "Employer" };
        db.Users.Add(u); await db.SaveChangesAsync();
        var co = new Company { UserID = u.UserID, CompanyName = "C" }; db.Companies.Add(co); await db.SaveChangesAsync();
        var j = new Job { CompanyID = co.CompanyID, Title = "T", Status = "Pending" }; db.Jobs.Add(j); await db.SaveChangesAsync();
        var c = new AdminJobController(db, Audit(db));
        c.TempData = new Microsoft.AspNetCore.Mvc.ViewFeatures.TempDataDictionary(new DefaultHttpContext(), new FakeTempData());
        await c.Approve(j.JobID);
        Assert.Equal("Active", db.Jobs.Find(j.JobID)!.Status);
        Assert.Contains(db.AuditLogs, l => l.Action == "Duyệt tin");
        Assert.IsType<NotFoundResult>(await c.Approve(9999));
    }

    [Fact]
    public async Task AdminUser_ToggleLock_AdminCannotBeLocked_AndLogs()
    {
        var db = NewDb();
        var admin = new User { FullName = "a", Email = "a@t", PasswordHash = "x", Role = "Admin" };
        var cand = new User { FullName = "c", Email = "c@t", PasswordHash = "x", Role = "Candidate" };
        db.Users.AddRange(admin, cand); await db.SaveChangesAsync();
        var c = new AdminUserController(db, Audit(db));
        c.TempData = new Microsoft.AspNetCore.Mvc.ViewFeatures.TempDataDictionary(new DefaultHttpContext(), new FakeTempData());
        await c.ToggleLock(admin.UserID);
        Assert.False(db.Users.Find(admin.UserID)!.IsLocked);
        await c.ToggleLock(cand.UserID);
        Assert.True(db.Users.Find(cand.UserID)!.IsLocked);
        Assert.Single(db.AuditLogs);
    }

    [Fact]
    public async Task AdminUser_Index_FiltersByQuery()
    {
        var db = NewDb();
        db.Users.AddRange(
            new User { FullName = "Nguyễn Văn Nam", Email = "nam.dotnet@t.vn", PasswordHash = "x", Role = "Candidate" },
            new User { FullName = "Trần Thị Lan", Email = "lan@t.vn", PasswordHash = "x", Role = "Candidate" });
        await db.SaveChangesAsync();
        var c = new AdminUserController(db, Audit(db));
        var res = (ViewResult)await c.Index("Candidate", "nam.dotnet");
        var model = Assert.IsAssignableFrom<IEnumerable<User>>(res.Model).ToList();
        Assert.Single(model);
        Assert.Equal("nam.dotnet@t.vn", model[0].Email);
    }
}

/// <summary>TempData provider trong bộ nhớ cho test.</summary>
public class FakeTempData : Microsoft.AspNetCore.Mvc.ViewFeatures.ITempDataProvider
{
    public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
    public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
}
