using JobMarket.BLL.Services;
using JobMarket.DAL.Data;
using JobMarket.DAL.Repositories;
using JobMarket.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace JobMarket.Tests;

/// <summary>Tạo DbContext InMemory độc lập cho mỗi test và dựng sẵn các service.</summary>
public sealed class TestEnv : IDisposable
{
    public void Dispose() => Db.Dispose();
    public JobMarketDbContext Db { get; }
    public UserService Users { get; }
    public JobService Jobs { get; }
    public ApplicationService Apps { get; }
    public SavedJobService Saved { get; }
    public NotificationService Notifs { get; }

    public TestEnv()
    {
        var options = new DbContextOptionsBuilder<JobMarketDbContext>()
            .UseInMemoryDatabase("jm_" + Guid.NewGuid())
            .Options;
        Db = new JobMarketDbContext(options);

        var userRepo = new UserRepository(Db);
        var jobRepo = new JobRepository(Db);
        var companyRepo = new CompanyRepository(Db);
        var appRepo = new ApplicationRepository(Db);
        var savedRepo = new SavedJobRepository(Db);
        var notifRepo = new NotificationRepository(Db);

        Notifs = new NotificationService(notifRepo);
        var email = new EmailService(Options.Create(new EmailSettings()), NullLogger<EmailService>.Instance);
        Users = new UserService(userRepo, Notifs);
        Jobs = new JobService(jobRepo, companyRepo, appRepo, savedRepo);
        Apps = new ApplicationService(appRepo, Notifs, email);
        Saved = new SavedJobService(savedRepo);
    }

    public async Task<User> AddUserAsync(string name, string email, string role = "Candidate")
    {
        var u = new User { FullName = name, Email = email, PasswordHash = BCryptHelper.HashPassword("pw"), Role = role };
        Db.Users.Add(u);
        await Db.SaveChangesAsync();
        return u;
    }

    public async Task<Company> AddCompanyAsync(User owner, string name = "ACME")
    {
        var c = new Company { UserID = owner.UserID, CompanyName = name };
        Db.Companies.Add(c);
        await Db.SaveChangesAsync();
        return c;
    }

    public async Task<Job> AddJobAsync(Company company, string title = "Dev .NET", string status = "Active")
    {
        var j = new Job { CompanyID = company.CompanyID, Title = title, Status = status, SalaryText = "10 - 20 Triệu", Location = "Hà Nội" };
        Db.Jobs.Add(j);
        await Db.SaveChangesAsync();
        return j;
    }
}
