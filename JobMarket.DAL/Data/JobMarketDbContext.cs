using Microsoft.EntityFrameworkCore;
using JobMarket.Models.Entities;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace JobMarket.DAL.Data
{
    /// <summary>
    /// DbContext chính của ứng dụng JobMarket
    /// </summary>
    public class JobMarketDbContext : DbContext
    {
        public JobMarketDbContext(DbContextOptions<JobMarketDbContext> options)
            : base(options) { }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Company> Companies { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Job> Jobs { get; set; }
        public DbSet<Application> Applications { get; set; }
        public DbSet<Resume> Resumes { get; set; }
        public DbSet<SavedJob> SavedJobs { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<SubscriptionPlan> SubscriptionPlans { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<Banner> Banners { get; set; }
        public DbSet<Partner> Partners { get; set; }
        public DbSet<Post> Posts { get; set; }
        public DbSet<JobReport> JobReports { get; set; }
        public DbSet<InterviewSchedule> InterviewSchedules { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }
        public DbSet<CompanyReview> CompanyReviews { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<SupportTicket> SupportTickets { get; set; }
        public DbSet<JobAlert> JobAlerts { get; set; }
        public DbSet<ResumeView> ResumeViews { get; set; }
        public DbSet<CandidateAchievement> CandidateAchievements { get; set; }
        public DbSet<CompanyFollower> CompanyFollowers { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Cấu hình composite key cho SavedJobs
            modelBuilder.Entity<SavedJob>()
                .HasKey(s => new { s.UserID, s.JobID });

            // Cấu hình unique constraint cho Email
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<CompanyFollower>()
                .HasIndex(f => new { f.UserID, f.CompanyID })
                .IsUnique();
            modelBuilder.Entity<CompanyFollower>()
                .HasOne(f => f.User)
                .WithMany()
                .HasForeignKey(f => f.UserID)
                .OnDelete(DeleteBehavior.Restrict);

            // Giải quyết xung đột cascade delete (Multiple cascade paths)
            // Application -> User: Restrict (không tự xóa khi xóa User)
            modelBuilder.Entity<Application>()
                .HasOne(a => a.User)
                .WithMany(u => u.Applications)
                .HasForeignKey(a => a.UserID)
                .OnDelete(DeleteBehavior.Restrict);

            // Application -> Job: Restrict
            modelBuilder.Entity<Application>()
                .HasOne(a => a.Job)
                .WithMany(j => j.Applications)
                .HasForeignKey(a => a.JobID)
                .OnDelete(DeleteBehavior.Restrict);

            // SavedJob -> User: Restrict
            modelBuilder.Entity<SavedJob>()
                .HasOne(s => s.User)
                .WithMany(u => u.SavedJobs)
                .HasForeignKey(s => s.UserID)
                .OnDelete(DeleteBehavior.Restrict);

            // SavedJob -> Job: Restrict
            modelBuilder.Entity<SavedJob>()
                .HasOne(s => s.Job)
                .WithMany(j => j.SavedJobs)
                .HasForeignKey(s => s.JobID)
                .OnDelete(DeleteBehavior.Restrict);

            // Application -> Resume: SetNull (cho phép xóa CV đã dùng để ứng tuyển)
            modelBuilder.Entity<Application>()
                .HasOne(a => a.Resume)
                .WithMany()
                .HasForeignKey(a => a.ResumeID)
                .OnDelete(DeleteBehavior.SetNull);

            // Seed dữ liệu mẫu
            SeedData(modelBuilder);
            SeedPosts(modelBuilder);
        }

        private void SeedData(ModelBuilder modelBuilder)
        {
            // --- Seed Users ---
            modelBuilder.Entity<User>().HasData(
                new User
                {
                    UserID = 1,
                    FullName = "Nhà tuyển dụng FPT",
                    Email = "hr@fpt.com",
                    PasswordHash = BCryptHelper.HashPassword("123456"),
                    Phone = "0901234567",
                    Role = "Employer",
                    IsPremium = true,
                    PremiumExpirationDate = new DateTime(2027, 12, 31),
                    CreatedAt = new DateTime(2026, 1, 1)
                },
                new User
                {
                    UserID = 2,
                    FullName = "Nhà tuyển dụng VNG",
                    Email = "hr@vng.com",
                    PasswordHash = BCryptHelper.HashPassword("123456"),
                    Phone = "0907654321",
                    Role = "Employer",
                    IsPremium = false,
                    CreatedAt = new DateTime(2026, 1, 1)
                },
                new User
                {
                    UserID = 3,
                    FullName = "Nguyễn Văn A",
                    Email = "vana@gmail.com",
                    PasswordHash = BCryptHelper.HashPassword("123456"),
                    Phone = "0912345678",
                    Role = "Candidate",
                    IsPremium = false,
                    CreatedAt = new DateTime(2026, 2, 1)
                },
                new User
                {
                    UserID = 4,
                    FullName = "Trần Thị B",
                    Email = "thib@gmail.com",
                    PasswordHash = BCryptHelper.HashPassword("123456"),
                    Phone = "0923456789",
                    Role = "Candidate",
                    IsPremium = true,
                    PremiumExpirationDate = new DateTime(2027, 12, 31),
                    CreatedAt = new DateTime(2026, 2, 15)
                },
                new User
                {
                    UserID = 5,
                    FullName = "Quản Trị Viên",
                    Email = "admin@jobmarket.com",
                    PasswordHash = BCryptHelper.HashPassword("123456"),
                    Phone = "0999999999",
                    Role = "Admin",
                    CreatedAt = new DateTime(2026, 3, 1)
                }
            );

            // --- Seed Categories ---
            modelBuilder.Entity<Category>().HasData(
                new Category { CategoryID = 1, CategoryName = "IT - Phần mềm", IconClass = "fas fa-laptop-code" },
                new Category { CategoryID = 2, CategoryName = "Marketing", IconClass = "fas fa-bullhorn" },
                new Category { CategoryID = 3, CategoryName = "Kinh doanh / Bán hàng", IconClass = "fas fa-chart-line" },
                new Category { CategoryID = 4, CategoryName = "Kế toán / Kiểm toán", IconClass = "fas fa-calculator" },
                new Category { CategoryID = 5, CategoryName = "Hành chính / Nhân sự", IconClass = "fas fa-users-cog" },
                new Category { CategoryID = 6, CategoryName = "Thiết kế đồ họa / UI-UX", IconClass = "fas fa-palette" },
                new Category { CategoryID = 7, CategoryName = "Tài chính / Ngân hàng", IconClass = "fas fa-university" },
                new Category { CategoryID = 8, CategoryName = "Logistics / Xuất nhập khẩu", IconClass = "fas fa-shipping-fast" },
                new Category { CategoryID = 9, CategoryName = "Chăm sóc khách hàng", IconClass = "fas fa-headset" },
                new Category { CategoryID = 10, CategoryName = "Giáo dục / Đào tạo", IconClass = "fas fa-graduation-cap" },
                new Category { CategoryID = 11, CategoryName = "Y tế / Dược phẩm", IconClass = "fas fa-heartbeat" },
                new Category { CategoryID = 12, CategoryName = "Xây dựng / Kiến trúc", IconClass = "fas fa-hard-hat" },
                new Category { CategoryID = 13, CategoryName = "Sản xuất / Vận hành", IconClass = "fas fa-industry" },
                new Category { CategoryID = 14, CategoryName = "Du lịch / Nhà hàng - Khách sạn", IconClass = "fas fa-concierge-bell" },
                new Category { CategoryID = 15, CategoryName = "Luật / Pháp lý", IconClass = "fas fa-balance-scale" },
                new Category { CategoryID = 16, CategoryName = "Bất động sản", IconClass = "fas fa-building" }
            );

            // --- Seed Companies ---
            modelBuilder.Entity<Company>().HasData(
                new Company
                {
                    CompanyID = 1,
                    UserID = 1,
                    CompanyName = "FPT Software",
                    LogoUrl = "https://vmoholding.com/wp-content/uploads/2021/08/logo-fpt.png",
                    Industry = "IT - Phần mềm",
                    Address = "Hà Nội",
                    Description = "Công ty phần mềm hàng đầu Việt Nam",
                    CreatedAt = new DateTime(2026, 1, 1)
                },
                new Company
                {
                    CompanyID = 2,
                    UserID = 2,
                    CompanyName = "VNG Corporation",
                    LogoUrl = "https://vmoholding.com/wp-content/uploads/2021/08/logo-vng.png",
                    Industry = "IT - Phần mềm",
                    Address = "TP. HCM",
                    Description = "Tập đoàn công nghệ giải trí hàng đầu Việt Nam",
                    CreatedAt = new DateTime(2026, 1, 1)
                }
            );

            // --- Seed Jobs ---
            modelBuilder.Entity<Job>().HasData(
                new Job
                {
                    JobID = 1,
                    CompanyID = 1,
                    CategoryID = 1,
                    Title = "Senior Full Stack Developer (Node.js/ReactJS)",
                    SalaryText = "25 - 45 Triệu",
                    Location = "Hà Nội",
                    JobType = "Full-time",
                    Description = "Phát triển hệ thống web sử dụng Node.js và ReactJS",
                    Requirements = "3+ năm kinh nghiệm với Node.js, ReactJS, AWS",
                    Benefits = "Lương thưởng cạnh tranh, bảo hiểm đầy đủ",
                    IsHot = true,
                    IsNew = true,
                    Status = "Active",
                    ExpirationDate = new DateTime(2026, 6, 1),
                    CreatedAt = new DateTime(2026, 3, 9)
                },
                new Job
                {
                    JobID = 2,
                    CompanyID = 2,
                    CategoryID = 1,
                    Title = ".NET Backend Developer (C#, ASP.NET Core)",
                    SalaryText = "20 - 35 Triệu",
                    Location = "TP. HCM",
                    JobType = "Full-time",
                    Description = "Phát triển hệ thống backend sử dụng .NET Core",
                    Requirements = "2+ năm kinh nghiệm với .NET Core, SQL Server",
                    Benefits = "Lương tháng 13, du lịch hàng năm",
                    IsHot = false,
                    IsNew = true,
                    Status = "Active",
                    ExpirationDate = new DateTime(2026, 5, 15),
                    CreatedAt = new DateTime(2026, 3, 4)
                },
                new Job
                {
                    JobID = 3,
                    CompanyID = 1,
                    CategoryID = 1,
                    Title = "Frontend Developer (VueJS/NuxtJS)",
                    SalaryText = "Thỏa thuận",
                    Location = "Đà Nẵng",
                    JobType = "Full-time",
                    Description = "Phát triển giao diện web với VueJS và NuxtJS",
                    Requirements = "2+ năm kinh nghiệm với VueJS",
                    Benefits = "Môi trường làm việc năng động",
                    IsHot = true,
                    IsNew = false,
                    Status = "Active",
                    ExpirationDate = new DateTime(2026, 5, 1),
                    CreatedAt = new DateTime(2026, 3, 1)
                },
                new Job
                {
                    JobID = 4,
                    CompanyID = 2,
                    CategoryID = 2,
                    Title = "Social Media Manager (Urgent)",
                    SalaryText = "15 - 20 Triệu",
                    Location = "TP. HCM",
                    JobType = "Full-time",
                    Description = "Quản lý các kênh social media của công ty",
                    Requirements = "1+ năm kinh nghiệm quản lý Fanpage, TikTok",
                    Status = "Pending",
                    CreatedAt = new DateTime(2026, 3, 14)
                },
                new Job
                {
                    JobID = 5,
                    CompanyID = 1,
                    CategoryID = 1,
                    Title = "Junior Java Developer",
                    SalaryText = "10 - 15 Triệu",
                    Location = "Hà Nội",
                    JobType = "Internship",
                    Description = "Hỗ trợ phát triển dự án Java",
                    Requirements = "Nắm vững Java Core, ưu tiên sinh viên năm cuối",
                    Status = "Pending",
                    CreatedAt = new DateTime(2026, 3, 13)
                }
            );

            // --- Seed SubscriptionPlans ---
            modelBuilder.Entity<SubscriptionPlan>().HasData(
                new SubscriptionPlan { PlanID = 1, Name = "Basic Pro", Price = 199000, DurationDays = 30, Description = "Dành cho cá nhân muốn nổi bật" },
                new SubscriptionPlan { PlanID = 2, Name = "Business Elite", Price = 999000, DurationDays = 90, Description = "Dành cho doanh nghiệp tuyển dụng lớn" }
            );

            // --- Seed Transactions ---
            modelBuilder.Entity<Transaction>().HasData(
                new Transaction { TransactionID = 1, UserID = 1, PlanID = 2, Amount = 999000, Status = "Completed", CreatedAt = new DateTime(2026, 3, 5) },
                new Transaction { TransactionID = 2, UserID = 4, PlanID = 1, Amount = 199000, Status = "Completed", CreatedAt = new DateTime(2026, 3, 10) }
            );

            // --- Seed Banners ---
            modelBuilder.Entity<Banner>().HasData(
                new Banner 
                { 
                    BannerID = 1, 
                    Title = "Tìm kiếm việc làm mơ ước", 
                    Subtitle = "Hàng ngàn cơ hội nghề nghiệp đang chờ đón bạn", 
                    ImageUrl = "https://images.unsplash.com/photo-1521737711867-e3b97375f902?q=80&w=1974&auto=format&fit=crop", 
                    LinkUrl = "/Job", 
                    SortOrder = 1, 
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 3, 1)
                },
                new Banner 
                { 
                    BannerID = 2, 
                    Title = "Nâng tầm sự nghiệp cùng JobMarket Pro", 
                    Subtitle = "Tính năng AI hỗ trợ viết CV và kết nối nhà tuyển dụng", 
                    ImageUrl = "https://images.unsplash.com/photo-1522071820081-009f0129c71c?q=80&w=2070&auto=format&fit=crop", 
                    LinkUrl = "/Premium", 
                    SortOrder = 2, 
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 3, 1)
                }
            );

            // --- Seed Applications ---
            modelBuilder.Entity<Application>().HasData(
                new Application
                {
                    ApplicationID = 1,
                    JobID = 1,
                    UserID = 3,
                    Status = "Pending",
                    CoverLetter = "Tôi rất quan tâm đến vị trí này...",
                    AppliedAt = new DateTime(2026, 3, 13)
                },
                new Application
                {
                    ApplicationID = 2,
                    JobID = 1,
                    UserID = 4,
                    Status = "Reviewed",
                    CoverLetter = "Với kinh nghiệm 3 năm, tôi tự tin...",
                    AppliedAt = new DateTime(2026, 3, 12)
                },
                new Application
                {
                    ApplicationID = 3,
                    JobID = 2,
                    UserID = 3,
                    Status = "Pending",
                    CoverLetter = "Tôi muốn ứng tuyển vị trí .NET Developer...",
                    AppliedAt = new DateTime(2026, 3, 10)
                }
            );

            // --- Seed SavedJobs ---
            modelBuilder.Entity<SavedJob>().HasData(
                new SavedJob
                {
                    UserID = 3,
                    JobID = 1,
                    SavedAt = new DateTime(2026, 3, 12)
                },
                new SavedJob
                {
                    UserID = 3,
                    JobID = 2,
                    SavedAt = new DateTime(2026, 3, 7)
                }
            );

            // --- Seed Partners ---
            modelBuilder.Entity<Partner>().HasData(
                new Partner { PartnerID = 1, Name = "Google", LogoUrl = "https://www.google.com/images/branding/googlelogo/1x/googlelogo_color_272x92dp.png", SortOrder = 1, CreatedAt = new DateTime(2026, 3, 1) },
                new Partner { PartnerID = 2, Name = "Microsoft", LogoUrl = "https://upload.wikimedia.org/wikipedia/commons/4/44/Microsoft_logo.svg", SortOrder = 2, CreatedAt = new DateTime(2026, 3, 1) },
                new Partner { PartnerID = 3, Name = "Amazon", LogoUrl = "https://upload.wikimedia.org/wikipedia/commons/a/a9/Amazon_logo.svg", SortOrder = 3, CreatedAt = new DateTime(2026, 3, 1) },
                new Partner { PartnerID = 4, Name = "Facebook", LogoUrl = "https://upload.wikimedia.org/wikipedia/commons/5/51/Facebook_f_logo_%282019%29.svg", SortOrder = 4, CreatedAt = new DateTime(2026, 3, 1) }
            );
        }

        private void SeedPosts(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Post>().HasData(
                new Post
                {
                    PostID = 1,
                    Title = "10 kỹ năng mềm cần có để thành công trong phỏng vấn",
                    Summary = "Khám phá những kỹ năng mềm quan trọng giúp bạn ghi điểm trong mắt nhà tuyển dụng...",
                    Content = "<p>Trong thị trường lao động cạnh tranh hiện nay, kỹ năng chuyên môn thôi là chưa đủ. Các nhà tuyển dụng ngày càng coi trọng kỹ năng mềm - những đặc điểm tính cách và khả năng tương tác giúp bạn làm việc hiệu quả với người khác.</p><ul><li>Kỹ năng giao tiếp</li><li>Khả năng làm việc nhóm</li><li>Giải quyết vấn đề</li><li>Quản lý thời gian</li></ul>",
                    Category = "Phỏng vấn",
                    ImageUrl = "https://images.unsplash.com/photo-1573497019940-1c28c88b4f3e?q=80&w=1974&auto=format&fit=crop",
                    CreatedAt = new DateTime(2026, 3, 14),
                    ViewCount = 0
                },
                new Post
                {
                    PostID = 2,
                    Title = "Top 5 ngành nghề có nhu cầu tuyển dụng cao nhất 2026",
                    Summary = "Thị trường lao động 2026 đang chứng kiến những thay đổi lớn với sự phát triển của AI...",
                    Content = "<p>Năm 2026 hứa hẹn mang lại nhiều cơ hội mới trong các lĩnh vực công nghệ và dịch vụ. Dưới đây là 5 ngành nghề đang khát nhân lực nhất:</p><ol><li>Kỹ sư Trí tuệ nhân tạo (AI Engineer)</li><li>Chuyên gia An ninh mạng</li><li>Phân tích dữ liệu lớn</li><li>Chăm sóc sức khỏe</li><li>Năng lượng tái tạo</li></ol>",
                    Category = "Xu hướng",
                    ImageUrl = "https://images.unsplash.com/photo-1485827404703-89b55fcc595e?q=80&w=2070&auto=format&fit=crop",
                    CreatedAt = new DateTime(2026, 3, 12),
                    ViewCount = 0
                },
                new Post
                {
                    PostID = 3,
                    Title = "Báo cáo lương ngành IT Việt Nam - Quý 1/2026",
                    Summary = "Tổng hợp dữ liệu lương chi tiết cho các vị trí phổ biến trong ngành công nghệ thông tin...",
                    Content = "<p>Ngành IT vẫn giữ vững vị thế là một trong những ngành có mức lương hấp dẫn nhất. Dựa trên dữ liệu từ Job Market, mức lương trung bình cho các vị trí như sau: ...</p>",
                    Category = "Lương thưởng",
                    ImageUrl = "https://images.unsplash.com/photo-1454165833767-027eeef1593e?q=80&w=2070&auto=format&fit=crop",
                    CreatedAt = new DateTime(2026, 3, 10),
                    ViewCount = 0
                },
                new Post
                {
                    PostID = 4,
                    Title = "Cách trả lời câu hỏi 'Điểm yếu của bạn là gì?'",
                    Summary = "Mẹo trả lời khôn ngoan giúp bạn biến điểm yếu thành điểm cộng trong mắt nhà tuyển dụng.",
                    Content = "<p>Đây là một câu hỏi kinh điển nhưng luôn khiến ứng viên bối rối. Bí quyết là hãy chọn một điểm yếu thật sự nhưng đang trong quá trình khắc phục...</p>",
                    Category = "Phỏng vấn",
                    ImageUrl = "https://images.unsplash.com/photo-1551836022-d5d88e9218df?q=80&w=2070&auto=format&fit=crop",
                    CreatedAt = new DateTime(2026, 3, 15),
                    ViewCount = 0
                }
            );
        }
    }

    /// <summary>
    /// Helper mã hóa mật khẩu bảo mật cao sử dụng PBKDF2 / HMAC-SHA256 có Salt
    /// Tự động tương thích ngược với các tài khoản đã băm bằng SHA256 cũ.
    /// </summary>
    public static class BCryptHelper
    {
        private const int SaltSize = 16; // 128 bit
        private const int KeySize = 32;  // 256 bit
        private const int Iterations = 100000;
        private static readonly System.Security.Cryptography.HashAlgorithmName Algorithm = System.Security.Cryptography.HashAlgorithmName.SHA256;

        public static string HashPassword(string password)
        {
            byte[] salt = System.Security.Cryptography.RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                Iterations,
                Algorithm,
                KeySize);

            // Format: $pbkdf2$iterations$salt$hash
            return $"$pbkdf2${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        public static bool VerifyPassword(string password, string hashedPassword)
        {
            if (string.IsNullOrEmpty(hashedPassword)) return false;

            // Nếu mật khẩu đã được mã hóa bằng chuẩn PBKDF2 mới
            if (hashedPassword.StartsWith("$pbkdf2$"))
            {
                var parts = hashedPassword.Split('$');
                if (parts.Length != 5) return false;

                if (!int.TryParse(parts[2], out int iterations)) return false;
                byte[] salt = Convert.FromBase64String(parts[3]);
                byte[] expectedHash = Convert.FromBase64String(parts[4]);

                byte[] actualHash = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(
                    password,
                    salt,
                    iterations,
                    Algorithm,
                    expectedHash.Length);

                return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
            }

            // Tương thích ngược: kiểm tra chuẩn SHA256 cũ
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes(password);
            var legacyHash = Convert.ToBase64String(sha256.ComputeHash(bytes));
            return legacyHash == hashedPassword;
        }
    }
}
