using JobMarket.BLL.Services;
using JobMarket.Models.ViewModels;

namespace JobMarket.Tests;

public class JobServiceTests
{
    [Theory]
    [InlineData(null, null, null, "Thỏa thuận")]
    [InlineData("", null, null, "Thỏa thuận")]
    [InlineData("0", null, null, "Thỏa thuận")]
    [InlineData("Thỏa thuận", null, null, "Thỏa thuận")]
    [InlineData("Negotiable", null, null, "Thỏa thuận")]
    [InlineData(null, 10, 20, "10 - 20 Triệu")]
    [InlineData(null, 10, null, "Từ 10 Triệu")]
    [InlineData(null, null, 30, "Lên tới 30 Triệu")]
    [InlineData("20.000.000 - 30.000.000 VND", null, null, "20 - 30 Triệu")]
    [InlineData("15000000 - 25000000", null, null, "15 - 25 Triệu")]
    public void FormatSalary_Normalizes(string? text, int? min, int? max, string expected)
    {
        Assert.Equal(expected, JobService.FormatSalary(text, min, max));
    }

    [Fact]
    public void FormatSalary_Usd_KeptAsUsd()
    {
        Assert.EndsWith("USD", JobService.FormatSalary("1000 - 2000 USD"));
    }

    static JobPostViewModel Model(string title = "Backend .NET") => new()
    {
        Title = title, Industry = "IT", Location = "Hà Nội", SalaryRange = "15 - 25 Triệu",
        JobType = "Full-time", Experience = "1-2 năm", Description = "d", Requirements = "r"
    };

    [Fact]
    public async Task CreateJob_WithoutCompany_ReturnsNull()
    {
        var t = new TestEnv();
        var u = await t.AddUserAsync("HR", "hr@t.vn", "Employer");
        Assert.Null(await t.Jobs.CreateJobAsync(Model(), u.UserID));
    }

    [Fact]
    public async Task CreateJob_WithCompany_SavesActiveNewJob()
    {
        var t = new TestEnv();
        var u = await t.AddUserAsync("HR", "hr@t.vn", "Employer");
        await t.AddCompanyAsync(u);
        var job = await t.Jobs.CreateJobAsync(Model(), u.UserID);
        Assert.NotNull(job);
        Assert.Equal("Active", job!.Status);
        Assert.True(job.IsNew);
        Assert.Equal(15, job.SalaryMin);
        Assert.Equal(25, job.SalaryMax);
    }

    [Fact]
    public async Task UpdateJob_ByOwner_ChangesTitle()
    {
        var t = new TestEnv();
        var u = await t.AddUserAsync("HR", "hr@t.vn", "Employer");
        await t.AddCompanyAsync(u);
        var job = (await t.Jobs.CreateJobAsync(Model(), u.UserID))!;
        Assert.True(await t.Jobs.UpdateJobAsync(job.JobID, Model("Senior .NET"), u.UserID));
        Assert.Equal("Senior .NET", (await t.Jobs.GetJobForEditAsync(job.JobID, u.UserID))!.Title);
    }

    [Fact]
    public async Task UpdateJob_ByOtherEmployer_Denied()
    {
        var t = new TestEnv();
        var u1 = await t.AddUserAsync("HR1", "h1@t.vn", "Employer");
        var u2 = await t.AddUserAsync("HR2", "h2@t.vn", "Employer");
        var c1 = await t.AddCompanyAsync(u1);
        await t.AddCompanyAsync(u2, "Other");
        var job = await t.AddJobAsync(c1);
        Assert.False(await t.Jobs.UpdateJobAsync(job.JobID, Model("Hack"), u2.UserID));
        Assert.Null(await t.Jobs.GetJobForEditAsync(job.JobID, u2.UserID));
    }

    [Fact]
    public async Task DeleteJob_ByOwner_Removes()
    {
        var t = new TestEnv();
        var u = await t.AddUserAsync("HR", "hr@t.vn", "Employer");
        var job = await t.AddJobAsync(await t.AddCompanyAsync(u));
        Assert.True(await t.Jobs.DeleteJobAsync(job.JobID, u.UserID));
        Assert.Null(await t.Jobs.GetJobDetailAsync(job.JobID, null));
    }

    [Fact]
    public async Task DeleteJob_ByOtherUser_Denied()
    {
        var t = new TestEnv();
        var u = await t.AddUserAsync("HR", "hr@t.vn", "Employer");
        var other = await t.AddUserAsync("X", "x@t.vn", "Employer");
        var job = await t.AddJobAsync(await t.AddCompanyAsync(u));
        Assert.False(await t.Jobs.DeleteJobAsync(job.JobID, other.UserID));
    }

    [Fact]
    public async Task UpdateJobStatus_Owner_Closes()
    {
        var t = new TestEnv();
        var u = await t.AddUserAsync("HR", "hr@t.vn", "Employer");
        var job = await t.AddJobAsync(await t.AddCompanyAsync(u));
        Assert.True(await t.Jobs.UpdateJobStatusAsync(job.JobID, "Closed", u.UserID));
        var dash = await t.Jobs.GetEmployerDashboardAsync(u.UserID);
        Assert.Equal(0, dash.ActiveJobs);
    }

    [Fact]
    public async Task GetJobDetail_Unknown_ReturnsNull()
    {
        var t = new TestEnv();
        Assert.Null(await t.Jobs.GetJobDetailAsync(424242, null));
    }

    [Fact]
    public async Task GetJobDetail_Anonymous_NotAuthenticated()
    {
        var t = new TestEnv();
        var u = await t.AddUserAsync("HR", "hr@t.vn", "Employer");
        var job = await t.AddJobAsync(await t.AddCompanyAsync(u), "QA");
        var d = await t.Jobs.GetJobDetailAsync(job.JobID, null);
        Assert.Equal("QA", d!.Title);
        Assert.False(d.IsAuthenticated);
        Assert.False(d.HasApplied);
    }

    [Fact]
    public async Task GetJobDetail_AfterApply_HasAppliedTrue()
    {
        var t = new TestEnv();
        var hr = await t.AddUserAsync("HR", "hr@t.vn", "Employer");
        var cand = await t.AddUserAsync("C", "c@t.vn");
        var job = await t.AddJobAsync(await t.AddCompanyAsync(hr));
        await t.Apps.ApplyAsync(cand.UserID, job.JobID, "hi");
        var d = await t.Jobs.GetJobDetailAsync(job.JobID, cand.UserID);
        Assert.True(d!.HasApplied);
        Assert.Equal(1, d.ApplicantsCount);
    }

    [Fact]
    public async Task EmployerDashboard_CountsApplications()
    {
        var t = new TestEnv();
        var hr = await t.AddUserAsync("HR", "hr@t.vn", "Employer");
        var job = await t.AddJobAsync(await t.AddCompanyAsync(hr, "Corp"));
        var c1 = await t.AddUserAsync("C1", "c1@t.vn");
        var c2 = await t.AddUserAsync("C2", "c2@t.vn");
        await t.Apps.ApplyAsync(c1.UserID, job.JobID, null);
        await t.Apps.ApplyAsync(c2.UserID, job.JobID, null);
        var dash = await t.Jobs.GetEmployerDashboardAsync(hr.UserID);
        Assert.Equal(2, dash.TotalApplications);
        Assert.Equal("Corp", dash.CompanyName);
        Assert.Equal(2, dash.PostedJobs[0].NewApplicantCount);
    }

    [Fact]
    public async Task SavedJob_Toggle_SavesThenUnsaves()
    {
        var t = new TestEnv();
        var hr = await t.AddUserAsync("HR", "hr@t.vn", "Employer");
        var cand = await t.AddUserAsync("C", "c@t.vn");
        var job = await t.AddJobAsync(await t.AddCompanyAsync(hr));
        Assert.True(await t.Saved.ToggleSaveAsync(cand.UserID, job.JobID));
        Assert.Contains(job.JobID, await t.Saved.GetSavedJobIdsAsync(cand.UserID));
        Assert.Single(await t.Saved.GetSavedJobsAsync(cand.UserID));
        Assert.False(await t.Saved.ToggleSaveAsync(cand.UserID, job.JobID));
        Assert.Empty(await t.Saved.GetSavedJobIdsAsync(cand.UserID));
    }

    [Fact]
    public async Task GetCategories_ReturnsStoredCategories()
    {
        var t = new TestEnv();
        t.Db.Categories.Add(new JobMarket.Models.Entities.Category { CategoryName = "IT - Phần mềm" });
        await t.Db.SaveChangesAsync();
        Assert.NotEmpty(await t.Jobs.GetCategoriesAsync());
    }
}
