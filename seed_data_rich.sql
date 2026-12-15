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
