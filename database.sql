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


-- ============================================
-- 11. BÁO CÁO CÔNG VIỆC (Job Reports)
-- Dành cho chức năng: Ứng viên báo cáo tin xấu / lừa đảo
-- ============================================
CREATE TABLE JobReports (
    ReportID INT IDENTITY(1,1) PRIMARY KEY,
    JobID INT NOT NULL,
    UserID INT NOT NULL,
    Reason NVARCHAR(255) NOT NULL,
    Details NVARCHAR(1000),
    Status NVARCHAR(50) DEFAULT 'Pending',
    CreatedAt DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (JobID) REFERENCES Jobs(JobID) ON DELETE CASCADE,
    FOREIGN KEY (UserID) REFERENCES Users(UserID)
);
GO
