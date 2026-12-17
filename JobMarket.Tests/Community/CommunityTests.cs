using System.Security.Claims;
using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using JobMarket.Web.Controllers;
using JobMarket.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.AspNetCore.Hosting;

namespace JobMarket.Tests.Community;

internal sealed class StubTempData : ITempDataProvider
{
    public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
    public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
}

internal sealed class StubAuth : IAuthenticationService
{
    public bool SignedOut;
    public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) => Task.FromResult(AuthenticateResult.NoResult());
    public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
    public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
    public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties) => Task.CompletedTask;
    public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) { SignedOut = true; return Task.CompletedTask; }
}

internal sealed class StubEnv : IWebHostEnvironment
{
    public string WebRootPath { get; set; } = Path.Combine(Path.GetTempPath(), "jm_web_" + Guid.NewGuid());
    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    public string ApplicationName { get; set; } = "t";
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    public string ContentRootPath { get; set; } = Path.GetTempPath();
    public string EnvironmentName { get; set; } = "Test";
}

internal sealed class StubUrl : Microsoft.AspNetCore.Mvc.IUrlHelper
{
    public Microsoft.AspNetCore.Mvc.ActionContext ActionContext { get; } = new();
    public string? Action(Microsoft.AspNetCore.Mvc.Routing.UrlActionContext a) => "/stub";
    public string? Content(string? contentPath) => contentPath;
    public bool IsLocalUrl(string? url) => !string.IsNullOrEmpty(url) && url.StartsWith("/") && !url.StartsWith("//");
    public string? Link(string? routeName, object? values) => "/stub";
    public string? RouteUrl(Microsoft.AspNetCore.Mvc.Routing.UrlRouteContext r) => "/stub";
}

internal static class Ctx
{
    public static void Setup(Controller c, int? userId, StubAuth? auth = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IAuthenticationService>(auth ?? new StubAuth());
        var http = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        if (userId.HasValue)
            http.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("UserID", userId.Value.ToString()) }, "t"));
        c.ControllerContext = new ControllerContext { HttpContext = http };
        c.TempData = new TempDataDictionary(http, new StubTempData());
        c.Url = new StubUrl();
    }

    /// <summary>HR(owner) + công ty + job + ứng viên đã ứng tuyển, và 1 ứng viên lạ.</summary>
    public static async Task<(User hr, User cand, User stranger, Company comp, Job job, Application app)> Seed(TestEnv e)
    {
        var hr = await e.AddUserAsync("HR", "hr@x.com", "Employer");
        var cand = await e.AddUserAsync("Cand", "c@x.com");
        var stranger = await e.AddUserAsync("Stranger", "s@x.com");
        var comp = await e.AddCompanyAsync(hr, "Công ty A");
        var job = await e.AddJobAsync(comp);
        var app = new Application { JobID = job.JobID, UserID = cand.UserID };
        e.Db.Applications.Add(app);
        await e.Db.SaveChangesAsync();
        return (hr, cand, stranger, comp, job, app);
    }
}

public class ChatAccessTests
{
    [Fact]
    public async Task CandidateAndHr_WithApplication_CanChat_BothDirections()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        Assert.True(await ChatAccess.CanChatAsync(e.Db, s.cand.UserID, s.hr.UserID));
        Assert.True(await ChatAccess.CanChatAsync(e.Db, s.hr.UserID, s.cand.UserID));
    }

    [Fact]
    public async Task Stranger_CannotChatWithHr()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        Assert.False(await ChatAccess.CanChatAsync(e.Db, s.stranger.UserID, s.hr.UserID));
        Assert.False(await ChatAccess.CanChatAsync(e.Db, s.hr.UserID, s.stranger.UserID));
    }

    [Fact]
    public async Task TwoCandidates_CannotChatEachOther()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        Assert.False(await ChatAccess.CanChatAsync(e.Db, s.cand.UserID, s.stranger.UserID));
    }

    [Fact]
    public async Task ChatWithSelf_Denied()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        Assert.False(await ChatAccess.CanChatAsync(e.Db, s.hr.UserID, s.hr.UserID));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 2)]
    [InlineData(999, 998)]
    public async Task InvalidOrUnknownIds_Denied(int a, int b)
    {
        var e = new TestEnv();
        Assert.False(await ChatAccess.CanChatAsync(e.Db, a, b));
    }

    [Fact]
    public void GetUserId_ParsesClaim_AndHandlesMissingOrBad()
    {
        Assert.Equal(7, ChatAccess.GetUserId(new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("UserID", "7") }))));
        Assert.Equal(0, ChatAccess.GetUserId(new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("UserID", "abc") }))));
        Assert.Equal(0, ChatAccess.GetUserId(new ClaimsPrincipal(new ClaimsIdentity())));
        Assert.Equal(0, ChatAccess.GetUserId(null));
    }
}

public class ChatControllerTests
{
    private static ChatController Make(TestEnv e, int? uid) { var c = new ChatController(e.Db); Ctx.Setup(c, uid); return c; }

    [Fact]
    public async Task Index_SelectedOnlyWhenAllowed()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        var ok = Make(e, s.cand.UserID); await ok.Index(s.hr.UserID);
        Assert.Equal(s.hr.UserID, (int)ok.ViewBag.SelectedId);
        var bad = Make(e, s.stranger.UserID); await bad.Index(s.hr.UserID);
        Assert.Equal(0, (int)bad.ViewBag.SelectedId);
    }

    [Fact]
    public async Task History_Forbidden_WhenNoRelationship()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        Assert.IsType<ForbidResult>(await Make(e, s.stranger.UserID).History(s.hr.UserID));
    }

    [Fact]
    public async Task History_Unauthorized_WhenAnonymous()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        Assert.IsType<UnauthorizedResult>(await Make(e, null).History(s.hr.UserID));
    }

    [Fact]
    public async Task History_ReturnsMessages_AndMarksIncomingRead()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        e.Db.ChatMessages.Add(new ChatMessage { SenderID = s.hr.UserID, ReceiverID = s.cand.UserID, Content = "Xin chào", SentAt = DateTime.Now.AddMinutes(-2) });
        e.Db.ChatMessages.Add(new ChatMessage { SenderID = s.cand.UserID, ReceiverID = s.hr.UserID, Content = "Dạ chào anh", SentAt = DateTime.Now.AddMinutes(-1) });
        await e.Db.SaveChangesAsync();

        var res = Assert.IsType<JsonResult>(await Make(e, s.cand.UserID).History(s.hr.UserID));
        Assert.Equal(2, ((System.Collections.IEnumerable)res.Value!).Cast<object>().Count());
    }

    [Fact]
    public async Task History_DoesNotLeakOtherConversations()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        e.Db.ChatMessages.Add(new ChatMessage { SenderID = s.hr.UserID, ReceiverID = s.stranger.UserID, Content = "bí mật" });
        await e.Db.SaveChangesAsync();
        var res = Assert.IsType<JsonResult>(await Make(e, s.cand.UserID).History(s.hr.UserID));
        Assert.Empty(((System.Collections.IEnumerable)res.Value!).Cast<object>());
    }

    [Fact]
    public async Task UnreadCount_CountsOnlyMyUnread()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        e.Db.ChatMessages.AddRange(
            new ChatMessage { SenderID = s.hr.UserID, ReceiverID = s.cand.UserID, Content = "1" },
            new ChatMessage { SenderID = s.hr.UserID, ReceiverID = s.cand.UserID, Content = "2", IsRead = true },
            new ChatMessage { SenderID = s.cand.UserID, ReceiverID = s.hr.UserID, Content = "3" });
        await e.Db.SaveChangesAsync();
        var res = Assert.IsType<JsonResult>(await Make(e, s.cand.UserID).UnreadCount());
        Assert.Equal(1, (int)res.Value!.GetType().GetProperty("count")!.GetValue(res.Value)!);
    }

    [Fact]
    public async Task UnreadCount_ZeroForAnonymous()
    {
        var e = new TestEnv();
        var res = Assert.IsType<JsonResult>(await Make(e, null).UnreadCount());
        Assert.Equal(0, (int)res.Value!.GetType().GetProperty("count")!.GetValue(res.Value)!);
    }

    [Fact]
    public async Task Start_RedirectsToChat_WhenAllowed_ElseToIndexWithError()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        var ok = Assert.IsType<RedirectToActionResult>(await Make(e, s.cand.UserID).Start(s.hr.UserID));
        Assert.Equal(s.hr.UserID, ok.RouteValues!["with"]);
        var c = Make(e, s.stranger.UserID);
        var bad = Assert.IsType<RedirectToActionResult>(await c.Start(s.hr.UserID));
        Assert.Null(bad.RouteValues);
        Assert.NotNull(c.TempData["Error"]);
    }

    [Fact]
    public async Task Conversations_ListsPartner_WithUnreadAndLastMessage()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        e.Db.ChatMessages.Add(new ChatMessage { SenderID = s.hr.UserID, ReceiverID = s.cand.UserID, Content = "<b>hi</b>" });
        await e.Db.SaveChangesAsync();
        var res = Assert.IsType<JsonResult>(await Make(e, s.cand.UserID).Conversations());
        var list = ((System.Collections.IEnumerable)res.Value!).Cast<object>().ToList();
        Assert.Single(list);
        Assert.Equal(1, (int)list[0].GetType().GetProperty("unread")!.GetValue(list[0])!);
    }

    [Fact]
    public async Task Conversations_EmptyForStranger()
    {
        var e = new TestEnv(); await Ctx.Seed(e);
        var other = await e.AddUserAsync("Z", "z@x.com");
        var res = Assert.IsType<JsonResult>(await Make(e, other.UserID).Conversations());
        Assert.Empty(((System.Collections.IEnumerable)res.Value!).Cast<object>());
    }
}

public class ProfileControllerTests
{
    private static ProfileController Make(TestEnv e, int? uid, StubAuth? auth = null)
    {
        var c = new ProfileController(e.Db, new StubEnv());
        Ctx.Setup(c, uid, auth);
        return c;
    }

    [Fact]
    public async Task ChangePassword_Success_ChangesHash_AndNotifies()
    {
        var e = new TestEnv(); var u = await e.AddUserAsync("A", "a@x.com");
        var c = Make(e, u.UserID);
        await c.ChangePassword("pw", "NewPass@1", "NewPass@1");
        var fresh = e.Db.Users.Single(x => x.UserID == u.UserID);
        Assert.True(BCryptHelper.VerifyPassword("NewPass@1", fresh.PasswordHash));
        Assert.False(BCryptHelper.VerifyPassword("pw", fresh.PasswordHash));
        Assert.NotNull(c.TempData["PwSuccess"]);
        Assert.Single(e.Db.Notifications.Where(n => n.UserID == u.UserID));
    }

    [Fact]
    public async Task ChangePassword_WeakPassword_Rejected()
    {
        var e = new TestEnv(); var u = await e.AddUserAsync("A", "a@x.com");
        var c = Make(e, u.UserID);
        await c.ChangePassword("pw", "newpass1", "newpass1");
        Assert.NotNull(c.TempData["PwError"]);
        var fresh = e.Db.Users.Single(x => x.UserID == u.UserID);
        Assert.True(BCryptHelper.VerifyPassword("pw", fresh.PasswordHash));
    }

    [Fact]
    public async Task ChangePassword_WrongOld_Rejected()
    {
        var e = new TestEnv(); var u = await e.AddUserAsync("A", "a@x.com");
        var c = Make(e, u.UserID);
        await c.ChangePassword("WRONG", "newpass1", "newpass1");
        Assert.NotNull(c.TempData["PwError"]);
        Assert.True(BCryptHelper.VerifyPassword("pw", e.Db.Users.Single().PasswordHash));
    }

    [Theory]
    [InlineData("12345", "12345")]       // quá ngắn
    [InlineData("", "")]                 // rỗng
    [InlineData("newpass1", "different")] // không khớp
    [InlineData("pw", "pw")]             // trùng mật khẩu cũ
    public async Task ChangePassword_InvalidNew_Rejected(string np, string cp)
    {
        var e = new TestEnv(); var u = await e.AddUserAsync("A", "a@x.com");
        var c = Make(e, u.UserID);
        await c.ChangePassword("pw", np, cp);
        Assert.NotNull(c.TempData["PwError"]);
        Assert.True(BCryptHelper.VerifyPassword("pw", e.Db.Users.Single().PasswordHash));
    }

    [Fact]
    public async Task ChangePassword_TooLong_Rejected()
    {
        var e = new TestEnv(); var u = await e.AddUserAsync("A", "a@x.com");
        var c = Make(e, u.UserID);
        var longPw = new string('a', 101);
        await c.ChangePassword("pw", longPw, longPw);
        Assert.NotNull(c.TempData["PwError"]);
    }

    [Fact]
    public async Task ChangePassword_UnknownUser_Challenge()
    {
        var e = new TestEnv();
        var c = Make(e, 12345);
        Assert.IsType<ChallengeResult>(await c.ChangePassword("a", "bbbbbb", "bbbbbb"));
    }

    [Fact]
    public async Task Deactivate_WrongPassword_DoesNotLock()
    {
        var e = new TestEnv(); var u = await e.AddUserAsync("A", "a@x.com");
        var auth = new StubAuth();
        var c = Make(e, u.UserID, auth);
        await c.DeactivateAccount("nope");
        Assert.False(e.Db.Users.Single().IsLocked);
        Assert.False(auth.SignedOut);
        Assert.NotNull(c.TempData["DelError"]);
    }

    [Fact]
    public async Task Deactivate_CorrectPassword_LocksAndSignsOut()
    {
        var e = new TestEnv(); var u = await e.AddUserAsync("A", "a@x.com");
        var auth = new StubAuth();
        var c = Make(e, u.UserID, auth);
        await c.DeactivateAccount("pw");
        Assert.True(e.Db.Users.Single().IsLocked);
        Assert.True(auth.SignedOut);
    }

    [Fact]
    public async Task Deactivate_Admin_Refused()
    {
        var e = new TestEnv(); var u = await e.AddUserAsync("Ad", "ad@x.com", "Admin");
        var c = Make(e, u.UserID);
        await c.DeactivateAccount("pw");
        Assert.False(e.Db.Users.Single().IsLocked);
    }

    [Theory]
    [InlineData("", "0901234567")]
    [InlineData("A", "0901234567")]
    [InlineData("Tên hợp lệ", "abc")]
    [InlineData("Tên hợp lệ", "12")]
    public async Task UpdateInfo_Invalid_NotSaved(string name, string phone)
    {
        var e = new TestEnv(); var u = await e.AddUserAsync("Gốc", "a@x.com");
        var c = Make(e, u.UserID);
        await c.UpdateInfo(name, phone);
        Assert.Equal("Gốc", e.Db.Users.Single().FullName);
        Assert.NotNull(c.TempData["Error"]);
    }

    [Fact]
    public async Task UpdateInfo_TooLongName_Rejected()
    {
        var e = new TestEnv(); var u = await e.AddUserAsync("Gốc", "a@x.com");
        var c = Make(e, u.UserID);
        await c.UpdateInfo(new string('x', 101), null);
        Assert.Equal("Gốc", e.Db.Users.Single().FullName);
    }

    [Fact]
    public async Task UpdateInfo_Valid_Saved()
    {
        var e = new TestEnv(); var u = await e.AddUserAsync("Gốc", "a@x.com");
        var c = Make(e, u.UserID);
        await c.UpdateInfo("  Tên Mới  ", "0901 234 567");
        var fresh = e.Db.Users.Single();
        Assert.Equal("Tên Mới", fresh.FullName);
        Assert.Equal("0901 234 567", fresh.Phone);
    }

    [Fact]
    public async Task UploadAvatar_NullFile_Rejected()
    {
        var e = new TestEnv(); var u = await e.AddUserAsync("A", "a@x.com");
        var c = Make(e, u.UserID);
        await c.UploadAvatar(null);
        Assert.NotNull(c.TempData["Error"]);
        Assert.Null(e.Db.Users.Single().AvatarUrl);
    }

    private static IFormFile FakeFile(string name, byte[] data) =>
        new FormFile(new MemoryStream(data), 0, data.Length, "avatar", name);

    [Fact]
    public async Task UploadAvatar_BadExtension_Rejected()
    {
        var e = new TestEnv(); var u = await e.AddUserAsync("A", "a@x.com");
        var c = Make(e, u.UserID);
        await c.UploadAvatar(FakeFile("evil.php", new byte[] { 0xFF, 0xD8, 0xFF, 0, 0, 0, 0, 0, 0, 0, 0, 0 }));
        Assert.Null(e.Db.Users.Single().AvatarUrl);
    }

    [Fact]
    public async Task UploadAvatar_FakeImageContent_Rejected()
    {
        var e = new TestEnv(); var u = await e.AddUserAsync("A", "a@x.com");
        var c = Make(e, u.UserID);
        await c.UploadAvatar(FakeFile("a.png", System.Text.Encoding.ASCII.GetBytes("<?php echo 1; ?>......")));
        Assert.Null(e.Db.Users.Single().AvatarUrl);
    }

    [Fact]
    public async Task UploadAvatar_TooBig_Rejected()
    {
        var e = new TestEnv(); var u = await e.AddUserAsync("A", "a@x.com");
        var c = Make(e, u.UserID);
        var big = new byte[2 * 1024 * 1024 + 10]; big[0] = 0xFF; big[1] = 0xD8; big[2] = 0xFF;
        await c.UploadAvatar(FakeFile("a.jpg", big));
        Assert.Null(e.Db.Users.Single().AvatarUrl);
    }

    [Fact]
    public async Task UploadAvatar_ValidPng_SavedUnderAvatars()
    {
        var e = new TestEnv(); var u = await e.AddUserAsync("A", "a@x.com");
        var env = new StubEnv();
        var c = new ProfileController(e.Db, env); Ctx.Setup(c, u.UserID);
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 1, 2, 3 };
        await c.UploadAvatar(FakeFile("me.PNG", png));
        var url = e.Db.Users.Single().AvatarUrl;
        Assert.NotNull(url);
        Assert.StartsWith("/uploads/avatars/", url);
        Assert.True(File.Exists(Path.Combine(env.WebRootPath, "uploads", "avatars", Path.GetFileName(url!))));
        Directory.Delete(env.WebRootPath, true);
    }
}

public class CompanyDirectoryTests
{
    private static CompanyDirectoryController Make(TestEnv e) { var c = new CompanyDirectoryController(e.Db); Ctx.Setup(c, null); return c; }

    private static async Task<(User, Company)> Add(TestEnv e, string name, string? industry, bool verified = false, bool locked = false, int activeJobs = 0)
    {
        var u = await e.AddUserAsync(name, name.Replace(" ", "") + "@x.com", "Employer");
        u.IsLocked = locked;
        var c = await e.AddCompanyAsync(u, name);
        c.Industry = industry; c.IsVerified = verified;
        for (int i = 0; i < activeJobs; i++) await e.AddJobAsync(c, "J" + i);
        await e.AddJobAsync(c, "Hidden", "Pending");
        await e.Db.SaveChangesAsync();
        return (u, c);
    }

    private static List<CompanyCardVM> Items(IActionResult r) => (List<CompanyCardVM>)Assert.IsType<ViewResult>(r).Model!;

    [Fact]
    public async Task Index_CountsOnlyActiveJobs()
    {
        var e = new TestEnv(); await Add(e, "Alpha", "IT", activeJobs: 3);
        var list = Items(await Make(e).Index(null, null));
        Assert.Equal(3, list.Single().OpenJobs);
    }

    [Fact]
    public async Task Index_HidesLockedOwners()
    {
        var e = new TestEnv(); await Add(e, "Alpha", "IT"); await Add(e, "Bad", "IT", locked: true);
        Assert.Equal(new[] { "Alpha" }, Items(await Make(e).Index(null, null)).Select(x => x.CompanyName));
    }

    [Fact]
    public async Task Index_SearchAndIndustryAndVerifiedFilters()
    {
        var e = new TestEnv();
        await Add(e, "Alpha Soft", "IT", true); await Add(e, "Beta Bank", "Tài chính"); await Add(e, "Alpha Food", "F&B");
        Assert.Equal(2, Items(await Make(e).Index("Alpha", null)).Count);
        Assert.Single(Items(await Make(e).Index(null, "Tài chính")));
        Assert.Equal("Alpha Soft", Items(await Make(e).Index(null, null, true)).Single().CompanyName);
        Assert.Empty(Items(await Make(e).Index("khôngtồntại", null)));
    }

    [Fact]
    public async Task Index_VerifiedFirst_AndPaging_ClampsPage()
    {
        var e = new TestEnv();
        for (int i = 0; i < 15; i++) await Add(e, "Co" + i.ToString("00"), "IT", verified: i == 14);
        var c = Make(e);
        var p1 = Items(await c.Index(null, null, false, 1));
        Assert.Equal(12, p1.Count);
        Assert.Equal("Co14", p1[0].CompanyName);
        Assert.Equal(2, (int)c.ViewBag.Pages);
        var c2 = Make(e);
        Assert.Equal(3, Items(await c2.Index(null, null, false, 999)).Count);
        Assert.Equal(2, (int)c2.ViewBag.Page);
        Assert.Equal(12, Items(await Make(e).Index(null, null, false, -5)).Count);
    }

    [Fact]
    public async Task Index_LongQuery_DoesNotThrow()
    {
        var e = new TestEnv(); await Add(e, "Alpha", "IT");
        Assert.Empty(Items(await Make(e).Index(new string('a', 5000), null)));
    }

    [Fact]
    public async Task Detail_ReturnsCompany_WithActiveJobsOnly()
    {
        var e = new TestEnv(); var (_, c) = await Add(e, "Alpha", "IT", activeJobs: 2);
        var ctrl = Make(e);
        var view = Assert.IsType<ViewResult>(await ctrl.Detail(c.CompanyID));
        Assert.Equal("Alpha", ((Company)view.Model!).CompanyName);
        Assert.Equal(2, ((List<Job>)ctrl.ViewBag.Jobs).Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(99999)]
    public async Task Detail_UnknownId_NotFound(int id)
    {
        var e = new TestEnv();
        Assert.IsType<NotFoundResult>(await Make(e).Detail(id));
    }

    [Fact]
    public async Task Detail_LockedOwner_NotFound()
    {
        var e = new TestEnv(); var (_, c) = await Add(e, "Bad", "IT", locked: true);
        Assert.IsType<NotFoundResult>(await Make(e).Detail(c.CompanyID));
    }

    [Fact]
    public void HtmlSafe_StripsScriptAndHandlers_FromCompanyDescription()
    {
        var html = HtmlSafe.Sanitize("<p onclick=\"x()\">Hi</p><script>alert(1)</script><img src=x onerror=alert(1)><a href=\"javascript:alert(1)\">l</a>");
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onclick", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onerror", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("javascript:", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Hi", html);
    }

    [Fact]
    public void HtmlSafe_NullOrEmpty_ReturnsEmpty()
    {
        Assert.Equal("", HtmlSafe.Sanitize(null));
        Assert.Equal("", HtmlSafe.Sanitize("   "));
    }
}

public class NotificationCenterTests
{
    private static NotificationController Make(TestEnv e, int? uid)
    {
        var c = new NotificationController(e.Notifs, e.Db); Ctx.Setup(c, uid); return c;
    }

    private static async Task Seed(TestEnv e, int uid, int read, int unread)
    {
        for (int i = 0; i < read; i++) e.Db.Notifications.Add(new Notification { UserID = uid, Title = "r" + i, Message = "m", IsRead = true });
        for (int i = 0; i < unread; i++) e.Db.Notifications.Add(new Notification { UserID = uid, Title = "u" + i, Message = "m" });
        await e.Db.SaveChangesAsync();
    }

    [Fact]
    public async Task Index_FiltersByReadState_AndOnlyOwn()
    {
        var e = new TestEnv(); var a = await e.AddUserAsync("A", "a@x.com"); var b = await e.AddUserAsync("B", "b@x.com");
        await Seed(e, a.UserID, 2, 3); await Seed(e, b.UserID, 5, 5);
        int Count(IActionResult r) => ((List<Notification>)Assert.IsType<ViewResult>(r).Model!).Count;
        Assert.Equal(5, Count(await Make(e, a.UserID).Index("all")));
        Assert.Equal(3, Count(await Make(e, a.UserID).Index("unread")));
        Assert.Equal(2, Count(await Make(e, a.UserID).Index("read")));
        Assert.Equal(5, Count(await Make(e, a.UserID).Index("garbage")));
    }

    [Fact]
    public async Task Index_PagesAndClamps()
    {
        var e = new TestEnv(); var a = await e.AddUserAsync("A", "a@x.com");
        await Seed(e, a.UserID, 0, 20);
        var c = Make(e, a.UserID);
        var model = (List<Notification>)Assert.IsType<ViewResult>(await c.Index("all", 99)).Model!;
        Assert.Equal(5, model.Count);
        Assert.Equal(2, (int)c.ViewBag.Pages);
    }

    [Fact]
    public async Task Index_Anonymous_Challenge()
    {
        var e = new TestEnv();
        Assert.IsType<ChallengeResult>(await Make(e, null).Index());
    }

    [Fact]
    public async Task ReadAllForm_MarksOnlyOwnNotifications()
    {
        var e = new TestEnv(); var a = await e.AddUserAsync("A", "a@x.com"); var b = await e.AddUserAsync("B", "b@x.com");
        await Seed(e, a.UserID, 0, 2); await Seed(e, b.UserID, 0, 2);
        await Make(e, a.UserID).ReadAllForm();
        Assert.All(e.Db.Notifications.Where(n => n.UserID == a.UserID), n => Assert.True(n.IsRead));
        Assert.All(e.Db.Notifications.Where(n => n.UserID == b.UserID), n => Assert.False(n.IsRead));
    }
}
