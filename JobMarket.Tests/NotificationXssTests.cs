using Microsoft.EntityFrameworkCore;

namespace JobMarket.Tests;

public class NotificationXssTests
{
    [Fact]
    public async Task StatusNotification_EncodesHtmlInJobTitle()
    {
        var t = new TestEnv();
        var hr = await t.AddUserAsync("HR", "hr@t.vn", "Employer");
        var cand = await t.AddUserAsync("C", "c@t.vn");
        var job = await t.AddJobAsync(await t.AddCompanyAsync(hr, "ACME"), "<img src=x onerror=alert(1)>");
        await t.Apps.ApplyAsync(cand.UserID, job.JobID, null);
        var id = t.Db.Applications.Single().ApplicationID;

        await t.Apps.UpdateStatusAsync(id, "Reviewed");

        var msg = (await t.Db.Notifications.SingleAsync(n => n.UserID == cand.UserID)).Message;
        Assert.DoesNotContain("<img", msg);
        Assert.Contains("&lt;img", msg);
    }

    [Fact]
    public async Task ContactNotification_EncodesHtmlInSubject()
    {
        var t = new TestEnv();
        var hr = await t.AddUserAsync("HR", "hr@t.vn", "Employer");
        var cand = await t.AddUserAsync("C", "c@t.vn");
        var job = await t.AddJobAsync(await t.AddCompanyAsync(hr));
        await t.Apps.ApplyAsync(cand.UserID, job.JobID, null);
        var id = t.Db.Applications.Single().ApplicationID;

        await t.Apps.SendEmployerContactEmailAsync(id, hr.UserID, "<script>x</script>", "body");

        var msg = (await t.Db.Notifications.SingleAsync(n => n.UserID == cand.UserID)).Message;
        Assert.DoesNotContain("<script>", msg);
    }
}
