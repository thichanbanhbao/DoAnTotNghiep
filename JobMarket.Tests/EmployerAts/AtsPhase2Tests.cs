using System.IO.Compression;
using System.Security.Claims;
using System.Text;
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

public class AtsPhase2Tests
{
    private sealed class NullTempData : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private static AtsController Make(TestEnv env, int userId)
    {
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("UserID", userId.ToString()), new Claim(ClaimTypes.Role, "Employer") }, "t"))
        };
        var email = new EmailService(Options.Create(new EmailSettings()), NullLogger<EmailService>.Instance);
        var c = new AtsController(env.Db, env.Apps, env.Notifs, email, new AIService(), NullLogger<AtsController>.Instance,
            new AuditService(env.Db, new HttpContextAccessor { HttpContext = http }))
        { ControllerContext = new ControllerContext { HttpContext = http } };
        c.TempData = new TempDataDictionary(http, new NullTempData());
        return c;
    }

    private static async Task<(User hr, User other, Job job, List<Application> apps)> SeedAsync(TestEnv env, int n = 3)
    {
        var hr = await env.AddUserAsync("HR", "hr@x.com", "Employer");
        var other = await env.AddUserAsync("HR2", "hr2@x.com", "Employer");
        var co = await env.AddCompanyAsync(hr);
        var co2 = await env.AddCompanyAsync(other, "Other");
        var job = await env.AddJobAsync(co);
        var job2 = await env.AddJobAsync(co2);
        var apps = new List<Application>();
        for (int i = 0; i < n; i++)
        {
            var u = await env.AddUserAsync("UV" + i, $"uv{i}@x.com");
            var a = new Application { JobID = job.JobID, UserID = u.UserID };
            env.Db.Applications.Add(a); apps.Add(a);
        }
        await env.Db.SaveChangesAsync();
        return (hr, other, job, apps);
    }

    private static Dictionary<string, string> Unzip(byte[] bytes)
    {
        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        return zip.Entries.ToDictionary(e => e.FullName, e => new StreamReader(e.Open(), Encoding.UTF8).ReadToEnd());
    }

    // ---- XLSX ----
    [Fact]
    public async Task Export_Xlsx_IsValidZipWithSheetAndData()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        var f = Assert.IsType<FileContentResult>(await Make(env, s.hr.UserID).Export(s.job.JobID, "xlsx"));
        Assert.Contains("spreadsheetml.sheet", f.ContentType);
        Assert.EndsWith(".xlsx", f.FileDownloadName);
        var parts = Unzip(f.FileContents);
        Assert.Contains("xl/workbook.xml", parts.Keys);
        Assert.Contains("uv0@x.com", parts["xl/worksheets/sheet1.xml"]);
        Assert.Contains("Họ tên", parts["xl/worksheets/sheet1.xml"]);
    }

    [Fact]
    public async Task Export_Xlsx_NonOwner_NotFound()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        Assert.IsType<NotFoundResult>(await Make(env, s.other.UserID).Export(s.job.JobID, "xlsx"));
    }

    [Fact]
    public void XlsxWriter_EscapesXmlAndStripsControlChars()
    {
        var bytes = XlsxWriter.Build("A/B:[x]?", new[] { "H" }, new[] { (IReadOnlyList<object?>)new object?[] { "<a&b>\u0001\"'" , 5 } });
        var parts = Unzip(bytes);
        var sheet = parts["xl/worksheets/sheet1.xml"];
        Assert.Contains("&lt;a&amp;b&gt;", sheet);
        Assert.DoesNotContain("\u0001", sheet, StringComparison.Ordinal);
        Assert.Contains("<v>5</v>", sheet);
        Assert.DoesNotContain("/", System.Text.RegularExpressions.Regex.Match(parts["xl/workbook.xml"], "sheet name=\"([^\"]*)\"").Groups[1].Value);
    }

    [Fact]
    public void XlsxWriter_EmptyRows_StillValid()
    {
        var parts = Unzip(XlsxWriter.Build("", new[] { "A", "B" }, Array.Empty<IReadOnlyList<object?>>()));
        Assert.Contains("Sheet1", parts["xl/workbook.xml"]);
        Assert.Contains("r=\"B1\"", parts["xl/worksheets/sheet1.xml"]);
    }

    [Fact]
    public void XlsxWriter_ManyColumns_UseMultiLetterRefs()
    {
        var row = Enumerable.Range(0, 30).Select(i => (object?)i).ToArray();
        var parts = Unzip(XlsxWriter.Build("S", Enumerable.Range(0, 30).Select(i => "h" + i).ToList(), new[] { (IReadOnlyList<object?>)row }));
        Assert.Contains("r=\"AA1\"", parts["xl/worksheets/sheet1.xml"]);
        Assert.Contains("r=\"AD2\"", parts["xl/worksheets/sheet1.xml"]);
    }

    [Fact]
    public async Task Export_DefaultStillCsv()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        var f = Assert.IsType<FileContentResult>(await Make(env, s.hr.UserID).Export(s.job.JobID));
        Assert.EndsWith(".csv", f.FileDownloadName);
    }

    // ---- Email / ICS ----
    [Fact]
    public void InterviewEmail_EncodesUserContent()
    {
        var html = AtsEmailTemplates.InterviewEmail("<b>Bob</b>", "<script>x</script>", "Dev", DateTime.Now, "Online", "https://meet.google.com/a", "<img src=x onerror=1>");
        Assert.DoesNotContain("<script>", html);
        Assert.DoesNotContain("<img", html);
        Assert.DoesNotContain("<b>Bob", html);
        Assert.Contains("href='https://meet.google.com/a'", html);
    }

    [Fact]
    public void InterviewEmail_OfflineAndJavascriptLink_NotRenderedAsAnchor()
    {
        var html = AtsEmailTemplates.InterviewEmail("A", "C", "J", DateTime.Now, "Online", "javascript:alert(1)", null);
        Assert.DoesNotContain("href='javascript", html);
        var off = AtsEmailTemplates.InterviewEmail("A", "C", "J", DateTime.Now, "Offline", "Tầng 5", null);
        Assert.Contains("Phỏng vấn trực tiếp", off);
        Assert.Contains("Địa điểm", off);
    }

    [Fact]
    public void AcceptedAndRejectedTemplates_ContainJobAndCompany()
    {
        Assert.Contains("ĐÃ TRÚNG TUYỂN", AtsEmailTemplates.AcceptedEmail("A", "ACME", "Dev"));
        var rej = AtsEmailTemplates.RejectedEmail("A", "ACME", "Dev");
        Assert.Contains("ACME", rej); Assert.Contains("Dev", rej);
    }

    [Fact]
    public void BuildIcs_HasRequiredFieldsAndEscapes()
    {
        var start = new DateTime(2030, 1, 2, 9, 30, 0);
        var ics = AtsEmailTemplates.BuildIcs("uid1@x", "PV, Dev; 1", start, 60, "Phòng A\nTầng 5", "Ghi chú", "ACME");
        Assert.StartsWith("BEGIN:VCALENDAR", ics);
        Assert.Contains("DTSTART:20300102T093000", ics);
        Assert.Contains("DTEND:20300102T103000", ics);
        Assert.Contains("SUMMARY:PV\\, Dev\\; 1", ics);
        Assert.Contains("LOCATION:Phòng A\\nTầng 5", ics);
        Assert.EndsWith("END:VCALENDAR\r\n", ics);
    }

    [Fact]
    public void BuildIcs_OmitsEmptyOptionalFields()
    {
        var ics = AtsEmailTemplates.BuildIcs("u", "S", DateTime.Now, 30, null, "  ", "C");
        Assert.DoesNotContain("LOCATION", ics);
        Assert.DoesNotContain("DESCRIPTION:  ", ics);
    }

    // ---- Compare ----
    [Fact]
    public async Task Compare_NonOwner_Redirects()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        var ids = string.Join(",", s.apps.Take(2).Select(a => a.ApplicationID));
        var r = Assert.IsType<RedirectToActionResult>(await Make(env, s.other.UserID).Compare(s.job.JobID, ids));
        Assert.Equal("Posted", r.ActionName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc,xyz")]
    public async Task Compare_TooFewOrInvalidIds_RedirectsToBoard(string? ids)
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        var r = Assert.IsType<RedirectToActionResult>(await Make(env, s.hr.UserID).Compare(s.job.JobID, ids));
        Assert.Equal("Board", r.ActionName);
    }

    [Fact]
    public async Task Compare_SameIdTwice_CountsAsOne_Redirects()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env);
        var id = s.apps[0].ApplicationID;
        Assert.IsType<RedirectToActionResult>(await Make(env, s.hr.UserID).Compare(s.job.JobID, $"{id},{id}"));
    }

    [Fact]
    public async Task Compare_Valid_ReturnsAtMostThree()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env, 4);
        var ids = string.Join(",", s.apps.Select(a => a.ApplicationID));
        var v = Assert.IsType<ViewResult>(await Make(env, s.hr.UserID).Compare(s.job.JobID, ids));
        Assert.Equal(3, ((AtsCompareViewModel)v.Model!).Candidates.Count);
    }

    [Fact]
    public async Task Compare_IgnoresApplicationsOfOtherJobs()
    {
        using var env = new TestEnv(); var s = await SeedAsync(env, 2);
        var otherJob = await env.Db.Jobs.FirstAsync(j => j.JobID != s.job.JobID);
        var foreign = new Application { JobID = otherJob.JobID, UserID = s.apps[0].UserID };
        env.Db.Applications.Add(foreign); await env.Db.SaveChangesAsync();
        // 1 hợp lệ + 1 của job khác => chỉ còn 1 => redirect
        var ids = $"{s.apps[0].ApplicationID},{foreign.ApplicationID}";
        Assert.IsType<RedirectToActionResult>(await Make(env, s.hr.UserID).Compare(s.job.JobID, ids));
    }
}
