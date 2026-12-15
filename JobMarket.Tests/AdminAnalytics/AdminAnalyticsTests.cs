using System.Reflection;
using System.Security.Claims;
using System.Text;
using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using JobMarket.Web.Controllers;
using JobMarket.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Tests.AdminAnalytics;

public class AdminAnalyticsTests
{
    static JobMarketDbContext NewDb() =>
        new(new DbContextOptionsBuilder<JobMarketDbContext>().UseInMemoryDatabase("aa_" + Guid.NewGuid()).Options);

    static AuditService NewAudit(JobMarketDbContext db, string? userId = null, string? name = null, string? ip = null)
    {
        var ctx = new DefaultHttpContext();
        if (userId != null)
            ctx.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("UserID", userId), new Claim(ClaimTypes.Name, name ?? "admin@t.vn") }, "test"));
        if (ip != null) ctx.Connection.RemoteIpAddress = System.Net.IPAddress.Parse(ip);
        return new AuditService(db, new HttpContextAccessor { HttpContext = ctx });
    }

    static string Text(FileContentResult f) => Encoding.UTF8.GetString(f.FileContents);

    // ---------- AuditService ----------
    [Fact]
    public async Task Audit_Log_StoresUserIpAndFields()
    {
        var db = NewDb();
        await NewAudit(db, "7", "a@t.vn", "10.0.0.5").LogAsync("Khóa user", "User", "UserID=3");
        var l = db.AuditLogs.Single();
        Assert.Equal(7, l.UserID); Assert.Equal("a@t.vn", l.UserName);
        Assert.Equal("Khóa user", l.Action); Assert.Equal("User", l.Entity);
        Assert.Equal("10.0.0.5", l.IP);
    }

    [Fact]
    public async Task Audit_Log_Anonymous_UserNull()
    {
        var db = NewDb();
        await NewAudit(db).LogAsync("X");
        Assert.Null(db.AuditLogs.Single().UserID);
    }

    [Fact]
    public async Task Audit_Log_NoHttpContext_DoesNotThrow()
    {
        var db = NewDb();
        var svc = new AuditService(db, new HttpContextAccessor());
        await svc.LogAsync("Y", "E", "d");
        Assert.Single(db.AuditLogs);
    }

    [Fact]
    public async Task Audit_Log_TruncatesLongValues()
    {
        var db = NewDb();
        await NewAudit(db).LogAsync(new string('a', 500), new string('b', 500), new string('c', 5000));
        var l = db.AuditLogs.Single();
        Assert.Equal(100, l.Action.Length); Assert.Equal(100, l.Entity!.Length); Assert.Equal(1000, l.Details!.Length);
    }

    [Fact]
    public async Task Audit_Log_InvalidUserIdClaim_Ignored()
    {
        var db = NewDb();
        await NewAudit(db, "abc").LogAsync("Z");
        Assert.Null(db.AuditLogs.Single().UserID);
    }

    [Fact]
    public async Task Audit_Log_DbFailure_Swallowed()
    {
        var db = NewDb();
        var svc = NewAudit(db);
        await db.DisposeAsync();
        var ex = await Record.ExceptionAsync(() => svc.LogAsync("fail"));
        Assert.Null(ex);
    }

    [Fact]
    public async Task Audit_Log_NullEntityDetails_Ok()
    {
        var db = NewDb();
        await NewAudit(db).LogAsync("A", null, null);
        Assert.Null(db.AuditLogs.Single().Details);
    }

    // ---------- Authorization ----------
    [Theory]
    [InlineData(typeof(AdminController))]
    [InlineData(typeof(AdminAuditController))]
    [InlineData(typeof(AdminExportController))]
    public void Controllers_RequireAdminRole(Type t)
    {
        var a = t.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(a);
        var roles = (a!.Roles ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Contains("Admin", roles);
        Assert.All(roles, r => Assert.True(JobMarket.Web.Services.AdminRbac.IsAdminPortalRole(r)));
    }

    // ---------- Audit controller ----------
    static async Task<JobMarketDbContext> SeedLogs()
    {
        var db = NewDb();
        var now = DateTime.Now;
        db.AuditLogs.AddRange(
            new AuditLog { Action = "Duyệt tin", Entity = "Job", UserName = "admin", Details = "JobID=1", IP = "1.1.1.1", CreatedAt = now.AddDays(-2) },
            new AuditLog { Action = "Khóa tài khoản", Entity = "User", UserName = "boss", Details = "Email=x@y", IP = "2.2.2.2", CreatedAt = now.AddDays(-1) },
            new AuditLog { Action = "Duyệt tin", Entity = "Job", UserName = "admin", Details = "JobID=2", IP = "1.1.1.1", CreatedAt = now });
        await db.SaveChangesAsync();
        return db;
    }

    [Fact]
    public async Task AuditIndex_NoFilter_ReturnsAllNewestFirst()
    {
        var c = new AdminAuditController(await SeedLogs());
        var m = Assert.IsType<List<AuditLog>>(Assert.IsType<ViewResult>(await c.Index(null, null, null, null)).Model);
        Assert.Equal(3, m.Count);
        Assert.Equal("JobID=2", m[0].Details);
    }

    [Fact]
    public async Task AuditIndex_FilterByAction()
    {
        var c = new AdminAuditController(await SeedLogs());
        var m = (List<AuditLog>)((ViewResult)await c.Index(null, "Duyệt tin", null, null)).Model!;
        Assert.Equal(2, m.Count);
    }

    [Fact]
    public async Task AuditIndex_SearchKeyword()
    {
        var c = new AdminAuditController(await SeedLogs());
        var m = (List<AuditLog>)((ViewResult)await c.Index("boss", null, null, null)).Model!;
        Assert.Single(m);
        m = (List<AuditLog>)((ViewResult)await c.Index("2.2.2", null, null, null)).Model!;
        Assert.Single(m);
    }

    [Fact]
    public async Task AuditIndex_DateRange_Inclusive()
    {
        var c = new AdminAuditController(await SeedLogs());
        var d = DateTime.Now.AddDays(-1);
        var m = (List<AuditLog>)((ViewResult)await c.Index(null, null, d, d)).Model!;
        Assert.Single(m);
    }

    [Fact]
    public async Task AuditIndex_NoMatch_Empty()
    {
        var c = new AdminAuditController(await SeedLogs());
        var m = (List<AuditLog>)((ViewResult)await c.Index("không-tồn-tại", null, null, null)).Model!;
        Assert.Empty(m);
    }

    [Fact]
    public async Task AuditIndex_PageNegative_TreatedAsFirst()
    {
        var c = new AdminAuditController(await SeedLogs());
        var r = (ViewResult)await c.Index(null, null, null, null, -5);
        Assert.Equal(1, r.ViewData["Page"]);
        Assert.Equal(1, r.ViewData["TotalPages"]);
    }

    [Fact]
    public async Task AuditIndex_Paging_20PerPage()
    {
        var db = NewDb();
        for (int i = 0; i < 45; i++) db.AuditLogs.Add(new AuditLog { Action = "A" });
        await db.SaveChangesAsync();
        var c = new AdminAuditController(db);
        var r = (ViewResult)await c.Index(null, null, null, null, 3);
        Assert.Equal(3, r.ViewData["TotalPages"]);
        Assert.Equal(5, ((List<AuditLog>)r.Model!).Count);
    }

    [Fact]
    public async Task AuditExport_CsvWithBomAndHeader()
    {
        var c = new AdminAuditController(await SeedLogs());
        var f = Assert.IsType<FileContentResult>(await c.Export(null, null, null, null));
        Assert.StartsWith("text/csv", f.ContentType);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, f.FileContents.Take(3).ToArray());
        Assert.Contains("Hành động", Text(f));
        Assert.Equal(4, Text(f).Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
    }

    [Fact]
    public async Task AuditExport_RespectsFilter()
    {
        var c = new AdminAuditController(await SeedLogs());
        var f = (FileContentResult)await c.Export(null, "Khóa tài khoản", null, null);
        Assert.Equal(2, Text(f).Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
    }

    // ---------- CSV util ----------
    [Fact]
    public void Csv_EscapesQuotes()
    {
        var s = Encoding.UTF8.GetString(CsvUtil.Build(new[] { "h" }, new[] { new object?[] { "a\"b,c" } }));
        Assert.Contains("\"a\"\"b,c\"", s);
    }

    [Theory]
    [InlineData("=SUM(A1)")]
    [InlineData("+1")]
    [InlineData("-1")]
    [InlineData("@cmd")]
    public void Csv_NeutralizesFormulaInjection(string input)
    {
        Assert.Equal("\"'" + input + "\"", CsvUtil.Cell(input));
    }

    [Fact]
    public void Csv_NullAndDateAndDecimal()
    {
        Assert.Equal("\"\"", CsvUtil.Cell(null));
        Assert.Equal("\"2026-01-02 03:04:05\"", CsvUtil.Cell(new DateTime(2026, 1, 2, 3, 4, 5)));
        Assert.Equal("\"1500.5\"", CsvUtil.Cell(1500.50m));
    }

    // ---------- Export controller ----------
    static async Task<(JobMarketDbContext db, AdminExportController c)> ExportEnv()
    {
        var db = NewDb();
        var u = new User { FullName = "Ứng viên A", Email = "a@t.vn", PasswordHash = "x", Role = "Candidate", CreatedAt = DateTime.Now.AddDays(-3) };
        var e = new User { FullName = "=HR", Email = "hr@t.vn", PasswordHash = "x", Role = "Employer", CreatedAt = DateTime.Now };
        db.Users.AddRange(u, e);
        var plan = new SubscriptionPlan { Name = "VIP", Price = 100000, DurationDays = 30 };
        db.SubscriptionPlans.Add(plan);
        await db.SaveChangesAsync();
        db.Transactions.AddRange(
            new Transaction { UserID = u.UserID, PlanID = plan.PlanID, Amount = 100000, Status = "Completed", CreatedAt = DateTime.Now },
            new Transaction { UserID = u.UserID, PlanID = plan.PlanID, Amount = 50000, Status = "Failed", CreatedAt = DateTime.Now },
            new Transaction { UserID = u.UserID, PlanID = plan.PlanID, Amount = 200000, Status = "Completed", CreatedAt = DateTime.Now.AddDays(-40) });
        await db.SaveChangesAsync();
        return (db, new AdminExportController(db, NewAudit(db, "1")));
    }

    [Fact]
    public async Task ExportRevenue_TotalOnlyCompleted()
    {
        var (_, c) = await ExportEnv();
        var t = Text((FileContentResult)await c.Revenue(null, null));
        Assert.Contains("TỔNG (Completed)\",\"300000\"", t);
    }

    [Fact]
    public async Task ExportRevenue_DateFilter()
    {
        var (_, c) = await ExportEnv();
        var t = Text((FileContentResult)await c.Revenue(DateTime.Now.AddDays(-5), DateTime.Now));
        Assert.Contains("\"100000\"", t);
        Assert.DoesNotContain("200000", t);
    }

    [Fact]
    public async Task ExportRevenue_Empty_StillHasHeaderAndZeroTotal()
    {
        var c = new AdminExportController(NewDb(), NewAudit(NewDb()));
        var t = Text((FileContentResult)await c.Revenue(null, null));
        Assert.Contains("Mã GD", t);
        Assert.Contains("\"0\"", t);
    }

    [Fact]
    public async Task ExportRevenue_WritesAuditLog()
    {
        var (db, c) = await ExportEnv();
        await c.Revenue(null, null);
        Assert.Contains(db.AuditLogs, l => l.Action == "Xuất báo cáo doanh thu");
    }

    [Fact]
    public async Task ExportUsers_RoleFilter()
    {
        var (_, c) = await ExportEnv();
        var t = Text((FileContentResult)await c.Users("Candidate", null, null));
        Assert.Contains("a@t.vn", t);
        Assert.DoesNotContain("hr@t.vn", t);
    }

    [Fact]
    public async Task ExportUsers_FormulaNameNeutralized()
    {
        var (_, c) = await ExportEnv();
        var t = Text((FileContentResult)await c.Users(null, null, null));
        Assert.Contains("\"'=HR\"", t);
    }

    [Fact]
    public async Task ExportUsers_UnknownRole_OnlyHeader()
    {
        var (_, c) = await ExportEnv();
        var t = Text((FileContentResult)await c.Users("Nope", null, null));
        Assert.Single(t.Split('\n', StringSplitOptions.RemoveEmptyEntries));
    }

    // ---------- Dashboard ----------
    [Fact]
    public async Task Dashboard_EmptyDb_NoCrash_ZeroKpis()
    {
        var c = new AdminController(NewDb());
        var r = Assert.IsType<ViewResult>(await c.Index());
        Assert.Equal(0, r.ViewData["UsersNow"]);
        Assert.Equal(0m, r.ViewData["RevNow"]);
        Assert.NotNull(r.ViewData["ChartData"]);
    }

    [Fact]
    public async Task Dashboard_Kpis_CountRecentAndRevenue()
    {
        var (db, _) = await ExportEnv();
        var r = (ViewResult)await new AdminController(db).Index();
        Assert.Equal(2, r.ViewData["UsersNow"]);
        Assert.Equal(100000m, r.ViewData["RevNow"]);
        Assert.Equal(300000m, r.ViewData["RevTotal"]);
    }

    [Fact]
    public async Task Dashboard_ChartData_IsValidJsonWith30Days()
    {
        var (db, _) = await ExportEnv();
        var r = (ViewResult)await new AdminController(db).Index();
        using var doc = System.Text.Json.JsonDocument.Parse((string)r.ViewData["ChartData"]!);
        Assert.Equal(30, doc.RootElement.GetProperty("growth").GetProperty("labels").GetArrayLength());
        Assert.Equal(2, doc.RootElement.GetProperty("roles").GetProperty("values").GetArrayLength());
    }

    [Fact]
    public async Task Dashboard_PendingCounters()
    {
        var db = NewDb();
        var hr = new User { FullName = "h", Email = "h@t", PasswordHash = "x", Role = "Employer" };
        db.Users.Add(hr); await db.SaveChangesAsync();
        var co = new Company { UserID = hr.UserID, CompanyName = "C", IsVerified = false };
        db.Companies.Add(co); await db.SaveChangesAsync();
        db.Jobs.Add(new Job { CompanyID = co.CompanyID, Title = "t", Status = "Pending" });
        await db.SaveChangesAsync();
        var r = (ViewResult)await new AdminController(db).Index();
        Assert.Equal(1, r.ViewData["PendingJobs"]);
        Assert.Equal(1, r.ViewData["PendingCompanies"]);
    }
}
