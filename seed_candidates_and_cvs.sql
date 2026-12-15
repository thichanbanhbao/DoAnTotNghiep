-- ======================================================================
-- BỔ SUNG TÀI KHOẢN ỨNG VIÊN, HỒ SƠ CV VÀ ĐƠN ỨNG TUYỂN (CHUẨN CHẮC CHẮN)
-- ĐÃ CÓ CỘT IsLocked = 0 VÀ HASH MẬT KHẨU CHUẨN PBKDF2 CHO '123456'
-- ======================================================================

USE JobMarket;
GO

SET NOCOUNT ON;

-- 1. TẠO CÁC TÀI KHOẢN ỨNG VIÊN (CANDIDATES)
-- Candidate 1: Trần Đăng Khoa (Senior DevOps & Cloud - Khớp hoàn hảo 90% High)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'khoa.devops@gmail.com')
BEGIN
    INSERT INTO Users (FullName, Email, PasswordHash, Phone, Role, IsPremium, PremiumExpirationDate, IsLocked, CreatedAt)
    VALUES (N'Trần Đăng Khoa', 'khoa.devops@gmail.com', 
            '$pbkdf2$100000$mUFsEr7VU7zX1kqN6M/ywA==$ogBPxdYPcca1nVnG5ysGlHgU4oIAnyIx3HGcXO+6jP4=', 
            '0912111222', 'Candidate', 1, DATEADD(day, 60, GETDATE()), 0, GETDATE());
END

-- Candidate 2: Lê Hoàng Long (Backend Golang & Node.js - Khớp vừa/trung bình 66% Medium)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'long.backend@gmail.com')
BEGIN
    INSERT INTO Users (FullName, Email, PasswordHash, Phone, Role, IsPremium, PremiumExpirationDate, IsLocked, CreatedAt)
    VALUES (N'Lê Hoàng Long', 'long.backend@gmail.com', 
            '$pbkdf2$100000$mUFsEr7VU7zX1kqN6M/ywA==$ogBPxdYPcca1nVnG5ysGlHgU4oIAnyIx3HGcXO+6jP4=', 
            '0912333444', 'Candidate', 0, NULL, 0, GETDATE());
END

-- Candidate 3: Nguyễn Phương Thảo (Chuyên viên Kế toán / Kiểm toán - Lệch hoàn toàn 37% Low)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'thao.ketoan@gmail.com')
BEGIN
    INSERT INTO Users (FullName, Email, PasswordHash, Phone, Role, IsPremium, PremiumExpirationDate, IsLocked, CreatedAt)
    VALUES (N'Nguyễn Phương Thảo', 'thao.ketoan@gmail.com', 
            '$pbkdf2$100000$mUFsEr7VU7zX1kqN6M/ywA==$ogBPxdYPcca1nVnG5ysGlHgU4oIAnyIx3HGcXO+6jP4=', 
            '0912555666', 'Candidate', 0, NULL, 0, GETDATE());
END

-- Candidate 4: Hoàng Văn Nam (Senior .NET Backend - Khớp rất cao 90% High)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'nam.dotnet@gmail.com')
BEGIN
    INSERT INTO Users (FullName, Email, PasswordHash, Phone, Role, IsPremium, PremiumExpirationDate, IsLocked, CreatedAt)
    VALUES (N'Hoàng Văn Nam', 'nam.dotnet@gmail.com', 
            '$pbkdf2$100000$mUFsEr7VU7zX1kqN6M/ywA==$ogBPxdYPcca1nVnG5ysGlHgU4oIAnyIx3HGcXO+6jP4=', 
            '0912777888', 'Candidate', 1, DATEADD(day, 90, GETDATE()), 0, GETDATE());
END

-- Candidate 5: Phạm Thu Trang (Frontend ReactJS/VueJS - Lệch chuyên môn Backend 51% Medium)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'trang.frontend@gmail.com')
BEGIN
    INSERT INTO Users (FullName, Email, PasswordHash, Phone, Role, IsPremium, PremiumExpirationDate, IsLocked, CreatedAt)
    VALUES (N'Phạm Thu Trang', 'trang.frontend@gmail.com', 
            '$pbkdf2$100000$mUFsEr7VU7zX1kqN6M/ywA==$ogBPxdYPcca1nVnG5ysGlHgU4oIAnyIx3HGcXO+6jP4=', 
            '0912999000', 'Candidate', 0, NULL, 0, GETDATE());
END

-- Candidate 6: Vũ Đức Thịnh (Sinh viên CNTT Mới tốt nghiệp / Fresher 46% Medium)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'thinh.intern@gmail.com')
BEGIN
    INSERT INTO Users (FullName, Email, PasswordHash, Phone, Role, IsPremium, PremiumExpirationDate, IsLocked, CreatedAt)
    VALUES (N'Vũ Đức Thịnh', 'thinh.intern@gmail.com', 
            '$pbkdf2$100000$mUFsEr7VU7zX1kqN6M/ywA==$ogBPxdYPcca1nVnG5ysGlHgU4oIAnyIx3HGcXO+6jP4=', 
            '0913123456', 'Candidate', 0, NULL, 0, GETDATE());
END
GO

-- 2. TẠO HỒ SƠ CV CHO TỪNG ỨNG VIÊN
DECLARE @UidKhoa INT = (SELECT UserID FROM Users WHERE Email = 'khoa.devops@gmail.com');
DECLARE @UidLong INT = (SELECT UserID FROM Users WHERE Email = 'long.backend@gmail.com');
DECLARE @UidThao INT = (SELECT UserID FROM Users WHERE Email = 'thao.ketoan@gmail.com');
DECLARE @UidNam INT = (SELECT UserID FROM Users WHERE Email = 'nam.dotnet@gmail.com');
DECLARE @UidTrang INT = (SELECT UserID FROM Users WHERE Email = 'trang.frontend@gmail.com');
DECLARE @UidThinh INT = (SELECT UserID FROM Users WHERE Email = 'thinh.intern@gmail.com');

-- CV 1: Trần Đăng Khoa (Senior DevOps & Cloud Engineer)
IF @UidKhoa IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Resumes WHERE UserID = @UidKhoa)
BEGIN
    INSERT INTO Resumes (UserID, ResumeTitle, HtmlContent, IsDefault, CreatedAt, UpdatedAt)
    VALUES (@UidKhoa, N'CV Trần Đăng Khoa - Senior DevOps & Cloud Solutions',
            N'<div style="font-family: Segoe UI, Arial, sans-serif; padding: 25px; line-height: 1.6; color: #222;">
                <div style="border-bottom: 2px solid #00b14f; padding-bottom: 15px; margin-bottom: 20px;">
                    <h1 style="color: #00b14f; margin: 0 0 5px 0;">TRẦN ĐĂNG KHOA</h1>
                    <h3 style="color: #555; margin: 0 0 10px 0; font-weight: normal;">Senior DevOps & Cloud Solutions Engineer</h3>
                    <div>Email: khoa.devops@gmail.com | SĐT: 0912111222 | Địa chỉ: Hà Nội</div>
                </div>
                <h3 style="color: #00b14f; border-bottom: 1px solid #eee; padding-bottom: 5px;">TÓM TẮT NĂNG LỰC</h3>
                <p>Kỹ sư DevOps với hơn 4 năm kinh nghiệm chuyên sâu về kiến trúc hạ tầng Cloud AWS, container hóa với Docker và Kubernetes (K8s). Thành thạo xây dựng hệ thống CI/CD tự động bằng Jenkins, GitLab CI, Terraform, quản trị hệ thống Linux và giải pháp Microservices.</p>
                <h3 style="color: #00b14f; border-bottom: 1px solid #eee; padding-bottom: 5px;">KỸ NĂNG CHUYÊN MÔN</h3>
                <p><strong>Cloud & DevOps:</strong> AWS (EC2, S3, RDS, Lambda, EKS), Docker, Kubernetes, CI/CD, Jenkins, GitLab CI, Terraform, Linux (Ubuntu/CentOS), Shell Script, Git, Microservices, Prometheus, Grafana.</p>
                <h3 style="color: #00b14f; border-bottom: 1px solid #eee; padding-bottom: 5px;">KINH NGHIỆM LÀM VIỆC</h3>
                <p><strong>Lead DevOps Engineer - Tập đoàn Công nghệ (2022 - Nay)</strong><br/>
                - Vận hành cụm Kubernetes với hơn 150 microservices, đảm bảo uptime đạt 99.95%.<br/>
                - Thiết kế và triển khai pipeline CI/CD tự động, rút ngắn thời gian release từ 2 ngày xuống 30 phút.<br/>
                - Tối ưu hóa chi phí hạ tầng Cloud AWS tiết kiệm 25% ngân sách mỗi tháng.</p>
                <h3 style="color: #00b14f; border-bottom: 1px solid #eee; padding-bottom: 5px;">HỌC VẤN & CHỨNG CHỈ</h3>
                <p>Đại học Bách Khoa Hà Nội - Kỹ sư Công nghệ Thông tin (GPA: 3.5/4.0)<br/>
                Chứng chỉ quốc tế: AWS Certified Solutions Architect - Associate, CKA (Certified Kubernetes Administrator).</p>
            </div>', 1, GETDATE(), GETDATE());
END

-- CV 2: Lê Hoàng Long (Backend Developer)
IF @UidLong IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Resumes WHERE UserID = @UidLong)
BEGIN
    INSERT INTO Resumes (UserID, ResumeTitle, HtmlContent, IsDefault, CreatedAt, UpdatedAt)
    VALUES (@UidLong, N'CV Lê Hoàng Long - Backend Developer',
            N'<div style="font-family: Segoe UI, Arial, sans-serif; padding: 25px; line-height: 1.6; color: #222;">
                <div style="border-bottom: 2px solid #1890ff; padding-bottom: 15px; margin-bottom: 20px;">
                    <h1 style="color: #1890ff; margin: 0 0 5px 0;">LÊ HOÀNG LONG</h1>
                    <h3 style="color: #555; margin: 0 0 10px 0; font-weight: normal;">Backend Developer (Node.js / Golang)</h3>
                    <div>Email: long.backend@gmail.com | SĐT: 0912333444 | Địa chỉ: Hà Nội</div>
                </div>
                <h3 style="color: #1890ff; border-bottom: 1px solid #eee; padding-bottom: 5px;">TÓM TẮT NĂNG LỰC</h3>
                <p>Lập trình viên Backend hơn 2 năm kinh nghiệm thiết kế RESTful API và phát triển hệ thống xử lý giao dịch sử dụng Node.js, Express, Golang và cơ sở dữ liệu MongoDB, PostgreSQL. Có kiến thức nền tảng về Linux và Docker container.</p>
                <h3 style="color: #1890ff; border-bottom: 1px solid #eee; padding-bottom: 5px;">KỸ NĂNG CHUYÊN MÔN</h3>
                <p><strong>Kỹ năng:</strong> Node.js, Golang, RESTful API, PostgreSQL, MongoDB, Docker, Git, Linux, Microservices cơ bản.</p>
                <h3 style="color: #1890ff; border-bottom: 1px solid #eee; padding-bottom: 5px;">KINH NGHIỆM LÀM VIỆC</h3>
                <p><strong>Backend Developer - Tech Solutions (2024 - Nay)</strong><br/>
                - Xây dựng hệ thống REST API cho ứng dụng quản lý kho và thanh toán.<br/>
                - Container hóa dịch vụ bằng Docker, chạy thử nghiệm trên máy chủ Linux.</p>
                <h3 style="color: #1890ff; border-bottom: 1px solid #eee; padding-bottom: 5px;">HỌC VẤN</h3>
                <p>Đại học Công Nghệ - ĐHQGHN - Cử nhân Công nghệ Thông tin.</p>
            </div>', 1, GETDATE(), GETDATE());
END

-- CV 3: Nguyễn Phương Thảo (Chuyên viên Kế toán & Kiểm toán)
IF @UidThao IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Resumes WHERE UserID = @UidThao)
BEGIN
    INSERT INTO Resumes (UserID, ResumeTitle, HtmlContent, IsDefault, CreatedAt, UpdatedAt)
    VALUES (@UidThao, N'CV Nguyễn Phương Thảo - Chuyên viên Kế toán Tổng hợp',
            N'<div style="font-family: Segoe UI, Arial, sans-serif; padding: 25px; line-height: 1.6; color: #222;">
                <div style="border-bottom: 2px solid #e74c3c; padding-bottom: 15px; margin-bottom: 20px;">
                    <h1 style="color: #e74c3c; margin: 0 0 5px 0;">NGUYỄN PHƯƠNG THẢO</h1>
                    <h3 style="color: #555; margin: 0 0 10px 0; font-weight: normal;">Chuyên viên Kế toán Tổng hợp & Thuế</h3>
                    <div>Email: thao.ketoan@gmail.com | SĐT: 0912555666 | Địa chỉ: Hà Nội</div>
                </div>
                <h3 style="color: #e74c3c; border-bottom: 1px solid #eee; padding-bottom: 5px;">MỤC TIÊU NGHỀ NGHIỆP</h3>
                <p>Chuyên viên Kế toán với 3 năm kinh nghiệm lập báo cáo tài chính, quyết toán thuế thu nhập doanh nghiệp, theo dõi công nợ và kiểm soát chi phí nội bộ.</p>
                <h3 style="color: #e74c3c; border-bottom: 1px solid #eee; padding-bottom: 5px;">KỸ NĂNG CHUYÊN MÔN</h3>
                <p><strong>Kế toán:</strong> Kế toán tài chính, Báo cáo thuế, Kiểm toán nội bộ, Phần mềm kế toán MISA, FAST, Kỹ năng Excel nâng cao, Quản lý dòng tiền.</p>
                <h3 style="color: #e74c3c; border-bottom: 1px solid #eee; padding-bottom: 5px;">KINH NGHIỆM LÀM VIỆC</h3>
                <p><strong>Kế toán viên - Công ty Thương mại & Dịch vụ (2023 - Nay)</strong><br/>
                - Lập báo cáo thuế quý, năm, hoàn thuế GTGT cho doanh nghiệp.<br/>
                - Kiểm kê chứng từ thu chi, đối chiếu số liệu ngân hàng và hạch toán sổ cái kế toán.</p>
                <h3 style="color: #e74c3c; border-bottom: 1px solid #eee; padding-bottom: 5px;">HỌC VẤN</h3>
                <p>Đại học Kinh tế Quốc dân - Cử nhân Kế toán Doanh nghiệp.</p>
            </div>', 1, GETDATE(), GETDATE());
END

-- CV 4: Hoàng Văn Nam (Senior .NET Backend Developer)
IF @UidNam IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Resumes WHERE UserID = @UidNam)
BEGIN
    INSERT INTO Resumes (UserID, ResumeTitle, HtmlContent, IsDefault, CreatedAt, UpdatedAt)
    VALUES (@UidNam, N'CV Hoàng Văn Nam - Senior .NET Developer',
            N'<div style="font-family: Segoe UI, Arial, sans-serif; padding: 25px; line-height: 1.6; color: #222;">
                <div style="border-bottom: 2px solid #52c41a; padding-bottom: 15px; margin-bottom: 20px;">
                    <h1 style="color: #52c41a; margin: 0 0 5px 0;">HOÀNG VĂN NAM</h1>
                    <h3 style="color: #555; margin: 0 0 10px 0; font-weight: normal;">Senior .NET Backend Developer / Technical Lead</h3>
                    <div>Email: nam.dotnet@gmail.com | SĐT: 0912777888 | Địa chỉ: Hà Nội</div>
                </div>
                <h3 style="color: #52c41a; border-bottom: 1px solid #eee; padding-bottom: 5px;">TÓM TẮT NĂNG LỰC</h3>
                <p>Hơn 3 năm kinh nghiệm phát triển phần mềm doanh nghiệp và fintech trên nền tảng .NET Core, C#, ASP.NET Core, SQL Server, Entity Framework Core, Microservices, Redis Cache, Docker, CI/CD, Clean Architecture và Unit Testing.</p>
                <h3 style="color: #52c41a; border-bottom: 1px solid #eee; padding-bottom: 5px;">KỸ NĂNG CHUYÊN MÔN</h3>
                <p><strong>Backend:</strong> C#, .NET, .NET Core, ASP.NET Core, Entity Framework Core, SQL Server, T-SQL, RESTful API, Microservices, Clean Architecture, SOLID, Docker, Redis, Unit Testing (xUnit), CI/CD.</p>
                <h3 style="color: #52c41a; border-bottom: 1px solid #eee; padding-bottom: 5px;">KINH NGHIỆM DỰ ÁN</h3>
                <p><strong>Senior .NET Engineer - Ngân hàng số (2023 - Nay)</strong><br/>
                - Thiết kế kiến trúc Microservices xử lý thanh toán trực tuyến trên nền ASP.NET Core và SQL Server.<br/>
                - Tối ưu hóa truy vấn cơ sở dữ liệu lớn, giảm thời gian phản hồi API từ 800ms xuống còn 120ms.<br/>
                - Viết Unit Test và tích hợp CI/CD tự động kiểm thử trước khi deploy lên môi trường Production.</p>
                <h3 style="color: #52c41a; border-bottom: 1px solid #eee; padding-bottom: 5px;">HỌC VẤN</h3>
                <p>Học viện Công nghệ Bưu chính Viễn thông (PTIT) - Chuyên ngành Kỹ thuật Phần mềm.</p>
            </div>', 1, GETDATE(), GETDATE());
END

-- CV 5: Phạm Thu Trang (Frontend React/Vue Developer)
IF @UidTrang IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Resumes WHERE UserID = @UidTrang)
BEGIN
    INSERT INTO Resumes (UserID, ResumeTitle, HtmlContent, IsDefault, CreatedAt, UpdatedAt)
    VALUES (@UidTrang, N'CV Phạm Thu Trang - Frontend Developer',
            N'<div style="font-family: Segoe UI, Arial, sans-serif; padding: 25px; line-height: 1.6; color: #222;">
                <div style="border-bottom: 2px solid #722ed1; padding-bottom: 15px; margin-bottom: 20px;">
                    <h1 style="color: #722ed1; margin: 0 0 5px 0;">PHẠM THU TRANG</h1>
                    <h3 style="color: #555; margin: 0 0 10px 0; font-weight: normal;">Frontend Developer & UI/UX Specialist</h3>
                    <div>Email: trang.frontend@gmail.com | SĐT: 0912999000 | Địa chỉ: TP. HCM</div>
                </div>
                <h3 style="color: #722ed1; border-bottom: 1px solid #eee; padding-bottom: 5px;">TÓM TẮT CHUYÊN MÔN</h3>
                <p>Lập trình viên giao diện người dùng với 2 năm kinh nghiệm chuyên môn về React, Vue.js, NuxtJS, TypeScript, TailwindCSS, Bootstrap và thiết kế Prototype Figma. Am hiểu trải nghiệm người dùng UI/UX và responsive design.</p>
                <h3 style="color: #722ed1; border-bottom: 1px solid #eee; padding-bottom: 5px;">KỸ NĂNG CHUYÊN MÔN</h3>
                <p><strong>Frontend:</strong> React, Vue.js, JavaScript, TypeScript, HTML/CSS, TailwindCSS, Bootstrap, Redux, Figma, UI/UX Design, Git.</p>
                <h3 style="color: #722ed1; border-bottom: 1px solid #eee; padding-bottom: 5px;">KINH NGHIỆM LÀM VIỆC</h3>
                <p><strong>Frontend Developer - Creative Agency (2024 - Nay)</strong><br/>
                - Xây dựng giao diện Web App thương mại điện tử bằng React và TailwindCSS.<br/>
                - Tối ưu điểm Core Web Vitals của Google đạt trên 90 điểm.</p>
                <h3 style="color: #722ed1; border-bottom: 1px solid #eee; padding-bottom: 5px;">HỌC VẤN</h3>
                <p>Đại học FPT - Chuyên ngành Kỹ thuật Phần mềm.</p>
            </div>', 1, GETDATE(), GETDATE());
END

-- CV 6: Vũ Đức Thịnh (Fresher / Intern)
IF @UidThinh IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Resumes WHERE UserID = @UidThinh)
BEGIN
    INSERT INTO Resumes (UserID, ResumeTitle, HtmlContent, IsDefault, CreatedAt, UpdatedAt)
    VALUES (@UidThinh, N'CV Vũ Đức Thịnh - Fresher IT',
            N'<div style="font-family: Segoe UI, Arial, sans-serif; padding: 25px; line-height: 1.6; color: #222;">
                <div style="border-bottom: 2px solid #fa8c16; padding-bottom: 15px; margin-bottom: 20px;">
                    <h1 style="color: #fa8c16; margin: 0 0 5px 0;">VŨ ĐỨC THỊNH</h1>
                    <h3 style="color: #555; margin: 0 0 10px 0; font-weight: normal;">Fresher / Intern Software Developer</h3>
                    <div>Email: thinh.intern@gmail.com | SĐT: 0913123456 | Địa chỉ: Hà Nội</div>
                </div>
                <h3 style="color: #fa8c16; border-bottom: 1px solid #eee; padding-bottom: 5px;">MỤC TIÊU NGHỀ NGHIỆP</h3>
                <p>Sinh viên năm cuối ngành Công nghệ thông tin muốn tìm kiếm cơ hội thực tập và học hỏi phát triển phần mềm trong môi trường chuyên nghiệp.</p>
                <h3 style="color: #fa8c16; border-bottom: 1px solid #eee; padding-bottom: 5px;">KỸ NĂNG NỀN TẢNG</h3>
                <p><strong>Cơ bản:</strong> C#, C/C++, HTML/CSS, SQL Server cơ bản, OOP, Git.</p>
                <h3 style="color: #fa8c16; border-bottom: 1px solid #eee; padding-bottom: 5px;">ĐỒ ÁN HỌC TẬP</h3>
                <p><strong>Website Bán Hàng Mini</strong>: Sử dụng C# ASP.NET Core cơ bản và SQL Server để quản lý danh mục sản phẩm và giỏ hàng.</p>
                <h3 style="color: #fa8c16; border-bottom: 1px solid #eee; padding-bottom: 5px;">HỌC VẤN</h3>
                <p>Đại học Giao thông Vận tải - Sinh viên năm 4 ngành CNTT (GPA: 3.1/4.0).</p>
            </div>', 1, GETDATE(), GETDATE());
END
GO

-- 3. NỘP ĐƠN ỨNG TUYỂN VÀO CÁC CÔNG VIỆC TRỌNG ĐIỂM ĐỂ TEST AI
DECLARE @JobDevOps INT = (SELECT TOP 1 JobID FROM Jobs WHERE Title LIKE N'%DevOps%AWS%');
DECLARE @JobDotNet INT = (SELECT TOP 1 JobID FROM Jobs WHERE Title LIKE N'%.NET Backend%');

DECLARE @UidKhoa INT = (SELECT UserID FROM Users WHERE Email = 'khoa.devops@gmail.com');
DECLARE @UidLong INT = (SELECT UserID FROM Users WHERE Email = 'long.backend@gmail.com');
DECLARE @UidThao INT = (SELECT UserID FROM Users WHERE Email = 'thao.ketoan@gmail.com');
DECLARE @UidNam INT = (SELECT UserID FROM Users WHERE Email = 'nam.dotnet@gmail.com');
DECLARE @UidTrang INT = (SELECT UserID FROM Users WHERE Email = 'trang.frontend@gmail.com');
DECLARE @UidThinh INT = (SELECT UserID FROM Users WHERE Email = 'thinh.intern@gmail.com');

DECLARE @CvKhoa INT = (SELECT ResumeID FROM Resumes WHERE UserID = @UidKhoa);
DECLARE @CvLong INT = (SELECT ResumeID FROM Resumes WHERE UserID = @UidLong);
DECLARE @CvThao INT = (SELECT ResumeID FROM Resumes WHERE UserID = @UidThao);
DECLARE @CvNam INT = (SELECT ResumeID FROM Resumes WHERE UserID = @UidNam);
DECLARE @CvTrang INT = (SELECT ResumeID FROM Resumes WHERE UserID = @UidTrang);
DECLARE @CvThinh INT = (SELECT ResumeID FROM Resumes WHERE UserID = @UidThinh);

-- NỘP ĐƠN VÀO JOB DEVOPS
IF @JobDevOps IS NOT NULL
BEGIN
    IF @UidKhoa IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Applications WHERE JobID = @JobDevOps AND UserID = @UidKhoa)
    BEGIN
        INSERT INTO Applications (JobID, UserID, ResumeID, CoverLetter, Status, AppliedAt)
        VALUES (@JobDevOps, @UidKhoa, @CvKhoa, 
                N'Kính gửi Viettel Solutions, tôi có 4 năm kinh nghiệm làm việc với AWS Cloud, Kubernetes K8s, Docker, CI/CD Jenkins, GitLab CI, Terraform và quản trị Linux. Tôi rất hào hứng muốn cống hiến vào hạ tầng Cloud chuyển đổi số của Viettel.', 
                'Pending', DATEADD(day, -2, GETDATE()));
    END

    IF @UidLong IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Applications WHERE JobID = @JobDevOps AND UserID = @UidLong)
    BEGIN
        INSERT INTO Applications (JobID, UserID, ResumeID, CoverLetter, Status, AppliedAt)
        VALUES (@JobDevOps, @UidLong, @CvLong, 
                N'Em chào anh/chị tuyển dụng, em là lập trình viên Backend có 2 năm kinh nghiệm Node.js, Golang, Linux và Docker. Em muốn thử sức mở rộng chuyên sâu sang mảng DevOps và hạ tầng điện toán đám mây.', 
                'Pending', DATEADD(day, -3, GETDATE()));
    END

    IF @UidThao IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Applications WHERE JobID = @JobDevOps AND UserID = @UidThao)
    BEGIN
        INSERT INTO Applications (JobID, UserID, ResumeID, CoverLetter, Status, AppliedAt)
        VALUES (@JobDevOps, @UidThao, @CvThao, 
                N'Tôi là cử nhân Kế toán muốn tìm kiếm cơ hội làm việc tại Tập đoàn Viettel. Tôi có kỹ năng tin học văn phòng và quản lý chứng từ tốt.', 
                'Pending', DATEADD(day, -4, GETDATE()));
    END
END

-- NỘP ĐƠN VÀO JOB .NET BACKEND DEVELOPER
IF @JobDotNet IS NOT NULL
BEGIN
    IF @UidNam IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Applications WHERE JobID = @JobDotNet AND UserID = @UidNam)
    BEGIN
        INSERT INTO Applications (JobID, UserID, ResumeID, CoverLetter, Status, AppliedAt)
        VALUES (@JobDotNet, @UidNam, @CvNam, 
                N'Tôi có hơn 3 năm kinh nghiệm lập trình C#, .NET Core, SQL Server, Entity Framework Core, Microservices, Clean Architecture và Docker. Rất mong có cơ hội phỏng vấn cùng quý công ty.', 
                'Pending', DATEADD(day, -1, GETDATE()));
    END

    IF @UidTrang IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Applications WHERE JobID = @JobDotNet AND UserID = @UidTrang)
    BEGIN
        INSERT INTO Applications (JobID, UserID, ResumeID, CoverLetter, Status, AppliedAt)
        VALUES (@JobDotNet, @UidTrang, @CvTrang, 
                N'Em là lập trình viên Frontend chuyên về React và Vue.js. Em mong muốn tìm hiểu thêm về kết nối API hệ thống Backend.', 
                'Pending', DATEADD(day, -2, GETDATE()));
    END

    IF @UidThinh IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Applications WHERE JobID = @JobDotNet AND UserID = @UidThinh)
    BEGIN
        INSERT INTO Applications (JobID, UserID, ResumeID, CoverLetter, Status, AppliedAt)
        VALUES (@JobDotNet, @UidThinh, @CvThinh, 
                N'Em là sinh viên năm cuối muốn ứng tuyển vị trí Fresher .NET Developer để học hỏi và tích lũy kinh nghiệm.', 
                'Pending', DATEADD(day, -3, GETDATE()));
    END
END
GO

PRINT N'Hoàn tất thêm ứng viên, hồ sơ CV và đơn ứng tuyển mẫu cho bài test AI!';
