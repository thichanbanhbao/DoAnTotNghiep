using JobMarket.DAL.Data;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Services
{
    public static class DemoSeedHelper
    {
        public static void EnsureMultiIndustryDemoData(JobMarketDbContext db)
        {
            try
            {
                db.Database.ExecuteSqlRaw(@"SET NOCOUNT ON;

DECLARE @CandUid INT = (SELECT TOP 1 UserID FROM Users WHERE Email = 'vana@gmail.com');
IF @CandUid IS NULL
    SET @CandUid = (SELECT TOP 1 UserID FROM Users WHERE Role = 'Candidate' ORDER BY UserID);

IF @CandUid IS NOT NULL
BEGIN
    -- Đảm bảo 10 CV đa ngành chuẩn HTML A4 (.cv-saved-state) cho tài khoản ứng viên demo (idempotent theo ResumeTitle)
    INSERT INTO Resumes (UserID, ResumeTitle, HtmlContent, IsDefault, IsPublic, CreatedAt, UpdatedAt)
    SELECT @CandUid, v.Title, v.Html, v.IsDefault, CAST(1 AS BIT), GETDATE(), GETDATE()
    FROM (VALUES
        (N'CV IT - Backend .NET & ASP.NET Core (3 năm KN)', CAST(1 AS BIT),
        N'<div class=""cv-saved-state"" data-tpl=""1"" data-layout=""auto"" data-theme=""#2563eb"" data-font=""''Be Vietnam Pro'', sans-serif"" data-fontsize=""14"" data-lineheight=""1.6"">
            <div class=""cv-paper-header""><div class=""cv-profile-main"">
                <h1 class=""cv-name"">NGUYỄN VĂN AN</h1>
                <p class=""cv-job-title"">Backend .NET Developer (C#, ASP.NET Core, SQL Server)</p>
                <div class=""cv-contact-grid""><div class=""contact-item"">0912 345 678</div><div class=""contact-item"">vana@gmail.com</div><div class=""contact-item"">TP. Hồ Chí Minh</div><div class=""contact-item"">github.com/nguyenvanan-dev</div></div>
            </div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">MỤC TIÊU NGHỀ NGHIỆP</h2><div class=""section-content"">Kỹ sư Phần mềm với 3 năm kinh nghiệm thiết kế, phát triển hệ thống Web API hiệu năng cao trên nền tảng C#, ASP.NET Core, Entity Framework Core, SQL Server, Redis và Docker. Đã xây dựng hệ thống phục vụ hơn 50.000 người dùng với thời gian phản hồi giảm 42%.</div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KINH NGHIỆM LÀM VIỆC</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">03/2023 - Hiện tại</div><div class=""exp-content""><strong>Công ty Công nghệ Phần mềm NovaTech</strong> | <span class=""exp-role-highlight"">Backend .NET Developer</span><div class=""exp-desc""><ul><li>Phát triển RESTful API bằng C#, ASP.NET Core 8/9, Entity Framework Core và Clean Architecture cho 4 dự án doanh nghiệp.</li><li>Tối ưu truy vấn SQL Server và triển khai Redis caching giúp giảm 45% độ trễ API, chịu tải 3.000 request/phút.</li><li>Thiết lập CI/CD với GitLab, Docker và viết Unit Test (xUnit) đạt độ phủ 85%.</li></ul></div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">HỌC VẤN</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">2019 - 2023</div><div class=""exp-content""><strong>Trường Đại học Công nghệ Thông tin (UIT)</strong> | <span class=""exp-role-highlight"">Kỹ sư Kỹ thuật Phần mềm</span><div class=""exp-desc"">Tốt nghiệp Đại học loại Giỏi — GPA: 3.62/4.0.</div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KỸ NĂNG</h2><div class=""skills-container"">C#, .NET Core, ASP.NET Core MVC, ASP.NET Web API, Entity Framework Core, SQL Server, Redis, Docker, Git, RESTful API, Microservices, Clean Architecture, Unit Testing, Agile/Scrum</div></div>
        </div>'),

        (N'CV Data Analyst & Business Intelligence (SQL, Python, PowerBI)', CAST(0 AS BIT),
        N'<div class=""cv-saved-state"" data-tpl=""4"" data-layout=""auto"" data-theme=""#0284c7"" data-font=""''Be Vietnam Pro'', sans-serif"" data-fontsize=""14"" data-lineheight=""1.6"">
            <div class=""cv-paper-header""><div class=""cv-profile-main"">
                <h1 class=""cv-name"">NGUYỄN VĂN AN</h1>
                <p class=""cv-job-title"">Data Analyst / Business Intelligence Specialist</p>
                <div class=""cv-contact-grid""><div class=""contact-item"">0912 345 678</div><div class=""contact-item"">vana@gmail.com</div><div class=""contact-item"">Hà Nội</div></div>
            </div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">MỤC TIÊU NGHỀ NGHIỆP</h2><div class=""section-content"">Chuyên viên Phân tích Dữ liệu (Data Analyst / BI) với 2.5 năm kinh nghiệm phân tích hành vi người tiêu dùng thương mại điện tử, xây dựng Dashboard Power BI và Tableau thời gian thực phục vụ chiến dịch Mega Sale giúp tăng 28% tỷ lệ chuyển đổi.</div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KINH NGHIỆM LÀM VIỆC</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">06/2023 - Hiện tại</div><div class=""exp-content""><strong>Công ty Thương mại Điện tử EcomData</strong> | <span class=""exp-role-highlight"">Data Analyst &amp; BI Specialist</span><div class=""exp-desc""><ul><li>Viết truy vấn SQL phức tạp và Python (Pandas, NumPy) để xử lý hơn 10 triệu dòng dữ liệu giao dịch mỗi tháng.</li><li>Thiết kế 25+ Dashboard báo cáo quản trị trên Power BI và Tableau giúp rút ngắn 60% thời gian lập báo cáo tuần.</li><li>Thực hiện A/B Testing và phân tích phễu chuyển đổi (Funnel Analysis) đóng góp tăng 18% doanh thu quý.</li></ul></div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">HỌC VẤN</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">2019 - 2023</div><div class=""exp-content""><strong>Trường Đại học Bách Khoa Hà Nội</strong> | <span class=""exp-role-highlight"">Cử nhân Khoa học Dữ liệu &amp; Trí tuệ Nhân tạo</span><div class=""exp-desc"">Tốt nghiệp Đại học loại Giỏi — GPA: 3.55/4.0.</div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KỸ NĂNG</h2><div class=""skills-container"">SQL, Python, Power BI, Tableau, Data Analysis, Pandas, NumPy, Excel nâng cao, A/B Testing, Data Visualization, ETL, PostgreSQL, BigQuery</div></div>
        </div>'),

        (N'CV Kinh doanh B2B / Account Executive (Sales & CRM)', CAST(0 AS BIT),
        N'<div class=""cv-saved-state"" data-tpl=""6"" data-layout=""auto"" data-theme=""#2563eb"" data-font=""''Be Vietnam Pro'', sans-serif"" data-fontsize=""14"" data-lineheight=""1.6"">
            <div class=""cv-paper-header""><div class=""cv-profile-main"">
                <h1 class=""cv-name"">NGUYỄN VĂN AN</h1>
                <p class=""cv-job-title"">Senior B2B Account Executive / Trưởng nhóm Kinh doanh</p>
                <div class=""cv-contact-grid""><div class=""contact-item"">0912 345 678</div><div class=""contact-item"">vana@gmail.com</div><div class=""contact-item"">Hà Nội</div></div>
            </div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">MỤC TIÊU NGHỀ NGHIỆP</h2><div class=""section-content"">Chuyên viên Kinh doanh B2B với 3 năm kinh nghiệm tư vấn giải pháp phần mềm doanh nghiệp, Cloud và quản lý Key Account. Liên tiếp vượt 130% KPI doanh số trong 6 quý, quản lý danh mục 90+ khách hàng doanh nghiệp.</div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KINH NGHIỆM LÀM VIỆC</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">01/2023 - Hiện tại</div><div class=""exp-content""><strong>Công ty Giải pháp Số TechBiz</strong> | <span class=""exp-role-highlight"">Account Executive (B2B Sales)</span><div class=""exp-desc""><ul><li>Tìm kiếm, thuyết trình giải pháp chuyển đổi số, đàm phán và ký kết hợp đồng B2B đạt doanh thu 12 tỷ VNĐ/năm.</li><li>Quản trị phễu bán hàng trên HubSpot CRM và Salesforce giúp tăng tỷ lệ chốt hợp đồng từ 22% lên 36%.</li><li>Xây dựng kế hoạch kinh doanh, chăm sóc khách hàng trọng điểm (Key Account Management) đạt tỷ lệ gia hạn 91%.</li></ul></div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">HỌC VẤN</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">2018 - 2022</div><div class=""exp-content""><strong>Trường Đại học Ngoại Thương (FTU)</strong> | <span class=""exp-role-highlight"">Cử nhân Quản trị Kinh doanh</span><div class=""exp-desc"">Tốt nghiệp Đại học loại Giỏi — GPA: 3.68/4.0.</div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KỸ NĂNG</h2><div class=""skills-container"">B2B Sales, Account Management, Đàm phán thương lượng, Thuyết trình Proposal, CRM, HubSpot, Salesforce, Phân tích thị trường, Lập kế hoạch kinh doanh, Quản lý KPI</div></div>
        </div>'),

        (N'CV Digital Marketing & Brand Campaign Lead', CAST(0 AS BIT),
        N'<div class=""cv-saved-state"" data-tpl=""2"" data-layout=""auto"" data-theme=""#4f46e5"" data-font=""''Be Vietnam Pro'', sans-serif"" data-fontsize=""14"" data-lineheight=""1.6"">
            <div class=""cv-paper-header""><div class=""cv-profile-main"">
                <h1 class=""cv-name"">NGUYỄN VĂN AN</h1>
                <p class=""cv-job-title"">Digital Marketing &amp; Brand Campaign Lead</p>
                <div class=""cv-contact-grid""><div class=""contact-item"">0912 345 678</div><div class=""contact-item"">vana@gmail.com</div><div class=""contact-item"">TP. Hồ Chí Minh</div></div>
            </div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">MỤC TIÊU NGHỀ NGHIỆP</h2><div class=""section-content"">Trưởng nhóm Digital Marketing với 3.5 năm kinh nghiệm hoạch định chiến dịch Brand Marketing, Mega Sales, Social Media và Performance Ads đa kênh (Facebook Ads, Google Ads, TikTok Ads, SEO). Quản lý ngân sách 600 triệu/tháng với ROAS trung bình 4.8.</div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KINH NGHIỆM LÀM VIỆC</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">04/2022 - Hiện tại</div><div class=""exp-content""><strong>Tập đoàn Truyền thông NovaMedia</strong> | <span class=""exp-role-highlight"">Brand Marketing Campaign Lead</span><div class=""exp-desc""><ul><li>Lên kế hoạch và thực thi 20+ chiến dịch Mega Sales hợp tác cùng 80+ KOL/KOC đạt 15 triệu lượt tiếp cận.</li><li>Tối ưu SEO, Content Marketing và Google Analytics 4 tăng 210% lưu lượng truy cập tự nhiên.</li><li>Điều phối đội ngũ Social Media quản trị Fanpage 350.000 lượt theo dõi, tăng 45% tương tác tự nhiên.</li></ul></div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">HỌC VẤN</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">2018 - 2022</div><div class=""exp-content""><strong>Trường Đại học Kinh tế Quốc dân (NEU)</strong> | <span class=""exp-role-highlight"">Cử nhân Marketing Số</span><div class=""exp-desc"">Tốt nghiệp Đại học loại Giỏi — GPA: 3.72/4.0.</div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KỸ NĂNG</h2><div class=""skills-container"">Digital Marketing, Brand Marketing, Social Media, Facebook Ads, Google Ads, TikTok Ads, SEO, Content Marketing, Google Analytics, KOL/KOC Booking, Copywriting</div></div>
        </div>'),

        (N'CV UI/UX Product Designer (Figma & Design System)', CAST(0 AS BIT),
        N'<div class=""cv-saved-state"" data-tpl=""7"" data-layout=""auto"" data-theme=""#0284c7"" data-font=""''Be Vietnam Pro'', sans-serif"" data-fontsize=""14"" data-lineheight=""1.6"">
            <div class=""cv-paper-header""><div class=""cv-profile-main"">
                <h1 class=""cv-name"">NGUYỄN VĂN AN</h1>
                <p class=""cv-job-title"">Senior UI/UX Product Designer</p>
                <div class=""cv-contact-grid""><div class=""contact-item"">0912 345 678</div><div class=""contact-item"">vana@gmail.com</div><div class=""contact-item"">TP. Hồ Chí Minh</div><div class=""contact-item"">behance.net/nguyenvanan</div></div>
            </div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">MỤC TIÊU NGHỀ NGHIỆP</h2><div class=""section-content"">Senior UI/UX Product Designer với 3.5 năm kinh nghiệm nghiên cứu hành vi người dùng (User Research), thiết kế luồng thanh toán ứng dụng Mobile Fintech và xây dựng Design System chuẩn WCAG trên Figma giúp tăng 32% tỷ lệ hoàn tất giao dịch.</div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KINH NGHIỆM LÀM VIỆC</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">05/2022 - Hiện tại</div><div class=""exp-content""><strong>Công ty Fintech PayWave</strong> | <span class=""exp-role-highlight"">Senior UI/UX Product Designer</span><div class=""exp-desc""><ul><li>Xây dựng bộ Design System gồm 180+ Component trên Figma phục vụ đồng bộ 3 nền tảng Web, iOS và Android.</li><li>Triển khai 40+ buổi Usability Testing &amp; User Research giúp giảm 38% tỷ lệ rời bỏ ở bước thanh toán.</li><li>Thiết kế Prototype tương tác, Micro-animation và phối hợp chặt với đội ngũ Frontend/Mobile Developer.</li></ul></div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">HỌC VẤN</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">2018 - 2022</div><div class=""exp-content""><strong>Trường Đại học Kiến trúc TP. Hồ Chí Minh</strong> | <span class=""exp-role-highlight"">Cử nhân Thiết kế Đồ họa &amp; Tương tác</span><div class=""exp-desc"">Tốt nghiệp Đại học loại Giỏi — GPA: 3.60/4.0.</div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KỸ NĂNG</h2><div class=""skills-container"">UI/UX Design, Figma, Design System, Wireframing, Prototyping, User Research, Usability Testing, Adobe Photoshop, Adobe Illustrator, Mobile App Design, Responsive Design</div></div>
        </div>'),

        (N'CV Kế toán Thuế & Kiểm toán Nội bộ (VAS/IFRS, MISA, ACCA)', CAST(0 AS BIT),
        N'<div class=""cv-saved-state"" data-tpl=""3"" data-layout=""auto"" data-theme=""#1e3a8a"" data-font=""''Be Vietnam Pro'', sans-serif"" data-fontsize=""14"" data-lineheight=""1.6"">
            <div class=""cv-paper-header""><div class=""cv-profile-main"">
                <h1 class=""cv-name"">NGUYỄN VĂN AN</h1>
                <p class=""cv-job-title"">Chuyên viên Kế toán Thuế &amp; Kiểm toán Nội bộ</p>
                <div class=""cv-contact-grid""><div class=""contact-item"">0912 345 678</div><div class=""contact-item"">vana@gmail.com</div><div class=""contact-item"">Hà Nội</div></div>
            </div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">MỤC TIÊU NGHỀ NGHIỆP</h2><div class=""section-content"">Chuyên viên Kế toán – Kiểm toán với 3.5 năm kinh nghiệm tại Big 4 và tập đoàn lớn. Am hiểu chuẩn mực kế toán VAS, IFRS, lập báo cáo tài chính hợp nhất, quyết toán thuế và đánh giá kiểm soát rủi ro nội bộ. Đang hoàn tất chứng chỉ ACCA / CIA.</div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KINH NGHIỆM LÀM VIỆC</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">02/2022 - Hiện tại</div><div class=""exp-content""><strong>Tập đoàn Đầu tư Tài chính Á Châu</strong> | <span class=""exp-role-highlight"">Chuyên viên Kiểm toán Nội bộ &amp; Kế toán Thuế</span><div class=""exp-desc""><ul><li>Thực hiện 15+ đợt kiểm toán nội bộ vận hành, kiểm soát rủi ro tín dụng và tuân thủ quy trình tài chính.</li><li>Lập báo cáo tài chính hợp nhất, quyết toán thuế GTGT, TNDN, TNCN trên SAP ERP và MISA AMIS chính xác 100%.</li><li>Tối ưu cấu trúc chi phí hợp lệ giúp tiết kiệm 14% ngân sách thuế hàng năm cho doanh nghiệp.</li></ul></div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">HỌC VẤN</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">2018 - 2022</div><div class=""exp-content""><strong>Học viện Tài chính (AOF)</strong> | <span class=""exp-role-highlight"">Cử nhân Kế toán – Kiểm toán</span><div class=""exp-desc"">Tốt nghiệp Đại học loại Giỏi — GPA: 3.70/4.0. Chứng chỉ ACCA F1-F9.</div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KỸ NĂNG</h2><div class=""skills-container"">Kế toán tổng hợp, Kế toán thuế, Kiểm toán nội bộ, Quản lý rủi ro, Báo cáo tài chính, VAS, IFRS, MISA, SAP ERP, Excel nâng cao, ACCA, CPA</div></div>
        </div>'),

        (N'CV Tài chính - Ngân hàng (Corporate RM & Phân tích Đầu tư)', CAST(0 AS BIT),
        N'<div class=""cv-saved-state"" data-tpl=""8"" data-layout=""auto"" data-theme=""#1e40af"" data-font=""''Be Vietnam Pro'', sans-serif"" data-fontsize=""14"" data-lineheight=""1.6"">
            <div class=""cv-paper-header""><div class=""cv-profile-main"">
                <h1 class=""cv-name"">NGUYỄN VĂN AN</h1>
                <p class=""cv-job-title"">Chuyên viên Quan hệ Khách hàng Doanh nghiệp (Corporate RM) &amp; FP&amp;A</p>
                <div class=""cv-contact-grid""><div class=""contact-item"">0912 345 678</div><div class=""contact-item"">vana@gmail.com</div><div class=""contact-item"">Hà Nội</div></div>
            </div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">MỤC TIÊU NGHỀ NGHIỆP</h2><div class=""section-content"">Chuyên viên Tài chính – Ngân hàng với 3 năm kinh nghiệm quản lý danh mục khách hàng doanh nghiệp lớn (Corporate RM), thẩm định tín dụng, tài trợ thương mại và phân tích tài chính doanh nghiệp (FP&amp;A, CFA Level 1).</div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KINH NGHIỆM LÀM VIỆC</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">07/2022 - Hiện tại</div><div class=""exp-content""><strong>Ngân hàng Thương mại Cổ phần Phương Đông</strong> | <span class=""exp-role-highlight"">Chuyên viên Khách hàng Doanh nghiệp Lớn (Corporate RM)</span><div class=""exp-desc""><ul><li>Phát triển và quản lý danh mục tín dụng doanh nghiệp quy mô 450 tỷ VNĐ với tỷ lệ nợ xấu dưới 0.3%.</li><li>Tư vấn giải pháp tài trợ thương mại (L/C, bảo lãnh), thẩm định báo cáo tài chính và xây dựng mô hình dự báo dòng tiền.</li><li>Hoàn thành 128% chỉ tiêu tăng trưởng dư nợ và thu phí dịch vụ năm 2025.</li></ul></div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">HỌC VẤN</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">2018 - 2022</div><div class=""exp-content""><strong>Học viện Ngân hàng</strong> | <span class=""exp-role-highlight"">Cử nhân Tài chính – Ngân hàng</span><div class=""exp-desc"">Tốt nghiệp Đại học loại Giỏi — GPA: 3.65/4.0. Đạt chứng chỉ CFA Level 1.</div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KỸ NĂNG</h2><div class=""skills-container"">Tài chính doanh nghiệp, Thẩm định tín dụng, Tài trợ thương mại, Corporate RM, Phân tích đầu tư, Financial Modeling, FP&amp;A, CFA, Quản trị rủi ro tín dụng, Excel Financial</div></div>
        </div>'),

        (N'CV Hành chính - Nhân sự & Tuyển dụng Công nghệ (IT TA / HRBP)', CAST(0 AS BIT),
        N'<div class=""cv-saved-state"" data-tpl=""1"" data-layout=""auto"" data-theme=""#2563eb"" data-font=""''Be Vietnam Pro'', sans-serif"" data-fontsize=""14"" data-lineheight=""1.6"">
            <div class=""cv-paper-header""><div class=""cv-profile-main"">
                <h1 class=""cv-name"">NGUYỄN VĂN AN</h1>
                <p class=""cv-job-title"">IT Talent Acquisition Specialist / Chuyên viên Tuyển dụng</p>
                <div class=""cv-contact-grid""><div class=""contact-item"">0912 345 678</div><div class=""contact-item"">vana@gmail.com</div><div class=""contact-item"">Hà Nội</div></div>
            </div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">MỤC TIÊU NGHỀ NGHIỆP</h2><div class=""section-content"">Chuyên viên Tuyển dụng Công nghệ (IT Talent Acquisition) với 2.5 năm kinh nghiệm vận hành quy trình End-to-End Recruitment cho các vị trí .NET, Java, Cloud, AI. Đã onboard thành công 110+ kỹ sư phần mềm, rút ngắn 35% thời gian tuyển dụng (Time-to-Hire).</div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KINH NGHIỆM LÀM VIỆC</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">08/2023 - Hiện tại</div><div class=""exp-content""><strong>Công ty Phần mềm GlobalTech</strong> | <span class=""exp-role-highlight"">IT Talent Acquisition Specialist</span><div class=""exp-desc""><ul><li>Phụ trách tuyển dụng toàn trình 35+ vị trí IT/quý qua LinkedIn Recruiter, GitHub, hệ thống ATS và Headhunt.</li><li>Thực hiện phỏng vấn đánh giá năng lực (Behavioral Interview), đàm phán Offer đạt tỷ lệ chấp nhận 88%.</li><li>Tổ chức chương trình đào tạo hội nhập (Onboarding) và phát triển thương hiệu tuyển dụng (Employer Branding).</li></ul></div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">HỌC VẤN</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">2019 - 2023</div><div class=""exp-content""><strong>Trường Đại học Kinh tế TP. Hồ Chí Minh (UEH)</strong> | <span class=""exp-role-highlight"">Cử nhân Quản trị Nhân lực</span><div class=""exp-desc"">Tốt nghiệp Đại học loại Giỏi — GPA: 3.58/4.0. Tiếng Anh TOEIC 820.</div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KỸ NĂNG</h2><div class=""skills-container"">Tuyển dụng IT, Talent Acquisition, Phỏng vấn hành vi, ATS, Employer Branding, Headhunt, C&amp;B, Luật Lao động, Đào tạo nhân sự, Tiếng Anh giao tiếp</div></div>
        </div>'),

        (N'CV Logistics & Quản lý Chuỗi cung ứng (Xuất nhập khẩu)', CAST(0 AS BIT),
        N'<div class=""cv-saved-state"" data-tpl=""3"" data-layout=""auto"" data-theme=""#0369a1"" data-font=""''Be Vietnam Pro'', sans-serif"" data-fontsize=""14"" data-lineheight=""1.6"">
            <div class=""cv-paper-header""><div class=""cv-profile-main"">
                <h1 class=""cv-name"">NGUYỄN VĂN AN</h1>
                <p class=""cv-job-title"">Chuyên viên Điều phối Chuỗi cung ứng &amp; Xuất nhập khẩu (Logistics)</p>
                <div class=""cv-contact-grid""><div class=""contact-item"">0912 345 678</div><div class=""contact-item"">vana@gmail.com</div><div class=""contact-item"">TP. Hồ Chí Minh</div></div>
            </div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">MỤC TIÊU NGHỀ NGHIỆP</h2><div class=""section-content"">Chuyên viên Logistics &amp; Chuỗi cung ứng với 2 năm kinh nghiệm điều phối vận hành kho ngoại quan, tối ưu giao nhận chặng cuối (Last-mile Delivery) và xử lý chứng từ xuất nhập khẩu (Incoterms, Hải quan điện tử VNACCS).</div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KINH NGHIỆM LÀM VIỆC</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">09/2023 - Hiện tại</div><div class=""exp-content""><strong>Công ty Giao nhận &amp; Kho vận VietLogis 3PL</strong> | <span class=""exp-role-highlight"">Logistics &amp; Supply Chain Specialist</span><div class=""exp-desc""><ul><li>Điều phối hơn 1.500 đơn hàng giao vận/ngày, tối ưu tuyến đường giúp giảm 16% chi phí vận chuyển và đạt 98.5% giao đúng hẹn.</li><li>Lập và kiểm tra bộ chứng từ xuất nhập khẩu (Invoice, Packing List, B/L, C/O) và khai báo hải quan điện tử.</li></ul></div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">HỌC VẤN</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">2019 - 2023</div><div class=""exp-content""><strong>Trường Đại học Giao thông Vận tải TP. Hồ Chí Minh</strong> | <span class=""exp-role-highlight"">Cử nhân Logistics &amp; Quản lý Chuỗi cung ứng</span><div class=""exp-desc"">Tốt nghiệp Đại học loại Giỏi — GPA: 3.52/4.0.</div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KỸ NĂNG</h2><div class=""skills-container"">Logistics, Supply Chain, Xuất nhập khẩu, Khai báo hải quan, Incoterms, Quản lý kho WMS, 3PL, Last-mile Delivery, SAP MM, Excel Pivot</div></div>
        </div>'),

        (N'CV Fresher / Sinh viên Chăm sóc Khách hàng & Hỗ trợ Dịch vụ', CAST(0 AS BIT),
        N'<div class=""cv-saved-state"" data-tpl=""7"" data-layout=""auto"" data-theme=""#0ea5e9"" data-font=""''Be Vietnam Pro'', sans-serif"" data-fontsize=""14"" data-lineheight=""1.6"">
            <div class=""cv-paper-header""><div class=""cv-profile-main"">
                <h1 class=""cv-name"">NGUYỄN VĂN AN</h1>
                <p class=""cv-job-title"">Chuyên viên Chăm sóc Khách hàng (CSKH / Customer Support)</p>
                <div class=""cv-contact-grid""><div class=""contact-item"">0912 345 678</div><div class=""contact-item"">vana@gmail.com</div><div class=""contact-item"">TP. Hồ Chí Minh</div></div>
            </div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">MỤC TIÊU NGHỀ NGHIỆP</h2><div class=""section-content"">Sinh viên mới tốt nghiệp năng động, giọng nói rõ ràng, có 6 tháng thực tập Chăm sóc Khách hàng đa kênh (Hotline, Livechat, Email) với điểm hài lòng khách hàng (CSAT) đạt 96%. Mong muốn gia nhập đội ngũ CSKH chuyên nghiệp.</div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KINH NGHIỆM LÀM VIỆC</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">06/2025 - 12/2025</div><div class=""exp-content""><strong>Trung tâm Hỗ trợ Khách hàng FinCare</strong> | <span class=""exp-role-highlight"">Thực tập sinh Chăm sóc Khách hàng</span><div class=""exp-desc""><ul><li>Tiếp nhận và xử lý trung bình 65 yêu cầu hỗ trợ/ngày qua Hotline, Livechat và Ticket Zendesk.</li><li>Phối hợp bộ phận kỹ thuật giải quyết khiếu nại giao dịch trong vòng 2 giờ, đạt tỷ lệ hài lòng CSAT 96%.</li></ul></div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">HỌC VẤN</h2><div class=""entries-container""><div class=""experience-item""><div class=""exp-date"">2021 - 2025</div><div class=""exp-content""><strong>Trường Đại học Kinh tế - Luật</strong> | <span class=""exp-role-highlight"">Cử nhân Quản trị Dịch vụ</span><div class=""exp-desc"">Tốt nghiệp Đại học loại Khá Giỏi — GPA: 3.45/4.0.</div></div></div></div></div>
            <div class=""cv-paper-section""><h2 class=""section-title"">KỸ NĂNG</h2><div class=""skills-container"">Chăm sóc khách hàng, CSKH, Xử lý khiếu nại, Giao tiếp thuyết phục, Zendesk, CRM, Livechat, Hotline, Tin học văn phòng</div></div>
        </div>')
    ) AS v(Title, IsDefault, Html)
    WHERE NOT EXISTS (SELECT 1 FROM Resumes r WHERE r.UserID = @CandUid AND r.ResumeTitle = v.Title);

    -- Đặt CV Backend .NET làm mặc định cho vana@gmail.com nếu chưa có CV mặc định nào
    IF NOT EXISTS (SELECT 1 FROM Resumes WHERE UserID = @CandUid AND IsDefault = 1)
    BEGIN
        UPDATE Resumes SET IsDefault = 1
        WHERE UserID = @CandUid AND ResumeTitle = N'CV IT - Backend .NET & ASP.NET Core (3 năm KN)';
    END
END

-- Bổ sung thêm 10 việc làm đa dạng cấp bậc (Thực tập, Fresher, Junior, Senior), loại hình (Remote, Bán thời gian, Freelance, Toàn thời gian) & mức lương (Dưới 10tr → Trên 25tr)
DECLARE @DefaultCo INT = (SELECT TOP 1 CompanyID FROM Companies ORDER BY CompanyID);
IF @DefaultCo IS NOT NULL
BEGIN
    DECLARE @CoFpt INT = ISNULL((SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%FPT%'), @DefaultCo);
    DECLARE @CoVng INT = ISNULL((SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%VNG%'), @DefaultCo);
    DECLARE @CoViettel INT = ISNULL((SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%Viettel%'), @DefaultCo);
    DECLARE @CoShopee INT = ISNULL((SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%Shopee%'), @DefaultCo);
    DECLARE @CoTcb INT = ISNULL((SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%Techcombank%'), @DefaultCo);
    DECLARE @CoMomo INT = ISNULL((SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%MoMo%'), @DefaultCo);
    DECLARE @CoVin INT = ISNULL((SELECT TOP 1 CompanyID FROM Companies WHERE CompanyName LIKE N'%Vingroup%'), @DefaultCo);

    INSERT INTO Jobs (CompanyID, CategoryID, Title, Description, Requirements, Benefits, SalaryMin, SalaryMax, SalaryText, Location, JobType, Experience, Status, IsHot, IsUrgent, IsNew, CreatedAt, ExpirationDate)
    SELECT v.CompanyID, c.CategoryID, v.Title, v.Description, v.Requirements, v.Benefits, v.SalaryMin, v.SalaryMax, v.SalaryText, v.Location, v.JobType, v.Experience, N'Active', v.IsHot, v.IsUrgent, v.IsNew, GETDATE(), DATEADD(DAY, 45, GETDATE())
    FROM (VALUES
        (@CoFpt, N'IT - Phần mềm', N'Thực tập sinh Lập trình .NET / ReactJS (Intern - Có hỗ trợ lương)',
            N'<p>Tham gia phát triển tính năng thực tế trên nền tảng ASP.NET Core MVC, RESTful API và ReactJS dưới sự hướng dẫn 1-1 của Senior Mentor.</p>',
            N'<p>- Sinh viên năm 3, năm 4 chuyên ngành CNTT, chưa có kinh nghiệm (được đào tạo bài bản).<br/>- Có kiến thức nền tảng C#, SQL Server, HTML/CSS/JavaScript và Git.</p>',
            N'<p>- Trợ cấp thực tập 5 - 8 triệu/tháng + Cơ hội trở thành nhân viên chính thức sau 3 tháng.</p>',
            5, 8, N'5 - 8 Triệu', N'TP. Hồ Chí Minh', N'Thực tập', N'None', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
        (@CoVng, N'IT - Phần mềm', N'Fullstack Developer (Node.js / ReactJS / TypeScript) — Làm việc từ xa',
            N'<p>Xây dựng ứng dụng Web SaaS chịu tải cao với ReactJS, TypeScript, Node.js và PostgreSQL theo mô hình Remote linh hoạt 100%.</p>',
            N'<p>- Từ 2 - 4 năm kinh nghiệm ReactJS, TypeScript, Node.js, RESTful API, Docker và Git.<br/>- Chủ động trong môi trường làm việc từ xa (Remote).</p>',
            N'<p>- Làm việc từ xa 100%, cấp MacBook Pro, thưởng hiệu suất quý và tháng lương 13+.</p>',
            28, 48, N'28 - 48 Triệu', N'TP. Hồ Chí Minh', N'Remote', N'3-5', CAST(1 AS BIT), CAST(0 AS BIT), CAST(1 AS BIT)),
        (@CoShopee, N'Marketing', N'Cộng tác viên Content & Social Media (Part-time / Bán thời gian)',
            N'<p>Sáng tạo nội dung ngắn cho TikTok, Fanpage và hỗ trợ seeding chiến dịch Mega Sale theo lịch làm việc bán thời gian linh hoạt.</p>',
            N'<p>- Sinh viên hoặc ứng viên dưới 1 năm kinh nghiệm yêu thích Content Marketing, Social Media, Canva/CapCut.<br/>- Chấp nhận chưa có kinh nghiệm nếu có tinh thần học hỏi nhanh.</p>',
            N'<p>- Thu nhập 6 - 9 triệu/tháng + Thưởng viral bài viết, lịch làm linh hoạt theo lịch học.</p>',
            6, 9, N'6 - 9 Triệu', N'Hà Nội', N'Bán thời gian', N'Junior', CAST(0 AS BIT), CAST(0 AS BIT), CAST(1 AS BIT)),
        (@CoMomo, N'Thiết kế đồ họa / UI-UX', N'Freelance UI/UX Designer (Thiết kế Landing Page & Mini-App)',
            N'<p>Thiết kế giao diện Landing Page chiến dịch và luồng UI Mini-App trên Figma theo dự án ngắn hạn linh hoạt thời gian.</p>',
            N'<p>- Thành thạo Figma, Design System, Responsive Design và Prototyping (từ 1 - 2 năm kinh nghiệm).<br/>- Đảm bảo tiến độ bàn giao đúng hạn.</p>',
            N'<p>- Thanh toán theo dự án hấp dẫn (12 - 20 Triệu/dự án), làm việc từ xa 100%.</p>',
            12, 20, N'12 - 20 Triệu', N'TP. Hồ Chí Minh', N'Freelance', N'1-2', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
        (@CoViettel, N'IT - Phần mềm', N'Kiến trúc sư Giải pháp Đám mây (Principal Cloud Solutions Architect)',
            N'<p>Thiết kế kiến trúc hệ thống Multi-Cloud (AWS, Azure, Kubernetes, Microservices) cho các dự án chuyển đổi số quốc gia quy mô hàng triệu người dùng.</p>',
            N'<p>- Trên 5 năm kinh nghiệm kiến trúc hệ thống phân tán, AWS/GCP/Azure, Kubernetes, Terraform và bảo mật Cloud.<br/>- Tốt nghiệp Đại học/Thạc sĩ CNTT.</p>',
            N'<p>- Gói đãi ngộ chuyên gia cấp cao 60 - 95 Triệu + Thưởng dự án trọng điểm.</p>',
            60, 95, N'60 - 95 Triệu', N'Hà Nội', N'Toàn thời gian', N'Senior', CAST(1 AS BIT), CAST(0 AS BIT), CAST(1 AS BIT)),
        (@CoTcb, N'Kế toán / Kiểm toán', N'Nhân viên Kế toán Thanh toán & Công nợ (Junior Accountant)',
            N'<p>Kiểm tra chứng từ thanh toán, đối chiếu công nợ nhà cung cấp, hạch toán hóa đơn đầu vào trên phần mềm MISA / SAP.</p>',
            N'<p>- Tốt nghiệp Cao đẳng/Đại học Kế toán, Tài chính; dưới 1 năm kinh nghiệm hoặc sinh viên mới ra trường.<br/>- Cẩn thận, thành thạo Excel và MISA.</p>',
            N'<p>- Lương 10 - 14 Triệu + Đào tạo nghiệp vụ ngân hàng, đầy đủ BHXH và thưởng lễ Tết.</p>',
            10, 14, N'10 - 14 Triệu', N'Hà Nội', N'Toàn thời gian', N'Junior', CAST(0 AS BIT), CAST(0 AS BIT), CAST(1 AS BIT)),
        (@CoFpt, N'Hành chính / Nhân sự', N'Chuyên viên C&B (Lương thưởng & Phúc lợi) và Hành chính Nhân sự',
            N'<p>Tính lương hàng tháng, quản lý chấm công, BHXH, thuế TNCN và triển khai các chính sách phúc lợi nhân viên cho khối 500+ nhân sự.</p>',
            N'<p>- Tốt nghiệp Đại học Quản trị Nhân lực / Kinh tế; 1 - 2 năm kinh nghiệm C&amp;B và Luật Lao động.<br/>- Thành thạo Excel nâng cao và phần mềm nhân sự HRM.</p>',
            N'<p>- Thu nhập 14 - 22 Triệu, bảo hiểm FPT Care và chế độ nghỉ dưỡng hàng năm.</p>',
            14, 22, N'14 - 22 Triệu', N'Đà Nẵng', N'Toàn thời gian', N'1-2', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
        (@CoShopee, N'Kinh doanh / Bán hàng', N'Nhân viên Kinh doanh & Hỗ trợ Đối tác Nhà bán hàng (Fresher Sales)',
            N'<p>Tư vấn mở gian hàng, hướng dẫn vận hành đơn hàng và hỗ trợ tăng trưởng doanh số cho các shop mới trên nền tảng thương mại điện tử.</p>',
            N'<p>- Chấp nhận sinh viên mới ra trường / chưa có kinh nghiệm; yêu thích kinh doanh, giao tiếp tự tin.<br/>- Được đào tạo quy trình bán hàng và CRM từ đầu.</p>',
            N'<p>- Lương cứng 9 - 14 Triệu + Hoa hồng KPI không giới hạn.</p>',
            9, 14, N'9 - 14 Triệu', N'TP. Hồ Chí Minh', N'Toàn thời gian', N'None', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
        (@CoVin, N'Logistics / Xuất nhập khẩu', N'Trưởng phòng Quản trị Chuỗi cung ứng & Xuất nhập khẩu (Supply Chain Manager)',
            N'<p>Hoạch định chiến lược cung ứng linh kiện quốc tế, đàm phán hãng tàu/3PL và quản trị hệ thống kho vận quy mô lớn.</p>',
            N'<p>- Trên 5 năm kinh nghiệm quản lý Supply Chain, Xuất nhập khẩu, Incoterms và SAP MM.<br/>- Tiếng Anh thương mại thành thạo.</p>',
            N'<p>- Mức lương 40 - 65 Triệu + Thưởng hiệu quả tối ưu chi phí chuỗi cung ứng.</p>',
            40, 65, N'40 - 65 Triệu', N'Hải Phòng', N'Toàn thời gian', N'Senior', CAST(1 AS BIT), CAST(0 AS BIT), CAST(1 AS BIT)),
        (@CoMomo, N'Chăm sóc khách hàng', N'Trưởng nhóm Chăm sóc Khách hàng & Trải nghiệm Người dùng (CS Team Lead)',
            N'<p>Quản lý đội ngũ 15 nhân viên CSKH đa kênh, xây dựng kịch bản chuẩn hóa chất lượng phản hồi (SLA/CSAT) và xử lý ca khiếu nại phức tạp.</p>',
            N'<p>- Từ 2 - 4 năm kinh nghiệm CSKH mảng Fintech / TMĐT / Ngân hàng, thành thạo Zendesk &amp; CRM.<br/>- Kỹ năng đào tạo và dẫn dắt đội nhóm tốt.</p>',
            N'<p>- Thu nhập 18 - 28 Triệu + Thưởng KPI chất lượng dịch vụ hàng quý.</p>',
            18, 28, N'18 - 28 Triệu', N'TP. Hồ Chí Minh', N'Toàn thời gian', N'3-5', CAST(0 AS BIT), CAST(0 AS BIT), CAST(1 AS BIT)),
        (@CoFpt, N'IT - Phần mềm', N'Lập trình viên .NET & Phần mềm Quản lý Nhà máy (MES / ERP)',
            N'<p>Phát triển và tích hợp phân hệ quản trị sản xuất thông minh (ASP.NET Core, C#, SQL Server, RESTful API) cho các doanh nghiệp FDI tại KCN VSIP Bình Dương.</p>',
            N'<p>- Từ 1 - 3 năm kinh nghiệm C#, .NET Core, SQL Server và Git.<br/>- Ưu tiên ứng viên sinh sống hoặc làm việc tại Thủ Dầu Một / Thuận An, Bình Dương.</p>',
            N'<p>- Lương 18 - 30 Triệu + Xe đưa đón từ TP.HCM &amp; Thủ Dầu Một, thưởng dự án.</p>',
            18, 30, N'18 - 30 Triệu', N'Bình Dương', N'Toàn thời gian', N'1-2', CAST(1 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
        (@CoVin, N'Sản xuất / Vận hành', N'Kỹ sư Quản lý Chất lượng & Cải tiến Sản xuất (QA/QC & Lean)',
            N'<p>Giám sát tiêu chuẩn chất lượng dây chuyền lắp ráp, áp dụng 5S, Kaizen và ISO 9001 nhằm giảm tỷ lệ lỗi công đoạn tại nhà máy Biên Hòa.</p>',
            N'<p>- Tốt nghiệp Đại học Kỹ thuật Công nghiệp / Cơ khí / Điện tử; 1 - 3 năm kinh nghiệm QA/QC sản xuất.<br/>- Nắm vững công cụ 7 QC Tools, ISO 9001.</p>',
            N'<p>- Thu nhập 16 - 24 Triệu + Phụ cấp nhà ở, ăn ca và thưởng năng suất.</p>',
            16, 24, N'16 - 24 Triệu', N'Đồng Nai', N'Toàn thời gian', N'1-2', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
        (@CoTcb, N'Tài chính / Ngân hàng', N'Chuyên viên Tín dụng Doanh nghiệp & Khách hàng Cá nhân Khu vực ĐBSCL',
            N'<p>Thẩm định hồ sơ vay vốn, tư vấn giải pháp tài chính - thanh toán số và phát triển danh mục khách hàng doanh nghiệp vừa và nhỏ tại Cần Thơ.</p>',
            N'<p>- Tốt nghiệp Đại học Tài chính - Ngân hàng, Kinh tế, Kế toán; từ 1 năm kinh nghiệm tín dụng hoặc kinh doanh ngân hàng.<br/>- Kỹ năng phân tích báo cáo tài chính tốt.</p>',
            N'<p>- Lương cứng 14 - 25 Triệu + Thưởng kinh doanh theo quý và chế độ bảo hiểm sức khỏe cao cấp.</p>',
            14, 25, N'14 - 25 Triệu', N'Cần Thơ', N'Toàn thời gian', N'1-2', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
        (@CoViettel, N'Sản xuất / Vận hành', N'Kỹ sư Tự động hóa & Điều khiển Thiết bị Công nghiệp (PLC / SCADA)',
            N'<p>Lập trình, bảo trì hệ thống PLC Siemens/Mitsubishi, mạng truyền thông công nghiệp và trạm robot tự động tại khu công nghệ cao Bắc Ninh.</p>',
            N'<p>- Tốt nghiệp Đại học Tự động hóa, Cơ điện tử, Điện - Điện tử; từ 2 năm kinh nghiệm PLC, SCADA, AutoCAD.<br/>- Sẵn sàng phối hợp xử lý kỹ thuật dây chuyền.</p>',
            N'<p>- Thu nhập 20 - 32 Triệu + Ký túc xá tiêu chuẩn cao hoặc xe tuyến Hà Nội - Bắc Ninh.</p>',
            20, 32, N'20 - 32 Triệu', N'Bắc Ninh', N'Toàn thời gian', N'3-5', CAST(1 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
        (@CoVin, N'Logistics / Xuất nhập khẩu', N'Chuyên viên Điều phối Khai thác Cảng biển & Chứng từ Xuất nhập khẩu',
            N'<p>Điều phối lịch tàu cập cảng Cái Mép - Thị Vải, kiểm tra bộ chứng từ hải quan điện tử VNACCS, vận đơn B/L và làm việc với hãng tàu quốc tế.</p>',
            N'<p>- Tốt nghiệp Cao đẳng/Đại học Logistics, Kinh tế Đối ngoại, Hàng hải; 1 - 2 năm kinh nghiệm XNK hoặc khai thác cảng.<br/>- Tiếng Anh giao tiếp và đọc hiểu chứng từ Incoterms tốt.</p>',
            N'<p>- Lương 15 - 23 Triệu + Phụ cấp khu vực cảng và thưởng sản lượng hàng tháng.</p>',
            15, 23, N'15 - 23 Triệu', N'Bà Rịa - Vũng Tàu', N'Toàn thời gian', N'1-2', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
        (@CoVin, N'Du lịch / Nhà hàng - Khách sạn', N'Quản lý Vận hành Khu nghỉ dưỡng & Chăm sóc Khách Quốc tế (Resort Operations)',
            N'<p>Điều hành tiêu chuẩn dịch vụ lưu trú 5 sao tại khu nghỉ dưỡng biển Nha Trang, đào tạo đội ngũ lễ tân - buồng phòng và nâng cao chỉ số hài lòng du khách.</p>',
            N'<p>- Tốt nghiệp chuyên ngành Quản trị Khách sạn - Du lịch; từ 3 năm kinh nghiệm giám sát/quản lý resort hoặc khách sạn 4-5 sao.<br/>- Tiếng Anh giao tiếp lưu loát, thành thạo phần mềm Opera PMS.</p>',
            N'<p>- Thu nhập 22 - 35 Triệu + Hỗ trợ lưu trú tiêu chuẩn quản lý và thưởng công suất phòng.</p>',
            22, 35, N'22 - 35 Triệu', N'Khánh Hòa (Nha Trang)', N'Toàn thời gian', N'3-5', CAST(1 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
        (@CoFpt, N'Giáo dục / Đào tạo', N'Giảng viên / Mentor Lập trình Web Fullstack & Kỹ thuật Phần mềm',
            N'<p>Hướng dẫn thực hành dự án thực tế về C#, ASP.NET Core, ReactJS, SQL Server và quy trình Git/Agile cho học viên công nghệ thông tin tại cơ sở Huế.</p>',
            N'<p>- Tốt nghiệp Đại học CNTT; có từ 2 năm kinh nghiệm phát triển phần mềm thực tế và yêu thích chia sẻ kiến thức.<br/>- Kỹ năng trình bày mạch lạc, tận tâm hỗ trợ học viên.</p>',
            N'<p>- Thu nhập 18 - 28 Triệu + Thưởng đánh giá chất lượng giảng dạy cuối khóa.</p>',
            18, 28, N'18 - 28 Triệu', N'Thừa Thiên Huế', N'Toàn thời gian', N'1-2', CAST(0 AS BIT), CAST(0 AS BIT), CAST(1 AS BIT))
    ) AS v(CompanyID, CatName, Title, Description, Requirements, Benefits, SalaryMin, SalaryMax, SalaryText, Location, JobType, Experience, IsHot, IsUrgent, IsNew)
    JOIN Categories c ON c.CategoryName = v.CatName
    WHERE NOT EXISTS (SELECT 1 FROM Jobs j WHERE j.Title = v.Title);
END");
            }
            catch { }
        }
    }
}
