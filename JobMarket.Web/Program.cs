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
        options.Events.OnValidatePrincipal = async ctx =>
        {
            var uidClaim = ctx.Principal?.FindFirst("UserID")?.Value;
            if (int.TryParse(uidClaim, out int uid) && uid > 0)
            {
                var db = ctx.HttpContext.RequestServices.GetRequiredService<JobMarketDbContext>();
                var isLocked = await db.Users.AsNoTracking()
                    .Where(u => u.UserID == uid)
                    .Select(u => (bool?)u.IsLocked)
                    .FirstOrDefaultAsync();
                if (isLocked != false)
                {
                    ctx.RejectPrincipal();
                    await Microsoft.AspNetCore.Authentication.AuthenticationHttpContextExtensions.SignOutAsync(
                        ctx.HttpContext, CookieAuthenticationDefaults.AuthenticationScheme);
                }
            }
        };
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
            IF COL_LENGTH('Jobs', 'ViewCount') IS NULL
                ALTER TABLE Jobs ADD ViewCount int NOT NULL CONSTRAINT DF_Jobs_ViewCount DEFAULT(0);
            IF OBJECT_ID('CompanyFollowers', 'U') IS NULL
            BEGIN
                CREATE TABLE CompanyFollowers (
                    FollowerID int IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    UserID int NOT NULL,
                    CompanyID int NOT NULL,
                    CreatedAt datetime2 NOT NULL DEFAULT(GETDATE()),
                    CONSTRAINT UQ_CompanyFollowers_User_Company UNIQUE (UserID, CompanyID),
                    CONSTRAINT FK_CompanyFollowers_Users FOREIGN KEY (UserID) REFERENCES Users(UserID),
                    CONSTRAINT FK_CompanyFollowers_Companies FOREIGN KEY (CompanyID) REFERENCES Companies(CompanyID) ON DELETE CASCADE
                );
            END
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
            END

            IF OBJECT_ID('Jobs', 'U') IS NOT NULL AND OBJECT_ID('Categories', 'U') IS NOT NULL
            BEGIN
                DECLARE @CatIT INT = (SELECT TOP 1 CategoryID FROM Categories WHERE CategoryName = N'IT - Phần mềm');
                DECLARE @CatDesign INT = (SELECT TOP 1 CategoryID FROM Categories WHERE CategoryName = N'Thiết kế đồ họa / UI-UX');
                DECLARE @CatBanking INT = (SELECT TOP 1 CategoryID FROM Categories WHERE CategoryName = N'Tài chính / Ngân hàng');
                DECLARE @CatSales INT = (SELECT TOP 1 CategoryID FROM Categories WHERE CategoryName = N'Kinh doanh / Bán hàng');

                -- 1. Chuẩn hóa các công việc bị gán nhầm nhóm ngành từ dữ liệu seed cũ (khi mới có 4 ngành đầu)
                IF @CatIT IS NOT NULL
                BEGIN
                    UPDATE Jobs SET CategoryID = @CatIT
                    WHERE (Title LIKE N'%Data Analyst%' OR Title LIKE N'%Business Intelligence%' OR Title LIKE N'%Business Analyst%')
                      AND (CategoryID IS NULL OR CategoryID = @CatSales);

                    UPDATE Jobs SET CategoryID = @CatIT
                    WHERE CategoryID IS NULL
                      AND (Title LIKE N'%tester%' OR Title LIKE N'%QA%' OR Title LIKE N'%QC%'
                           OR Title LIKE N'%Python%' OR Title LIKE N'%Developer%' OR Title LIKE N'%Engineer%'
                           OR Title LIKE N'%.NET%' OR Title LIKE N'%Java%' OR Title LIKE N'%Frontend%' OR Title LIKE N'%Backend%');
                END

                IF @CatDesign IS NOT NULL
                BEGIN
                    UPDATE Jobs SET CategoryID = @CatDesign
                    WHERE (Title LIKE N'%UI/UX%' OR Title LIKE N'%UI-UX%' OR Title LIKE N'%Product Designer%' OR Title LIKE N'%Graphic Designer%')
                      AND (CategoryID IS NULL OR CategoryID <> @CatDesign);
                END

                IF @CatBanking IS NOT NULL
                BEGIN
                    UPDATE Jobs SET CategoryID = @CatBanking
                    WHERE (Title LIKE N'%Corporate RM%' OR Title LIKE N'%Tín dụng%' OR Title LIKE N'%Ngân hàng%')
                      AND (CategoryID IS NULL OR CategoryID = @CatSales);
                END

                -- Đảm bảo không còn bản ghi Job nào bị CategoryID = NULL
                IF @CatIT IS NOT NULL
                BEGIN
                    UPDATE Jobs SET CategoryID = @CatIT WHERE CategoryID IS NULL;
                END

                -- 2. Chuẩn hóa cột Experience cho các job seed cũ bị NULL để bộ lọc Kinh nghiệm khớp chính xác
                UPDATE Jobs SET Experience = N'3-5'
                WHERE Experience IS NULL AND (Title LIKE N'%Senior%' OR Title LIKE N'%Lead%' OR Title LIKE N'%Manager%' OR Requirements LIKE N'%3 năm%' OR Requirements LIKE N'%4 năm%' OR Requirements LIKE N'%3+ năm%');

                UPDATE Jobs SET Experience = N'Junior'
                WHERE Experience IS NULL AND (Title LIKE N'%Junior%' OR Title LIKE N'%Fresher%' OR Requirements LIKE N'%dưới 1 năm%');

                UPDATE Jobs SET Experience = N'1-2'
                WHERE Experience IS NULL;

                -- 3. Bổ sung việc làm mẫu chuẩn chuyên môn cho đầy đủ 16 nhóm ngành (idempotent theo Title)
                DECLARE @DefaultCo INT = (SELECT TOP 1 CompanyID FROM Companies ORDER BY CompanyID);
                IF @DefaultCo IS NOT NULL
                BEGIN
                    DECLARE @CoFpt INT = ISNULL((SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%FPT%'), @DefaultCo);
                    DECLARE @CoViettel INT = ISNULL((SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%Viettel%'), @DefaultCo);
                    DECLARE @CoShopee INT = ISNULL((SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%Shopee%'), @DefaultCo);
                    DECLARE @CoTcb INT = ISNULL((SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%Techcombank%'), @DefaultCo);
                    DECLARE @CoMomo INT = ISNULL((SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%MoMo%'), @DefaultCo);
                    DECLARE @CoVin INT = ISNULL((SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%Vingroup%'), @DefaultCo);

                    INSERT INTO Jobs (CompanyID, CategoryID, Title, Description, Requirements, Benefits, SalaryMin, SalaryMax, SalaryText, Location, JobType, Experience, Status, IsHot, IsUrgent, IsNew, CreatedAt, ExpirationDate)
                    SELECT v.CompanyID, c.CategoryID, v.Title, v.Description, v.Requirements, v.Benefits, v.SalaryMin, v.SalaryMax, v.SalaryText, v.Location, v.JobType, v.Experience, N'Active', v.IsHot, v.IsUrgent, v.IsNew, GETDATE(), DATEADD(DAY, 45, GETDATE())
                    FROM (VALUES
                        (@CoViettel, N'Kinh doanh / Bán hàng', N'Chuyên viên Kinh doanh Giải pháp Doanh nghiệp B2B (Account Executive)',
                            N'<p>Tìm kiếm, tư vấn và phát triển khách hàng doanh nghiệp cho các giải pháp chuyển đổi số, Cloud và hạ tầng CNTT. Xây dựng kế hoạch kinh doanh, đàm phán hợp đồng và chăm sóc khách hàng trọng điểm.</p>',
                            N'<p>- Kinh nghiệm 1 - 2 năm mảng kinh doanh B2B, phần mềm hoặc giải pháp doanh nghiệp.<br/>- Kỹ năng giao tiếp, thuyết trình, đàm phán và chốt hợp đồng tốt.</p>',
                            N'<p>- Lương cứng + Hoa hồng doanh số hấp dẫn.<br/>- Thưởng quý/năm, bảo hiểm sức khỏe toàn diện.</p>',
                            18, 35, N'18 - 35 Triệu', N'Hà Nội', N'Toàn thời gian', N'1-2', CAST(1 AS BIT), CAST(0 AS BIT), CAST(1 AS BIT)),
                        (@CoShopee, N'Kinh doanh / Bán hàng', N'Trưởng nhóm Phát triển Kinh doanh Thương mại Điện tử (Key Account Sales Lead)',
                            N'<p>Quản lý và mở rộng danh mục đối tác thương hiệu lớn (Key Accounts) trên sàn TMĐT. Tư vấn chiến lược tăng trưởng doanh số, gói hiển thị và chương trình Mega Campaign cho nhà bán hàng.</p>',
                            N'<p>- Từ 3 năm kinh nghiệm Sales / Key Account Management trong lĩnh vực TMĐT, FMCG hoặc Bán lẻ.<br/>- Tư duy phân tích số liệu doanh thu và dẫn dắt đội nhóm.</p>',
                            N'<p>- Thu nhập cạnh tranh theo KPI tăng trưởng ngành hàng.<br/>- Môi trường năng động, lộ trình thăng tiến rõ ràng.</p>',
                            22, 40, N'22 - 40 Triệu', N'TP. Hồ Chí Minh', N'Toàn thời gian', N'3-5', CAST(1 AS BIT), CAST(1 AS BIT), CAST(0 AS BIT)),
                        (@CoShopee, N'Thiết kế đồ họa / UI-UX', N'Chuyên viên Thiết kế Đồ họa & Nhận diện Thương hiệu (Senior Graphic Designer)',
                            N'<p>Thiết kế bộ nhận diện chủ đạo (Key Visual), banner chiến dịch Mega Sale và ấn phẩm truyền thông đa kênh. Phối hợp cùng đội ngũ Creative & Brand để đảm bảo chất lượng thẩm mỹ đồng nhất.</p>',
                            N'<p>- Thành thạo Adobe Photoshop, Illustrator, After Effects/Figma cơ bản.<br/>- Có Portfolio nổi bật trong mảng E-commerce, Agency hoặc Digital Brand (1 - 2 năm kinh nghiệm).</p>',
                            N'<p>- Cấp máy MacBook làm việc, thưởng dự án sáng tạo.<br/>- Bảo hiểm sức khỏe cao cấp và 15 ngày phép/năm.</p>',
                            16, 26, N'16 - 26 Triệu', N'TP. Hồ Chí Minh', N'Toàn thời gian', N'1-2', CAST(0 AS BIT), CAST(0 AS BIT), CAST(1 AS BIT)),
                        (@CoTcb, N'Tài chính / Ngân hàng', N'Chuyên viên Phân tích Đầu tư & Tài chính Doanh nghiệp (FP&A / CFA)',
                            N'<p>Xây dựng mô hình tài chính, phân tích hiệu quả danh mục đầu tư, lập dự báo dòng tiền và báo cáo quản trị chiến lược cho khối Ngân hàng Bán buôn.</p>',
                            N'<p>- Tốt nghiệp Đại học chuyên ngành Tài chính - Ngân hàng, Đầu tư; ưu tiên ứng viên có CFA Level 1/2.<br/>- Từ 2 - 4 năm kinh nghiệm phân tích tài chính, định giá hoặc tín dụng doanh nghiệp.</p>',
                            N'<p>- Thưởng hiệu quả kinh doanh 3 - 6 tháng lương.<br/>- Gói vay ưu đãi CBNV và bảo hiểm Techcare.</p>',
                            25, 42, N'25 - 42 Triệu', N'Hà Nội', N'Toàn thời gian', N'3-5', CAST(1 AS BIT), CAST(0 AS BIT), CAST(1 AS BIT)),
                        (@CoFpt, N'Hành chính / Nhân sự', N'Chuyên viên Tuyển dụng Công nghệ (IT Talent Acquisition Specialist)',
                            N'<p>Phụ trách quy trình tuyển dụng trọn gói (End-to-end Recruitment) cho các dự án phần mềm quốc tế (Java, .NET, Cloud, AI). Xây dựng nguồn ứng viên chất lượng và thương hiệu tuyển dụng.</p>',
                            N'<p>- Từ 1 - 2 năm kinh nghiệm tuyển dụng IT tại doanh nghiệp công nghệ hoặc Headhunt.<br/>- Kỹ năng phỏng vấn đánh giá năng lực (Behavioral Interview) và tiếng Anh giao tiếp tốt.</p>',
                            N'<p>- Thưởng tuyển dụng theo từng vị trí onboard thành công.<br/>- Khám sức khỏe định kỳ, bảo hiểm FPT Care.</p>',
                            15, 25, N'15 - 25 Triệu', N'Hà Nội', N'Toàn thời gian', N'1-2', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
                        (@CoShopee, N'Logistics / Xuất nhập khẩu', N'Chuyên viên Điều phối Chuỗi cung ứng & Vận hành Kho vận (Logistics Specialist)',
                            N'<p>Quản lý kế hoạch điều phối luồng hàng hóa, tối ưu thời gian giao nhận chặng cuối (Last-mile Delivery) và kiểm soát chứng từ xuất nhập khẩu cho kho ngoại quan.</p>',
                            N'<p>- Tốt nghiệp chuyên ngành Logistics, Quản lý chuỗi cung ứng, Kinh tế đối ngoại.<br/>- Từ 1 - 2 năm kinh nghiệm vận hành kho vận, 3PL hoặc thủ tục hải quan / XNK.</p>',
                            N'<p>- Phụ cấp ca/vận hành, thưởng KPI giao vận.<br/>- Bảo hiểm sức khỏe toàn diện và cơ hội luân chuyển quốc tế.</p>',
                            15, 24, N'15 - 24 Triệu', N'TP. Hồ Chí Minh', N'Toàn thời gian', N'1-2', CAST(0 AS BIT), CAST(0 AS BIT), CAST(1 AS BIT)),
                        (@CoMomo, N'Chăm sóc khách hàng', N'Chuyên viên Chăm sóc Khách hàng & Đảm bảo Chất lượng Dịch vụ (CSKH)',
                            N'<p>Tiếp nhận, tư vấn và giải đáp thắc mắc của khách hàng & đối tác thanh toán qua kênh đa phương tiện (Hotline, Livechat, Email). Phối hợp xử lý khiếu nại giao dịch nhanh chóng.</p>',
                            N'<p>- Giọng nói rõ ràng, kỹ năng lắng nghe và xử lý tình huống bình tĩnh, tận tâm.<br/>- Chấp nhận sinh viên mới tốt nghiệp hoặc ứng viên chưa có kinh nghiệm (được đào tạo bài bản).</p>',
                            N'<p>- Lương cứng + Thưởng chất lượng cuộc gọi (CSAT).<br/>- Đóng BHXH đầy đủ, môi trường trẻ trung hiện đại.</p>',
                            10, 15, N'10 - 15 Triệu', N'TP. Hồ Chí Minh', N'Toàn thời gian', N'None', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
                        (@CoFpt, N'Giáo dục / Đào tạo', N'Chuyên viên Đào tạo & Phát triển Năng lực Nhân sự (L&D / Corporate Trainer)',
                            N'<p>Thiết kế khung chương trình đào tạo hội nhập, kỹ năng mềm và quản lý học viện nội bộ. Tổ chức đánh giá hiệu quả sau đào tạo và phát triển lộ trình nghề nghiệp cho nhân sự.</p>',
                            N'<p>- Kinh nghiệm 1 - 2 năm trong lĩnh vực Đào tạo doanh nghiệp (L&D), Giáo dục hoặc Phát triển tổ chức.<br/>- Kỹ năng đứng lớp, biên soạn học liệu E-learning và thuyết trình cuốn hút.</p>',
                            N'<p>- Tài trợ 100% các chứng chỉ đào tạo quốc tế.<br/>- Chế độ nghỉ mát, bảo hiểm FPT Care cho bản thân và gia đình.</p>',
                            16, 26, N'16 - 26 Triệu', N'Hà Nội', N'Toàn thời gian', N'1-2', CAST(0 AS BIT), CAST(0 AS BIT), CAST(1 AS BIT)),
                        (@CoVin, N'Y tế / Dược phẩm', N'Dược sĩ Lâm sàng & Đảm bảo Chất lượng Dược phẩm (Hệ thống Y tế)',
                            N'<p>Tư vấn sử dụng thuốc an toàn, hợp lý tại bệnh viện; thẩm định y lệnh, theo dõi phản ứng thuốc và kiểm soát tiêu chuẩn bảo quản GSP/GPP cho danh mục dược phẩm.</p>',
                            N'<p>- Tốt nghiệp Đại học Dược, có Chứng chỉ hành nghề Dược hoặc từ 1 - 2 năm kinh nghiệm tại bệnh viện / chuỗi nhà thuốc chuẩn GPP.<br/>- Cẩn thận, chuẩn mực đạo đức nghề nghiệp và đọc hiểu tài liệu y khoa tiếng Anh.</p>',
                            N'<p>- Ưu đãi khám chữa bệnh tiêu chuẩn quốc tế cho nhân viên & người thân.<br/>- Thu nhập cạnh tranh, đào tạo liên tục CME.</p>',
                            18, 30, N'18 - 30 Triệu', N'Hà Nội', N'Toàn thời gian', N'1-2', CAST(1 AS BIT), CAST(0 AS BIT), CAST(1 AS BIT)),
                        (@CoVin, N'Xây dựng / Kiến trúc', N'Kỹ sư Quản lý Dự án Xây dựng & Giám sát Thi công (Khu đô thị)',
                            N'<p>Quản lý tiến độ, chất lượng kỹ thuật và an toàn lao động tại công trường dự án khu đô thị phức hợp. Phối hợp thẩm tra bản vẽ thiết kế, nghiệm thu khối lượng cùng nhà thầu.</p>',
                            N'<p>- Tốt nghiệp Đại học Xây dựng Dân dụng & Công nghiệp, Kiến trúc.<br/>- Từ 3 - 5 năm kinh nghiệm giám sát hoặc quản lý dự án cao tầng; thành thạo AutoCAD, Revit/MS Project.</p>',
                            N'<p>- Phụ cấp công trường, thưởng tiến độ bàn giao dự án.<br/>- Bảo hiểm tai nạn & sức khỏe 24/7, ưu đãi mua nhà nội bộ.</p>',
                            22, 38, N'22 - 38 Triệu', N'Hà Nội', N'Toàn thời gian', N'3-5', CAST(1 AS BIT), CAST(1 AS BIT), CAST(0 AS BIT)),
                        (@CoVin, N'Sản xuất / Vận hành', N'Kỹ sư Quản lý Sản xuất & Tối ưu Vận hành Nhà máy (Lean / QA-QC)',
                            N'<p>Điều hành dây chuyền sản xuất tự động hóa, áp dụng Lean / Six Sigma để giảm tỷ lệ lỗi, tối ưu năng suất thiết bị tổng thể (OEE) và kiểm soát tiêu chuẩn ISO.</p>',
                            N'<p>- Tốt nghiệp Kỹ thuật Cơ khí, Tự động hóa, Quản lý Công nghiệp.<br/>- Từ 3 năm kinh nghiệm quản lý sản xuất, QA/QC hoặc cải tiến quy trình tại nhà máy quy mô lớn.</p>',
                            N'<p>- Xe đưa đón tuyến Hà Nội - Hải Phòng / hỗ trợ ký túc xá chuyên gia.<br/>- Thưởng năng suất sản xuất và tháng lương 13+.</p>',
                            20, 35, N'20 - 35 Triệu', N'Hải Phòng', N'Toàn thời gian', N'3-5', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
                        (@CoVin, N'Du lịch / Nhà hàng - Khách sạn', N'Quản lý Điều hành Dịch vụ Khách sạn & Nghỉ dưỡng 5 Sao (Hospitality Manager)',
                            N'<p>Quản lý vận hành khối Tiền sảnh & Ẩm thực (Front Office / F&B) theo tiêu chuẩn nghỉ dưỡng 5 sao quốc tế. Đảm bảo trải nghiệm khách lưu trú và đào tạo nghiệp vụ đội ngũ.</p>',
                            N'<p>- Tốt nghiệp Quản trị Khách sạn - Du lịch; giao tiếp tiếng Anh lưu loát.<br/>- Từ 3 năm kinh nghiệm vị trí Giám sát / Quản lý tại Resort hoặc Khách sạn 4 - 5 sao.</p>',
                            N'<p>- Hỗ trợ lưu trú & ăn ca tiêu chuẩn khách sạn.<br/>- Phí phục vụ (Service Charge) hàng tháng + thưởng mùa cao điểm.</p>',
                            18, 30, N'18 - 30 Triệu', N'Đà Nẵng', N'Toàn thời gian', N'3-5', CAST(0 AS BIT), CAST(0 AS BIT), CAST(1 AS BIT)),
                        (@CoTcb, N'Luật / Pháp lý', N'Chuyên viên Pháp chế Doanh nghiệp & Tuân thủ (Corporate Legal Counsel)',
                            N'<p>Thẩm định pháp lý hợp đồng thương mại, hồ sơ tín dụng doanh nghiệp và quy chế nội bộ. Tư vấn tuân thủ quy định pháp luật về tài chính - ngân hàng và bảo vệ dữ liệu.</p>',
                            N'<p>- Tốt nghiệp Cử nhân Luật (Luật Kinh tế / Luật Thương mại).<br/>- Từ 3 năm kinh nghiệm pháp chế doanh nghiệp, ngân hàng hoặc công ty luật uy tín.</p>',
                            N'<p>- Chế độ đãi ngộ cạnh tranh khối Hội sở.<br/>- Bảo hiểm sức khỏe cao cấp, lộ trình lên Trưởng nhóm Pháp chế.</p>',
                            22, 36, N'22 - 36 Triệu', N'Hà Nội', N'Toàn thời gian', N'3-5', CAST(0 AS BIT), CAST(0 AS BIT), CAST(1 AS BIT)),
                        (@CoVin, N'Bất động sản', N'Chuyên viên Tư vấn & Phát triển Kinh doanh Bất động sản Dự án',
                            N'<p>Tư vấn danh mục sản phẩm căn hộ, nhà phố thương mại từ chủ đầu tư; phân tích bài toán dòng tiền đầu tư, hỗ trợ khách hàng thủ tục pháp lý và giải ngân ngân hàng.</p>',
                            N'<p>- Kinh nghiệm 1 - 2 năm tư vấn bất động sản dự án, tài chính cá nhân hoặc bán hàng cao cấp.<br/>- Kỹ năng tư vấn chuyên nghiệp, am hiểu thị trường và chăm sóc khách hàng dài hạn.</p>',
                            N'<p>- Lương cứng ổn định + Hoa hồng giao dịch lũy tiến cao + Thưởng nóng.<br/>- Cung cấp giỏ hàng trực tiếp chủ đầu tư và data khách hàng MKT.</p>',
                            15, 35, N'15 - 35 Triệu', N'TP. Hồ Chí Minh', N'Toàn thời gian', N'1-2', CAST(1 AS BIT), CAST(0 AS BIT), CAST(1 AS BIT))
                    ) AS v(CompanyID, CatName, Title, Description, Requirements, Benefits, SalaryMin, SalaryMax, SalaryText, Location, JobType, Experience, IsHot, IsUrgent, IsNew)
                    JOIN Categories c ON c.CategoryName = v.CatName
                    WHERE NOT EXISTS (SELECT 1 FROM Jobs j WHERE j.Title = v.Title);
                END
            END");
        JobMarket.Web.Services.DemoSeedHelper.EnsureMultiIndustryDemoData(db);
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
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
// [quality-docs] rate limit + header + XSRF-TOKEN cookie — PHẢI đặt SAU UseAuthentication để token gắn đúng người dùng đăng nhập
app.UseJobMarketSecurity();
app.UseAuthorization();

app.MapHub<JobMarket.Web.Hubs.ChatHub>("/chatHub");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// [quality-docs] cho phép WebApplicationFactory<Program> trong JobMarket.Tests
public partial class Program { }
