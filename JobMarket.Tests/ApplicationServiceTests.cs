namespace JobMarket.Tests;

public class ApplicationServiceTests
{
    static async Task<(TestEnv t, Models.Entities.User hr, Models.Entities.User cand, Models.Entities.Job job)> Setup()
    {
        var t = new TestEnv();
        var hr = await t.AddUserAsync("HR", "hr@t.vn", "Employer");
        var cand = await t.AddUserAsync("Ứng viên", "c@t.vn");
        var job = await t.AddJobAsync(await t.AddCompanyAsync(hr, "ACME"));
        return (t, hr, cand, job);
    }

    [Fact]
    public async Task Apply_First_Succeeds_StatusPending()
    {
        var (t, _, c, j) = await Setup();
        var r = await t.Apps.ApplyAsync(c.UserID, j.JobID, "Xin chào");
        Assert.True(r.Success);
        Assert.Equal("Pending", t.Db.Applications.Single().Status);
    }

    [Fact]
    public async Task Apply_Twice_Rejected()
    {
        var (t, _, c, j) = await Setup();
        await t.Apps.ApplyAsync(c.UserID, j.JobID, null);
        var r = await t.Apps.ApplyAsync(c.UserID, j.JobID, null);
        Assert.False(r.Success);
        Assert.Single(t.Db.Applications);
    }

    [Fact]
    public async Task Apply_ResumeIdZero_StoredAsNull()
    {
        var (t, _, c, j) = await Setup();
        await t.Apps.ApplyAsync(c.UserID, j.JobID, null, 0);
        Assert.Null(t.Db.Applications.Single().ResumeID);
    }

    [Fact]
    public async Task GetAppliedJobIds_ReturnsOnlyOwn()
    {
        var (t, hr, c, j) = await Setup();
        await t.Apps.ApplyAsync(c.UserID, j.JobID, null);
        Assert.Equal(new List<int> { j.JobID }, await t.Apps.GetAppliedJobIdsAsync(c.UserID));
        Assert.Empty(await t.Apps.GetAppliedJobIdsAsync(hr.UserID));
    }

    [Fact]
    public async Task GetAppliedJobs_MapsPendingTag()
    {
        var (t, _, c, j) = await Setup();
        await t.Apps.ApplyAsync(c.UserID, j.JobID, null);
        var list = await t.Apps.GetAppliedJobsAsync(c.UserID);
        Assert.Single(list);
        Assert.Contains("Chờ duyệt", list[0].Tags);
        Assert.Equal("ACME", list[0].CompanyName);
    }

    [Fact]
    public async Task GetApplicants_ListsCandidates()
    {
        var (t, hr, c, j) = await Setup();
        await t.Apps.ApplyAsync(c.UserID, j.JobID, "cover");
        var vm = await t.Apps.GetApplicantsAsync(j.JobID, hr.UserID);
        Assert.Single(vm.Applicants);
        Assert.Equal("cover", vm.Applicants[0].Message);
        Assert.Equal("#", vm.Applicants[0].ResumeUrl);
        Assert.False(vm.IsEmployerPremium);
    }

    [Fact]
    public async Task GetApplicants_NoApplications_PlaceholderTitle()
    {
        var (t, hr, _, j) = await Setup();
        var vm = await t.Apps.GetApplicantsAsync(j.JobID, hr.UserID);
        Assert.Empty(vm.Applicants);
    }

    [Theory]
    [InlineData("Reviewed")]
    [InlineData("Interviewing")]
    [InlineData("Accepted")]
    [InlineData("Rejected")]
    public async Task UpdateStatus_ChangesStatusAndNotifiesCandidate(string status)
    {
        var (t, _, c, j) = await Setup();
        await t.Apps.ApplyAsync(c.UserID, j.JobID, null);
        var id = t.Db.Applications.Single().ApplicationID;
        Assert.True(await t.Apps.UpdateStatusAsync(id, status));
        Assert.Equal(status, t.Db.Applications.Single().Status);
        Assert.Equal(1, await t.Notifs.GetUnreadCountAsync(c.UserID));
    }

    [Fact]
    public async Task UpdateStatus_Unknown_ReturnsFalse()
    {
        var (t, _, _, _) = await Setup();
        Assert.False(await t.Apps.UpdateStatusAsync(98765, "Accepted"));
    }

    [Fact]
    public async Task ContactEmail_ByOwner_SucceedsAndUpdatesStatus()
    {
        var (t, hr, c, j) = await Setup();
        await t.Apps.ApplyAsync(c.UserID, j.JobID, null);
        var id = t.Db.Applications.Single().ApplicationID;
        var r = await t.Apps.SendEmployerContactEmailAsync(id, hr.UserID, "Hẹn", "Nội dung", "Accepted");
        Assert.True(r.Success);
        Assert.Equal("Accepted", t.Db.Applications.Single().Status);
    }

    [Fact]
    public async Task ContactEmail_ByNonOwner_Denied()
    {
        var (t, _, c, j) = await Setup();
        var stranger = await t.AddUserAsync("S", "s@t.vn", "Employer");
        await t.Apps.ApplyAsync(c.UserID, j.JobID, null);
        var id = t.Db.Applications.Single().ApplicationID;
        var r = await t.Apps.SendEmployerContactEmailAsync(id, stranger.UserID, "x", "y", "Rejected");
        Assert.False(r.Success);
        Assert.Equal("Pending", t.Db.Applications.Single().Status);
    }

    [Fact]
    public async Task ContactEmail_UnknownApplication_Fails()
    {
        var (t, hr, _, _) = await Setup();
        Assert.False((await t.Apps.SendEmployerContactEmailAsync(1234, hr.UserID, "x", "y")).Success);
    }
}
