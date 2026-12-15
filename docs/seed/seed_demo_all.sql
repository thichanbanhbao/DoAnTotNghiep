-- ======================================================================
-- JOBMARKET - SCRIPT DỮ LIỆU DEMO DUY NHẤT (CHẠY LẠI NHIỀU LẦN AN TOÀN)
-- Gộp từ: seed_data_rich.sql + seed_candidates_and_cvs.sql + seed_full_demo.sql
--         + dữ liệu cho bảng chức năng mới (lịch phỏng vấn, chat, nhật ký).
-- Mọi INSERT đều có điều kiện NOT EXISTS (idempotent) - không xóa dữ liệu hiện có.
-- Yêu cầu: đã chạy ứng dụng ít nhất 1 lần (EF Migrate tạo bảng + 5 tài khoản gốc:
--          admin@jobmarket.com, hr@fpt.com, hr@vng.com, vana@gmail.com, thib@gmail.com, mật khẩu 123456).
-- Cách chạy:
--   sqlcmd -S "<SERVER>" -d JobMarket -E -f 65001 -i docs\seed\seed_demo_all.sql
--   (hoặc mở bằng SSMS và nhấn Execute; file mã hóa UTF-8)
-- ======================================================================

USE JobMarket;
GO
-- ======================================================================
-- KỊCH BẢN THÊM DỮ LIỆU TÀI KHOẢN HR, CÔNG TY VÀ CÔNG VIỆC MẪU (CHUẨN CHẮC CHẮN)
-- ĐÃ CÓ CỘT IsLocked = 0 VÀ HASH MẬT KHẨU CHUẨN PBKDF2 CHO '123456'
-- ======================================================================

USE JobMarket;
GO

SET NOCOUNT ON;

-- Mật khẩu chuẩn '123456' (PBKDF2):
-- $pbkdf2$100000$mUFsEr7VU7zX1kqN6M/ywA==$ogBPxdYPcca1nVnG5ysGlHgU4oIAnyIx3HGcXO+6jP4=

-- 1. THÊM TÀI KHOẢN USER CHO CÁC NHÀ TUYỂN DỤNG (HR)
-- User: HR Viettel Digital (Gói Premium - 90 ngày)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'hr@viettel.com.vn')
BEGIN
    INSERT INTO Users (FullName, Email, PasswordHash, Phone, Role, IsPremium, PremiumExpirationDate, IsLocked, CreatedAt)
    VALUES (N'Lê Hoàng Nam (HR Lead)', 'hr@viettel.com.vn', 
            '$pbkdf2$100000$mUFsEr7VU7zX1kqN6M/ywA==$ogBPxdYPcca1nVnG5ysGlHgU4oIAnyIx3HGcXO+6jP4=', 
            '0988123456', 'Employer', 1, DATEADD(day, 90, GETDATE()), 0, GETDATE());
END

-- User: HR Shopee Việt Nam (Gói Premium - 60 ngày)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'hr@shopee.vn')
BEGIN
    INSERT INTO Users (FullName, Email, PasswordHash, Phone, Role, IsPremium, PremiumExpirationDate, IsLocked, CreatedAt)
    VALUES (N'Nguyễn Phương Thảo (Talent Acquisition)', 'hr@shopee.vn', 
            '$pbkdf2$100000$mUFsEr7VU7zX1kqN6M/ywA==$ogBPxdYPcca1nVnG5ysGlHgU4oIAnyIx3HGcXO+6jP4=', 
            '0977889900', 'Employer', 1, DATEADD(day, 60, GETDATE()), 0, GETDATE());
END

-- User: HR Techcombank (Gói Standard/Free)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'hr@techcombank.com.vn')
BEGIN
    INSERT INTO Users (FullName, Email, PasswordHash, Phone, Role, IsPremium, PremiumExpirationDate, IsLocked, CreatedAt)
    VALUES (N'Phạm Minh Tuấn (Recruitment Manager)', 'hr@techcombank.com.vn', 
            '$pbkdf2$100000$mUFsEr7VU7zX1kqN6M/ywA==$ogBPxdYPcca1nVnG5ysGlHgU4oIAnyIx3HGcXO+6jP4=', 
            '0966554433', 'Employer', 0, NULL, 0, GETDATE());
END

-- User: HR Momo (Gói Premium - 30 ngày)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'hr@momo.vn')
BEGIN
    INSERT INTO Users (FullName, Email, PasswordHash, Phone, Role, IsPremium, PremiumExpirationDate, IsLocked, CreatedAt)
    VALUES (N'Võ Hoàng Yến (HR Specialist)', 'hr@momo.vn', 
            '$pbkdf2$100000$mUFsEr7VU7zX1kqN6M/ywA==$ogBPxdYPcca1nVnG5ysGlHgU4oIAnyIx3HGcXO+6jP4=', 
            '0911223344', 'Employer', 1, DATEADD(day, 30, GETDATE()), 0, GETDATE());
END

-- User: HR VinGroup / VinFast (Gói Standard/Free)
IF NOT EXISTS (SELECT 1 FROM Users WHERE Email = 'hr@vingroup.net')
BEGIN
    INSERT INTO Users (FullName, Email, PasswordHash, Phone, Role, IsPremium, PremiumExpirationDate, IsLocked, CreatedAt)
    VALUES (N'Đỗ Quốc Khánh (Senior HR)', 'hr@vingroup.net', 
            '$pbkdf2$100000$mUFsEr7VU7zX1kqN6M/ywA==$ogBPxdYPcca1nVnG5ysGlHgU4oIAnyIx3HGcXO+6jP4=', 
            '0933445566', 'Employer', 0, NULL, 0, GETDATE());
END
GO

-- 2. THÊM THÔNG TIN CÔNG TY (COMPANIES)
DECLARE @ViettelUid INT = (SELECT UserID FROM Users WHERE Email = 'hr@viettel.com.vn');
DECLARE @ShopeeUid INT = (SELECT UserID FROM Users WHERE Email = 'hr@shopee.vn');
DECLARE @TcbUid INT = (SELECT UserID FROM Users WHERE Email = 'hr@techcombank.com.vn');
DECLARE @MomoUid INT = (SELECT UserID FROM Users WHERE Email = 'hr@momo.vn');
DECLARE @VinUid INT = (SELECT UserID FROM Users WHERE Email = 'hr@vingroup.net');

IF @ViettelUid IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Companies WHERE CompanyName LIKE N'%Viettel Solutions%')
BEGIN
    INSERT INTO Companies (UserID, CompanyName, LogoUrl, Industry, Address, Website, Description, IsVerified, CreatedAt)
    VALUES (@ViettelUid, N'Tổng Công ty Giải pháp Doanh nghiệp Viettel (Viettel Solutions)', 
            'https://cdn.haitrieu.com/wp-content/uploads/2022/01/Logo-Viettel-Solutions.png', 
            N'IT - Phần mềm & Viễn thông', N'Số 1 Trần Hữu Dực, Mỹ Đình 2, Nam Từ Liêm, Hà Nội', 
            'https://viettelsolutions.vn', 
            N'Đơn vị tiên phong thực hiện sứ mệnh chuyển đổi số quốc gia của Tập đoàn Công nghiệp - Viễn thông Quân đội Viettel.', 
            1, GETDATE());
END

IF @ShopeeUid IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Companies WHERE CompanyName LIKE N'%Shopee Việt Nam%')
BEGIN
    INSERT INTO Companies (UserID, CompanyName, LogoUrl, Industry, Address, Website, Description, IsVerified, CreatedAt)
    VALUES (@ShopeeUid, N'Shopee Việt Nam', 
            'https://upload.wikimedia.org/wikipedia/commons/f/fe/Shopee.svg', 
            N'Thương mại điện tử & Fintech', N'Tầng 4-5 Tòa nhà Capital Place, 29 Liễu Giai, Ba Đình, Hà Nội', 
            'https://careers.shopee.vn', 
            N'Shopee là nền tảng thương mại điện tử hàng đầu tại Đông Nam Á và Đài Loan, cung cấp trải nghiệm mua sắm trực tuyến liền mạch, an toàn và nhanh chóng.', 
            1, GETDATE());
END

IF @TcbUid IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Companies WHERE CompanyName LIKE N'%Techcombank%')
BEGIN
    INSERT INTO Companies (UserID, CompanyName, LogoUrl, Industry, Address, Website, Description, IsVerified, CreatedAt)
    VALUES (@TcbUid, N'Ngân hàng TMCP Kỹ Thương Việt Nam (Techcombank)', 
            'https://cdn.haitrieu.com/wp-content/uploads/2022/01/Logo-Techcombank-TCB.png', 
            N'Tài chính - Ngân hàng', N'Số 6 Quang Trung, Trần Hưng Đạo, Hoàn Kiếm, Hà Nội', 
            'https://techcombank.com', 
            N'Một trong những ngân hàng thương mại cổ phần lớn nhất Việt Nam dẫn đầu về trải nghiệm khách hàng và giải pháp tài chính toàn diện.', 
            1, GETDATE());
END

IF @MomoUid IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Companies WHERE CompanyName LIKE N'%Ví MoMo%')
BEGIN
    INSERT INTO Companies (UserID, CompanyName, LogoUrl, Industry, Address, Website, Description, IsVerified, CreatedAt)
    VALUES (@MomoUid, N'Công ty Cổ phần Dịch vụ Di động Trực tuyến (Ví MoMo)', 
            'https://upload.wikimedia.org/wikipedia/vi/f/fe/MoMo_Logo.png', 
            N'Fintech & Thanh toán số', N'Tầng 6, Tòa nhà Phú Mỹ Hưng, 08 Hoàng Văn Thái, Quận 7, TP. HCM', 
            'https://momo.vn', 
            N'Siêu ứng dụng số 1 Việt Nam với hơn 31 triệu người dùng tin cậy thanh toán và tài chính thông minh.', 
            1, GETDATE());
END

IF @VinUid IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Companies WHERE CompanyName LIKE N'%Vingroup%')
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

-- 3. THÊM CÁC VIỆC LÀM ĐA DẠNG (JOBS)
DECLARE @CidViettel INT = (SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%Viettel Solutions%');
DECLARE @CidShopee INT = (SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%Shopee Việt Nam%');
DECLARE @CidTcb INT = (SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%Techcombank%');
DECLARE @CidMomo INT = (SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%Ví MoMo%');
DECLARE @CidVin INT = (SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%Vingroup%');

-- Viettel
IF @CidViettel IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Jobs WHERE Title LIKE N'%DevOps%AWS%' AND CompanyID = @CidViettel)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidViettel, 1, N'DevOps / Cloud Solutions Engineer (AWS/Kubernetes)', N'30 - 55 Triệu', N'Hà Nội', N'Full-time',
            N'Vận hành hệ thống hạ tầng Cloud quy mô lớn, thiết kế triển khai CI/CD pipeline và tối ưu chi phí hạ tầng doanh nghiệp.',
            N'Tối thiểu 3 năm kinh nghiệm Docker, K8s, CI/CD Jenkins/GitLab. Có chứng chỉ AWS/GCP là lợi thế.',
            N'Chế độ đãi ngộ hàng đầu, thưởng dự án, du lịch nghỉ dưỡng chuẩn tập đoàn quân đội, đào tạo quốc tế.',
            1, 1, 0, 'Active', DATEADD(day, 60, GETDATE()), GETDATE());
END

IF @CidViettel IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Jobs WHERE Title LIKE N'%An toàn Thông tin%' AND CompanyID = @CidViettel)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidViettel, 1, N'Chuyên viên An toàn Thông tin (Cyber Security Specialist)', N'25 - 45 Triệu', N'Hà Nội', N'Full-time',
            N'Đánh giá an ninh mạng hệ thống thông tin trọng yếu, ứng cứu sự cố và tham gia kiểm thử xâm nhập (Penetration Testing).',
            N'Kinh nghiệm 2 năm về SOC, SIEM, pentest web/mobile. Ưu tiên chứng chỉ CEH, CISSP, OSCP.',
            N'Môi trường nghiên cứu đỉnh cao, lương thưởng cạnh tranh, bảo hiểm sức khỏe VIP cho người thân.',
            1, 1, 1, 'Active', DATEADD(day, 45, GETDATE()), GETDATE());
END

-- Shopee
IF @CidShopee IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Jobs WHERE Title LIKE N'%Product Manager%' AND CompanyID = @CidShopee)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidShopee, 1, N'Senior Product Manager (ShopeePay & Marketplace)', N'40 - 70 Triệu', N'Hà Nội', N'Full-time',
            N'Định hướng phát triển tính năng sản phẩm cho người tiêu dùng và nhà bán hàng, dẫn dắt đội ngũ kỹ sư và thiết kế đa quốc gia.',
            N'Từ 4 năm kinh nghiệm làm Product Management mảng E-commerce, Fintech hoặc Tech Product. Tiếng Anh lưu loát.',
            N'Gói ESOP, phụ cấp ăn trưa hàng ngày, môi trường công nghệ quốc tế năng động, bảo hiểm quốc tế cao cấp.',
            1, 1, 0, 'Active', DATEADD(day, 60, GETDATE()), GETDATE());
END

IF @CidShopee IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Jobs WHERE Title LIKE N'%Data Analyst%' AND CompanyID = @CidShopee)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidShopee, 3, N'Data Analyst / Business Intelligence Specialist', N'22 - 38 Triệu', N'Hà Nội', N'Full-time',
            N'Phân tích hành vi người tiêu dùng, xây dựng Dashboard báo cáo thời gian thực phục vụ các chiến dịch siêu sale.',
            N'Thành thạo SQL, Python, Tableau / PowerBI. Kỹ năng tư duy logic và giải quyết vấn đề số liệu nhạy bén.',
            N'Lương thưởng cạnh tranh, trà sữa snack miễn phí tại văn phòng, teambuilding thường niên.',
            0, 1, 0, 'Active', DATEADD(day, 45, GETDATE()), GETDATE());
END

IF @CidShopee IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Jobs WHERE Title LIKE N'%Brand Marketing%' AND CompanyID = @CidShopee)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidShopee, 2, N'Brand Marketing Campaign Lead (Mega Sales)', N'25 - 40 Triệu', N'Hà Nội', N'Full-time',
            N'Lên kế hoạch và thực thi các chiến dịch marketing mùa lễ hội và ngày đôi, hợp tác cùng các KOL/KOC hàng đầu.',
            N'3 năm kinh nghiệm trong ngành truyền thông, digital marketing, sáng tạo nội dung quy mô lớn.',
            N'Cơ hội thăng tiến nhanh, ngân sách marketing lớn để phát huy sáng tạo, thưởng doanh số chiến dịch hấp dẫn.',
            1, 0, 1, 'Active', DATEADD(day, 30, GETDATE()), GETDATE());
END

-- Techcombank
IF @CidTcb IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Jobs WHERE Title LIKE N'%Big Data Engineer%' AND CompanyID = @CidTcb)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidTcb, 1, N'Big Data Engineer (Data Platform & Spark)', N'35 - 60 Triệu', N'Hà Nội', N'Full-time',
            N'Xây dựng kiến trúc dữ liệu Lakehouse cho ngân hàng số, xử lý dữ liệu giao dịch quy mô hàng triệu transaction mỗi ngày.',
            N'Thành thạo Apache Spark, Hadoop, Kafka, Python/Scala, Data Modeling. Có kinh nghiệm trong ngân hàng/fintech là lợi thế.',
            N'Thưởng hiệu quả công việc từ 3-6 tháng lương, bảo hiểm sức khỏe toàn diện, cơ hội học hỏi từ các chuyên gia toàn cầu.',
            1, 1, 0, 'Active', DATEADD(day, 60, GETDATE()), GETDATE());
END

IF @CidTcb IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Jobs WHERE Title LIKE N'%Khách hàng Doanh nghiệp%' AND CompanyID = @CidTcb)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidTcb, 3, N'Chuyên viên Khách hàng Doanh nghiệp Lớn (Corporate RM)', N'18 - 35 Triệu', N'Hà Nội', N'Full-time',
            N'Tìm kiếm, phát triển và quản lý danh mục khách hàng doanh nghiệp, tư vấn giải pháp tín dụng và tài trợ thương mại.',
            N'Tốt nghiệp ĐH chuyên ngành Kinh tế, Tài chính - Ngân hàng. Kỹ năng đàm phán xuất sắc và am hiểu thị trường tài chính.',
            N'Hoa hồng và thưởng chỉ tiêu không giới hạn, lộ trình thăng tiến rõ ràng lên vị trí Giám đốc quan hệ khách hàng.',
            0, 1, 0, 'Active', DATEADD(day, 45, GETDATE()), GETDATE());
END

IF @CidTcb IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Jobs WHERE Title LIKE N'%Kiểm toán Nội bộ%' AND CompanyID = @CidTcb)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidTcb, 4, N'Chuyên viên Kiểm toán Nội bộ & Quản lý Rủi ro', N'20 - 32 Triệu', N'Hà Nội', N'Full-time',
            N'Thực hiện kiểm toán định kỳ các hoạt động vận hành, tín dụng và hệ thống CNTT của ngân hàng nhằm phát hiện sớm rủi ro.',
            N'Có kinh nghiệm 2+ năm tại các công ty kiểm toán Big 4 hoặc ngân hàng. Có chứng chỉ CIA, CPA, ACCA là lợi thế lớn.',
            N'Chế độ phúc lợi ngân hàng top đầu thị trường, môi trường làm việc minh bạch, chuyên nghiệp.',
            0, 0, 0, 'Active', DATEADD(day, 50, GETDATE()), GETDATE());
END

-- MoMo
IF @CidMomo IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Jobs WHERE Title LIKE N'%Senior Backend Engineer%' AND CompanyID = @CidMomo)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidMomo, 1, N'Senior Backend Engineer (Golang / High Concurrency)', N'35 - 55 Triệu', N'TP. HCM', N'Full-time',
            N'Thiết kế và phát triển các microservices chịu tải cao (High Concurrency), đảm bảo giao dịch tiền tệ an toàn và độ trễ thấp.',
            N'Thành thạo Golang hoặc Java, kinh nghiệm Microservices, Redis, Kafka, gRPC, phân tán database.',
            N'Lương tháng 13 + thưởng KPI, gói chăm sóc sức khỏe VIP, ngày nghỉ phép 15 ngày/năm, làm việc hybrid linh hoạt.',
            1, 1, 1, 'Active', DATEADD(day, 40, GETDATE()), GETDATE());
END

IF @CidMomo IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Jobs WHERE Title LIKE N'%Mobile Engineer%' AND CompanyID = @CidMomo)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidMomo, 1, N'Mobile Engineer (iOS / Android / Flutter)', N'25 - 45 Triệu', N'TP. HCM', N'Full-time',
            N'Xây dựng các mini-app và tính năng thanh toán mượt mà trên ứng dụng MoMo phục vụ hàng chục triệu người dùng.',
            N'Thành thạo Kotlin/Swift hoặc Flutter. Từng phát hành ứng dụng lên Google Play / App Store.',
            N'Được cấp Macbook Pro cấu hình cao, bảo hiểm sức khỏe Bảo Việt, môi trường công nghệ trẻ trung, cởi mở.',
            0, 1, 0, 'Active', DATEADD(day, 45, GETDATE()), GETDATE());
END

IF @CidMomo IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Jobs WHERE Title LIKE N'%Senior UI/UX%' AND CompanyID = @CidMomo)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidMomo, 2, N'Senior UI/UX Product Designer', N'22 - 38 Triệu', N'TP. HCM', N'Full-time',
            N'Nghiên cứu hành vi người dùng (User Research), thiết kế luồng trải nghiệm thanh toán và thiết kế Design System cho MoMo.',
            N'Có Portfolio thực tế ấn tượng về ứng dụng Mobile, thành thạo Figma, Design System và Animation tương tác.',
            N'Không gian làm việc sáng tạo, khu vực giải trí gym, PS5, trà cà phê miễn phí, thưởng dự án hấp dẫn.',
            1, 0, 0, 'Active', DATEADD(day, 60, GETDATE()), GETDATE());
END

-- Vingroup
IF @CidVin IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Jobs WHERE Title LIKE N'%Nghiên cứu AI%' AND CompanyID = @CidVin)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidVin, 1, N'Kỹ sư Nghiên cứu AI / Machine Learning (VinAI - VinFast)', N'45 - 80 Triệu', N'Hà Nội', N'Full-time',
            N'Nghiên cứu và triển khai mô hình học sâu cho xe điện tự hành (Computer Vision, Sensor Fusion, Autonomous Driving).',
            N'Có bằng Thạc sĩ/Tiến sĩ hoặc kinh nghiệm xuất sắc trong Computer Vision, Deep Learning (PyTorch, TensorRT).',
            N'Thu nhập xứng tầm tài năng, chính sách ưu đãi mua nhà VinHomes và xe VinFast, cơ hội công tác quốc tế.',
            1, 1, 0, 'Active', DATEADD(day, 60, GETDATE()), GETDATE());
END

IF @CidVin IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Jobs WHERE Title LIKE N'%Kế toán Thuế%' AND CompanyID = @CidVin)
BEGIN
    INSERT INTO Jobs (CompanyID, CategoryID, Title, SalaryText, Location, JobType, Description, Requirements, Benefits, IsHot, IsNew, IsUrgent, Status, ExpirationDate, CreatedAt)
    VALUES (@CidVin, 4, N'Chuyên viên Kế toán Thuế & Quản trị Tài chính', N'18 - 28 Triệu', N'Hà Nội', N'Full-time',
            N'Lập báo cáo tài chính hợp nhất, quyết toán thuế doanh nghiệp, kiểm soát dòng tiền và lập kế hoạch ngân sách hàng quý.',
            N'Tốt nghiệp ĐH chuyên ngành Kế toán - Kiểm toán, ít nhất 3 năm kinh nghiệm kế toán tổng hợp ở các tập đoàn lớn.',
            N'Được hưởng đầy đủ phúc lợi trong hệ sinh thái Vingroup (Vinmec, Vinschool, Vinpearl), thưởng tháng 13.',
            0, 0, 0, 'Active', DATEADD(day, 45, GETDATE()), GETDATE());
END
GO

-- 4. THÊM LỊCH SỬ GIAO DỊCH MẪU
DECLARE @UidViettel INT = (SELECT UserID FROM Users WHERE Email = 'hr@viettel.com.vn');
DECLARE @UidShopee INT = (SELECT UserID FROM Users WHERE Email = 'hr@shopee.vn');
DECLARE @UidMomo INT = (SELECT UserID FROM Users WHERE Email = 'hr@momo.vn');

IF @UidViettel IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Transactions WHERE UserID = @UidViettel)
BEGIN
    INSERT INTO Transactions (UserID, PlanID, Amount, Status, CreatedAt)
    VALUES (@UidViettel, 2, 999000, 'Completed', DATEADD(day, -5, GETDATE()));
END

IF @UidShopee IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Transactions WHERE UserID = @UidShopee)
BEGIN
    INSERT INTO Transactions (UserID, PlanID, Amount, Status, CreatedAt)
    VALUES (@UidShopee, 2, 999000, 'Completed', DATEADD(day, -12, GETDATE()));
END

IF @UidMomo IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Transactions WHERE UserID = @UidMomo)
BEGIN
    INSERT INTO Transactions (UserID, PlanID, Amount, Status, CreatedAt)
    VALUES (@UidMomo, 1, 199000, 'Completed', DATEADD(day, -2, GETDATE()));
END
GO

PRINT N'Hoàn tất thêm dữ liệu tài khoản HR, Công ty, Việc làm và Giao dịch mẫu!';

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

GO

-- ======================================================================
-- PHẦN BỔ SUNG: dữ liệu mẫu cho các bảng chức năng mới (có thì mới chèn)
-- (InterviewSchedules, ChatMessages, AuditLogs) - chạy lại nhiều lần an toàn
-- Dùng SQL động để script không lỗi khi bảng chưa tồn tại (ứng dụng chưa chạy bản mới).
-- ======================================================================
SET NOCOUNT ON;

-- Lịch phỏng vấn mẫu
IF OBJECT_ID('InterviewSchedules', 'U') IS NOT NULL
EXEC(N'
DECLARE @Khoa INT = (SELECT TOP 1 UserID FROM Users WHERE Email = ''khoa.devops@gmail.com'');
DECLARE @KhoaApp INT = (SELECT TOP 1 ApplicationID FROM Applications WHERE UserID = @Khoa ORDER BY ApplicationID);
IF @KhoaApp IS NOT NULL AND NOT EXISTS (SELECT 1 FROM InterviewSchedules WHERE ApplicationID = @KhoaApp)
    INSERT INTO InterviewSchedules (ApplicationID, ScheduledAt, Mode, LocationOrLink, Note, Status, CreatedAt)
    VALUES (@KhoaApp, DATEADD(day, 3, GETDATE()), ''Online'', ''https://meet.google.com/demo-jobmarket'',
            N''Phỏng vấn vòng 1 với trưởng nhóm DevOps (45 phút).'', ''Scheduled'', GETDATE());
');
GO

-- Tin nhắn mẫu giữa HR Viettel và ứng viên Khoa
IF OBJECT_ID('ChatMessages', 'U') IS NOT NULL
EXEC(N'
DECLARE @Hr INT = (SELECT TOP 1 UserID FROM Users WHERE Email = ''hr@viettel.com.vn'');
DECLARE @Khoa INT = (SELECT TOP 1 UserID FROM Users WHERE Email = ''khoa.devops@gmail.com'');
DECLARE @App INT = (SELECT TOP 1 ApplicationID FROM Applications WHERE UserID = @Khoa ORDER BY ApplicationID);
IF @Hr IS NOT NULL AND @Khoa IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM ChatMessages WHERE (SenderID = @Hr AND ReceiverID = @Khoa) OR (SenderID = @Khoa AND ReceiverID = @Hr))
    INSERT INTO ChatMessages (SenderID, ReceiverID, ApplicationID, Content, SentAt, IsRead) VALUES
    (@Hr, @Khoa, @App, N''Chào bạn, bên mình đã xem CV DevOps của bạn và rất ấn tượng.'', DATEADD(hour, -5, GETDATE()), 1),
    (@Khoa, @Hr, @App, N''Em cảm ơn anh/chị, em có thể tham gia phỏng vấn trong tuần này ạ.'', DATEADD(hour, -4, GETDATE()), 1),
    (@Hr, @Khoa, @App, N''Tuyệt vời, mình sẽ gửi lịch phỏng vấn qua email trong hôm nay.'', DATEADD(hour, -1, GETDATE()), 0);
');
GO

-- Nhật ký hoạt động mẫu (chỉ khi bảng còn trống)
IF OBJECT_ID('AuditLogs', 'U') IS NOT NULL
EXEC(N'
IF NOT EXISTS (SELECT 1 FROM AuditLogs)
BEGIN
    DECLARE @Hr INT = (SELECT TOP 1 UserID FROM Users WHERE Email = ''hr@viettel.com.vn'');
    DECLARE @Khoa INT = (SELECT TOP 1 UserID FROM Users WHERE Email = ''khoa.devops@gmail.com'');
    INSERT INTO AuditLogs (UserID, UserName, Action, Entity, Details, IP, CreatedAt) VALUES
    (@Hr, N''hr@viettel.com.vn'', N''Đăng tin tuyển dụng'', N''Job'', N''Đăng tin DevOps Engineer'', ''127.0.0.1'', DATEADD(day, -2, GETDATE())),
    (@Khoa, N''khoa.devops@gmail.com'', N''Ứng tuyển'', N''Application'', N''Ứng tuyển vị trí DevOps Engineer'', ''127.0.0.1'', DATEADD(day, -2, GETDATE())),
    (NULL, N''admin@jobmarket.com'', N''Đăng nhập quản trị'', N''User'', N''Đăng nhập cổng quản trị'', ''127.0.0.1'', DATEADD(day, -1, GETDATE()));
END
');
GO

PRINT N'=== HOÀN TẤT: dữ liệu demo JobMarket đã sẵn sàng (mật khẩu mọi tài khoản demo: 123456) ===';
GO
