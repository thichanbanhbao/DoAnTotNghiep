using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using JobMarket.DAL.Data;
using JobMarket.DAL.Repositories;
using JobMarket.BLL.Services;
using JobMarket.Web.Services;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.AddServerHeader = false;
});

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();

// Cấu hình Entity Framework Core - SQL Server
builder.Services.AddDbContext<JobMarketDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Đăng ký Repositories (DAL)
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<JobRepository>();
builder.Services.AddScoped<ApplicationRepository>();
builder.Services.AddScoped<SavedJobRepository>();
builder.Services.AddScoped<CompanyRepository>();
builder.Services.AddScoped<NotificationRepository>();

// Cấu hình EmailSettings & Đăng ký EmailService
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddScoped<EmailService>();

// Đăng ký Services (BLL)
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<JobService>();
builder.Services.AddScoped<ApplicationService>();
builder.Services.AddScoped<SavedJobService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<AIService>();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<CandidateAIService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuditService>();

// Cấu hình Cookie Authentication + OAuth2 (Google / Facebook nếu đã cấu hình key)
var authBuilder = builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.Events.OnRedirectToLogin = ctx =>
        {
            var path = ctx.Request.Path;
            var loginUrl = path.StartsWithSegments("/Admin") || path.Value?.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase) == true
                ? "/AdminAccount/Login"
                : "/Account/Login";
            var returnUrl = Uri.EscapeDataString(path + ctx.Request.QueryString);
            ctx.Response.Redirect($"{loginUrl}?ReturnUrl={returnUrl}");
            return Task.CompletedTask;
        };
    });

static Task HandleOAuthRemoteFailure(Microsoft.AspNetCore.Authentication.RemoteFailureContext ctx)
{
    ctx.HandleResponse();
    ctx.Response.Redirect("/Account/ExternalLoginCallback?remoteError=cancelled");
    return Task.CompletedTask;
}

var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    authBuilder.AddGoogle(options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.Events.OnRemoteFailure = HandleOAuthRemoteFailure;
    });
}

var fbAppId = builder.Configuration["Authentication:Facebook:AppId"];
var fbAppSecret = builder.Configuration["Authentication:Facebook:AppSecret"];
if (!string.IsNullOrWhiteSpace(fbAppId) && !string.IsNullOrWhiteSpace(fbAppSecret))
{
    authBuilder.AddFacebook(options =>
    {
        options.AppId = fbAppId;
        options.AppSecret = fbAppSecret;
        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.Events.OnRemoteFailure = HandleOAuthRemoteFailure;
    });
}

// [quality-docs] CSRF toàn cục, cookie HttpOnly/SameSite/Secure, rate limit, header bảo mật
builder.Services.AddJobMarketSecurity(builder.Environment);
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o => o.MultipartBodyLengthLimit = 20 * 1024 * 1024);

var app = builder.Build();

// Tự động Migrate database khi khởi chạy
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<JobMarketDbContext>();
    try
    {
        db.Database.Migrate(); // Áp dụng các migration mới nhất
    }
    catch { }

    // Đảm bảo cột Username tồn tại trên bảng Users & TxnRef trên bảng Transactions + Seed thêm ngành nghề
    try
    {
        db.Database.ExecuteSqlRaw(@"
            IF COL_LENGTH('Users', 'Username') IS NULL
                ALTER TABLE Users ADD Username nvarchar(50) NULL;
            IF COL_LENGTH('Transactions', 'TxnRef') IS NULL
                ALTER TABLE Transactions ADD TxnRef nvarchar(100) NULL;
            IF OBJECT_ID('Categories', 'U') IS NOT NULL
            BEGIN
                INSERT INTO Categories (CategoryName, IconClass)
                SELECT v.Name, v.Icon
                FROM (VALUES
                    (N'Hành chính / Nhân sự', 'fas fa-users-cog'),
                    (N'Thiết kế đồ họa / UI-UX', 'fas fa-palette'),
                    (N'Tài chính / Ngân hàng', 'fas fa-university'),
                    (N'Logistics / Xuất nhập khẩu', 'fas fa-shipping-fast'),
                    (N'Chăm sóc khách hàng', 'fas fa-headset'),
                    (N'Giáo dục / Đào tạo', 'fas fa-graduation-cap'),
                    (N'Y tế / Dược phẩm', 'fas fa-heartbeat'),
                    (N'Xây dựng / Kiến trúc', 'fas fa-hard-hat'),
                    (N'Sản xuất / Vận hành', 'fas fa-industry'),
                    (N'Du lịch / Nhà hàng - Khách sạn', 'fas fa-concierge-bell'),
                    (N'Luật / Pháp lý', 'fas fa-balance-scale'),
                    (N'Bất động sản', 'fas fa-building')
                ) AS v(Name, Icon)
                WHERE NOT EXISTS (SELECT 1 FROM Categories c WHERE c.CategoryName = v.Name);
            END");
    }
    catch { }

    // Đảm bảo bảng JobReports luôn tồn tại trong SQL Server
    try
    {
        db.Database.ExecuteSqlRaw(@"
            IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'JobReports')
            BEGIN
                CREATE TABLE JobReports (
                    ReportID INT IDENTITY(1,1) PRIMARY KEY,
                    JobID INT NOT NULL,
                    UserID INT NOT NULL,
                    Reason NVARCHAR(255) NOT NULL,
                    Details NVARCHAR(1000) NULL,
                    Status NVARCHAR(50) DEFAULT 'Pending',
                    CreatedAt DATETIME DEFAULT GETDATE(),
                    CONSTRAINT FK_JobReports_Jobs FOREIGN KEY (JobID) REFERENCES Jobs(JobID) ON DELETE CASCADE,
                    CONSTRAINT FK_JobReports_Users FOREIGN KEY (UserID) REFERENCES Users(UserID)
                );
            END
        ");
    }
    catch (Exception ex)
    {
        Console.WriteLine("Error verifying JobReports table: " + ex.Message);
    }

    // Bảng InterviewSchedules (employer-ats)
    try
    {
        db.Database.ExecuteSqlRaw(@"
            IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'InterviewSchedules')
            BEGIN
                CREATE TABLE InterviewSchedules (
                    InterviewScheduleID INT IDENTITY(1,1) PRIMARY KEY,
                    ApplicationID INT NOT NULL,
                    ScheduledAt DATETIME NOT NULL,
                    Mode NVARCHAR(20) NOT NULL DEFAULT 'Online',
                    LocationOrLink NVARCHAR(500) NULL,
                    Note NVARCHAR(1000) NULL,
                    Status NVARCHAR(20) NOT NULL DEFAULT 'Scheduled',
                    CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
                    CONSTRAINT FK_InterviewSchedules_Applications FOREIGN KEY (ApplicationID) REFERENCES Applications(ApplicationID) ON DELETE CASCADE
                );
                CREATE INDEX IX_InterviewSchedules_ApplicationID ON InterviewSchedules(ApplicationID);
            END
        ");
    }
    catch (Exception ex)
    {
        Console.WriteLine("Error verifying InterviewSchedules table: " + ex.Message);
    }

    // Bảng AuditLogs (admin-analytics)
    try
    {
        db.Database.ExecuteSqlRaw(@"
            IF COL_LENGTH('Resumes', 'IsPublic') IS NULL
                ALTER TABLE Resumes ADD IsPublic BIT NOT NULL DEFAULT 1;
            IF COL_LENGTH('Resumes', 'BoostedUntil') IS NULL
                ALTER TABLE Resumes ADD BoostedUntil DATETIME2 NULL;
            IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ResumeViews')
            BEGIN
                CREATE TABLE ResumeViews (
                    ResumeViewID INT IDENTITY(1,1) PRIMARY KEY,
                    ResumeID INT NOT NULL,
                    ViewerUserID INT NOT NULL,
                    CompanyName NVARCHAR(180) NOT NULL,
                    ViewedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
                    CONSTRAINT FK_ResumeViews_Resumes FOREIGN KEY (ResumeID) REFERENCES Resumes(ResumeID) ON DELETE CASCADE
                );
                CREATE INDEX IX_ResumeViews_Resume ON ResumeViews(ResumeID, ViewedAt DESC);
            END
            IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'CandidateAchievements')
            BEGIN
                CREATE TABLE CandidateAchievements (
                    AchievementID INT IDENTITY(1,1) PRIMARY KEY,
                    UserID INT NOT NULL,
                    Title NVARCHAR(150) NOT NULL,
                    Issuer NVARCHAR(120) NOT NULL DEFAULT '',
                    Year NVARCHAR(20) NOT NULL DEFAULT '',
                    BadgeIcon NVARCHAR(40) NOT NULL DEFAULT 'fa-trophy',
                    CreatedAt DATETIME2 NOT NULL DEFAULT GETDATE(),
                    CONSTRAINT FK_CandidateAchievements_Users FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
                );
                CREATE INDEX IX_CandidateAchievements_User ON CandidateAchievements(UserID);
            END
            IF COL_LENGTH('CandidateAchievements', 'ProofImageUrl') IS NULL
                ALTER TABLE CandidateAchievements ADD ProofImageUrl NVARCHAR(300) NULL;
            IF COL_LENGTH('CandidateAchievements', 'ProofLink') IS NULL
                ALTER TABLE CandidateAchievements ADD ProofLink NVARCHAR(400) NULL;
            IF COL_LENGTH('Users', 'ProfileThemeJson') IS NULL
                ALTER TABLE Users ADD ProfileThemeJson NVARCHAR(1000) NULL;
            IF COL_LENGTH('Users', 'ContactEmail') IS NULL
                ALTER TABLE Users ADD ContactEmail NVARCHAR(150) NULL;
            IF COL_LENGTH('Users', 'ContactPhone') IS NULL
                ALTER TABLE Users ADD ContactPhone NVARCHAR(20) NULL;
            IF COL_LENGTH('Users', 'Bio') IS NULL
                ALTER TABLE Users ADD Bio NVARCHAR(600) NULL;
            IF COL_LENGTH('Applications', 'IsAutoApplied') IS NULL
                ALTER TABLE Applications ADD IsAutoApplied BIT NOT NULL DEFAULT 0;
            IF COL_LENGTH('CandidateAchievements', 'ProofImageUrl') IS NOT NULL
                ALTER TABLE CandidateAchievements ALTER COLUMN ProofImageUrl NVARCHAR(1200) NULL;
        ");
    }
    catch (Exception ex)
    {
        Console.WriteLine("Error verifying Resume/Achievement tables: " + ex.Message);
    }

    try
    {
        db.Database.ExecuteSqlRaw(@"
            IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AuditLogs')
            BEGIN
                CREATE TABLE AuditLogs (
                    AuditLogID INT IDENTITY(1,1) PRIMARY KEY,
                    UserID INT NULL,
                    UserName NVARCHAR(150) NULL,
                    Action NVARCHAR(100) NOT NULL,
                    Entity NVARCHAR(100) NULL,
                    Details NVARCHAR(1000) NULL,
                    IP NVARCHAR(64) NULL,
                    CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
                );
                CREATE INDEX IX_AuditLogs_CreatedAt ON AuditLogs(CreatedAt DESC);
            END
        ");
    }
    catch (Exception ex)
    {
        Console.WriteLine("Error verifying AuditLogs table: " + ex.Message);
    }
    // Bảng ChatMessages (community)
    try
    {
        db.Database.ExecuteSqlRaw(@"
            IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ChatMessages')
            BEGIN
                CREATE TABLE ChatMessages (
                    ChatMessageID INT IDENTITY(1,1) PRIMARY KEY,
                    SenderID INT NOT NULL,
                    ReceiverID INT NOT NULL,
                    ApplicationID INT NULL,
                    JobID INT NULL,
                    Content NVARCHAR(2000) NOT NULL,
                    SentAt DATETIME NOT NULL DEFAULT GETDATE(),
                    IsRead BIT NOT NULL DEFAULT 0
                );
                CREATE INDEX IX_ChatMessages_Receiver ON ChatMessages(ReceiverID, IsRead);
                CREATE INDEX IX_ChatMessages_Pair ON ChatMessages(SenderID, ReceiverID, SentAt);
            END
        ");
    }
    catch (Exception ex)
    {
        Console.WriteLine("Error verifying ChatMessages table: " + ex.Message);
    }

    // Cột/bảng bổ sung phiên 2 (community): đính kèm chat, email tin nhắn, đánh giá công ty
    try
    {
        db.Database.ExecuteSqlRaw(@"
            IF COL_LENGTH('ChatMessages','AttachmentUrl') IS NULL ALTER TABLE ChatMessages ADD AttachmentUrl NVARCHAR(255) NULL;
            IF COL_LENGTH('ChatMessages','AttachmentName') IS NULL ALTER TABLE ChatMessages ADD AttachmentName NVARCHAR(100) NULL;
            IF COL_LENGTH('Users','NotifyChatEmail') IS NULL ALTER TABLE Users ADD NotifyChatEmail BIT NOT NULL CONSTRAINT DF_Users_NotifyChatEmail DEFAULT 0;
            IF COL_LENGTH('Jobs','Experience') IS NULL ALTER TABLE Jobs ADD Experience NVARCHAR(50) NULL;
            IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'SupportTickets')
            BEGIN
                CREATE TABLE SupportTickets (
                    TicketID INT IDENTITY(1,1) PRIMARY KEY,
                    UserID INT NULL,
                    FullName NVARCHAR(120) NOT NULL,
                    Email NVARCHAR(150) NOT NULL,
                    Category NVARCHAR(40) NOT NULL DEFAULT N'Hỗ trợ chung',
                    Subject NVARCHAR(200) NOT NULL,
                    Message NVARCHAR(2000) NOT NULL,
                    Status NVARCHAR(30) NOT NULL DEFAULT 'Open',
                    StaffReply NVARCHAR(2000) NULL,
                    CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
                    ResolvedAt DATETIME NULL
                );
                CREATE INDEX IX_SupportTickets_Status ON SupportTickets(Status, CreatedAt);
            END
            IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'JobAlerts')
            BEGIN
                CREATE TABLE JobAlerts (
                    AlertID INT IDENTITY(1,1) PRIMARY KEY,
                    UserID INT NOT NULL,
                    Keyword NVARCHAR(150) NULL,
                    Location NVARCHAR(100) NULL,
                    CategoryID INT NULL,
                    SalaryRange NVARCHAR(60) NULL,
                    IsActive BIT NOT NULL DEFAULT 1,
                    CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
                );
                CREATE INDEX IX_JobAlerts_User ON JobAlerts(UserID, IsActive);
            END
            IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'CompanyReviews')
            BEGIN
                CREATE TABLE CompanyReviews (
                    ReviewID INT IDENTITY(1,1) PRIMARY KEY,
                    CompanyID INT NOT NULL,
                    UserID INT NOT NULL,
                    Rating INT NOT NULL,
                    Comment NVARCHAR(1000) NULL,
                    Status NVARCHAR(20) NOT NULL DEFAULT 'Pending',
                    CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
                );
                CREATE INDEX IX_CompanyReviews_Company ON CompanyReviews(CompanyID, Status);
            END
        ");
    }
    catch (Exception ex)
    {
        Console.WriteLine("Error updating community schema: " + ex.Message);
    }

    // Seed tài khoản nhân sự nội bộ Admin RBAC (mật khẩu mặc định: 123456) trên DB thật nếu chưa tồn tại
    try
    {
        if (db.Database.IsRelational())
        {
            var staffSeeds = new (string Email, string FullName, string Role)[]
            {
                ("ketoan@jobmarket.com", "Nguyễn Minh Kế Toán", "Accountant"),
                ("content@jobmarket.com", "Trần Thảo Content", "Content"),
                ("mod@jobmarket.com", "Lê Văn Kiểm Duyệt", "Moderator"),
                ("cskh@jobmarket.com", "Phạm Lan CSKH", "Support")
            };
            foreach (var s in staffSeeds)
            {
                if (!db.Users.Any(u => u.Email == s.Email))
                {
                    db.Users.Add(new JobMarket.Models.Entities.User
                    {
                        Email = s.Email,
                        FullName = s.FullName,
                        Role = s.Role,
                        PasswordHash = JobMarket.DAL.Data.BCryptHelper.HashPassword("123456"),
                        IsLocked = false,
                        CreatedAt = DateTime.Now
                    });
                }
            }
            db.SaveChanges();

            if (!db.CompanyReviews.Any())
            {
                var cand = db.Users.FirstOrDefault(u => u.Role == "Candidate");
                var comp = db.Companies.FirstOrDefault();
                if (cand != null && comp != null)
                {
                    db.CompanyReviews.Add(new JobMarket.Models.Entities.CompanyReview
                    {
                        CompanyID = comp.CompanyID,
                        UserID = cand.UserID,
                        Rating = 5,
                        Comment = "Môi trường làm việc chuyên nghiệp, quy trình phỏng vấn nhanh gọn và minh bạch.",
                        Status = "Pending",
                        CreatedAt = DateTime.Now
                    });
                    db.SaveChanges();
                }
            }

            // Đảm bảo VNG Corporation có sẵn giấy phép KYC mẫu ở trạng thái chờ duyệt để demo Admin
            var vng = db.Companies.FirstOrDefault(c => !c.IsVerified && string.IsNullOrEmpty(c.BusinessLicenseUrl));
            if (vng != null)
            {
                vng.BusinessLicenseUrl = "/uploads/licenses/demo-kyc-license.svg";
                db.SaveChanges();
            }

            // Sửa các link giấy phép cũ bị mất file vật lý trên ổ đĩa (VD: FPT Software) về ảnh mẫu hợp lệ
            var brokenLicenseCompanies = db.Companies
                .Where(c => c.BusinessLicenseUrl != null && c.BusinessLicenseUrl.StartsWith("/uploads/"))
                .ToList();
            bool fixedBrokenLicense = false;
            foreach (var c in brokenLicenseCompanies)
            {
                var rel = c.BusinessLicenseUrl!.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                if (!File.Exists(Path.Combine(app.Environment.WebRootPath, rel)))
                {
                    c.BusinessLicenseUrl = "/uploads/licenses/demo-kyc-license.svg";
                    fixedBrokenLicense = true;
                }
            }
            if (fixedBrokenLicense) db.SaveChanges();

            // Đảm bảo có 1 tài khoản bị khóa + ticket yêu cầu mở khóa để demo CSKH / Kiểm duyệt
            var lockedDemo = db.Users.FirstOrDefault(u => u.Email == "demo.locked@jobmarket.com");
            if (lockedDemo == null)
            {
                lockedDemo = new JobMarket.Models.Entities.User
                {
                    Email = "demo.locked@jobmarket.com",
                    FullName = "Nguyễn Văn Tạm Khóa",
                    Role = "Candidate",
                    PasswordHash = JobMarket.DAL.Data.BCryptHelper.HashPassword("123456"),
                    IsLocked = true,
                    CreatedAt = DateTime.Now.AddDays(-2)
                };
                db.Users.Add(lockedDemo);
                db.SaveChanges();
            }
            if (!db.SupportTickets.Any(t => t.Email == "demo.locked@jobmarket.com" && t.Status == "Open"))
            {
                db.SupportTickets.Add(new JobMarket.Models.Entities.SupportTicket
                {
                    UserID = lockedDemo.UserID,
                    FullName = lockedDemo.FullName,
                    Email = lockedDemo.Email,
                    Category = "Mở khóa tài khoản",
                    Subject = "Xin hỗ trợ mở khóa tài khoản demo.locked@jobmarket.com",
                    Message = "Tài khoản của em bị khóa tạm thời, nhờ CSKH kiểm tra và mở khóa giúp ạ.",
                    Status = "Open",
                    CreatedAt = DateTime.Now.AddHours(-1)
                });
                db.SaveChanges();
            }

            if (!db.Jobs.Any(j => j.Status == "Pending"))
            {
                var firstComp = db.Companies.FirstOrDefault();
                var firstCat = db.Categories.FirstOrDefault();
                if (firstComp != null && firstCat != null)
                {
                    db.Jobs.Add(new JobMarket.Models.Entities.Job
                    {
                        CompanyID = firstComp.CompanyID,
                        CategoryID = firstCat.CategoryID,
                        Title = "Backend .NET Developer (Tin chờ duyệt mẫu)",
                        Location = "Hà Nội",
                        SalaryText = "20 - 30 Triệu",
                        SalaryMin = 20000000,
                        SalaryMax = 30000000,
                        JobType = "Toàn thời gian",
                        Experience = "1 - 3 năm",
                        Description = "<p>Phát triển API và hệ thống web trên nền tảng ASP.NET Core.</p>",
                        Requirements = "<p>Thành thạo C#, ASP.NET Core, SQL Server.</p>",
                        Benefits = "<p>Thưởng tháng 13, bảo hiểm đầy đủ.</p>",
                        Status = "Pending",
                        CreatedAt = DateTime.Now
                    });
                    db.SaveChanges();
                }
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine("Error seeding admin staff accounts: " + ex.Message);
    }
}

// Configure the HTTP request pipeline.
app.UseExceptionHandler("/Home/Error");
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseMiddleware<SourceProtectionMiddleware>();
app.UseRouting();

app.UseAuthentication();
// [quality-docs] rate limit + header + XSRF-TOKEN cookie — PHẢI đặt SAU UseAuthentication để token gắn đúng người dùng đăng nhập
app.UseJobMarketSecurity();
app.UseAuthorization();

app.MapStaticAssets();
app.MapHub<JobMarket.Web.Hubs.ChatHub>("/chatHub");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

// [quality-docs] cho phép WebApplicationFactory<Program> trong JobMarket.Tests
public partial class Program { }
