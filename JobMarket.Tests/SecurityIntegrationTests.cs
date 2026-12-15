using System.Net;
using System.Text.RegularExpressions;
using JobMarket.BLL.Services;
using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace JobMarket.Tests;

/// <summary>Khởi chạy toàn bộ website trong bộ nhớ (TestServer) với DB InMemory.</summary>
public sealed class WebFactory : WebApplicationFactory<Program>
{
    private readonly string _db = "web_" + Guid.NewGuid();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(s =>
        {
            s.RemoveAll<DbContextOptions<JobMarketDbContext>>();
            s.RemoveAll<IDbContextOptionsConfiguration<JobMarketDbContext>>();
            s.AddDbContext<JobMarketDbContext>(o => o.UseInMemoryDatabase(_db));
        });
    }

    public HttpClient NewClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        HandleCookies = true
    });

    public async Task<User> AddUserAsync(string email, string password, bool locked = false, string role = "Candidate")
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<JobMarketDbContext>();
        var u = new User
        {
            FullName = "Test", Email = email, Role = role, IsLocked = locked,
            PasswordHash = BCryptHelper.HashPassword(password)
        };
        db.Users.Add(u);
        await db.SaveChangesAsync();
        return u;
    }
}

public class SecurityIntegrationTests
{
    static readonly Regex TokenRx = new("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"", RegexOptions.Compiled);

    static async Task<string> GetLoginTokenAsync(HttpClient c)
    {
        var html = await (await c.GetAsync("/Account/Login")).Content.ReadAsStringAsync();
        var m = TokenRx.Match(html);
        Assert.True(m.Success, "Trang đăng nhập phải có antiforgery token");
        return m.Groups[1].Value;
    }

    static FormUrlEncodedContent LoginForm(string token, string email, string pw) => new(new Dictionary<string, string>
    {
        ["__RequestVerificationToken"] = token, ["Username"] = email, ["Password"] = pw
    });

    [Fact]
    public async Task LoginPage_HasSecurityHeaders()
    {
        using var f = new WebFactory();
        var r = await f.NewClient().GetAsync("/Account/Login");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("nosniff", r.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("SAMEORIGIN", r.Headers.GetValues("X-Frame-Options").Single());
    }

    [Fact]
    public async Task LoginPage_IssuesXsrfCookieForJavaScript()
    {
        using var f = new WebFactory();
        var r = await f.NewClient().GetAsync("/Account/Login");
        Assert.Contains(r.Headers.GetValues("Set-Cookie"), c => c.StartsWith("XSRF-TOKEN="));
    }

    [Fact]
    public async Task Login_PostWithoutAntiforgeryToken_IsRejected()
    {
        using var f = new WebFactory();
        var r = await f.NewClient().PostAsync("/Account/Login", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["Username"] = "a@b.vn", ["Password"] = "x" }));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Login_ValidCredentials_SetsHardenedAuthCookie()
    {
        using var f = new WebFactory();
        await f.AddUserAsync("ok@test.vn", "secret1");
        var c = f.NewClient();
        var token = await GetLoginTokenAsync(c);
        var r = await c.PostAsync("/Account/Login", LoginForm(token, "ok@test.vn", "secret1"));
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        var auth = r.Headers.GetValues("Set-Cookie").Single(x => x.StartsWith("JobMarket.Auth="));
        Assert.Contains("httponly", auth, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", auth, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_WrongPassword_DoesNotSignIn()
    {
        using var f = new WebFactory();
        await f.AddUserAsync("ok@test.vn", "secret1");
        var c = f.NewClient();
        var token = await GetLoginTokenAsync(c);
        var r = await c.PostAsync("/Account/Login", LoginForm(token, "ok@test.vn", "wrong"));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.False(r.Headers.TryGetValues("Set-Cookie", out var cookies) && cookies.Any(x => x.StartsWith("JobMarket.Auth=")));
    }

    [Fact]
    public async Task Login_LockedAccount_DoesNotSignIn()
    {
        using var f = new WebFactory();
        await f.AddUserAsync("locked@test.vn", "secret1", locked: true);
        var c = f.NewClient();
        var token = await GetLoginTokenAsync(c);
        var r = await c.PostAsync("/Account/Login", LoginForm(token, "locked@test.vn", "secret1"));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.False(r.Headers.TryGetValues("Set-Cookie", out var cookies) && cookies.Any(x => x.StartsWith("JobMarket.Auth=")));
    }

    [Fact]
    public async Task Login_BruteForce_IsRateLimited()
    {
        using var f = new WebFactory();
        var c = f.NewClient();
        var token = await GetLoginTokenAsync(c);
        HttpStatusCode last = HttpStatusCode.OK;
        for (int i = 0; i < 14; i++)
        {
            var r = await c.PostAsync("/Account/Login", LoginForm(token, "x@test.vn", "bad" + i));
            last = r.StatusCode;
            if (last == HttpStatusCode.TooManyRequests) break;
        }
        Assert.Equal(HttpStatusCode.TooManyRequests, last);
    }

    [Fact]
    public async Task ForgotPassword_IsRateLimitedAfter5Requests()
    {
        using var f = new WebFactory();
        var c = f.NewClient();
        var html = await (await c.GetAsync("/Account/ForgotPassword")).Content.ReadAsStringAsync();
        var token = TokenRx.Match(html).Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(token));
        HttpStatusCode last = HttpStatusCode.OK;
        for (int i = 0; i < 8; i++)
        {
            var r = await c.PostAsync("/Account/ForgotPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            { ["__RequestVerificationToken"] = token, ["Email"] = "nobody@test.vn" }));
            last = r.StatusCode;
            if (last == HttpStatusCode.TooManyRequests) break;
        }
        Assert.Equal(HttpStatusCode.TooManyRequests, last);
    }

    [Theory]
    [InlineData("/CV/Save")]
    [InlineData("/CV/Upload")]
    [InlineData("/Job/ToggleSave")]
    [InlineData("/Job/Apply")]
    [InlineData("/Premium/Upgrade")]
    public async Task ProtectedPost_Anonymous_IsNotAccessible(string url)
    {
        using var f = new WebFactory();
        var r = await f.NewClient().PostAsync(url, new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));
        // Chưa đăng nhập: chuyển hướng đăng nhập (302) hoặc bị từ chối - không bao giờ 200
        Assert.NotEqual(HttpStatusCode.OK, r.StatusCode);
    }

    // Hồi quy: cookie XSRF-TOKEN phải được cấp SAU UseAuthentication, nếu không token gắn với user ẩn danh
    // và mọi POST AJAX của người dùng đã đăng nhập bị 400.
    static async Task<(HttpClient client, string xsrf, int jobId)> LoggedInCandidateAsync(WebFactory f)
    {
        await SmokeRouteTests.SeedAsync(f);
        int jobId;
        using (var scope = f.Services.CreateScope())
            jobId = scope.ServiceProvider.GetRequiredService<JobMarket.DAL.Data.JobMarketDbContext>().Jobs.First(j => j.Status == "Active").JobID;
        var c = f.NewClient();
        await SmokeRouteTests.LoginAsync(c, "/Account/Login", "vana@gmail.com");
        var page = await c.GetAsync($"/Job/Detail/{jobId}");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var xsrf = page.Headers.GetValues("Set-Cookie").First(x => x.StartsWith("XSRF-TOKEN="));
        var token = Uri.UnescapeDataString(xsrf.Split(';')[0].Substring("XSRF-TOKEN=".Length));
        return (c, token, jobId);
    }

    [Fact]
    public async Task LoggedIn_AjaxPostWithXsrfHeader_IsAccepted()
    {
        using var f = new WebFactory();
        var (c, token, jobId) = await LoggedInCandidateAsync(f);
        var req = new HttpRequestMessage(HttpMethod.Post, "/Job/ToggleSave")
        { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["id"] = jobId.ToString() }) };
        req.Headers.Add("RequestVerificationToken", token);
        var r = await c.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
    }

    [Fact]
    public async Task LoggedIn_AjaxPostWithoutToken_IsRejected()
    {
        using var f = new WebFactory();
        var (c, _, jobId) = await LoggedInCandidateAsync(f);
        var r = await c.PostAsync("/Job/ToggleSave",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["id"] = jobId.ToString() }));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task LoggedIn_AjaxPostWithForgedToken_IsRejected()
    {
        using var f = new WebFactory();
        var (c, _, jobId) = await LoggedInCandidateAsync(f);
        var req = new HttpRequestMessage(HttpMethod.Post, "/Job/ToggleSave")
        { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["id"] = jobId.ToString() }) };
        req.Headers.Add("RequestVerificationToken", "forged-token");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.SendAsync(req)).StatusCode);
    }

    [Fact]
    public async Task PublicPages_Respond()
    {
        using var f = new WebFactory();
        var c = f.NewClient();
        foreach (var url in new[] { "/Account/Login", "/Account/Register", "/Account/ForgotPassword" })
            Assert.Equal(HttpStatusCode.OK, (await c.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task AdminArea_Anonymous_IsRedirectedOrDenied()
    {
        using var f = new WebFactory();
        var r = await f.NewClient().GetAsync("/Admin");
        Assert.True(r.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden);
    }
}
