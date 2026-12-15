using JobMarket.BLL.Services;
using JobMarket.Models.Entities;
using Microsoft.Extensions.Caching.Memory;

namespace JobMarket.Tests.CandidateAI;

public class CandidateAITests
{
    private static CandidateAIService Svc(TestEnv env) =>
        new(env.Db, new MemoryCache(new MemoryCacheOptions()));

    private static async Task<Resume> AddResume(TestEnv env, User u, string title, string? html, bool def = false)
    {
        var r = new Resume { UserID = u.UserID, ResumeTitle = title, HtmlContent = html, IsDefault = def };
        env.Db.Resumes.Add(r);
        await env.Db.SaveChangesAsync();
        return r;
    }

    private static async Task<Job> AddJob(TestEnv env, Company c, string title, string req, string status = "Active")
    {
        var j = new Job { CompanyID = c.CompanyID, Title = title, Requirements = req, Description = req, Status = status };
        env.Db.Jobs.Add(j);
        await env.Db.SaveChangesAsync();
        return j;
    }

    // ---------- Truy vấn CV / Job ----------
    [Fact]
    public async Task GetCvs_OnlyOwn_DefaultFirst()
    {
        var env = new TestEnv();
        var a = await env.AddUserAsync("A", "a@x.com");
        var b = await env.AddUserAsync("B", "b@x.com");
        await AddResume(env, a, "CV1", "<p>x</p>");
        await AddResume(env, a, "CV2", "<p>y</p>", def: true);
        await AddResume(env, b, "CVB", "<p>z</p>");
        var list = await Svc(env).GetCvsAsync(a.UserID);
        Assert.Equal(2, list.Count);
        Assert.Equal("CV2", list[0].Title);
    }

    [Fact]
    public async Task GetCvs_NoCv_ReturnsEmpty()
    {
        var env = new TestEnv();
        var a = await env.AddUserAsync("A", "a@x.com");
        Assert.Empty(await Svc(env).GetCvsAsync(a.UserID));
    }

    [Fact]
    public async Task GetActiveJobs_ExcludesInactiveAndExpired()
    {
        var env = new TestEnv();
        var hr = await env.AddUserAsync("HR", "hr@x.com", "Employer");
        var c = await env.AddCompanyAsync(hr);
        await AddJob(env, c, "Open", "C#");
        await AddJob(env, c, "Closed", "C#", "Closed");
        var exp = await AddJob(env, c, "Expired", "C#");
        exp.ExpirationDate = DateTime.Now.AddDays(-1);
        await env.Db.SaveChangesAsync();
        var jobs = await Svc(env).GetActiveJobsAsync();
        Assert.Single(jobs);
        Assert.Equal("Open", jobs[0].Title);
    }

    [Fact]
    public async Task GetActiveJobs_KeywordFiltersTitleAndCompany()
    {
        var env = new TestEnv();
        var hr = await env.AddUserAsync("HR", "hr@x.com", "Employer");
        var c = await env.AddCompanyAsync(hr, "FPT Software");
        await AddJob(env, c, "Java Dev", "Java");
        await AddJob(env, c, "Tester", "QA");
        Assert.Single(await Svc(env).GetActiveJobsAsync("Java"));
        Assert.Equal(2, (await Svc(env).GetActiveJobsAsync("FPT")).Count);
        Assert.Empty(await Svc(env).GetActiveJobsAsync("zzz-none"));
    }

    [Fact]
    public async Task GetActiveJobs_RespectsTake()
    {
        var env = new TestEnv();
        var hr = await env.AddUserAsync("HR", "hr@x.com", "Employer");
        var c = await env.AddCompanyAsync(hr);
        for (int i = 0; i < 5; i++) await AddJob(env, c, "J" + i, "C#");
        Assert.Equal(3, (await Svc(env).GetActiveJobsAsync(null, 3)).Count);
    }

    // ---------- Quyền sở hữu / ID không hợp lệ (không gọi Python) ----------
    [Fact]
    public async Task Analyze_OtherUsersCv_ReturnsNull()
    {
        var env = new TestEnv();
        var owner = await env.AddUserAsync("Owner", "o@x.com");
        var attacker = await env.AddUserAsync("Evil", "e@x.com");
        var hr = await env.AddUserAsync("HR", "hr@x.com", "Employer");
        var job = await AddJob(env, await env.AddCompanyAsync(hr), "Dev", "C#");
        var cv = await AddResume(env, owner, "CV", "<p>C# developer</p>");
        Assert.Null(await Svc(env).AnalyzeAsync(attacker.UserID, cv.ResumeID, job.JobID));
    }

    [Fact]
    public async Task Analyze_NonexistentResume_ReturnsNull()
    {
        var env = new TestEnv();
        var u = await env.AddUserAsync("A", "a@x.com");
        var hr = await env.AddUserAsync("HR", "hr@x.com", "Employer");
        var job = await AddJob(env, await env.AddCompanyAsync(hr), "Dev", "C#");
        Assert.Null(await Svc(env).AnalyzeAsync(u.UserID, 9999, job.JobID));
    }

    [Fact]
    public async Task Analyze_NonexistentJob_ReturnsNull()
    {
        var env = new TestEnv();
        var u = await env.AddUserAsync("A", "a@x.com");
        var cv = await AddResume(env, u, "CV", "<p>C#</p>");
        Assert.Null(await Svc(env).AnalyzeAsync(u.UserID, cv.ResumeID, 9999));
    }

    [Fact]
    public async Task Analyze_InactiveJob_ReturnsNull()
    {
        var env = new TestEnv();
        var u = await env.AddUserAsync("A", "a@x.com");
        var hr = await env.AddUserAsync("HR", "hr@x.com", "Employer");
        var job = await AddJob(env, await env.AddCompanyAsync(hr), "Dev", "C#", "Pending");
        var cv = await AddResume(env, u, "CV", "<p>C#</p>");
        Assert.Null(await Svc(env).AnalyzeAsync(u.UserID, cv.ResumeID, job.JobID));
    }

    [Fact]
    public async Task Top_NoCv_ReturnsEmptyWithoutCv()
    {
        var env = new TestEnv();
        var u = await env.AddUserAsync("A", "a@x.com");
        var r = await Svc(env).GetTopJobsAsync(u.UserID, null);
        Assert.Null(r.Cv);
        Assert.Empty(r.Items);
    }

    [Fact]
    public async Task Top_OtherUsersResumeId_IsIgnored()
    {
        var env = new TestEnv();
        var owner = await env.AddUserAsync("Owner", "o@x.com");
        var other = await env.AddUserAsync("Other", "x@x.com");
        var cv = await AddResume(env, owner, "CV", "<p>C#</p>");
        var r = await Svc(env).GetTopJobsAsync(other.UserID, cv.ResumeID);
        Assert.Null(r.Cv);
        Assert.Empty(r.Items);
    }

    [Fact]
    public async Task Top_NoActiveJobs_ReturnsCvAndNoItems()
    {
        var env = new TestEnv();
        var u = await env.AddUserAsync("A", "a@x.com");
        await AddResume(env, u, "CV", "<p>C#</p>", true);
        var r = await Svc(env).GetTopJobsAsync(u.UserID, null);
        Assert.NotNull(r.Cv);
        Assert.Empty(r.Items);
    }

    // ---------- Tích hợp với Python thật ----------
    [Fact]
    public async Task Analyze_EmptyCv_ReturnsNull()
    {
        var env = new TestEnv();
        var u = await env.AddUserAsync("A", "a@x.com");
        var hr = await env.AddUserAsync("HR", "hr@x.com", "Employer");
        var job = await AddJob(env, await env.AddCompanyAsync(hr), "Dev", "C#");
        var cv = await AddResume(env, u, "Rỗng", null);
        Assert.Null(await Svc(env).AnalyzeAsync(u.UserID, cv.ResumeID, job.JobID));
    }

    [Fact]
    public async Task Analyze_Integration_ScoreSkillsRoadmapAndCache()
    {
        var env = new TestEnv();
        var u = await env.AddUserAsync("A", "a@x.com");
        var hr = await env.AddUserAsync("HR", "hr@x.com", "Employer");
        var job = await AddJob(env, await env.AddCompanyAsync(hr), "Backend .NET",
            "Yêu cầu C#, ASP.NET Core, Docker, SQL Server, 3 năm kinh nghiệm");
        var cv = await AddResume(env, u, "CV",
            "<h1>Dev</h1><p>C# ASP.NET Core 2 năm kinh nghiệm. Kỹ năng: SQL Server, Git. <script>alert(1)</script></p>");
        var svc = Svc(env);

        var r = await svc.AnalyzeAsync(u.UserID, cv.ResumeID, job.JobID);
        Assert.NotNull(r);
        Assert.InRange(r!.Match.Score, 0, 100);
        Assert.Contains("C#", r.Match.MatchedSkills);
        Assert.Contains("Docker", r.Match.MissingSkills);
        Assert.Contains(r.Match.Roadmap, x => x.Skill == "Docker");
        Assert.NotEmpty(r.Match.CvTips);
        Assert.Equal("CV", r.Cv.Title);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var r2 = await svc.AnalyzeAsync(u.UserID, cv.ResumeID, job.JobID);
        sw.Stop();
        Assert.Same(r.Match, r2!.Match);          // lấy từ cache
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(2));
    }

    [Fact]
    public async Task Analyze_ResidentServer_UsedWhenReady_AndSecondCallFast()
    {
        // Lần đầu có thể fallback process (server đang khởi động); chờ server sẵn sàng rồi gọi lại với CV khác (tránh cache).
        var env = new TestEnv();
        var u = await env.AddUserAsync("A", "a@x.com");
        var hr = await env.AddUserAsync("HR", "hr@x.com", "Employer");
        var job = await AddJob(env, await env.AddCompanyAsync(hr), "Dev", "C# Docker");
        var cv1 = await AddResume(env, u, "CV1", "<p>C# developer 2 năm kinh nghiệm</p>");
        var svc = Svc(env);
        Assert.NotNull(await svc.AnalyzeAsync(u.UserID, cv1.ResumeID, job.JobID));

        var cv2 = await AddResume(env, u, "CV2", "<p>C# Docker developer 3 năm kinh nghiệm</p>");
        TimeSpan elapsed = TimeSpan.MaxValue;
        for (int i = 0; i < 40 && elapsed > TimeSpan.FromSeconds(4); i++)
        {
            await Task.Delay(1500);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var cvN = await AddResume(env, u, "CVn" + i, "<p>C# Docker developer " + i + " năm kinh nghiệm</p>");
            Assert.NotNull(await svc.AnalyzeAsync(u.UserID, cvN.ResumeID, job.JobID));
            elapsed = sw.Elapsed;
        }
        Assert.True(elapsed <= TimeSpan.FromSeconds(4), "server thường trú không phản hồi nhanh: " + elapsed);
    }

    [Fact]
    public async Task Top_Integration_SortedDescendingAndClamped()
    {
        var env = new TestEnv();
        var u = await env.AddUserAsync("A", "a@x.com");
        var hr = await env.AddUserAsync("HR", "hr@x.com", "Employer");
        var c = await env.AddCompanyAsync(hr);
        await AddJob(env, c, "Java Spring", "Java Spring Boot MySQL Docker Kubernetes AWS");
        var match = await AddJob(env, c, ".NET Dev", "C# ASP.NET Core SQL Server");
        await AddJob(env, c, "Flutter", "Flutter Dart Firebase");
        await AddResume(env, u, "CV", "<p>Lập trình viên C# ASP.NET Core, SQL Server, 2 năm kinh nghiệm</p>", true);

        var r = await Svc(env).GetTopJobsAsync(u.UserID, null, 100); // take > 30 được kẹp
        Assert.True(r.AiAvailable);
        Assert.Equal(3, r.Items.Count);
        Assert.Equal(r.Items.OrderByDescending(i => i.Score).Select(i => i.Job.JobId), r.Items.Select(i => i.Job.JobId));
        Assert.Equal(match.JobID, r.Items[0].Job.JobId);

        var top1 = await Svc(env).GetTopJobsAsync(u.UserID, null, 1);
        Assert.Single(top1.Items);
    }
}
