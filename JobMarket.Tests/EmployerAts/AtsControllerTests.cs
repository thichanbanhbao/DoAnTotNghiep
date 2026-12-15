using System.Security.Claims;
using System.Text;
using System.Text.Json;
using JobMarket.BLL.Services;
using JobMarket.Models.Entities;
using JobMarket.Models.ViewModels;
using JobMarket.Web.Controllers;
using JobMarket.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace JobMarket.Tests.EmployerAts;

public class AtsControllerTests
{
    private sealed class NullTempData : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private static AtsController Make(TestEnv env, int userId, string role)
    {
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("UserID", userId.ToString()),
                new Claim(ClaimTypes.Role, role),
                new Claim(ClaimTypes.Name, "tester")
            }, "test"))
        };
        var email = new EmailService(Options.Create(new EmailSettings()), NullLogger<EmailService>.Instance);
        var c = new AtsController(env.Db, env.Apps, env.Notifs, email, new AIService(),
            NullLogger<AtsController>.Instance, new AuditService(env.Db, new HttpContextAccessor { HttpContext = http }))
        {
            ControllerContext = new ControllerContext { HttpContext = http }
        };
        c.TempData = new TempDataDictionary(http, new NullTempData());
        return c;
    }

    private static JsonElement J(IActionResult r)
    {
        var json = Assert.IsType<JsonResult>(r);
        return JsonSerializer.SerializeToElement(json.Value);
    }

    private static bool Ok(IActionResult r) => J(r).GetProperty("success").GetBoolean();

    private sealed record Seed(User Hr, User Other, User Cand, Company Co, Job Job, Application App);

    private static async Task<Seed> SeedAsync(TestEnv env, string companyName = "ACME")
    {
        var hr = await env.AddUserAsync("HR", "hr@x.com", "Employer");
        var other = await env.AddUserAsync("HR2", "hr2@x.com", "Employer");
        var cand = await env.AddUserAsync("Ung Vien", "cand@x.com");
        var co = await env.AddCompanyAsync(hr, companyName);
        await env.AddCompanyAsync(other, "Other");
        var job = await env.AddJobAsync(co);
        var app = new Application { JobID = job.JobID, UserID = cand.UserID, Status = "Pending" };
        env.Db.Applications.Add(app);
        await env.Db.SaveChangesAsync();
        return new Seed(hr, other, cand, co, job, app);
    }

    private static AtsController.ScheduleRequest Req(int appId, string mode = "Online", string? place = "https://meet.google.com/abc", DateTime? at = null, string? note = null)
        => new() { ApplicationId = appId, Mode = mode, LocationOrLink = place, ScheduledAt = at ?? DateTime.Now.AddDays(2), Note = note };

    // ---------- Board ----------
    [Fact]
    public async Task Board_NonOwner_RedirectsToPosted()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        var r = await Make(env, s.Other.UserID, "Employer").Board(s.Job.JobID);
        var red = Assert.IsType<RedirectToActionResult>(r);
        Assert.Equal("Posted", red.ActionName);
    }

    [Fact]
    public async Task Board_UnknownJob_Redirects()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        Assert.IsType<RedirectToActionResult>(await Make(env, s.Hr.UserID, "Employer").Board(9999));
    }

    [Fact]
    public async Task Board_Owner_ReturnsCards()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        var view = Assert.IsType<ViewResult>(await Make(env, s.Hr.UserID, "Employer").Board(s.Job.JobID));
        var model = Assert.IsType<AtsBoardViewModel>(view.Model);
        Assert.Single(model.Cards);
        Assert.Equal("Pending", model.Cards[0].Status);
        Assert.Equal(s.Cand.UserID, model.Cards[0].UserId);
    }

    [Fact]
    public async Task Board_UnknownStatus_MappedToPending()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        s.App.Status = "Weird"; await env.Db.SaveChangesAsync();
        var view = Assert.IsType<ViewResult>(await Make(env, s.Hr.UserID, "Employer").Board(s.Job.JobID));
        Assert.Equal("Pending", ((AtsBoardViewModel)view.Model!).Cards[0].Status);
    }

    // ---------- Move ----------
    [Fact]
    public async Task Move_InvalidStatus_Fails()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        Assert.False(Ok(await Make(env, s.Hr.UserID, "Employer").Move(s.App.ApplicationID, "Hacked")));
    }

    [Fact]
    public async Task Move_NonOwner_FailsAndStatusUnchanged()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        Assert.False(Ok(await Make(env, s.Other.UserID, "Employer").Move(s.App.ApplicationID, "Accepted")));
        Assert.Equal("Pending", (await env.Db.Applications.AsNoTracking().FirstAsync()).Status);
    }

    [Fact]
    public async Task Move_UnknownApplication_Fails()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        Assert.False(Ok(await Make(env, s.Hr.UserID, "Employer").Move(12345, "Reviewed")));
    }

    [Fact]
    public async Task Move_Owner_UpdatesStatusAndNotifiesCandidate()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        Assert.True(Ok(await Make(env, s.Hr.UserID, "Employer").Move(s.App.ApplicationID, "Reviewed")));
        Assert.Equal("Reviewed", (await env.Db.Applications.AsNoTracking().FirstAsync()).Status);
        Assert.Contains(await env.Db.Notifications.ToListAsync(), n => n.UserID == s.Cand.UserID);
    }

    // ---------- Schedule ----------
    [Fact]
    public async Task Schedule_NullBody_Fails()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        Assert.False(Ok(await Make(env, s.Hr.UserID, "Employer").Schedule(null!)));
    }

    [Theory]
    [InlineData("Hybrid")]
    [InlineData("")]
    public async Task Schedule_InvalidMode_Fails(string mode)
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        Assert.False(Ok(await Make(env, s.Hr.UserID, "Employer").Schedule(Req(s.App.ApplicationID, mode))));
        Assert.Empty(env.Db.InterviewSchedules);
    }

    [Fact]
    public async Task Schedule_PastDate_Fails()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        Assert.False(Ok(await Make(env, s.Hr.UserID, "Employer").Schedule(Req(s.App.ApplicationID, at: DateTime.Now.AddHours(-1)))));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task Schedule_EmptyPlace_Fails(string? place)
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        Assert.False(Ok(await Make(env, s.Hr.UserID, "Employer").Schedule(Req(s.App.ApplicationID, place: place))));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://x.com/a")]
    [InlineData("not a url")]
    public async Task Schedule_OnlineWithNonHttpLink_Fails(string link)
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        Assert.False(Ok(await Make(env, s.Hr.UserID, "Employer").Schedule(Req(s.App.ApplicationID, place: link))));
        Assert.Empty(env.Db.InterviewSchedules);
    }

    [Fact]
    public async Task Schedule_NoteTooLong_Fails()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        Assert.False(Ok(await Make(env, s.Hr.UserID, "Employer").Schedule(Req(s.App.ApplicationID, note: new string('a', 1001)))));
    }

    [Fact]
    public async Task Schedule_NonOwner_FailsAndNoRow()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        Assert.False(Ok(await Make(env, s.Other.UserID, "Employer").Schedule(Req(s.App.ApplicationID))));
        Assert.Empty(env.Db.InterviewSchedules);
        Assert.Equal("Pending", (await env.Db.Applications.AsNoTracking().FirstAsync()).Status);
    }

    [Fact]
    public async Task Schedule_Offline_AcceptsPlainAddress()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        Assert.True(Ok(await Make(env, s.Hr.UserID, "Employer").Schedule(Req(s.App.ApplicationID, "Offline", "Tầng 5, 12 Duy Tân"))));
        Assert.Equal("Offline", (await env.Db.InterviewSchedules.SingleAsync()).Mode);
    }

    [Fact]
    public async Task Schedule_Success_CreatesRowSetsInterviewingAndNotifies()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        Assert.True(Ok(await Make(env, s.Hr.UserID, "Employer").Schedule(Req(s.App.ApplicationID, note: "Mang CCCD"))));
        var row = await env.Db.InterviewSchedules.SingleAsync();
        Assert.Equal("Scheduled", row.Status);
        Assert.Equal("Interviewing", (await env.Db.Applications.AsNoTracking().FirstAsync()).Status);
        Assert.Contains(await env.Db.Notifications.ToListAsync(), n => n.UserID == s.Cand.UserID && n.Title.Contains("phỏng vấn"));
        Assert.Contains(await env.Db.AuditLogs.ToListAsync(), a => a.Action == "Đặt lịch phỏng vấn");
    }

    [Fact]
    public async Task Schedule_NotificationEncodesCompanyNameAgainstXss()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env, "<script>alert(1)</script>");
        Assert.True(Ok(await Make(env, s.Hr.UserID, "Employer").Schedule(Req(s.App.ApplicationID))));
        var n = await env.Db.Notifications.FirstAsync(x => x.UserID == s.Cand.UserID);
        Assert.DoesNotContain("<script>", n.Message);
    }

    // ---------- Export ----------
    [Fact]
    public async Task Export_NonOwner_NotFound()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        Assert.IsType<NotFoundResult>(await Make(env, s.Other.UserID, "Employer").Export(s.Job.JobID));
    }

    [Fact]
    public async Task Export_UnknownJob_NotFound()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        Assert.IsType<NotFoundResult>(await Make(env, s.Hr.UserID, "Employer").Export(777));
    }

    [Fact]
    public async Task Export_Owner_CsvWithBomAndHeader()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        var f = Assert.IsType<FileContentResult>(await Make(env, s.Hr.UserID, "Employer").Export(s.Job.JobID));
        Assert.StartsWith("text/csv", f.ContentType);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, f.FileContents.Take(3).ToArray());
        var text = Encoding.UTF8.GetString(f.FileContents);
        Assert.Contains("Họ tên", text);
        Assert.Contains("cand@x.com", text);
        Assert.Contains("Chờ duyệt", text);
    }

    [Fact]
    public async Task Export_NeutralizesFormulaInjectionAndEscapesQuotes()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        s.Cand.FullName = "=HYPERLINK(\"http://evil\")"; await env.Db.SaveChangesAsync();
        var f = Assert.IsType<FileContentResult>(await Make(env, s.Hr.UserID, "Employer").Export(s.Job.JobID));
        var text = Encoding.UTF8.GetString(f.FileContents);
        Assert.Contains("\"'=HYPERLINK(\"\"http://evil\"\")\"", text);
    }

    // ---------- Dashboard ----------
    [Fact]
    public async Task Dashboard_CountsOnlyOwnData()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        var otherJob = await env.AddJobAsync(await env.Db.Companies.FirstAsync(c => c.UserID == s.Other.UserID));
        env.Db.Applications.Add(new Application { JobID = otherJob.JobID, UserID = s.Cand.UserID, Status = "Accepted" });
        s.App.Status = "Interviewing";
        await env.Db.SaveChangesAsync();

        var d = J(await Make(env, s.Hr.UserID, "Employer").DashboardData());
        Assert.Equal(1, d.GetProperty("totalApplicants").GetInt32());
        Assert.Equal(1, d.GetProperty("totalJobs").GetInt32());
        Assert.Equal(1, d.GetProperty("newCandidates7d").GetInt32());
        Assert.Equal(1, d.GetProperty("funnel").GetProperty("values")[2].GetInt32());
        Assert.Equal(0, d.GetProperty("funnel").GetProperty("values")[3].GetInt32());
    }

    [Fact]
    public async Task Dashboard_EmployerWithNoData_ReturnsZerosWithoutError()
    {
        using var env = new TestEnv();
        var hr = await env.AddUserAsync("HR", "h@x.com", "Employer");
        var d = J(await Make(env, hr.UserID, "Employer").DashboardData());
        Assert.Equal(0, d.GetProperty("totalApplicants").GetInt32());
        Assert.Equal(0, d.GetProperty("funnel").GetProperty("rates")[1].GetDouble());
        Assert.Equal(7, d.GetProperty("daily").GetProperty("labels").GetArrayLength());
    }

    // ---------- MyInterviews ----------
    [Fact]
    public async Task MyInterviews_ReturnsOnlyOwnUpcomingScheduled()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        var other = await env.AddUserAsync("Khac", "k@x.com");
        var otherApp = new Application { JobID = s.Job.JobID, UserID = other.UserID };
        env.Db.Applications.Add(otherApp); await env.Db.SaveChangesAsync();
        env.Db.InterviewSchedules.AddRange(
            new InterviewSchedule { ApplicationID = s.App.ApplicationID, ScheduledAt = DateTime.Now.AddDays(1), Status = "Scheduled", LocationOrLink = "A" },
            new InterviewSchedule { ApplicationID = s.App.ApplicationID, ScheduledAt = DateTime.Now.AddDays(2), Status = "Cancelled" },
            new InterviewSchedule { ApplicationID = s.App.ApplicationID, ScheduledAt = DateTime.Now.AddDays(-5), Status = "Scheduled" },
            new InterviewSchedule { ApplicationID = otherApp.ApplicationID, ScheduledAt = DateTime.Now.AddDays(1), Status = "Scheduled" });
        await env.Db.SaveChangesAsync();

        var p = Assert.IsType<PartialViewResult>(await Make(env, s.Cand.UserID, "Candidate").MyInterviews());
        var list = Assert.IsType<List<InterviewItemViewModel>>(p.Model);
        Assert.Single(list);
        Assert.Equal("A", list[0].LocationOrLink);
    }
}
