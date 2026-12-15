-- Cơ sở dữ liệu cho Job Market (Dựa trên giao diện HTML đã phân tích)
-- Hỗ trợ cho .NET/C# (Sử dụng cú pháp SQL Server / T-SQL)

CREATE DATABASE JobMarket;
GO
USE JobMarket;
GO

-- ============================================
-- 1. NGƯỜI DÙNG & PHÂN QUYỀN
-- Dành cho chức năng: Đăng ký, Đăng nhập, Quản lý tài khoản
-- ============================================
CREATE TABLE Users (
    UserID INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(100) NOT NULL,
    Email VARCHAR(100) UNIQUE NOT NULL,
    PasswordHash VARCHAR(255) NOT NULL,
    Phone VARCHAR(20),
    Role VARCHAR(20) DEFAULT 'Candidate', -- Các role: 'Candidate' (Ứng viên), 'Employer' (Nhà tuyển dụng), 'Admin' (Quản trị viên)
    AvatarUrl VARCHAR(255),
    CreatedAt DATETIME DEFAULT GETDATE()
);
GO

-- ============================================
-- 2. NHÀ TUYỂN DỤNG / CÔNG TY (Top Companies Section)
-- Dành cho chức năng: Hồ sơ công ty, Công ty hàng đầu
-- ============================================
CREATE TABLE Companies (
    CompanyID INT IDENTITY(1,1) PRIMARY KEY,
    UserID INT NOT NULL, -- TK Nhà tuyển dụng đại diện
    CompanyName NVARCHAR(150) NOT NULL,
    LogoUrl VARCHAR(255),
    Industry NVARCHAR(100),
    Address NVARCHAR(255),
    Website VARCHAR(255),
    Description NVARCHAR(MAX),
    CreatedAt DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (UserID) REFERENCES Users(UserID)
);
GO

-- ============================================
-- 3. NGÀNH NGHỀ (Industry Categories Section)
-- Dành cho chức năng: Khám phá ngành nghề, Lọc tìm kiếm
-- ============================================
CREATE TABLE Categories (
    CategoryID INT IDENTITY(1,1) PRIMARY KEY,
    CategoryName NVARCHAR(100) NOT NULL, -- VD: Công nghệ thông tin, Marketing
    IconClass VARCHAR(50) -- VD: fas fa-laptop-code
);
GO

-- ============================================
-- 4. VIỆC LÀM (Featured Jobs & Search)
-- Dành cho chức năng: Đăng tin tuyển dụng, Tìm việc, Việc làm nổi bật
-- ============================================
CREATE TABLE Jobs (
    JobID INT IDENTITY(1,1) PRIMARY KEY,
    CompanyID INT NOT NULL,
    CategoryID INT,
    Title NVARCHAR(150) NOT NULL,
    SalaryMin DECIMAL(18,2), -- Lương tối thiểu
    SalaryMax DECIMAL(18,2), -- Lương tối đa
    SalaryText NVARCHAR(100), -- VD: "15 - 25 Triệu", "Thỏa thuận"
    Location NVARCHAR(100), -- Nơi làm việc (Hà Nội, TP.HCM...)
    JobType NVARCHAR(50), -- Full-time, Part-time
    Description NVARCHAR(MAX),
    Requirements NVARCHAR(MAX),
    Benefits NVARCHAR(MAX),
    -- Các nhãn dán (Badge) hiển thị trên card
    IsHot BIT DEFAULT 0,
    IsNew BIT DEFAULT 0,
    IsUrgent BIT DEFAULT 0,
    ExpirationDate DATETIME, -- Ngày hết hạn
    Status VARCHAR(20) DEFAULT 'Active', -- Active, Closed
    CreatedAt DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (CompanyID) REFERENCES Companies(CompanyID),
    FOREIGN KEY (CategoryID) REFERENCES Categories(CategoryID)
);
GO

-- ============================================
-- 5. THẺ / KỸ NĂNG (Job Tags)
-- Dành cho chức năng: Các tag nghề nghiệp (ReactJS, UI/UX, C#...)
-- ============================================
CREATE TABLE Tags (
    TagID INT IDENTITY(1,1) PRIMARY KEY,
    TagName NVARCHAR(50) UNIQUE NOT NULL
);
GO

CREATE TABLE JobTags (
    JobID INT NOT NULL,
    TagID INT NOT NULL,
    PRIMARY KEY (JobID, TagID),
    FOREIGN KEY (JobID) REFERENCES Jobs(JobID) ON DELETE CASCADE,
    FOREIGN KEY (TagID) REFERENCES Tags(TagID) ON DELETE CASCADE
);
GO

-- ============================================
-- 6. HỒ SƠ ỨNG VIÊN / CV (CTA Section)
-- Dành cho chức năng: Tạo hồ sơ, Quản lý CV
-- ============================================
CREATE TABLE Resumes (
    ResumeID INT IDENTITY(1,1) PRIMARY KEY,
    UserID INT NOT NULL,
    ResumeTitle NVARCHAR(150),
    FileUrl VARCHAR(255), -- Link file PDF CV gốc
    HtmlContent NVARCHAR(MAX), -- Nội dung HTML của CV
    IsDefault BIT DEFAULT 0,
    CreatedAt DATETIME DEFAULT GETDATE(),
    UpdatedAt DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (UserID) REFERENCES Users(UserID)
);
GO

-- ============================================
-- 7. ỨNG TUYỂN VIỆC LÀM (Applications)
-- Dành cho chức năng: Nhấn nút "Ứng tuyển"
-- ============================================
CREATE TABLE Applications (
    ApplicationID INT IDENTITY(1,1) PRIMARY KEY,
    JobID INT NOT NULL,
    UserID INT NOT NULL, -- Ứng viên ứng tuyển
    ResumeID INT, -- CV dùng để ứng tuyển
    CoverLetter NVARCHAR(MAX),
    Status VARCHAR(20) DEFAULT 'Pending', -- Pending, Reviewed, Interviewing, Rejected, Accepted
    AppliedAt DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (JobID) REFERENCES Jobs(JobID),
    FOREIGN KEY (UserID) REFERENCES Users(UserID),
    FOREIGN KEY (ResumeID) REFERENCES Resumes(ResumeID)
);
GO

-- ============================================
-- 8. VIỆC LÀM ĐÃ LƯU (Saved Jobs)
-- Dành cho chức năng: Nút thả tim (Lưu việc) trên Job Card
-- ============================================
CREATE TABLE SavedJobs (
    UserID INT NOT NULL,
    JobID INT NOT NULL,
    SavedAt DATETIME DEFAULT GETDATE(),
    PRIMARY KEY (UserID, JobID),
    FOREIGN KEY (UserID) REFERENCES Users(UserID),
    FOREIGN KEY (JobID) REFERENCES Jobs(JobID)
);
GO

-- ============================================
-- 9. BLOG & TIN TỨC (News Section)
-- Dành cho chức năng: Blog nghề nghiệp
-- ============================================
CREATE TABLE Articles (
    ArticleID INT IDENTITY(1,1) PRIMARY KEY,
    Title NVARCHAR(200) NOT NULL,
    CategoryName NVARCHAR(100), -- VD: Kỹ năng, Xu hướng, Lương thưởng
    ImageUrl VARCHAR(255),
    Content NVARCHAR(MAX),
    ViewsCount INT DEFAULT 0,
);
GO

-- ============================================
-- 10. THÔNG BÁO (Notifications)
-- Dành cho chức năng: Thông báo hệ thống cho Ứng viên/NTD
-- ============================================
CREATE TABLE Notifications (
    NotificationID INT IDENTITY(1,1) PRIMARY KEY,
    UserID INT NOT NULL,
    Title NVARCHAR(200) NOT NULL,
    Message NVARCHAR(MAX) NOT NULL,
    LinkUrl VARCHAR(255),
    IsRead BIT DEFAULT 0,
    CreatedAt DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (UserID) REFERENCES Users(UserID)
);
GO

-- ======================================================================
-- KỊCH BẢN THÊM DỮ LIỆU TÀI KHOẢN HR, CÔNG TY VÀ CÔNG VIỆC MẪU
-- Bao gồm cả tài khoản HR thường và HR có gói Premium (JobMarket Pro)
-- Mật khẩu mặc định cho tất cả tài khoản mới: 123456
-- ======================================================================

USE JobMarket;
GO

SET NOCOUNT ON;

-- 1. THÊM TÀI KHOẢN USER CHO CÁC NHÀ TUYỂN DỤNG (HR)
-- Mật khẩu PBKDF2 của '123456': /ywA==+6jP4=

-- User 6: HR Viettel Digital (Gói Premium - 90 ngày)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'hr@viettel.com.vn')
BEGIN
    INSERT INTO Users (FullName, Email, PasswordHash, Phone, Role, IsPremium, PremiumExpirationDate, CreatedAt)
    VALUES (N'Lê Hoàng Nam (HR Lead)', 'hr@viettel.com.vn', 
            '/ywA==+6jP4=', 
            '0988123456', 'Employer', 1, DATEADD(day, 90, GETDATE()), GETDATE());
END

-- User 7: HR Shopee Việt Nam (Gói Premium - 60 ngày)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'hr@shopee.vn')
BEGIN
    INSERT INTO Users (FullName, Email, PasswordHash, Phone, Role, IsPremium, PremiumExpirationDate, CreatedAt)
    VALUES (N'Nguyễn Phương Thảo (Talent Acquisition)', 'hr@shopee.vn', 
            '/ywA==+6jP4=', 
            '0977889900', 'Employer', 1, DATEADD(day, 60, GETDATE()), GETDATE());
END

-- User 8: HR Techcombank (Gói Standard/Free)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'hr@techcombank.com.vn')
BEGIN
    INSERT INTO Users (FullName, Email, PasswordHash, Phone, Role, IsPremium, PremiumExpirationDate, CreatedAt)
    VALUES (N'Phạm Minh Tuấn (Recruitment Manager)', 'hr@techcombank.com.vn', 
            '/ywA==+6jP4=', 
            '0966554433', 'Employer', 0, NULL, GETDATE());
END

-- User 9: HR Momo (Gói Premium - 30 ngày)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'hr@momo.vn')
BEGIN
    INSERT INTO Users (FullName, Email, PasswordHash, Phone, Role, IsPremium, PremiumExpirationDate, CreatedAt)
    VALUES (N'Võ Hoàng Yến (HR Specialist)', 'hr@momo.vn', 
            '/ywA==+6jP4=', 
            '0911223344', 'Employer', 1, DATEADD(day, 30, GETDATE()), GETDATE());
END

-- User 10: HR VinGroup / VinFast (Gói Standard/Free)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'hr@vingroup.net')
BEGIN
    INSERT INTO Users (FullName, Email, PasswordHash, Phone, Role, IsPremium, PremiumExpirationDate, CreatedAt)
    VALUES (N'Đỗ Quốc Khánh (Senior HR)', 'hr@vingroup.net', 
            '/ywA==+6jP4=', 
            '0933445566', 'Employer', 0, NULL, GETDATE());
END
GO

-- 2. THÊM THÔNG TIN CÔNG TY (COMPANIES)
DECLARE @ViettelUid INT = (SELECT UserID FROM Users WHERE Email = 'hr@viettel.com.vn');
DECLARE @ShopeeUid INT = (SELECT UserID FROM Users WHERE Email = 'hr@shopee.vn');
DECLARE @TcbUid INT = (SELECT UserID FROM Users WHERE Email = 'hr@techcombank.com.vn');
DECLARE @MomoUid INT = (SELECT UserID FROM Users WHERE Email = 'hr@momo.vn');
DECLARE @VinUid INT = (SELECT UserID FROM Users WHERE Email = 'hr@vingroup.net');

IF NOT EXISTS (SELECT 1 FROM Companies WHERE CompanyName = N'Tổng Công ty Giải pháp Doanh nghiệp Viettel (Viettel Solutions)')
BEGIN
    INSERT INTO Companies (UserID, CompanyName, LogoUrl, Industry, Address, Website, Description, IsVerified, CreatedAt)
    VALUES (@ViettelUid, N'Tổng Công ty Giải pháp Doanh nghiệp Viettel (Viettel Solutions)', 
            'https://cdn.haitrieu.com/wp-content/uploads/2022/01/Logo-Viettel-Solutions.png', 
            N'IT - Phần mềm & Viễn thông', N'Số 1 Trần Hữu Dực, Mỹ Đình 2, Nam Từ Liêm, Hà Nội', 
            'https://viettelsolutions.vn', 
            N'Đơn vị tiên phong thực hiện sứ mệnh chuyển đổi số quốc gia của Tập đoàn Công nghiệp - Viễn thông Quân đội Viettel.', 
            1, GETDATE());
END

IF NOT EXISTS (SELECT 1 FROM Companies WHERE CompanyName = N'Shopee Việt Nam')
BEGIN
    INSERT INTO Companies (UserID, CompanyName, LogoUrl, Industry, Address, Website, Description, IsVerified, CreatedAt)
    VALUES (@ShopeeUid, N'Shopee Việt Nam', 
            'https://upload.wikimedia.org/wikipedia/commons/f/fe/Shopee.svg', 
            N'Thương mại điện tử & Fintech', N'Tầng 4-5 Tòa nhà Capital Place, 29 Liễu Giai, Ba Đình, Hà Nội', 
            'https://careers.shopee.vn', 
            N'Shopee là nền tảng thương mại điện tử hàng đầu tại Đông Nam Á và Đài Loan, cung cấp trải nghiệm mua sắm trực tuyến liền mạch, an toàn và nhanh chóng.', 
            1, GETDATE());
END

IF NOT EXISTS (SELECT 1 FROM Companies WHERE CompanyName = N'Ngân hàng TMCP Kỹ Thương Việt Nam (Techcombank)')
BEGIN
    INSERT INTO Companies (UserID, CompanyName, LogoUrl, Industry, Address, Website, Description, IsVerified, CreatedAt)
    VALUES (@TcbUid, N'Ngân hàng TMCP Kỹ Thương Việt Nam (Techcombank)', 
            'https://cdn.haitrieu.com/wp-content/uploads/2022/01/Logo-Techcombank-TCB.png', 
            N'Tài chính - Ngân hàng', N'Số 6 Quang Trung, Trần Hưng Đạo, Hoàn Kiếm, Hà Nội', 
            'https://techcombank.com', 
            N'Một trong những ngân hàng thương mại cổ phần lớn nhất Việt Nam dẫn đầu về trải nghiệm khách hàng và giải pháp tài chính toàn diện.', 
            1, GETDATE());
END

IF NOT EXISTS (SELECT 1 FROM Companies WHERE CompanyName = N'Công ty Cổ phần Dịch vụ Di động Trực tuyến (Ví MoMo)')
BEGIN
    INSERT INTO Companies (UserID, CompanyName, LogoUrl, Industry, Address, Website, Description, IsVerified, CreatedAt)
    VALUES (@MomoUid, N'Công ty Cổ phần Dịch vụ Di động Trực tuyến (Ví MoMo)', 
            'https://upload.wikimedia.org/wikipedia/vi/f/fe/MoMo_Logo.png', 
            N'Fintech & Thanh toán số', N'Tầng 6, Tòa nhà Phú Mỹ Hưng, 08 Hoàng Văn Thái, Quận 7, TP. HCM', 
            'https://momo.vn', 
            N'Siêu ứng dụng số 1 Việt Nam với hơn 31 triệu người dùng tin cậy thanh toán và tài chính thông minh.', 
            1, GETDATE());
END

IF NOT EXISTS (SELECT 1 FROM Companies WHERE CompanyName = N'Tập đoàn Vingroup')
BEGIN
    INSERT INTO Companies (UserID, CompanyName, LogoUrl, Industry, Address, Website, Description, IsVerified, CreatedAt)
    VALUES (@VinUid, N'Tập đoàn Vingroup', 
            'https://cdn.haitrieu.com/wp-content/uploads/2022/01/Logo-Vingroup.png', 
            N'Đa ngành & Công nghệ cao', N'Số 7 Đường Bằng Lăng 1, KĐT Sinh thái Vinhomes Riverside, Long Biên, Hà Nội', 
            'https://vingroup.net', 
            N'Tập đoàn kinh tế tư nhân đa ngành hàng đầu Việt Nam tập trung vào 3 trụ cột: Công nghệ - Công nghiệp, Thương mại Dịch vụ, Thiện nguyện Xã hội.', 
            1, GETDATE());
END
GO

-- 3. THÊM TIN ĐĂNG TUYỂN DỤNG ĐA DẠNG CHO CÁC CÔNG TY TRÊN
DECLARE @CidViettel INT = (SELECT CompanyID FROM Companies WHERE CompanyName LIKE N'%Viettel Solutions%');
DECLARE @CidShopee INT = (SELECT CompanyID FROM Companies WHERE CompanyName LIKE N'%Shopee Việt Nam%');
DECLARE @CidTcb INT = (SELECT CompanyID FROM Companies WHERE CompanyName LIKE N'%Techcombank%');
DECLARE @CidMomo INT = (SELECT CompanyID FROM Companies WHERE CompanyName LIKE N'%Ví MoMo%');
DECLARE @CidVin INT = (SELECT CompanyID FROM Companies WHERE CompanyName LIKE N'%Vingroup%');

-- Công việc Viettel (Cloud, DevOps, An toàn thông tin)
IF NOT EXISTS (SELECT 1 FROM Jobs WHERE Title = N'DevOps / Cloud Solutions Engineer (AWS/Kubernetes)' AND CompanyID = @CidViettel)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidViettel, 1, N'DevOps / Cloud Solutions Engineer (AWS/Kubernetes)', N'30 - 55 Triệu', N'Hà Nội', N'Full-time',
            N'Vận hành hệ thống hạ tầng Cloud quy mô lớn, thiết kế triển khai CI/CD pipeline và tối ưu chi phí hạ tầng doanh nghiệp.',
            N'Tối thiểu 3 năm kinh nghiệm Docker, K8s, CI/CD Jenkins/GitLab. Có chứng chỉ AWS/GCP là lợi thế.',
            N'Chế độ đãi ngộ hàng đầu, thưởng dự án, du lịch nghỉ dưỡng chuẩn tập đoàn quân đội, đào tạo quốc tế.',
            1, 1, 0, 'Active', DATEADD(day, 60, GETDATE()), GETDATE());
END

IF NOT EXISTS (SELECT 1 FROM Jobs WHERE Title = N'Chuyên viên An toàn Thông tin (Cyber Security Specialist)' AND CompanyID = @CidViettel)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidViettel, 1, N'Chuyên viên An toàn Thông tin (Cyber Security Specialist)', N'25 - 45 Triệu', N'Hà Nội', N'Full-time',
            N'Đánh giá an ninh mạng hệ thống thông tin trọng yếu, ứng cứu sự cố và tham gia kiểm thử xâm nhập (Penetration Testing).',
            N'Kinh nghiệm 2 năm về SOC, SIEM, pentest web/mobile. Ưu tiên chứng chỉ CEH, CISSP, OSCP.',
            N'Môi trường nghiên cứu đỉnh cao, lương thưởng cạnh tranh, bảo hiểm sức khỏe VIP cho người thân.',
            1, 1, 1, 'Active', DATEADD(day, 45, GETDATE()), GETDATE());
END

-- Công việc Shopee (Product Manager, Data Analyst, Marketing)
IF NOT EXISTS (SELECT 1 FROM Jobs WHERE Title = N'Senior Product Manager (ShopeePay & Marketplace)' AND CompanyID = @CidShopee)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidShopee, 1, N'Senior Product Manager (ShopeePay & Marketplace)', N'40 - 70 Triệu', N'Hà Nội', N'Full-time',
            N'Định hướng phát triển tính năng sản phẩm cho người tiêu dùng và nhà bán hàng, dẫn dắt đội ngũ kỹ sư và thiết kế đa quốc gia.',
            N'Từ 4 năm kinh nghiệm làm Product Management mảng E-commerce, Fintech hoặc Tech Product. Tiếng Anh lưu loát.',
            N'Gói ESOP, phụ cấp ăn trưa hàng ngày, môi trường công nghệ quốc tế năng động, bảo hiểm quốc tế cao cấp.',
            1, 1, 0, 'Active', DATEADD(day, 60, GETDATE()), GETDATE());
END

IF NOT EXISTS (SELECT 1 FROM Jobs WHERE Title = N'Data Analyst / Business Intelligence Specialist' AND CompanyID = @CidShopee)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidShopee, 3, N'Data Analyst / Business Intelligence Specialist', N'22 - 38 Triệu', N'Hà Nội', N'Full-time',
            N'Phân tích hành vi người tiêu dùng, xây dựng Dashboard báo cáo thời gian thực phục vụ các chiến dịch siêu sale.',
            N'Thành thạo SQL, Python, Tableau / PowerBI. Kỹ năng tư duy logic và giải quyết vấn đề số liệu nhạy bén.',
            N'Lương thưởng cạnh tranh, trà sữa snack miễn phí tại văn phòng, teambuilding thường niên.',
            0, 1, 0, 'Active', DATEADD(day, 45, GETDATE()), GETDATE());
END

IF NOT EXISTS (SELECT 1 FROM Jobs WHERE Title = N'Brand Marketing Campaign Lead (Mega Sales)' AND CompanyID = @CidShopee)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidShopee, 2, N'Brand Marketing Campaign Lead (Mega Sales)', N'25 - 40 Triệu', N'Hà Nội', N'Full-time',
            N'Lên kế hoạch và thực thi các chiến dịch marketing mùa lễ hội và ngày đôi, hợp tác cùng các KOL/KOC hàng đầu.',
            N'3 năm kinh nghiệm trong ngành truyền thông, digital marketing, sáng tạo nội dung quy mô lớn.',
            N'Cơ hội thăng tiến nhanh, ngân sách marketing lớn để phát huy sáng tạo, thưởng doanh số chiến dịch hấp dẫn.',
            1, 0, 1, 'Active', DATEADD(day, 30, GETDATE()), GETDATE());
END

-- Công việc Techcombank (Data Engineer, Quan he Khach hang Doanh nghiep, Kiem toan Noi bo)
IF NOT EXISTS (SELECT 1 FROM Jobs WHERE Title = N'Big Data Engineer (Data Platform & Spark)' AND CompanyID = @CidTcb)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidTcb, 1, N'Big Data Engineer (Data Platform & Spark)', N'35 - 60 Triệu', N'Hà Nội', N'Full-time',
            N'Xây dựng kiến trúc dữ liệu Lakehouse cho ngân hàng số, xử lý dữ liệu giao dịch quy mô hàng triệu transaction mỗi ngày.',
            N'Thành thạo Apache Spark, Hadoop, Kafka, Python/Scala, Data Modeling. Có kinh nghiệm trong ngân hàng/fintech là lợi thế.',
            N'Thưởng hiệu quả công việc từ 3-6 tháng lương, bảo hiểm sức khỏe toàn diện, cơ hội học hỏi từ các chuyên gia toàn cầu.',
            1, 1, 0, 'Active', DATEADD(day, 60, GETDATE()), GETDATE());
END

IF NOT EXISTS (SELECT 1 FROM Jobs WHERE Title = N'Chuyên viên Khách hàng Doanh nghiệp Lớn (Corporate RM)' AND CompanyID = @CidTcb)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidTcb, 3, N'Chuyên viên Khách hàng Doanh nghiệp Lớn (Corporate RM)', N'18 - 35 Triệu', N'Hà Nội', N'Full-time',
            N'Tìm kiếm, phát triển và quản lý danh mục khách hàng doanh nghiệp, tư vấn giải pháp tín dụng và tài trợ thương mại.',
            N'Tốt nghiệp ĐH chuyên ngành Kinh tế, Tài chính - Ngân hàng. Kỹ năng đàm phán xuất sắc và am hiểu thị trường tài chính.',
            N'Hoa hồng và thưởng chỉ tiêu không giới hạn, lộ trình thăng tiến rõ ràng lên vị trí Giám đốc quan hệ khách hàng.',
            0, 1, 0, 'Active', DATEADD(day, 45, GETDATE()), GETDATE());
END

IF NOT EXISTS (SELECT 1 FROM Jobs WHERE Title = N'Chuyên viên Kiểm toán Nội bộ & Quản lý Rủi ro' AND CompanyID = @CidTcb)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidTcb, 4, N'Chuyên viên Kiểm toán Nội bộ & Quản lý Rủi ro', N'20 - 32 Triệu', N'Hà Nội', N'Full-time',
            N'Thực hiện kiểm toán định kỳ các hoạt động vận hành, tín dụng và hệ thống CNTT của ngân hàng nhằm phát hiện sớm rủi ro.',
            N'Có kinh nghiệm 2+ năm tại các công ty kiểm toán Big 4 hoặc ngân hàng. Có chứng chỉ CIA, CPA, ACCA là lợi thế lớn.',
            N'Chế độ phúc lợi ngân hàng top đầu thị trường, môi trường làm việc minh bạch, chuyên nghiệp.',
            0, 0, 0, 'Active', DATEADD(day, 50, GETDATE()), GETDATE());
END

-- Công việc Ví MoMo (Backend Go/Java, Mobile Flutter/React Native, UI/UX Designer)
IF NOT EXISTS (SELECT 1 FROM Jobs WHERE Title = N'Senior Backend Engineer (Golang / High Concurrency)' AND CompanyID = @CidMomo)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidMomo, 1, N'Senior Backend Engineer (Golang / High Concurrency)', N'35 - 55 Triệu', N'TP. HCM', N'Full-time',
            N'Thiết kế và phát triển các microservices chịu tải cao (High Concurrency), đảm bảo giao dịch tiền tệ an toàn và độ trễ thấp.',
            N'Thành thạo Golang hoặc Java, kinh nghiệm Microservices, Redis, Kafka, gRPC, phân tán database.',
            N'Lương tháng 13 + thưởng KPI, gói chăm sóc sức khỏe VIP, ngày nghỉ phép 15 ngày/năm, làm việc hybrid linh hoạt.',
            1, 1, 1, 'Active', DATEADD(day, 40, GETDATE()), GETDATE());
END

IF NOT EXISTS (SELECT 1 FROM Jobs WHERE Title = N'Mobile Engineer (iOS / Android / Flutter)' AND CompanyID = @CidMomo)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidMomo, 1, N'Mobile Engineer (iOS / Android / Flutter)', N'25 - 45 Triệu', N'TP. HCM', N'Full-time',
            N'Xây dựng các mini-app và tính năng thanh toán mượt mà trên ứng dụng MoMo phục vụ hàng chục triệu người dùng.',
            N'Thành thạo Kotlin/Swift hoặc Flutter. Từng phát hành ứng dụng lên Google Play / App Store.',
            N'Được cấp Macbook Pro cấu hình cao, bảo hiểm sức khỏe Bảo Việt, môi trường công nghệ trẻ trung, cởi mở.',
            0, 1, 0, 'Active', DATEADD(day, 45, GETDATE()), GETDATE());
END

IF NOT EXISTS (SELECT 1 FROM Jobs WHERE Title = N'Senior UI/UX Product Designer' AND CompanyID = @CidMomo)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidMomo, 2, N'Senior UI/UX Product Designer', N'22 - 38 Triệu', N'TP. HCM', N'Full-time',
            N'Nghiên cứu hành vi người dùng (User Research), thiết kế luồng trải nghiệm thanh toán và thiết kế Design System cho MoMo.',
            N'Có Portfolio thực tế ấn tượng về ứng dụng Mobile, thành thạo Figma, Design System và Animation tương tác.',
            N'Không gian làm việc sáng tạo, khu vực giải trí gym, PS5, trà cà phê miễn phí, thưởng dự án hấp dẫn.',
            1, 0, 0, 'Active', DATEADD(day, 60, GETDATE()), GETDATE());
END

-- Công việc Vingroup (AI Research Engineer, Chuyên viên Kế toán Thuế)
IF NOT EXISTS (SELECT 1 FROM Jobs WHERE Title = N'Kỹ sư Nghiên cứu AI / Machine Learning (VinAI - VinFast)' AND CompanyID = @CidVin)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidVin, 1, N'Kỹ sư Nghiên cứu AI / Machine Learning (VinAI - VinFast)', N'45 - 80 Triệu', N'Hà Nội', N'Full-time',
            N'Nghiên cứu và triển khai mô hình học sâu cho xe điện tự hành (Computer Vision, Sensor Fusion, Autonomous Driving).',
            N'Có bằng Thạc sĩ/Tiến sĩ hoặc kinh nghiệm xuất sắc trong Computer Vision, Deep Learning (PyTorch, TensorRT).',
            N'Thu nhập xứng tầm tài năng, chính sách ưu đãi mua nhà VinHomes và xe VinFast, cơ hội công tác quốc tế.',
            1, 1, 0, 'Active', DATEADD(day, 60, GETDATE()), GETDATE());
END

IF NOT EXISTS (SELECT 1 FROM Jobs WHERE Title = N'Chuyên viên Kế toán Thuế & Quản trị Tài chính' AND CompanyID = @CidVin)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidVin, 4, N'Chuyên viên Kế toán Thuế & Quản trị Tài chính', N'18 - 28 Triệu', N'Hà Nội', N'Full-time',
            N'Lập báo cáo tài chính hợp nhất, quyết toán thuế doanh nghiệp, kiểm soát dòng tiền và lập kế hoạch ngân sách hàng quý.',
            N'Tốt nghiệp ĐH chuyên ngành Kế toán - Kiểm toán, ít nhất 3 năm kinh nghiệm kế toán tổng hợp ở các tập đoàn lớn.',
            N'Được hưởng đầy đủ phúc lợi trong hệ sinh thái Vingroup (Vinmec, Vinschool, Vinpearl), thưởng tháng 13.',
            0, 0, 0, 'Active', DATEADD(day, 45, GETDATE()), GETDATE());
END
GO

-- 4. THÊM LỊCH SỬ GIAO DỊCH GÓI DỊCH VỤ PREMIUM MẪU CHO ADMIN XEM DOANH THU
DECLARE @UidViettel INT = (SELECT UserID FROM Users WHERE Email = 'hr@viettel.com.vn');
DECLARE @UidShopee INT = (SELECT UserID FROM Users WHERE Email = 'hr@shopee.vn');
DECLARE @UidMomo INT = (SELECT UserID FROM Users WHERE Email = 'hr@momo.vn');

IF NOT EXISTS (SELECT 1 FROM Transactions WHERE UserID = @UidViettel)
BEGIN
    INSERT INTO Transactions (UserID, PlanID, Amount, Status, CreatedAt)
    VALUES (@UidViettel, 2, 999000, 'Completed', DATEADD(day, -5, GETDATE()));
END

IF NOT EXISTS (SELECT 1 FROM Transactions WHERE UserID = @UidShopee)
BEGIN
    INSERT INTO Transactions (UserID, PlanID, Amount, Status, CreatedAt)
    VALUES (@UidShopee, 2, 999000, 'Completed', DATEADD(day, -12, GETDATE()));
END

IF NOT EXISTS (SELECT 1 FROM Transactions WHERE UserID = @UidMomo)
BEGIN
    INSERT INTO Transactions (UserID, PlanID, Amount, Status, CreatedAt)
    VALUES (@UidMomo, 1, 199000, 'Completed', DATEADD(day, -2, GETDATE()));
END
GO

PRINT N'Hoàn tất thêm dữ liệu tài khoản HR, Công ty, Việc làm và Giao dịch mẫu!';


-- 5. BẢNG BÁO CÁO TIN TUYỂN DỤNG (JobReports)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'JobReports')
BEGIN
    CREATE TABLE JobReports (
        ReportID INT IDENTITY(1,1) PRIMARY KEY,
        JobID INT NOT NULL FOREIGN KEY REFERENCES Jobs(JobID) ON DELETE CASCADE,
        UserID INT NOT NULL FOREIGN KEY REFERENCES Users(UserID),
        Reason NVARCHAR(255) NOT NULL,
        Details NVARCHAR(1000) NULL,
        Status NVARCHAR(50) DEFAULT 'Pending',
        CreatedAt DATETIME DEFAULT GETDATE()
    );
END
GO
