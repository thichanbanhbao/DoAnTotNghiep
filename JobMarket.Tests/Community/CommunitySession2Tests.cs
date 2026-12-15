using System.Reflection;
using JobMarket.Models.Entities;
using JobMarket.Web.Controllers;
using JobMarket.Web.Hubs;
using JobMarket.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;

namespace JobMarket.Tests.Community;

internal sealed class StubProxy : IClientProxy
{
    public List<(string Method, object?[] Args)> Sent { get; } = new();
    public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
    { Sent.Add((method, args)); return Task.CompletedTask; }
}

internal sealed class StubClients : IHubClients
{
    public Dictionary<string, StubProxy> GroupProxies { get; } = new();
    public IClientProxy Group(string groupName)
    {
        if (!GroupProxies.TryGetValue(groupName, out var p)) GroupProxies[groupName] = p = new StubProxy();
        return p;
    }
    public IClientProxy All => new StubProxy();
    public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => new StubProxy();
    public IClientProxy Client(string connectionId) => new StubProxy();
    public IClientProxy Clients(IReadOnlyList<string> connectionIds) => new StubProxy();
    public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => new StubProxy();
    public IClientProxy Groups(IReadOnlyList<string> groupNames) => new StubProxy();
    public IClientProxy User(string userId) => new StubProxy();
    public IClientProxy Users(IReadOnlyList<string> userIds) => new StubProxy();
}

internal sealed class StubGroupManager : IGroupManager
{
    public Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task RemoveFromGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default) => Task.CompletedTask;
}

internal sealed class StubHubContext : IHubContext<ChatHub>
{
    public StubClients StubClients { get; } = new();
    public IHubClients Clients => StubClients;
    public IGroupManager Groups { get; } = new StubGroupManager();
}

public class PresenceAndEmailTests
{
    [Fact]
    public void Presence_FirstConnectOnline_LastDisconnectOffline()
    {
        const int id = 910001;
        Assert.False(PresenceTracker.IsOnline(id));
        Assert.True(PresenceTracker.Connect(id));      // kết nối đầu tiên
        Assert.False(PresenceTracker.Connect(id));     // tab thứ hai
        Assert.True(PresenceTracker.IsOnline(id));
        Assert.False(PresenceTracker.Disconnect(id));  // còn 1 tab
        Assert.True(PresenceTracker.IsOnline(id));
        Assert.True(PresenceTracker.Disconnect(id));   // hết kết nối
        Assert.False(PresenceTracker.IsOnline(id));
    }

    [Fact]
    public void Presence_DisconnectUnknownUser_DoesNotThrowOrGoNegative()
    {
        const int id = 910002;
        PresenceTracker.Disconnect(id);
        Assert.False(PresenceTracker.IsOnline(id));
        Assert.True(PresenceTracker.Connect(id));
        PresenceTracker.Disconnect(id);
    }

    [Fact]
    public void BuildEmail_HtmlEncodesUserContent()
    {
        var (_, body) = ChatDelivery.BuildEmail("<b>Evil</b>", "R<script>", "<script>alert(1)</script>", null, "https://x.test");
        Assert.DoesNotContain("<script>", body);
        Assert.DoesNotContain("<b>Evil</b>", body);
        Assert.Contains("&lt;script&gt;", body);
        Assert.Contains("https://x.test/Chat", body);
    }

    [Fact]
    public void BuildEmail_TruncatesLongContent_AndShowsAttachmentWhenNoText()
    {
        var (_, longBody) = ChatDelivery.BuildEmail("A", "B", new string('x', 500), null, null);
        Assert.DoesNotContain(new string('x', 250), longBody);
        var (_, fileBody) = ChatDelivery.BuildEmail("A", "B", "", "cv.pdf", null);
        Assert.Contains("cv.pdf", fileBody);
    }

    [Fact]
    public void BuildEmail_SubjectContainsSender()
    {
        var (subject, _) = ChatDelivery.BuildEmail("Nguyễn A", "B", "hi", null, null);
        Assert.Contains("Nguyễn A", subject);
    }

    [Fact]
    public async Task PartnerIds_ReturnsBothSides_NotSelf()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        Assert.Equal(new[] { s.hr.UserID }, await ChatAccess.PartnerIdsAsync(e.Db, s.cand.UserID));
        Assert.Equal(new[] { s.cand.UserID }, await ChatAccess.PartnerIdsAsync(e.Db, s.hr.UserID));
        Assert.Empty(await ChatAccess.PartnerIdsAsync(e.Db, s.stranger.UserID));
        Assert.Empty(await ChatAccess.PartnerIdsAsync(e.Db, 0));
    }

    [Fact]
    public async Task Deliver_SavesAndPushesToBothGroups()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        var hub = new StubHubContext();
        var scopes = new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        var m = await ChatDelivery.DeliverAsync(e.Db, hub.Clients, scopes, s.cand.UserID, s.hr.UserID, "chào", null, null, null, null);
        Assert.True(m.ChatMessageID > 0);
        Assert.Single(hub.StubClients.GroupProxies["user-" + s.hr.UserID].Sent);
        Assert.Single(hub.StubClients.GroupProxies["user-" + s.cand.UserID].Sent);
        Assert.Equal("ReceiveMessage", hub.StubClients.GroupProxies["user-" + s.hr.UserID].Sent[0].Method);
    }
}

public class ChatUploadTests
{
    private static (ChatController c, StubHubContext hub, StubEnv env) Make(TestEnv e, int? uid)
    {
        var hub = new StubHubContext(); var env = new StubEnv();
        var scopes = new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        var c = new ChatController(e.Db, hub, scopes, env);
        Ctx.Setup(c, uid);
        c.ControllerContext.HttpContext.Request.Scheme = "https";
        c.ControllerContext.HttpContext.Request.Host = new HostString("test.local");
        return (c, hub, env);
    }

    private static IFormFile F(string name, byte[] data) => new FormFile(new MemoryStream(data), 0, data.Length, "file", name);
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4 };
    private static readonly byte[] Pdf = System.Text.Encoding.ASCII.GetBytes("%PDF-1.4 hello");

    [Fact]
    public async Task Upload_Anonymous_Unauthorized()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        Assert.IsType<UnauthorizedResult>(await Make(e, null).c.Upload(s.hr.UserID, F("a.png", Png), null));
    }

    [Fact]
    public async Task Upload_WithoutRelationship_Forbidden()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        var r = Assert.IsType<ObjectResult>(await Make(e, s.stranger.UserID).c.Upload(s.hr.UserID, F("a.png", Png), null));
        Assert.Equal(403, r.StatusCode);
        Assert.Empty(e.Db.ChatMessages);
    }

    [Theory]
    [InlineData("shell.php")]
    [InlineData("run.exe")]
    [InlineData("noext")]
    [InlineData("pic.svg")]
    public async Task Upload_BadExtension_Rejected(string name)
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        var (c, _, env) = Make(e, s.cand.UserID);
        Assert.IsType<BadRequestObjectResult>(await c.Upload(s.hr.UserID, F(name, Png), null));
        Assert.Empty(e.Db.ChatMessages);
    }

    [Fact]
    public async Task Upload_FakeContent_Rejected()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        var (c, _, _) = Make(e, s.cand.UserID);
        Assert.IsType<BadRequestObjectResult>(await c.Upload(s.hr.UserID, F("a.png", System.Text.Encoding.ASCII.GetBytes("<?php evil ?>")), null));
    }

    [Fact]
    public async Task Upload_NullFile_Rejected()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        Assert.IsType<BadRequestObjectResult>(await Make(e, s.cand.UserID).c.Upload(s.hr.UserID, null, null));
    }

    [Fact]
    public async Task Upload_TooLargeImage_Rejected()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        var big = new byte[5 * 1024 * 1024 + 10]; Array.Copy(Png, big, Png.Length);
        Assert.IsType<BadRequestObjectResult>(await Make(e, s.cand.UserID).c.Upload(s.hr.UserID, F("a.png", big), null));
    }

    [Fact]
    public async Task Upload_LockedReceiver_Rejected()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        s.hr.IsLocked = true; await e.Db.SaveChangesAsync();
        Assert.IsType<BadRequestObjectResult>(await Make(e, s.cand.UserID).c.Upload(s.hr.UserID, F("a.png", Png), null));
    }

    [Fact]
    public async Task Upload_ValidPdf_SavesMessageWithSafeName_AndPushes()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        var (c, hub, env) = Make(e, s.cand.UserID);
        var res = await c.Upload(s.hr.UserID, F("../../CV <Của> tôi.pdf", Pdf), "  xem giúp  ");
        Assert.IsType<JsonResult>(res);
        var m = Assert.Single(e.Db.ChatMessages);
        Assert.Equal("xem giúp", m.Content);
        Assert.StartsWith("/uploads/chat/", m.AttachmentUrl);
        Assert.EndsWith(".pdf", m.AttachmentUrl);
        Assert.DoesNotContain("..", m.AttachmentUrl);
        Assert.DoesNotContain("<", m.AttachmentName);
        Assert.DoesNotContain("/", m.AttachmentName);
        Assert.True(File.Exists(Path.Combine(env.WebRootPath, "uploads", "chat", Path.GetFileName(m.AttachmentUrl!))));
        Assert.Single(hub.StubClients.GroupProxies["user-" + s.hr.UserID].Sent);
        Directory.Delete(env.WebRootPath, true);
    }

    [Fact]
    public async Task Upload_ThenHistoryAndConversations_ExposeAttachment()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        var (c, _, env) = Make(e, s.cand.UserID);
        await c.Upload(s.hr.UserID, F("cv.pdf", Pdf), null);

        var hist = Assert.IsType<JsonResult>(await c.History(s.hr.UserID));
        var first = ((System.Collections.IEnumerable)hist.Value!).Cast<object>().Single();
        Assert.Equal("cv.pdf", (string)first.GetType().GetProperty("attachmentName")!.GetValue(first)!);

        var hr = new ChatController(e.Db); Ctx.Setup(hr, s.hr.UserID);
        var conv = Assert.IsType<JsonResult>(await hr.Conversations());
        var item = ((System.Collections.IEnumerable)conv.Value!).Cast<object>().Single();
        Assert.Contains("cv.pdf", (string)item.GetType().GetProperty("lastMessage")!.GetValue(item)!);
        Directory.Delete(env.WebRootPath, true);
    }
}

public class ReviewTests
{
    private static CompanyReviewController Make(TestEnv e, int? uid) { var c = new CompanyReviewController(e.Db); Ctx.Setup(c, uid); return c; }

    [Fact]
    public async Task Candidate_WhoApplied_CanReview_PendingStatus()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        var c = Make(e, s.cand.UserID);
        var r = Assert.IsType<RedirectToActionResult>(await c.Submit(s.comp.CompanyID, 5, "Rất tốt"));
        Assert.Equal("Detail", r.ActionName);
        var rv = Assert.Single(e.Db.CompanyReviews);
        Assert.Equal("Pending", rv.Status);
        Assert.Equal(5, rv.Rating);
        Assert.NotNull(c.TempData["ReviewOk"]);
    }

    [Fact]
    public async Task Candidate_WhoNeverApplied_CannotReview()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        var c = Make(e, s.stranger.UserID);
        await c.Submit(s.comp.CompanyID, 5, "spam");
        Assert.Empty(e.Db.CompanyReviews);
        Assert.NotNull(c.TempData["ReviewError"]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-3)]
    public async Task InvalidRating_Rejected(int rating)
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        var c = Make(e, s.cand.UserID);
        await c.Submit(s.comp.CompanyID, rating, "x");
        Assert.Empty(e.Db.CompanyReviews);
        Assert.NotNull(c.TempData["ReviewError"]);
    }

    [Fact]
    public async Task UnknownCompany_NotFound()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        Assert.IsType<NotFoundResult>(await Make(e, s.cand.UserID).Submit(9999, 4, "x"));
    }

    [Fact]
    public async Task Anonymous_Challenge()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        Assert.IsType<ChallengeResult>(await Make(e, null).Submit(s.comp.CompanyID, 4, "x"));
    }

    [Fact]
    public async Task LongComment_IsTruncated_EmptyBecomesNull()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        await Make(e, s.cand.UserID).Submit(s.comp.CompanyID, 3, new string('a', 5000));
        Assert.Equal(1000, e.Db.CompanyReviews.Single().Comment!.Length);
        var cand2 = await e.AddUserAsync("C2", "c2@x.com");
        e.Db.Applications.Add(new Application { JobID = s.job.JobID, UserID = cand2.UserID }); await e.Db.SaveChangesAsync();
        await Make(e, cand2.UserID).Submit(s.comp.CompanyID, 3, "   ");
        Assert.Null(e.Db.CompanyReviews.Single(r => r.UserID == cand2.UserID).Comment);
    }

    [Fact]
    public async Task Resubmit_UpdatesSameRow_AndResetsToPending()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        await Make(e, s.cand.UserID).Submit(s.comp.CompanyID, 5, "tốt");
        e.Db.CompanyReviews.Single().Status = "Approved"; await e.Db.SaveChangesAsync();
        await Make(e, s.cand.UserID).Submit(s.comp.CompanyID, 2, "tệ hơn");
        var rv = Assert.Single(e.Db.CompanyReviews);
        Assert.Equal(2, rv.Rating);
        Assert.Equal("Pending", rv.Status);
    }

    [Fact]
    public async Task CanReviewAsync_Rules()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        Assert.True(await CompanyReviewController.CanReviewAsync(e.Db, s.cand.UserID, s.comp.CompanyID));
        Assert.False(await CompanyReviewController.CanReviewAsync(e.Db, s.stranger.UserID, s.comp.CompanyID));
        Assert.False(await CompanyReviewController.CanReviewAsync(e.Db, 0, s.comp.CompanyID));
        Assert.False(await CompanyReviewController.CanReviewAsync(e.Db, s.cand.UserID, 12345));
    }

    [Fact]
    public async Task Detail_ShowsOnlyApprovedReviews_WithAverage()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        var u2 = await e.AddUserAsync("U2", "u2@x.com"); var u3 = await e.AddUserAsync("U3", "u3@x.com");
        e.Db.CompanyReviews.AddRange(
            new CompanyReview { CompanyID = s.comp.CompanyID, UserID = s.cand.UserID, Rating = 5, Status = "Approved" },
            new CompanyReview { CompanyID = s.comp.CompanyID, UserID = u2.UserID, Rating = 3, Status = "Approved" },
            new CompanyReview { CompanyID = s.comp.CompanyID, UserID = u3.UserID, Rating = 1, Status = "Pending" });
        await e.Db.SaveChangesAsync();

        var dir = new CompanyDirectoryController(e.Db); Ctx.Setup(dir, null);
        Assert.IsType<ViewResult>(await dir.Detail(s.comp.CompanyID));
        Assert.Equal(2, (int)dir.ViewBag.ReviewCount);
        Assert.Equal(4.0, (double)dir.ViewBag.AvgRating, 3);
        Assert.False((bool)dir.ViewBag.CanReview);
    }

    [Fact]
    public async Task Index_Card_ShowsApprovedAverageOnly()
    {
        var e = new TestEnv(); var s = await Ctx.Seed(e);
        e.Db.CompanyReviews.AddRange(
            new CompanyReview { CompanyID = s.comp.CompanyID, UserID = s.cand.UserID, Rating = 4, Status = "Approved" },
            new CompanyReview { CompanyID = s.comp.CompanyID, UserID = s.stranger.UserID, Rating = 1, Status = "Rejected" });
        await e.Db.SaveChangesAsync();
        var dir = new CompanyDirectoryController(e.Db); Ctx.Setup(dir, null);
        var list = (List<CompanyCardVM>)Assert.IsType<ViewResult>(await dir.Index(null, null)).Model!;
        Assert.Equal(1, list.Single().ReviewCount);
        Assert.Equal(4.0, list.Single().AvgRating, 3);
    }

    [Fact]
    public void ReviewController_RequiresCandidateRole()
    {
        var attr = typeof(CompanyReviewController).GetCustomAttribute<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>();
        Assert.Equal("Candidate", attr!.Roles);
    }

    [Fact]
    public void AdminReviewController_RequiresAdminRole()
    {
        var attr = typeof(AdminReviewController).GetCustomAttribute<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>();
        var roles = (attr!.Roles ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Contains("Admin", roles);
        Assert.All(roles, r => Assert.True(JobMarket.Web.Services.AdminRbac.IsAdminPortalRole(r)));
    }
}

public class ChatEmailPreferenceTests
{
    [Fact]
    public async Task SetChatEmail_TogglesFlag()
    {
        var e = new TestEnv(); var u = await e.AddUserAsync("A", "a@x.com");
        Assert.False(e.Db.Users.Single().NotifyChatEmail);
        var c = new ProfileController(e.Db, new StubEnv()); Ctx.Setup(c, u.UserID);
        await c.SetChatEmail(true);
        Assert.True(e.Db.Users.Single().NotifyChatEmail);
        await c.SetChatEmail(false);
        Assert.False(e.Db.Users.Single().NotifyChatEmail);
    }

    [Fact]
    public async Task SetChatEmail_UnknownUser_Challenge()
    {
        var e = new TestEnv();
        var c = new ProfileController(e.Db, new StubEnv()); Ctx.Setup(c, 777);
        Assert.IsType<ChallengeResult>(await c.SetChatEmail(true));
    }
}
