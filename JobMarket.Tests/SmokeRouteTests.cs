using System.Net;
using JobMarket.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using JobMarket.DAL.Data;

namespace JobMarket.Tests;

/// <summary>
/// Smoke test: chạy cả website trong bộ nhớ (TestServer, DB InMemory + dữ liệu mẫu) và gọi các route chính
/// với từng vai trò. Mục tiêu: không có trang nào trả 500 (lỗi Razor/runtime).
/// </summary>
public class SmokeRouteTests
{
    static readonly System.Text.RegularExpressions.Regex TokenRx =
        new("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

    internal static async Task SeedAsync(WebFactory f)
    {
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<JobMarketDbContext>();
        db.Database.EnsureCreated();
        var cat = new Category { CategoryName = "IT - Phần mềm" };
        db.Categories.Add(cat);
        await db.SaveChangesAsync();
        var hr = db.Users.First(u => u.Email == "hr@fpt.com");
        var company = db.Companies.FirstOrDefault(c => c.UserID == hr.UserID)
                      ?? db.Companies.Add(new Company { UserID = hr.UserID, CompanyName = "FPT", Description = "<b>FPT</b><script>x()</script>" }).Entity;
        await db.SaveChangesAsync();
        var job = new Job { CompanyID = company.CompanyID, CategoryID = cat.CategoryID, Title = "Dev .NET", Status = "Active", Location = "Hà Nội", SalaryMin = 10, SalaryMax = 20, Description = "<p>Mô tả</p>", Requirements = "C#", Benefits = "Lương tốt" };
        db.Jobs.Add(job);
        db.Posts.Add(new Post { Title = "Bài viết", Content = "<p>Nội dung</p>", IsPublished = true });
        await db.SaveChangesAsync();
        var cand = db.Users.First(u => u.Email == "vana@gmail.com");
        var resume = new Resume { UserID = cand.UserID, ResumeTitle = "CV test", HtmlContent = "<div>CV</div>", IsDefault = true };
        db.Resumes.Add(resume);
        await db.SaveChangesAsync();
        db.Applications.Add(new Application { JobID = job.JobID, UserID = cand.UserID, ResumeID = resume.ResumeID });
        await db.SaveChangesAsync();
    }

    internal static async Task LoginAsync(HttpClient c, string loginPath, string email)
    {
        var html = await (await c.GetAsync(loginPath)).Content.ReadAsStringAsync();
        var token = TokenRx.Match(html).Groups[1].Value;
        var r = await c.PostAsync(loginPath, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["Username"] = email, ["Password"] = "123456"
        }));
        Assert.True(r.StatusCode == HttpStatusCode.Redirect, $"Đăng nhập {email} phải chuyển hướng, nhận {(int)r.StatusCode}");
    }

    static async Task<List<string>> HitAsync(HttpClient c, IEnumerable<string> urls)
    {
        var bad = new List<string>();
        foreach (var u in urls)
        {
            var r = await c.GetAsync(u);
            if ((int)r.StatusCode >= 500) bad.Add($"{u} -> {(int)r.StatusCode}");
        }
        return bad;
    }

    [Fact]
    public async Task Anonymous_PublicRoutes_NoServerError()
    {
        using var f = new WebFactory();
        await SeedAsync(f);
        var bad = await HitAsync(f.NewClient(), new[]
        {
            "/", "/Job", "/Job?Keyword=dev", "/Job/Detail/1", "/Blog", "/Blog/Detail/1", "/CV/Templates", "/CompanyDirectory",
            "/Account/Login", "/Account/Register", "/Account/ForgotPassword", "/Account/EmployerLogin", "/Account/EmployerRegister",
            "/AdminAccount/Login", "/Premium", "/Tool/Salary", "/Tool/Tax", "/Tool/Quiz", "/Home/Privacy"
        });
        Assert.True(bad.Count == 0, "Lỗi 5xx: " + string.Join("; ", bad));
    }

    [Fact]
    public async Task Anonymous_ProtectedRoutes_RedirectToLogin()
    {
        using var f = new WebFactory();
        await SeedAsync(f);
        var c = f.NewClient();
        foreach (var u in new[] { "/Profile", "/Chat", "/Notification", "/CandidateAI", "/CV/Manage", "/Job/Saved", "/Job/Applied", "/Job/Posted", "/Ats/Board/1", "/Admin", "/AdminAudit", "/AdminUser" })
        {
            var r = await c.GetAsync(u);
            Assert.True(r.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden,
                $"{u} phải yêu cầu đăng nhập, nhận {(int)r.StatusCode}");
        }
    }

    [Fact]
    public async Task Candidate_Routes_NoServerError()
    {
        using var f = new WebFactory();
        await SeedAsync(f);
        var c = f.NewClient();
        await LoginAsync(c, "/Account/Login", "vana@gmail.com");
        var bad = await HitAsync(c, new[]
        {
            "/", "/Job", "/Job/Detail/1", "/Job/Saved", "/Job/Applied", "/CV/Manage", "/CV/Create", "/CV/Templates", "/CV/View/1",
            "/Profile", "/Chat", "/Chat/UnreadCount", "/Notification", "/CandidateAI", "/CandidateAI/Top", "/CompanyDirectory", "/CompanyDirectory/Detail/1",
            "/Premium", "/Ats/MyInterviews", "/Blog", "/Tool/Salary"
        });
        Assert.True(bad.Count == 0, "Lỗi 5xx: " + string.Join("; ", bad));
    }

    [Fact]
    public async Task Employer_Routes_NoServerError()
    {
        using var f = new WebFactory();
        await SeedAsync(f);
        var c = f.NewClient();
        await LoginAsync(c, "/Account/EmployerLogin", "hr@fpt.com");
        var bad = await HitAsync(c, new[]
        {
            "/Job/Posted", "/Job/Create", "/Job/Edit/1", "/Job/Applicants/1", "/Job/Manage/1", "/Ats/Board/1", "/Ats/DashboardData",
            "/Ats/Export/1", "/Employer", "/Company/Profile", "/Chat", "/Notification", "/Profile", "/Premium", "/CompanyDirectory"
        });
        Assert.True(bad.Count == 0, "Lỗi 5xx: " + string.Join("; ", bad));
    }

    [Fact]
    public async Task Admin_Routes_NoServerError()
    {
        using var f = new WebFactory();
        await SeedAsync(f);
        var c = f.NewClient();
        await LoginAsync(c, "/AdminAccount/Login", "admin@jobmarket.com");
        var bad = await HitAsync(c, new[]
        {
            "/Admin", "/Admin/ChartData", "/AdminAudit", "/AdminExport", "/AdminUser", "/AdminCompany", "/AdminJob", "/AdminBlog",
            "/AdminBanner", "/AdminPartner", "/AdminMarketing", "/AdminReport", "/AdminRevenue"
        });
        Assert.True(bad.Count == 0, "Lỗi 5xx: " + string.Join("; ", bad));
    }
}
