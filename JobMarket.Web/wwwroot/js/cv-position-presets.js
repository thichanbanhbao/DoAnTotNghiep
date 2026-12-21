/**
 * Thư viện Nội dung CV Mẫu theo Vị trí & Ngôn ngữ (Tiếng Việt / Tiếng Anh)
 * Dùng chung cho cả Modal Xem trước (/CV/Templates) và Trình thiết kế CV (/CV/Create)
 */
(function (window) {
    'use strict';

    var LABELS = {
        vi: {
            contact: 'Thông tin liên hệ',
            dob: 'Ngày sinh',
            phone: 'Điện thoại',
            email: 'Email',
            website: 'Website',
            address: 'Địa chỉ',
            objective: 'MỤC TIÊU NGHỀ NGHIỆP',
            experience: 'KINH NGHIỆM LÀM VIỆC',
            education: 'HỌC VẤN',
            skills: 'KỸ NĂNG',
            certs: 'CHỨNG CHỈ',
            projects: 'DỰ ÁN NỔI BẬT',
            awards: 'GIẢI THƯỞNG',
            activities: 'HOẠT ĐỘNG',
            languages: 'NGOẠI NGỮ',
            interests: 'SỞ THÍCH',
            references: 'NGƯỜI THAM CHIẾU'
        },
        en: {
            contact: 'Contact Info',
            dob: 'Date of Birth',
            phone: 'Phone',
            email: 'Email',
            website: 'Portfolio',
            address: 'Address',
            objective: 'CAREER OBJECTIVE',
            experience: 'WORK EXPERIENCE',
            education: 'EDUCATION',
            skills: 'CORE SKILLS',
            certs: 'CERTIFICATIONS',
            projects: 'KEY PROJECTS',
            awards: 'HONORS & AWARDS',
            activities: 'ACTIVITIES',
            languages: 'LANGUAGES',
            interests: 'INTERESTS',
            references: 'REFERENCES'
        }
    };

    var GROUPS = [
        {
            group: 'Công nghệ thông tin (IT / Phần mềm)',
            items: [
                { key: 'it_dotnet', label: 'Lập trình viên Backend .NET / ASP.NET Core' },
                { key: 'it_frontend', label: 'Lập trình viên Frontend ReactJS / TypeScript' },
                { key: 'it_data', label: 'Chuyên viên Phân tích Dữ liệu (Data Analyst / BI)' },
                { key: 'it_qa', label: 'Chuyên viên Kiểm thử Phần mềm (QA / QC Tester)' },
                { key: 'fresher', label: 'Thực tập sinh / Fresher Phát triển Phần mềm' }
            ]
        },
        {
            group: 'Kinh doanh, Marketing & Dịch vụ Khách hàng',
            items: [
                { key: 'sales', label: 'Nhân viên Kinh doanh B2B / Phát triển Thị trường' },
                { key: 'marketing', label: 'Chuyên viên Digital Marketing & Performance Ads' },
                { key: 'cskh', label: 'Chuyên viên Chăm sóc Khách hàng (CSKH)' }
            ]
        },
        {
            group: 'Tài chính, Kế toán & Ngân hàng',
            items: [
                { key: 'finance', label: 'Chuyên viên Kế toán Tổng hợp & Thuế' },
                { key: 'banking', label: 'Chuyên viên Tín dụng & Quan hệ Khách hàng Ngân hàng' }
            ]
        },
        {
            group: 'Nhân sự, Xuất nhập khẩu, Thiết kế & Kỹ thuật',
            items: [
                { key: 'hr', label: 'Chuyên viên Tuyển dụng & Nhân sự (HR / C&B)' },
                { key: 'logistics', label: 'Nhân viên Hiện trường & Xuất nhập khẩu (Logistics)' },
                { key: 'design', label: 'Chuyên viên Thiết kế Đồ họa / UI-UX Designer' },
                { key: 'production', label: 'Kỹ sư Sản xuất & Quản lý Chất lượng (QA/QC Nhà máy)' }
            ]
        },
        {
            group: 'Giáo dục & Nhà hàng - Khách sạn',
            items: [
                { key: 'education', label: 'Giáo viên / Giảng viên & Đào tạo' },
                { key: 'hospitality', label: 'Giám sát / Quản lý Vận hành Nhà hàng - Khách sạn' }
            ]
        }
    ];

    var PRESETS = {
        it_dotnet: {
            vi: {
                title: 'CV Lập trình viên Backend .NET',
                name: 'NGUYỄN HOÀNG NAM',
                role: 'Lập trình viên Backend .NET & ASP.NET Core',
                dob: '15/08/1999', phone: '0912 345 678', email: 'hoangnam.dotnet@email.com', gender: 'Nam',
                address: 'Quận Cầu Giấy, Hà Nội', website: 'github.com/hoangnam-dotnet',
                objective: 'Kỹ sư Phần mềm với hơn 3 năm kinh nghiệm phát triển hệ thống Web API và ứng dụng doanh nghiệp trên nền tảng C#, ASP.NET Core, Entity Framework Core và SQL Server. Mong muốn đóng góp năng lực tối ưu hiệu năng hệ thống và phát triển lên vị trí Senior Backend Engineer.',
                eduTime: '2017 - 2021', eduSchool: 'Trường Đại học Bách Khoa Hà Nội', eduMajor: 'Kỹ thuật Phần mềm',
                eduDesc: 'Tốt nghiệp loại Giỏi — GPA: 3.62/4.0.',
                expTime: '06/2022 - Hiện tại', expCompany: 'Công ty Cổ phần Phần mềm FPT Software', expRole: 'Backend .NET Software Engineer',
                expBullets: [
                    'Thiết kế và xây dựng RESTful API phục vụ hơn 50.000 người dùng trên nền tảng ASP.NET Core 8, EF Core, Redis và SQL Server.',
                    'Tối ưu chỉ mục truy vấn SQL và bộ nhớ đệm giúp giảm 42% độ trễ phản hồi API giờ cao điểm.',
                    'Triển khai quy trình CI/CD với Docker, Git và viết Unit Test với xUnit đạt độ phủ trên 80%.'
                ],
                skills: ['C# / ASP.NET Core', 'Entity Framework Core', 'SQL Server & Redis', 'RESTful API & Microservices', 'Docker & CI/CD', 'Git / Agile Scrum'],
                certs: 'Microsoft Certified: Azure Developer Associate (2025) • TOEIC 850'
            },
            en: {
                title: 'CV Backend .NET Software Engineer',
                name: 'NGUYEN HOANG NAM',
                role: 'Backend .NET & ASP.NET Core Engineer',
                dob: '15/08/1999', phone: '+84 912 345 678', email: 'hoangnam.dotnet@email.com', gender: 'Male',
                address: 'Cau Giay District, Hanoi', website: 'github.com/hoangnam-dotnet',
                objective: 'Results-driven Software Engineer with 3+ years of hands-on experience building scalable Web APIs and enterprise systems using C#, ASP.NET Core, Entity Framework Core, and SQL Server. Seeking to contribute to high-throughput backend architecture and grow toward a Senior Engineer role.',
                eduTime: '2017 - 2021', eduSchool: 'Hanoi University of Science and Technology', eduMajor: 'B.Eng. in Software Engineering',
                eduDesc: 'Graduated with Distinction — GPA: 3.62/4.0.',
                expTime: '06/2022 - Present', expCompany: 'FPT Software Co., Ltd.', expRole: 'Backend .NET Engineer',
                expBullets: [
                    'Architected and delivered high-availability RESTful APIs serving 50,000+ active users with ASP.NET Core, EF Core, Redis, and SQL Server.',
                    'Optimized SQL indexing strategies and distributed caching, cutting p95 API latency by 42%.',
                    'Automated CI/CD pipelines with Docker and GitHub Actions while maintaining 80%+ xUnit test coverage.'
                ],
                skills: ['C# / ASP.NET Core', 'Entity Framework Core', 'SQL Server & Redis', 'RESTful API Design', 'Docker & CI/CD', 'Git / Agile Scrum'],
                certs: 'Microsoft Certified: Azure Developer Associate (2025) • TOEIC 850'
            }
        },
        it_frontend: {
            vi: {
                title: 'CV Lập trình viên Frontend ReactJS',
                name: 'LÊ MINH KHÔI',
                role: 'Frontend Developer (ReactJS / Next.js / TypeScript)',
                dob: '20/03/2000', phone: '0938 221 445', email: 'minhkhoi.fe@email.com', gender: 'Nam',
                address: 'Quận Bình Thạnh, TP. Hồ Chí Minh', website: 'github.com/minhkhoi-ui',
                objective: 'Lập trình viên Frontend với 3 năm kinh nghiệm xây dựng giao diện Web SaaS hiện đại, chuẩn Responsive và tối ưu Core Web Vitals bằng ReactJS, Next.js và TypeScript. Luôn chú trọng trải nghiệm người dùng mượt mà và khả năng tiếp cận chuẩn WCAG.',
                eduTime: '2018 - 2022', eduSchool: 'Trường Đại học Công nghệ Thông tin — ĐHQG TP.HCM', eduMajor: 'Khoa học Máy tính',
                eduDesc: 'Tốt nghiệp loại Khá Giỏi — GPA: 3.48/4.0.',
                expTime: '05/2022 - Hiện tại', expCompany: 'Công ty Cổ phần Công nghệ VNG', expRole: 'Frontend ReactJS Engineer',
                expBullets: [
                    'Phát triển hệ thống Design System gồm 45+ UI component tái sử dụng trên React 18, TypeScript và TailwindCSS.',
                    'Tối ưu Code Splitting và Server-Side Rendering trên Next.js giúp tăng điểm Lighthouse Performance từ 68 lên 95.',
                    'Phối hợp chặt chẽ với UI/UX Designer trên Figma và đội Backend tích hợp RESTful API / WebSocket thời gian thực.'
                ],
                skills: ['ReactJS & Next.js', 'TypeScript / JavaScript ES6+', 'HTML5 / CSS3 / TailwindCSS', 'Redux Toolkit / React Query', 'Figma & Responsive UI', 'Git & Jest Testing'],
                certs: 'Meta Front-End Developer Professional Certificate • IELTS 6.5'
            },
            en: {
                title: 'CV Frontend ReactJS Developer',
                name: 'LE MINH KHOI',
                role: 'Frontend Developer (ReactJS / Next.js / TypeScript)',
                dob: '20/03/2000', phone: '+84 938 221 445', email: 'minhkhoi.fe@email.com', gender: 'Male',
                address: 'Binh Thanh District, Ho Chi Minh City', website: 'github.com/minhkhoi-ui',
                objective: 'Frontend Engineer with 3 years of experience crafting responsive, high-performance SaaS web interfaces using ReactJS, Next.js, and TypeScript. Passionate about clean component architecture, Core Web Vitals optimization, and WCAG accessibility.',
                eduTime: '2018 - 2022', eduSchool: 'University of Information Technology (VNU-HCM)', eduMajor: 'B.Sc. in Computer Science',
                eduDesc: 'GPA: 3.48/4.0.',
                expTime: '05/2022 - Present', expCompany: 'VNG Corporation', expRole: 'Frontend Software Engineer',
                expBullets: [
                    'Built a shared Design System of 45+ accessible UI components using React 18, TypeScript, and TailwindCSS.',
                    'Improved Lighthouse Performance score from 68 to 95 via Next.js SSR, bundle splitting, and asset lazy-loading.',
                    'Collaborated with Product Designers in Figma and integrated real-time WebSocket & REST APIs.'
                ],
                skills: ['ReactJS & Next.js', 'TypeScript / JavaScript', 'HTML5 / CSS3 / TailwindCSS', 'State Management (Redux)', 'Figma to Code', 'Git & Automated Testing'],
                certs: 'Meta Front-End Developer Certificate • IELTS 6.5'
            }
        },
        it_data: {
            vi: {
                title: 'CV Chuyên viên Phân tích Dữ liệu (Data Analyst)',
                name: 'PHẠM HOÀNG YẾN',
                role: 'Data Analyst / Business Intelligence Specialist',
                dob: '12/10/2000', phone: '0904 556 789', email: 'hoangyen.da@email.com', gender: 'Nữ',
                address: 'Quận 7, TP. Hồ Chí Minh', website: 'linkedin.com/in/hoangyen-data',
                objective: 'Chuyên viên Phân tích Dữ liệu với gần 3 năm kinh nghiệm khai phá dữ liệu thương mại điện tử, xây dựng hệ thống báo cáo BI tự động và phân tích hành vi khách hàng bằng SQL, Python và Power BI nhằm hỗ trợ ban lãnh đạo ra quyết định dựa trên dữ liệu.',
                eduTime: '2018 - 2022', eduSchool: 'Trường Đại học Kinh tế TP. Hồ Chí Minh (UEH)', eduMajor: 'Hệ thống Thông tin Quản lý',
                eduDesc: 'Tốt nghiệp loại Giỏi — GPA: 3.65/4.0.',
                expTime: '07/2022 - Hiện tại', expCompany: 'Shopee Việt Nam', expRole: 'Business Intelligence & Data Analyst',
                expBullets: [
                    'Viết truy vấn SQL phức tạp và pipeline Python (Pandas) xử lý hơn 5 triệu bản ghi đơn hàng mỗi ngày.',
                    'Xây dựng 18 Dashboard Power BI trực quan hóa doanh thu, phễu chuyển đổi và tồn kho, tiết kiệm 20 giờ làm báo cáo thủ công/tuần.',
                    'Phân tích phân khúc khách hàng RFM giúp chiến dịch giữ chân người dùng tăng 19% tỷ lệ mua lặp lại.'
                ],
                skills: ['SQL nâng cao (T-SQL / PostgreSQL)', 'Power BI & DAX / Tableau', 'Python (Pandas, NumPy)', 'Excel Pivot & Power Query', 'Phân tích A/B Testing & RFM', 'Trực quan hóa Dữ liệu'],
                certs: 'Google Data Analytics Professional Certificate • Microsoft PL-300 Power BI'
            },
            en: {
                title: 'CV Data Analyst & BI Specialist',
                name: 'PHAM HOANG YEN',
                role: 'Data Analyst / Business Intelligence Specialist',
                dob: '12/10/2000', phone: '+84 904 556 789', email: 'hoangyen.da@email.com', gender: 'Female',
                address: 'District 7, Ho Chi Minh City', website: 'linkedin.com/in/hoangyen-data',
                objective: 'Analytical Data Specialist with 3 years of experience transforming e-commerce datasets into actionable business insights using SQL, Python, and Power BI. Proven track record in automating KPI dashboards and driving retention growth.',
                eduTime: '2018 - 2022', eduSchool: 'University of Economics Ho Chi Minh City (UEH)', eduMajor: 'B.Sc. in Management Information Systems',
                eduDesc: 'Graduated with Distinction — GPA: 3.65/4.0.',
                expTime: '07/2022 - Present', expCompany: 'Shopee Vietnam', expRole: 'Business Intelligence Analyst',
                expBullets: [
                    'Engineered SQL queries and Python (Pandas) ETL scripts processing 5M+ daily transaction records.',
                    'Designed 18 interactive Power BI dashboards tracking GMV, funnel conversion, and cohort retention, saving 20 hours/week.',
                    'Conducted RFM customer segmentation that lifted repeat purchase rate by 19%.'
                ],
                skills: ['Advanced SQL', 'Power BI (DAX) & Tableau', 'Python (Pandas, NumPy)', 'Excel Power Query', 'A/B Testing & Cohort Analysis', 'Data Storytelling'],
                certs: 'Google Data Analytics Professional • Microsoft Certified: Power BI Data Analyst (PL-300)'
            }
        },
        it_qa: {
            vi: {
                title: 'CV Chuyên viên Kiểm thử Phần mềm (QA/QC)',
                name: 'VŨ MINH THƯ',
                role: 'QA / QC Engineer (Manual & Automation Testing)',
                dob: '08/06/2000', phone: '0974 312 678', email: 'minhthu.qa@email.com', gender: 'Nữ',
                address: 'Quận Nam Từ Liêm, Hà Nội', website: 'linkedin.com/in/minhthu-qa',
                objective: 'Kỹ sư Kiểm thử Phần mềm với 3 năm kinh nghiệm đảm bảo chất lượng cho các ứng dụng Tài chính - Ngân hàng trên Web và Mobile. Thành thạo thiết kế Test Case, kiểm thử API bằng Postman và xây dựng kịch bản Automation Test với Playwright/Selenium.',
                eduTime: '2018 - 2022', eduSchool: 'Học viện Công nghệ Bưu chính Viễn thông (PTIT)', eduMajor: 'Công nghệ Thông tin',
                eduDesc: 'Tốt nghiệp loại Giỏi — GPA: 3.52/4.0.',
                expTime: '06/2022 - Hiện tại', expCompany: 'Tổng Công ty Giải pháp Doanh nghiệp Viettel', expRole: 'QA / Software Testing Engineer',
                expBullets: [
                    'Phân tích tài liệu SRS, lập Test Plan và viết hơn 1.200 Test Case cho hệ thống thanh toán số, phát hiện sớm 96% lỗi nghiêm trọng trước khi golive.',
                    'Thực hiện kiểm thử RESTful API bằng Postman và kiểm thử hiệu năng chịu tải với JMeter.',
                    'Xây dựng bộ Regression Automation Test bằng Playwright giúp rút ngắn 50% thời gian kiểm thử hồi quy mỗi Sprint.'
                ],
                skills: ['Manual Testing & Test Design', 'API Testing (Postman)', 'Automation (Playwright / Selenium)', 'SQL & Kiểm thử Dữ liệu', 'JMeter Performance Test', 'Jira & Agile/Scrum'],
                certs: 'Chứng chỉ Quốc tế ISTQB Foundation Level • TOEIC 790'
            },
            en: {
                title: 'CV QA / QC Software Testing Engineer',
                name: 'VU MINH THU',
                role: 'QA / QC Engineer (Manual & Automation)',
                dob: '08/06/2000', phone: '+84 974 312 678', email: 'minhthu.qa@email.com', gender: 'Female',
                address: 'Nam Tu Liem District, Hanoi', website: 'linkedin.com/in/minhthu-qa',
                objective: 'Detail-oriented QA Engineer with 3 years of experience assuring quality for fintech web and mobile products. Skilled in test case design, Postman API validation, SQL verification, and Playwright UI test automation.',
                eduTime: '2018 - 2022', eduSchool: 'Posts and Telecommunications Institute of Technology', eduMajor: 'B.Eng. in Information Technology',
                eduDesc: 'GPA: 3.52/4.0.',
                expTime: '06/2022 - Present', expCompany: 'Viettel Solutions', expRole: 'Software QA Engineer',
                expBullets: [
                    'Authored 1,200+ comprehensive test cases from SRS specs, catching 96% of critical defects prior to production release.',
                    'Executed automated API test suites in Postman and load testing benchmarks via Apache JMeter.',
                    'Developed Playwright end-to-end regression scripts that cut sprint regression testing time by 50%.'
                ],
                skills: ['Test Plan & Test Case Design', 'Postman API Testing', 'Playwright & Selenium', 'SQL Database Verification', 'JMeter Load Testing', 'Jira / Agile Scrum'],
                certs: 'ISTQB Certified Tester Foundation Level (CTFL) • TOEIC 790'
            }
        },
        fresher: {
            vi: {
                title: 'CV Thực tập sinh / Fresher Công nghệ Thông tin',
                name: 'TRẦN GIA BẢO',
                role: 'Thực tập sinh / Fresher Lập trình Phần mềm (.NET & ReactJS)',
                dob: '14/09/2004', phone: '0945 678 910', email: 'giabao.it@email.com', gender: 'Nam',
                address: 'TP. Thủ Dầu Một, Bình Dương', website: 'github.com/giabao-dev',
                objective: 'Sinh viên năm cuối chuyên ngành Công nghệ Thông tin với nền tảng vững về Lập trình Hướng đối tượng (OOP), ASP.NET Core MVC, SQL Server và ReactJS. Mong muốn ứng tuyển vị trí Thực tập sinh / Fresher để học hỏi quy trình phát triển phần mềm thực tế và gắn bó lâu dài cùng doanh nghiệp.',
                eduTime: '2022 - 2026', eduSchool: 'Trường Đại học Thủ Dầu Một', eduMajor: 'Công nghệ Thông tin',
                eduDesc: 'Điểm trung bình tích lũy (GPA): 3.50/4.0 — Đạt học bổng khuyến khích học tập.',
                expTime: '09/2025 - Hiện tại', expCompany: 'Dự án Đồ án Tốt nghiệp — Nền tảng Tuyển dụng Thông minh', expRole: 'Fullstack Developer (Dự án học thuật)',
                expBullets: [
                    'Xây dựng ứng dụng Web tuyển dụng theo kiến trúc 3 tầng sử dụng ASP.NET Core 9, Entity Framework Core và SQL Server.',
                    'Tích hợp mô hình Học máy Random Forest bằng Python giúp tự động sàng lọc và chấm điểm độ khớp giữa CV và JD.',
                    'Triển khai xác thực phân quyền RBAC, thanh toán trực tuyến VNPay Sandbox và giao tiếp thời gian thực SignalR.'
                ],
                skills: ['C# & ASP.NET Core MVC', 'SQL Server & EF Core', 'HTML5 / CSS3 / JavaScript', 'Python cơ bản & Scikit-learn', 'Git / GitHub', 'Tinh thần tự học & Làm việc nhóm'],
                certs: 'Giải Nhì Nghiên cứu Khoa học Sinh viên • TOEIC 650'
            },
            en: {
                title: 'CV Software Engineering Intern / Fresher',
                name: 'TRAN GIA BAO',
                role: 'Software Engineering Intern / Fresher (.NET & Web)',
                dob: '14/09/2004', phone: '+84 945 678 910', email: 'giabao.it@email.com', gender: 'Male',
                address: 'Thu Dau Mot City, Binh Duong', website: 'github.com/giabao-dev',
                objective: 'Final-year Information Technology undergraduate with a solid foundation in Object-Oriented Programming, ASP.NET Core MVC, SQL Server, and JavaScript. Eager to join as a Software Engineering Intern/Fresher to contribute to real-world projects and grow professionally.',
                eduTime: '2022 - 2026', eduSchool: 'Thu Dau Mot University', eduMajor: 'B.Sc. in Information Technology',
                eduDesc: 'Cumulative GPA: 3.50/4.0 — Merit Scholarship Recipient.',
                expTime: '09/2025 - Present', expCompany: 'Capstone Project — Smart Recruitment Platform', expRole: 'Fullstack Developer',
                expBullets: [
                    'Built a 3-tier recruitment web platform using ASP.NET Core 9 MVC, Entity Framework Core, and SQL Server.',
                    'Integrated a Python Random Forest ML service to score CV-to-JD compatibility and suggest skill roadmaps.',
                    'Implemented RBAC authorization, VNPay Sandbox payments, and SignalR real-time messaging.'
                ],
                skills: ['C# & ASP.NET Core MVC', 'SQL Server & EF Core', 'HTML5 / CSS3 / JavaScript', 'Python Basics', 'Git / GitHub', 'Teamwork & Fast Learner'],
                certs: '2nd Prize Student Scientific Research Award • TOEIC 650'
            }
        },
        sales: {
            vi: {
                title: 'CV Nhân viên Kinh doanh B2B (Sales Executive)',
                name: 'LÊ QUANG DŨNG',
                role: 'Chuyên viên Kinh doanh & Phát triển Thị trường (B2B Sales)',
                dob: '06/12/1998', phone: '0909 112 233', email: 'quangdung.sales@email.com', gender: 'Nam',
                address: 'Quận Hoàng Mai, Hà Nội', website: 'linkedin.com/in/lequangdung',
                objective: 'Chuyên viên Kinh doanh B2B với 4 năm kinh nghiệm khai thác khách hàng doanh nghiệp và quản lý tài khoản trọng điểm (Key Accounts). Đã đóng góp tăng trưởng 28% doanh số khu vực và vượt 125% KPI liên tiếp trong 6 quý.',
                eduTime: '2016 - 2020', eduSchool: 'Trường Đại học Ngoại Thương (FTU)', eduMajor: 'Quản trị Kinh doanh Quốc tế',
                eduDesc: 'Tốt nghiệp loại Giỏi — GPA: 3.65/4.0.',
                expTime: '03/2021 - Hiện tại', expCompany: 'Công ty TNHH Giải pháp Doanh nghiệp TechBiz', expRole: 'Senior B2B Sales Executive',
                expBullets: [
                    'Tìm kiếm, tư vấn giải pháp và đàm phán ký kết hợp đồng mới với hơn 85 khách hàng doanh nghiệp vừa và lớn.',
                    'Quản lý phễu bán hàng trên HubSpot CRM, nâng tỷ lệ tái ký hợp đồng hàng năm từ 72% lên 91%.',
                    'Phối hợp bộ phận Kỹ thuật và CSKH triển khai nghiệm thu dự án đúng cam kết, đạt chỉ số hài lòng 95%.'
                ],
                skills: ['Tư vấn & Đàm phán B2B', 'Quản trị CRM (HubSpot / Salesforce)', 'Thuyết trình & Xây dựng Proposal', 'Phân tích Thị trường', 'Chăm sóc Key Accounts', 'Tiếng Anh Thương mại'],
                certs: 'Danh hiệu Best Salesperson of the Year (2025) • IELTS 7.0'
            },
            en: {
                title: 'CV B2B Business Development Executive',
                name: 'LE QUANG DUNG',
                role: 'B2B Sales & Business Development Executive',
                dob: '06/12/1998', phone: '+84 909 112 233', email: 'quangdung.sales@email.com', gender: 'Male',
                address: 'Hoang Mai District, Hanoi', website: 'linkedin.com/in/lequangdung',
                objective: 'High-performing B2B Sales Specialist with 4 years of experience acquiring enterprise clients and managing key accounts. Delivered 28% regional revenue growth and exceeded 125% quota for 6 consecutive quarters.',
                eduTime: '2016 - 2020', eduSchool: 'Foreign Trade University (FTU)', eduMajor: 'B.A. in International Business Administration',
                eduDesc: 'Graduated with Distinction — GPA: 3.65/4.0.',
                expTime: '03/2021 - Present', expCompany: 'TechBiz Enterprise Solutions Co., Ltd.', expRole: 'Senior Business Development Executive',
                expBullets: [
                    'Prospected, pitched, and closed SaaS contracts with 85+ SME and enterprise accounts.',
                    'Streamlined pipeline tracking in HubSpot CRM, increasing annual contract renewal rate from 72% to 91%.',
                    'Partnered with delivery and support teams to maintain a 95% client satisfaction score.'
                ],
                skills: ['B2B Negotiation & Closing', 'HubSpot & Salesforce CRM', 'Solution Pitching & Proposals', 'Market Research', 'Key Account Management', 'Business English'],
                certs: 'Top Sales Performer Award (2025) • IELTS 7.0'
            }
        },
        marketing: {
            vi: {
                title: 'CV Chuyên viên Digital Marketing',
                name: 'TRẦN NGỌC MINH ANH',
                role: 'Chuyên viên Digital Marketing & Tăng trưởng',
                dob: '22/04/2000', phone: '0987 654 321', email: 'minhanh.mkt@email.com', gender: 'Nữ',
                address: 'Quận 1, TP. Hồ Chí Minh', website: 'linkedin.com/in/minhanh-mkt',
                objective: 'Chuyên viên Digital Marketing với 3 năm kinh nghiệm hoạch định và tối ưu các chiến dịch quảng cáo đa kênh (Facebook, Google, TikTok, SEO). Hướng tới mục tiêu nâng cao tỷ lệ chuyển đổi và tăng trưởng 35% doanh thu thương mại điện tử cho thương hiệu.',
                eduTime: '2018 - 2022', eduSchool: 'Trường Đại học Kinh tế Quốc dân (NEU)', eduMajor: 'Marketing Số (Digital Marketing)',
                eduDesc: 'Tốt nghiệp loại Giỏi — GPA: 3.75/4.0.',
                expTime: '04/2022 - Hiện tại', expCompany: 'Công ty Cổ phần Truyền thông NovaMedia', expRole: 'Performance Marketing Specialist',
                expBullets: [
                    'Quản lý ngân sách quảng cáo 500 triệu VNĐ/tháng trên Meta Ads, Google Ads và TikTok Ads đạt ROAS trung bình 4.8.',
                    'Triển khai chiến lược Content SEO đưa 150+ từ khóa sản phẩm lên Top 3 Google, tăng 210% lượng truy cập tự nhiên.',
                    'Phân tích hành vi người dùng trên Google Analytics 4 để tối ưu Landing Page, giảm 24% chi phí thu hút khách hàng (CAC).'
                ],
                skills: ['Facebook / Google / TikTok Ads', 'SEO / SEM & Google Analytics 4', 'Hoạch định Content Marketing', 'Tối ưu chuyển đổi (CRO)', 'Canva & CapCut cơ bản', 'Báo cáo Dữ liệu Marketing'],
                certs: 'Google Analytics 4 Certified • Meta Certified Media Buying Professional'
            },
            en: {
                title: 'CV Digital Marketing Specialist',
                name: 'TRAN NGOC MINH ANH',
                role: 'Digital & Performance Marketing Specialist',
                dob: '22/04/2000', phone: '+84 987 654 321', email: 'minhanh.mkt@email.com', gender: 'Female',
                address: 'District 1, Ho Chi Minh City', website: 'linkedin.com/in/minhanh-mkt',
                objective: 'Data-driven Digital Marketer with 3 years of experience scaling multi-channel paid acquisition (Meta, Google, TikTok) and organic SEO. Focused on maximizing ROAS and boosting e-commerce conversion rates.',
                eduTime: '2018 - 2022', eduSchool: 'National Economics University (NEU)', eduMajor: 'B.A. in Digital Marketing',
                eduDesc: 'Graduated with Distinction — GPA: 3.75/4.0.',
                expTime: '04/2022 - Present', expCompany: 'NovaMedia Group', expRole: 'Performance Marketing Specialist',
                expBullets: [
                    'Managed $20,000/month ad spend across Meta, Google, and TikTok Ads with an average 4.8x ROAS.',
                    'Led SEO content strategy ranking 150+ commercial keywords in Google Top 3 and growing organic traffic by 210%.',
                    'Optimized landing page funnels using GA4 insights, reducing customer acquisition cost (CAC) by 24%.'
                ],
                skills: ['Meta / Google / TikTok Ads', 'SEO / SEM & GA4', 'Content & Funnel Strategy', 'Conversion Rate Optimization', 'A/B Testing', 'Marketing Analytics'],
                certs: 'Google Analytics 4 Certified • Meta Media Buying Professional'
            }
        },
        cskh: {
            vi: {
                title: 'CV Chuyên viên Chăm sóc Khách hàng (CSKH)',
                name: 'NGUYỄN LAN HƯƠNG',
                role: 'Chuyên viên Chăm sóc Khách hàng & Trải nghiệm Người dùng',
                dob: '18/07/2001', phone: '0918 334 556', email: 'lanhuong.cs@email.com', gender: 'Nữ',
                address: 'Quận Tân Bình, TP. Hồ Chí Minh', website: 'linkedin.com/in/lanhuong-cs',
                objective: 'Chuyên viên Chăm sóc Khách hàng với hơn 2 năm kinh nghiệm tiếp nhận, tư vấn và giải quyết khiếu nại đa kênh (Hotline, Livechat, Email, Zalo OA). Giao tiếp khéo léo, kiên nhẫn, luôn duy trì chỉ số hài lòng khách hàng (CSAT) trên 96%.',
                eduTime: '2019 - 2023', eduSchool: 'Trường Đại học Mở TP. Hồ Chí Minh', eduMajor: 'Quản trị Kinh doanh',
                eduDesc: 'Tốt nghiệp loại Khá Giỏi — GPA: 3.38/4.0.',
                expTime: '06/2023 - Hiện tại', expCompany: 'Công ty Cổ phần Dịch vụ Di động Trực tuyến (Ví MoMo)', expRole: 'Chuyên viên Chăm sóc Khách hàng Đa kênh',
                expBullets: [
                    'Tiếp nhận và xử lý trung bình 75+ cuộc gọi, ticket và tin nhắn mỗi ngày trên hệ thống Zendesk đúng cam kết SLA.',
                    'Phối hợp bộ phận Kỹ thuật và Vận hành giải quyết khiếu nại giao dịch trong vòng 2 giờ, đạt điểm chất lượng CSAT 96.8%.',
                    'Tổng hợp ý kiến đóng góp của người dùng hàng tuần để đề xuất cải thiện giao diện và quy trình hỗ trợ.'
                ],
                skills: ['Tư vấn & Xử lý Khiếu nại', 'Hệ thống Zendesk & CRM', 'Giao tiếp Đa kênh (Hotline/Chat)', 'Kiểm soát Cảm xúc & Lắng nghe', 'Tin học Văn phòng (Excel/Word)', 'Tiếng Anh Giao tiếp'],
                certs: 'Nhân viên Dịch vụ Khách hàng Xuất sắc Quý 4/2025'
            },
            en: {
                title: 'CV Customer Support Specialist',
                name: 'NGUYEN LAN HUONG',
                role: 'Customer Experience & Support Specialist',
                dob: '18/07/2001', phone: '+84 918 334 556', email: 'lanhuong.cs@email.com', gender: 'Female',
                address: 'Tan Binh District, Ho Chi Minh City', website: 'linkedin.com/in/lanhuong-cs',
                objective: 'Empathetic Customer Support Specialist with 2+ years of omnichannel experience (Hotline, Livechat, Email) in fast-paced fintech services. Dedicated to rapid issue resolution and maintaining 96%+ CSAT scores.',
                eduTime: '2019 - 2023', eduSchool: 'Ho Chi Minh City Open University', eduMajor: 'B.A. in Business Administration',
                eduDesc: 'GPA: 3.38/4.0.',
                expTime: '06/2023 - Present', expCompany: 'M_Service JSC (MoMo)', expRole: 'Omnichannel Customer Support Agent',
                expBullets: [
                    'Resolved 75+ daily customer inquiries across phone, live chat, and Zendesk tickets within strict SLA targets.',
                    'Coordinated with technical teams to settle payment disputes under 2 hours, achieving a 96.8% CSAT rating.',
                    'Compiled weekly voice-of-customer reports to improve FAQ self-service workflows.'
                ],
                skills: ['Complaint Resolution', 'Zendesk & CRM Platforms', 'Omnichannel Support', 'Active Listening & Empathy', 'Microsoft Office Suite', 'Communicative English'],
                certs: 'Outstanding Customer Care Representative Q4/2025'
            }
        },
        finance: {
            vi: {
                title: 'CV Chuyên viên Kế toán Tổng hợp',
                name: 'ĐỖ THANH HẰNG',
                role: 'Chuyên viên Kế toán Tổng hợp & Thuế',
                dob: '10/11/1998', phone: '0933 445 566', email: 'thanhhang.acc@email.com', gender: 'Nữ',
                address: 'Quận Đống Đa, Hà Nội', website: 'linkedin.com/in/thanhhang-acc',
                objective: 'Chuyên viên Kế toán Tổng hợp với hơn 4 năm kinh nghiệm lập Báo cáo tài chính, kê khai quyết toán thuế và kiểm soát nội bộ tại doanh nghiệp thương mại - sản xuất. Nắm vững chuẩn mực kế toán Việt Nam (VAS), luật thuế hiện hành và thành thạo phần mềm MISA, SAP.',
                eduTime: '2016 - 2020', eduSchool: 'Học viện Tài chính', eduMajor: 'Kế toán - Kiểm toán Doanh nghiệp',
                eduDesc: 'Tốt nghiệp loại Giỏi — GPA: 3.68/4.0.',
                expTime: '01/2021 - Hiện tại', expCompany: 'Công ty Cổ phần Đầu tư & Sản xuất Á Châu', expRole: 'Kế toán Tổng hợp (General Accountant)',
                expBullets: [
                    'Kiểm tra chứng từ, hạch toán doanh thu - chi phí - giá thành và lập Báo cáo tài chính tháng/quý/năm chính xác đúng hạn.',
                    'Trực tiếp lập tờ khai và làm việc với cơ quan thuế trong 3 kỳ quyết toán thuế GTGT, TNCN, TNDN không phát sinh phạt.',
                    'Quản lý dòng tiền và đối chiếu công nợ trên phần mềm MISA AMIS & SAP ERP, rút ngắn thời gian khóa sổ cuối tháng từ 7 ngày còn 4 ngày.'
                ],
                skills: ['Lập Báo cáo Tài chính (VAS)', 'Kê khai & Quyết toán Thuế', 'Phần mềm MISA AMIS & SAP', 'Kiểm soát Công nợ & Giá thành', 'Excel nâng cao (Pivot/VLOOKUP)', 'Cẩn trọng & Bảo mật số liệu'],
                certs: 'Chứng chỉ Kế toán trưởng Bộ Tài chính • ACCA F1–F3'
            },
            en: {
                title: 'CV General Accountant & Tax Specialist',
                name: 'DO THANH HANG',
                role: 'General Accountant & Tax Specialist',
                dob: '10/11/1998', phone: '+84 933 445 566', email: 'thanhhang.acc@email.com', gender: 'Female',
                address: 'Dong Da District, Hanoi', website: 'linkedin.com/in/thanhhang-acc',
                objective: 'Meticulous General Accountant with 4+ years of experience preparing financial statements, managing tax compliance (VAT, CIT, PIT), and strengthening internal controls under VAS standards using SAP ERP and MISA.',
                eduTime: '2016 - 2020', eduSchool: 'Academy of Finance', eduMajor: 'B.A. in Corporate Accounting & Auditing',
                eduDesc: 'Graduated with Distinction — GPA: 3.68/4.0.',
                expTime: '01/2021 - Present', expCompany: 'Asia Manufacturing & Investment JSC', expRole: 'General Accountant',
                expBullets: [
                    'Prepared monthly, quarterly, and annual financial statements, AR/AP reconciliations, and cost accounting.',
                    'Led 3 statutory tax audits (VAT, CIT, PIT) with tax authorities achieving zero compliance penalties.',
                    'Streamlined month-end closing on SAP ERP and MISA AMIS, shortening closing cycle from 7 days to 4 days.'
                ],
                skills: ['Financial Reporting (VAS)', 'Tax Compliance & Audits', 'SAP ERP & MISA AMIS', 'Cost & Cashflow Control', 'Advanced Excel Modeling', 'Internal Audit Readiness'],
                certs: 'Chief Accountant Certificate • ACCA F1–F3'
            }
        },
        banking: {
            vi: {
                title: 'CV Chuyên viên Tín dụng Ngân hàng',
                name: 'HOÀNG MINH TUẤN',
                role: 'Chuyên viên Quan hệ Khách hàng Doanh nghiệp (RM Ngân hàng)',
                dob: '25/09/1998', phone: '0902 778 899', email: 'minhtuan.bank@email.com', gender: 'Nam',
                address: 'Quận Hoàn Kiếm, Hà Nội', website: 'linkedin.com/in/minhtuan-rm',
                objective: 'Chuyên viên Quan hệ Khách hàng với 3.5 năm kinh nghiệm thẩm định tín dụng, tư vấn gói vay vốn lưu động và bảo lãnh tài chính cho doanh nghiệp SME. Luôn hoàn thành trên 120% chỉ tiêu dư nợ và kiểm soát tỷ lệ nợ xấu ở mức 0%.',
                eduTime: '2016 - 2020', eduSchool: 'Học viện Ngân hàng', eduMajor: 'Tài chính - Ngân hàng',
                eduDesc: 'Tốt nghiệp loại Giỏi — GPA: 3.56/4.0.',
                expTime: '04/2021 - Hiện tại', expCompany: 'Ngân hàng TMCP Kỹ Thương Việt Nam (Techcombank)', expRole: 'Corporate Relationship Manager',
                expBullets: [
                    'Quản lý danh mục 60+ khách hàng doanh nghiệp SME với tổng quy mô dư nợ tín dụng đạt 240 tỷ VNĐ.',
                    'Thẩm định hồ sơ pháp lý, phân tích báo cáo tài chính và phương án kinh doanh, trình phê duyệt cấp tín dụng an toàn hiệu quả.',
                    'Bán chéo dịch vụ thanh toán quốc tế, bảo lãnh và trả lương qua ngân hàng đạt 135% KPI huy động CASA.'
                ],
                skills: ['Thẩm định Tín dụng Doanh nghiệp', 'Phân tích Báo cáo Tài chính', 'Tài trợ Thương mại & Bảo lãnh', 'Phát triển Khách hàng SME', 'Quản trị Rủi ro Tín dụng', 'Đàm phán & Thuyết phục'],
                certs: 'Chứng chỉ Phân tích Tài chính & Tín dụng Ngân hàng • TOEIC 810'
            },
            en: {
                title: 'CV Corporate Relationship Manager (Banking)',
                name: 'HOANG MINH TUAN',
                role: 'Corporate Relationship Manager (SME Banking)',
                dob: '25/09/1998', phone: '+84 902 778 899', email: 'minhtuan.bank@email.com', gender: 'Male',
                address: 'Hoan Kiem District, Hanoi', website: 'linkedin.com/in/minhtuan-rm',
                objective: 'Banking Relationship Manager with 3.5 years of experience in corporate credit appraisal, working capital financing, and SME portfolio growth. Consistently achieved 120%+ lending targets while maintaining 0% NPL.',
                eduTime: '2016 - 2020', eduSchool: 'Banking Academy of Vietnam', eduMajor: 'B.A. in Finance and Banking',
                eduDesc: 'Graduated with Distinction — GPA: 3.56/4.0.',
                expTime: '04/2021 - Present', expCompany: 'Techcombank', expRole: 'SME Relationship Manager',
                expBullets: [
                    'Managed a portfolio of 60+ SME corporate clients with total credit exposure exceeding VND 240 billion.',
                    'Conducted financial statement analysis, collateral valuation, and credit risk structuring with zero non-performing loans.',
                    'Cross-sold trade finance, guarantees, and payroll solutions, achieving 135% of annual CASA targets.'
                ],
                skills: ['Credit Risk Appraisal', 'Financial Statement Analysis', 'Trade Finance & Guarantees', 'SME Portfolio Growth', 'CASA Mobilization', 'Client Relationship Management'],
                certs: 'Commercial Credit Risk Certification • TOEIC 810'
            }
        },
        hr: {
            vi: {
                title: 'CV Chuyên viên Tuyển dụng & Nhân sự (HR)',
                name: 'PHẠM THU TRANG',
                role: 'Chuyên viên Tuyển dụng & Quản trị Nhân sự (HR Generalist)',
                dob: '19/05/1999', phone: '0978 998 877', email: 'thutrang.hr@email.com', gender: 'Nữ',
                address: 'Quận 3, TP. Hồ Chí Minh', website: 'linkedin.com/in/thutrang-hr',
                objective: 'Chuyên viên Nhân sự với hơn 3 năm kinh nghiệm phụ trách tuyển dụng đa vị trí, đào tạo hội nhập và chế độ phúc lợi C&B. Đã tuyển dụng thành công hơn 180 nhân sự với tỷ lệ gắn bó sau thử việc đạt 92%.',
                eduTime: '2017 - 2021', eduSchool: 'Trường Đại học Kinh tế TP. Hồ Chí Minh (UEH)', eduMajor: 'Quản trị Nhân lực',
                eduDesc: 'Tốt nghiệp loại Giỏi — GPA: 3.55/4.0.',
                expTime: '05/2021 - Hiện tại', expCompany: 'Công ty Cổ phần Bán lẻ & Công nghệ VinaGroup', expRole: 'Talent Acquisition & HR Specialist',
                expBullets: [
                    'Thực hiện quy trình tuyển dụng trọn gói (đăng tin, sàng lọc CV trên ATS, phỏng vấn, đàm phán Offer) cho 35+ vị trí mỗi quý.',
                    'Rút ngắn thời gian tuyển dụng trung bình (Time-to-Hire) từ 28 ngày xuống 16 ngày nhờ chuẩn hóa kênh nguồn ứng viên.',
                    'Phối hợp tính lương, quản lý hợp đồng lao động, BHXH và tổ chức Onboarding cho nhân viên mới.'
                ],
                skills: ['Tuyển dụng & Phỏng vấn (BEI)', 'Vận hành Hệ thống ATS', 'Luật Lao động & BHXH / C&B', 'Đào tạo Hội nhập (Onboarding)', 'Đánh giá Hiệu suất KPI/OKR', 'Xây dựng Thương hiệu Tuyển dụng'],
                certs: 'Chứng chỉ Quản trị Nhân sự Chuyên nghiệp • TOEIC 785'
            },
            en: {
                title: 'CV Talent Acquisition & HR Specialist',
                name: 'PHAM THU TRANG',
                role: 'Talent Acquisition & HR Generalist',
                dob: '19/05/1999', phone: '+84 978 998 877', email: 'thutrang.hr@email.com', gender: 'Female',
                address: 'District 3, Ho Chi Minh City', website: 'linkedin.com/in/thutrang-hr',
                objective: 'People-focused HR Specialist with 3+ years of experience in full-cycle recruitment, onboarding, and labor law compliance. Successfully closed 180+ roles with a 92% post-probation retention rate.',
                eduTime: '2017 - 2021', eduSchool: 'University of Economics Ho Chi Minh City', eduMajor: 'B.A. in Human Resource Management',
                eduDesc: 'GPA: 3.55/4.0.',
                expTime: '05/2021 - Present', expCompany: 'VinaGroup Retail & Tech JSC', expRole: 'Senior Talent Acquisition Specialist',
                expBullets: [
                    'Managed end-to-end recruitment across Tech and Commercial functions, filling 35+ vacancies per quarter.',
                    'Reduced average time-to-hire from 28 days to 16 days through ATS workflow optimization and proactive sourcing.',
                    'Administered onboarding programs, employment contracts, social insurance, and quarterly KPI appraisals.'
                ],
                skills: ['Full-Cycle Recruitment', 'Behavioral Interviewing', 'ATS & Employer Branding', 'Vietnam Labor Law & C&B', 'Onboarding & Engagement', 'KPI / OKR Appraisal'],
                certs: 'SHRM Essentials of HR Management • TOEIC 785'
            }
        },
        logistics: {
            vi: {
                title: 'CV Nhân viên Hiện trường & Xuất nhập khẩu (Logistics)',
                name: 'NGUYỄN BÌNH MINH',
                role: 'Nhân viên Hiện trường & Chứng từ Xuất nhập khẩu',
                dob: '04/03/1998', phone: '0908 668 588', email: 'binhminh.logs@email.com', gender: 'Nam',
                address: 'Quận 7, TP. Hồ Chí Minh', website: 'linkedin.com/in/binhminh-logistics',
                objective: 'Hơn 4 năm kinh nghiệm đảm nhiệm vai trò Nhân viên Hiện trường và Xuất nhập khẩu tại doanh nghiệp Logistics quốc tế. Thành thạo khai báo hải quan điện tử VNACCS, làm thủ tục thông quan hàng hóa tại cảng Cát Lái / sân bay Tân Sơn Nhất và điều phối vận tải đảm bảo đúng tiến độ giao hàng 100%.',
                eduTime: '2016 - 2020', eduSchool: 'Trường Đại học Giao thông Vận tải TP. Hồ Chí Minh', eduMajor: 'Logistics và Quản trị Chuỗi cung ứng',
                eduDesc: 'Tốt nghiệp loại Giỏi — GPA: 3.58/4.0.',
                expTime: '02/2021 - Hiện tại', expCompany: 'Công ty TNHH Tiếp vận Quốc tế SVT Logistics', expRole: 'Nhân viên Hiện trường & Hải quan (Customs & Field Ops)',
                expBullets: [
                    'Trực tiếp làm thủ tục thông quan hải quan, kiểm hóa, kiểm dịch và lấy lệnh giao hàng (D/O) tại cảng Cát Lái cho hơn 120 lô hàng FCL/LCL mỗi tháng.',
                    'Kiểm tra bộ chứng từ xuất nhập khẩu (Invoice, Packing List, B/L, C/O) và truyền tờ khai trên phần mềm ECUS5-VNACCS chính xác tuyệt đối.',
                    'Điều phối đội xe container và hãng tàu tối ưu lịch bốc xếp, giúp doanh nghiệp tiết kiệm 18% chi phí lưu kho bãi (DEM/DET).'
                ],
                skills: ['Nghiệp vụ Hiện trường Cảng / Sân bay', 'Khai báo Hải quan ECUS5-VNACCS', 'Bộ chứng từ XNK & Incoterms 2020', 'Điều phối Vận tải FCL / LCL', 'Làm việc với Hãng tàu & Hải quan', 'Tiếng Anh Xuất nhập khẩu'],
                certs: 'Chứng chỉ Nghiệp vụ Khai Hải quan Tổng cục Hải quan • TOEIC 760'
            },
            en: {
                title: 'CV Logistics Field Operations & Import-Export Specialist',
                name: 'NGUYEN BINH MINH',
                role: 'Logistics Field Operations & Customs Clearance Specialist',
                dob: '04/03/1998', phone: '+84 908 668 588', email: 'binhminh.logs@email.com', gender: 'Male',
                address: 'District 7, Ho Chi Minh City', website: 'linkedin.com/in/binhminh-logistics',
                objective: 'Experienced Logistics & Import-Export Specialist with 4+ years handling port field operations, ECUS5-VNACCS customs declaration, and FCL/LCL freight coordination. Committed to 100% on-time customs clearance and minimizing demurrage costs.',
                eduTime: '2016 - 2020', eduSchool: 'Ho Chi Minh City University of Transport', eduMajor: 'B.Sc. in Logistics & Supply Chain Management',
                eduDesc: 'Graduated with Distinction — GPA: 3.58/4.0.',
                expTime: '02/2021 - Present', expCompany: 'SVT International Logistics Co., Ltd.', expRole: 'Customs & Field Operations Specialist',
                expBullets: [
                    'Executed on-site customs clearance, cargo inspection, quarantine, and D/O release at Cat Lai Port for 120+ FCL/LCL shipments monthly.',
                    'Verified shipping documents (Commercial Invoice, Packing List, B/L, C/O) and filed declarations on ECUS5-VNACCS.',
                    'Coordinated trucking fleets and shipping lines to cut DEM/DET storage surcharges by 18%.'
                ],
                skills: ['Port & Airport Field Operations', 'ECUS5-VNACCS Customs Filing', 'Import-Export Docs & Incoterms', 'FCL / LCL Freight Coordination', 'Carrier & Customs Liaison', 'Maritime & Trade English'],
                certs: 'Licensed Customs Brokerage Certificate • TOEIC 760'
            }
        },
        design: {
            vi: {
                title: 'CV Chuyên viên Thiết kế UI/UX & Đồ họa',
                name: 'ĐẶNG KHÁNH LINH',
                role: 'Product UI/UX & Brand Graphic Designer',
                dob: '11/02/2000', phone: '0936 789 123', email: 'khanhlinh.design@email.com', gender: 'Nữ',
                address: 'Quận Phú Nhuận, TP. Hồ Chí Minh', website: 'behance.net/khanhlinh-uiux',
                objective: 'Nhà thiết kế UI/UX và Đồ họa với 3 năm kinh nghiệm thiết kế sản phẩm ứng dụng di động, Website thương mại điện tử và bộ nhận diện thương hiệu. Tư duy thẩm mỹ hiện đại, lấy người dùng làm trung tâm và thành thạo Figma, Adobe Creative Suite.',
                eduTime: '2018 - 2022', eduSchool: 'Trường Đại học Kiến trúc TP. Hồ Chí Minh', eduMajor: 'Thiết kế Đồ họa & Truyền thông Đa phương tiện',
                eduDesc: 'Tốt nghiệp loại Giỏi — Đồ án xuất sắc Top 5 khoa Mỹ thuật Công nghiệp.',
                expTime: '05/2022 - Hiện tại', expCompany: 'Studio Sáng tạo & Công nghệ PixelCraft', expRole: 'UI/UX & Visual Designer',
                expBullets: [
                    'Nghiên cứu User Flow, dựng Wireframe, Prototype tương tác và hệ thống Design System trên Figma cho 8 dự án Web/App.',
                    'Tái thiết kế luồng thanh toán ứng dụng mua sắm giúp tăng 27% tỷ lệ hoàn tất đơn hàng của người dùng.',
                    'Thiết kế bộ Key Visual, Banner chiến dịch truyền thông sử dụng Photoshop và Illustrator đồng bộ nhận diện thương hiệu.'
                ],
                skills: ['Figma (Auto Layout & Design System)', 'Wireframing & Interactive Prototype', 'User Research & Usability Test', 'Adobe Illustrator & Photoshop', 'Thiết kế Responsive Web/Mobile', 'Tư duy Thẩm mỹ & Bố cục'],
                certs: 'Google UX Design Professional Certificate'
            },
            en: {
                title: 'CV Product UI/UX & Visual Designer',
                name: 'DANG KHANH LINH',
                role: 'Product UI/UX & Visual Designer',
                dob: '11/02/2000', phone: '+84 936 789 123', email: 'khanhlinh.design@email.com', gender: 'Female',
                address: 'Phu Nhuan District, Ho Chi Minh City', website: 'behance.net/khanhlinh-uiux',
                objective: 'User-centric UI/UX & Visual Designer with 3 years of experience crafting intuitive mobile apps, e-commerce websites, and cohesive design systems in Figma and Adobe Creative Cloud.',
                eduTime: '2018 - 2022', eduSchool: 'University of Architecture Ho Chi Minh City', eduMajor: 'B.F.A. in Graphic & Multimedia Design',
                eduDesc: 'Graduated with Distinction — Top 5 Capstone Thesis.',
                expTime: '05/2022 - Present', expCompany: 'PixelCraft Digital Studio', expRole: 'Product UI/UX Designer',
                expBullets: [
                    'Designed end-to-end user flows, wireframes, interactive prototypes, and token-based Design Systems in Figma for 8 products.',
                    'Redesigned mobile checkout UX, lifting order completion conversion rate by 27%.',
                    'Produced campaign key visuals and brand assets using Adobe Illustrator and Photoshop.'
                ],
                skills: ['Figma & Design Systems', 'Wireframing & Prototyping', 'UX Research & Usability Testing', 'Adobe Photoshop & Illustrator', 'Responsive Web & Mobile UI', 'Visual Hierarchy & Typography'],
                certs: 'Google UX Design Professional Certificate'
            }
        },
        production: {
            vi: {
                title: 'CV Kỹ sư Sản xuất & Quản lý Chất lượng',
                name: 'PHAN VĂN ĐỨC',
                role: 'Kỹ sư Quản lý Chất lượng & Cải tiến Sản xuất (QA/QC & Lean)',
                dob: '29/01/1997', phone: '0965 432 198', email: 'vanduc.mfg@email.com', gender: 'Nam',
                address: 'TP. Thuận An, Bình Dương', website: 'linkedin.com/in/vanduc-lean',
                objective: 'Kỹ sư Sản xuất với hơn 4 năm kinh nghiệm giám sát chất lượng dây chuyền, áp dụng công cụ Lean 5S, Kaizen và tiêu chuẩn ISO 9001 tại các nhà máy FDI điện tử - cơ khí. Hướng tới mục tiêu giảm tối đa tỷ lệ phế phẩm và nâng cao hiệu suất thiết bị tổng thể (OEE).',
                eduTime: '2015 - 2019', eduSchool: 'Trường Đại học Sư phạm Kỹ thuật TP. Hồ Chí Minh', eduMajor: 'Kỹ thuật Công nghiệp & Quản lý Sản xuất',
                eduDesc: 'Tốt nghiệp loại Giỏi — GPA: 3.45/4.0.',
                expTime: '03/2020 - Hiện tại', expCompany: 'Công ty TNHH Điện tử Công nghệ Cao VSIP Bình Dương', expRole: 'Kỹ sư QA/QC & Cải tiến Dây chuyền',
                expBullets: [
                    'Giám sát tiêu chuẩn chất lượng IQC, PQC, OQC trên 6 dây chuyền lắp ráp tự động với sản lượng 120.000 sản phẩm/tháng.',
                    'Ứng dụng 7 công cụ QC, phân tích nguyên nhân gốc rễ (5 Whys, Fishbone) giúp giảm tỷ lệ lỗi công đoạn từ 2.4% xuống 0.7%.',
                    'Chủ trì các dự án cải tiến Kaizen & 5S rút ngắn 15% thời gian chuyển đổi mã hàng và đạt chứng nhận đánh giá ISO 9001:2015.'
                ],
                skills: ['Quản lý Chất lượng IQC/PQC/OQC', 'Tiêu chuẩn ISO 9001 & IATF 16949', 'Công cụ 7 QC Tools & FMEA', 'Lean Manufacturing / 5S / Kaizen', 'Đọc bản vẽ AutoCAD Kỹ thuật', 'Tiếng Anh Kỹ thuật Sản xuất'],
                certs: 'Chứng chỉ Lean Six Sigma Green Belt • Đánh giá viên Nội bộ ISO 9001:2015'
            },
            en: {
                title: 'CV Manufacturing & Quality Assurance Engineer',
                name: 'PHAN VAN DUC',
                role: 'Quality Assurance & Lean Manufacturing Engineer',
                dob: '29/01/1997', phone: '+84 965 432 198', email: 'vanduc.mfg@email.com', gender: 'Male',
                address: 'Thuan An City, Binh Duong', website: 'linkedin.com/in/vanduc-lean',
                objective: 'Manufacturing & QA Engineer with 4+ years of FDI factory experience driving assembly line quality, ISO 9001 compliance, and Lean Kaizen continuous improvement to reduce defect rates and boost OEE.',
                eduTime: '2015 - 2019', eduSchool: 'HCMC University of Technology and Education', eduMajor: 'B.Eng. in Industrial & Manufacturing Engineering',
                eduDesc: 'GPA: 3.45/4.0.',
                expTime: '03/2020 - Present', expCompany: 'VSIP Precision Electronics Co., Ltd.', expRole: 'QA/QC & Process Improvement Engineer',
                expBullets: [
                    'Managed IQC, IPQC, and OQC inspections across 6 automated assembly lines producing 120,000+ units/month.',
                    'Applied 7 QC Tools, 8D reports, and 5-Why root-cause analysis to cut inline defect rate from 2.4% to 0.7%.',
                    'Spearheaded 5S and Kaizen initiatives reducing line changeover time by 15% under ISO 9001:2015 standards.'
                ],
                skills: ['IQC / IPQC / OQC Management', 'ISO 9001 & IATF 16949', '7 QC Tools, 8D & FMEA', 'Lean 5S & Kaizen', 'AutoCAD Technical Drawings', 'Statistical Process Control'],
                certs: 'Lean Six Sigma Green Belt • ISO 9001:2015 Internal Auditor'
            }
        },
        education: {
            vi: {
                title: 'CV Giáo viên / Giảng viên Đào tạo',
                name: 'LƯƠNG THỊ MAI THẢO',
                role: 'Giáo viên Tiếng Anh & Phát triển Chương trình Đào tạo',
                dob: '16/08/1999', phone: '0915 246 357', email: 'maithao.edu@email.com', gender: 'Nữ',
                address: 'Quận Hải Châu, Đà Nẵng', website: 'linkedin.com/in/maithao-teacher',
                objective: 'Giáo viên Tiếng Anh tâm huyết với 3.5 năm kinh nghiệm giảng dạy luyện thi IELTS/TOEIC và xây dựng giáo trình tương tác hiện đại. Cam kết truyền cảm hứng học tập và giúp trên 90% học viên đạt mục tiêu đầu ra đúng lộ trình.',
                eduTime: '2017 - 2021', eduSchool: 'Trường Đại học Ngoại ngữ — Đại học Đà Nẵng', eduMajor: 'Sư phạm Tiếng Anh',
                eduDesc: 'Tốt nghiệp loại Xuất sắc — GPA: 3.78/4.0.',
                expTime: '08/2021 - Hiện tại', expCompany: 'Hệ thống Anh ngữ Quốc tế Apollo / ILA', expRole: 'Giáo viên Tiếng Anh & Điều phối Học thuật',
                expBullets: [
                    'Trực tiếp giảng dạy hơn 35 lớp giao tiếp học thuật và luyện thi IELTS (mục tiêu 6.0–7.5+) với 92% học viên đạt và vượt cam kết đầu ra.',
                    'Biên soạn hệ thống bài giảng số hóa, ngân hàng đề kiểm tra định kỳ và ứng dụng LMS nâng mức độ tương tác lớp học.',
                    'Hướng dẫn chuyên môn cho đội ngũ 8 trợ giảng, duy trì điểm đánh giá chất lượng giảng dạy từ phụ huynh/học viên đạt 4.9/5.0.'
                ],
                skills: ['Phương pháp Giảng dạy Tương tác', 'Luyện thi IELTS / TOEIC', 'Thiết kế Giáo trình & Bài giảng số', 'Quản lý Lớp học & LMS', 'Tư vấn Lộ trình Học viên', 'Truyền đạt & Tạo động lực'],
                certs: 'IELTS 8.0 Overall • Chứng chỉ Giảng dạy Quốc tế TESOL (120 giờ)'
            },
            en: {
                title: 'CV English Teacher & Academic Coordinator',
                name: 'LUONG THI MAI THAO',
                role: 'ESL / IELTS Instructor & Curriculum Developer',
                dob: '16/08/1999', phone: '+84 915 246 357', email: 'maithao.edu@email.com', gender: 'Female',
                address: 'Hai Chau District, Da Nang', website: 'linkedin.com/in/maithao-teacher',
                objective: 'Dedicated English Instructor with 3.5 years of experience teaching IELTS/TOEIC preparation and designing interactive digital curricula, helping 92% of learners achieve their target band scores.',
                eduTime: '2017 - 2021', eduSchool: 'University of Foreign Language Studies — UD', eduMajor: 'B.A. in English Language Teaching',
                eduDesc: 'Graduated Summa Cum Laude — GPA: 3.78/4.0.',
                expTime: '08/2021 - Present', expCompany: 'International English Academy', expRole: 'Senior IELTS Instructor',
                expBullets: [
                    'Delivered 35+ Academic English and IELTS (6.0–7.5+) courses with a 92% target band achievement rate.',
                    'Designed interactive lesson materials and LMS assessments tailored to diverse learner proficiencies.',
                    'Mentored 8 teaching assistants and maintained a 4.9/5.0 student satisfaction rating.'
                ],
                skills: ['Communicative Language Teaching', 'IELTS & TOEIC Preparation', 'Curriculum & Syllabus Design', 'Classroom & LMS Management', 'Student Assessment & Coaching', 'Public Speaking'],
                certs: 'IELTS 8.0 Overall • 120-Hour TESOL Certificate'
            }
        },
        hospitality: {
            vi: {
                title: 'CV Giám sát Nhà hàng - Khách sạn',
                name: 'BÙI QUỐC HUY',
                role: 'Giám sát Tiền sảnh & Vận hành Khách sạn (Front Office Supervisor)',
                dob: '03/11/1998', phone: '0905 889 234', email: 'quochuy.hotel@email.com', gender: 'Nam',
                address: 'TP. Nha Trang, Khánh Hòa', website: 'linkedin.com/in/quochuy-hospitality',
                objective: 'Hơn 4 năm kinh nghiệm làm việc trong môi trường Khách sạn & Khu nghỉ dưỡng 5 sao quốc tế. Thành thạo điều phối nghiệp vụ Lễ tân (Front Office), xử lý tình huống dịch vụ tinh tế và vận hành phần mềm Opera PMS nhằm mang lại trải nghiệm lưu trú xuất sắc cho du khách.',
                eduTime: '2016 - 2020', eduSchool: 'Trường Đại học Nha Trang', eduMajor: 'Quản trị Khách sạn & Du lịch',
                eduDesc: 'Tốt nghiệp loại Giỏi — GPA: 3.50/4.0.',
                expTime: '04/2021 - Hiện tại', expCompany: 'Khu nghỉ dưỡng Biển 5 Sao Vinpearl Resort', expRole: 'Giám sát Bộ phận Tiền sảnh (Front Office Supervisor)',
                expBullets: [
                    'Điều phối ca trực đội ngũ 18 nhân viên Lễ tân & Quan hệ Khách hàng (GRO) phục vụ công suất 350+ phòng nghỉ cao cấp.',
                    'Quản lý quy trình Check-in/Check-out đoàn VIP, tối ưu bán nâng hạng phòng (Upselling) tăng 22% doanh thu phụ trợ tại quầy.',
                    'Giải quyết chuyên nghiệp các phản hồi của du khách quốc tế, góp phần nâng điểm đánh giá Booking.com / TripAdvisor lên 9.3/10.'
                ],
                skills: ['Quản trị Nghiệp vụ Lễ tân 5 Sao', 'Phần mềm Khách sạn Opera PMS', 'Chăm sóc Khách VIP & Xử lý Tình huống', 'Bán chéo & Upselling Dịch vụ', 'Đào tạo Tiêu chuẩn Phục vụ', 'Tiếng Anh Du lịch Lưu loát'],
                certs: 'Chứng chỉ Nghiệp vụ Khách sạn Quốc tế VTOS • TOEIC 800'
            },
            en: {
                title: 'CV Hotel Front Office & Hospitality Supervisor',
                name: 'BUI QUOC HUY',
                role: 'Hotel Front Office & Guest Relations Supervisor',
                dob: '03/11/1998', phone: '+84 905 889 234', email: 'quochuy.hotel@email.com', gender: 'Male',
                address: 'Nha Trang City, Khanh Hoa', website: 'linkedin.com/in/quochuy-hospitality',
                objective: 'Hospitality professional with 4+ years of 5-star resort experience overseeing Front Office operations, VIP guest relations, and Opera PMS workflows to deliver memorable guest experiences.',
                eduTime: '2016 - 2020', eduSchool: 'Nha Trang University', eduMajor: 'B.A. in Hospitality & Tourism Management',
                eduDesc: 'GPA: 3.50/4.0.',
                expTime: '04/2021 - Present', expCompany: '5-Star Beachfront Resort & Spa', expRole: 'Front Office Supervisor',
                expBullets: [
                    'Supervised a 18-member Front Desk and Guest Relations team operating a 350-key luxury resort.',
                    'Led VIP check-in operations and room-upgrade upselling programs, generating a 22% lift in ancillary front-desk revenue.',
                    'Resolved international guest feedback promptly, raising Booking.com and TripAdvisor review scores to 9.3/10.'
                ],
                skills: ['5-Star Front Office Operations', 'Oracle Opera PMS', 'VIP Guest Relations', 'Room & Service Upselling', 'Service Standard Training', 'Fluent Hospitality English'],
                certs: 'VTOS Hospitality Operations Certificate • TOEIC 800'
            }
        },
        blank: {
            vi: {
                title: 'CV Mới Chưa Điền',
                name: 'HỌ VÀ TÊN',
                role: 'Vị trí ứng tuyển',
                dob: 'DD/MM/YYYY', phone: '0123 456 789', email: 'email@student.tdmu.edu.vn', gender: 'Nam/Nữ',
                address: 'Quận A, Thành phố Hà Nội', website: 'facebook.com/CVProfile',
                objective: 'Mục tiêu nghề nghiệp của bạn, bao gồm mục tiêu ngắn hạn và dài hạn',
                eduTime: 'Bắt đầu - Kết thúc', eduSchool: 'Tên trường học', eduMajor: 'Ngành học / Môn học',
                eduDesc: 'Mô tả quá trình học tập hoặc thành tích của bạn',
                expTime: 'Bắt đầu - Kết thúc', expCompany: 'Tên công ty', expRole: 'Vị trí công việc',
                expBullets: ['Mô tả kinh nghiệm làm việc của bạn'],
                skills: ['Tên kỹ năng', 'Tên kỹ năng', 'Tên kỹ năng', 'Tên kỹ năng'],
                certs: 'Nhập nội dung tại đây'
            },
            en: {
                title: 'Untitled CV',
                name: 'HỌ VÀ TÊN',
                role: 'Vị trí ứng tuyển',
                dob: 'DD/MM/YYYY', phone: '0123 456 789', email: 'email@student.tdmu.edu.vn', gender: 'Nam/Nữ',
                address: 'Quận A, Thành phố Hà Nội', website: 'facebook.com/CVProfile',
                objective: 'Mục tiêu nghề nghiệp của bạn, bao gồm mục tiêu ngắn hạn và dài hạn',
                eduTime: 'Bắt đầu - Kết thúc', eduSchool: 'Tên trường học', eduMajor: 'Ngành học / Môn học',
                eduDesc: 'Mô tả quá trình học tập hoặc thành tích của bạn',
                expTime: 'Bắt đầu - Kết thúc', expCompany: 'Tên công ty', expRole: 'Vị trí công việc',
                expBullets: ['Mô tả kinh nghiệm làm việc của bạn'],
                skills: ['Tên kỹ năng', 'Tên kỹ năng', 'Tên kỹ năng', 'Tên kỹ năng'],
                certs: 'Nhập nội dung tại đây'
            }
        }
    };

    // Alias tương thích ngược với link cũ (?industry=it)
    PRESETS.it = PRESETS.it_dotnet;

    function getPreset(posKey, lang) {
        var key = PRESETS[posKey] ? posKey : 'it_dotnet';
        var lg = (lang === 'en') ? 'en' : 'vi';
        var item = PRESETS[key][lg] || PRESETS[key].vi;
        return {
            title: item.title,
            name: item.name,
            role: item.role,
            dob: item.dob,
            phone: item.phone,
            email: item.email,
            gender: item.gender,
            address: item.address,
            website: item.website,
            objective: item.objective,
            eduTime: item.eduTime,
            eduDate: item.eduTime,
            eduSchool: item.eduSchool,
            eduMajor: item.eduMajor,
            eduDesc: item.eduDesc || item.eduMajor,
            expTime: item.expTime,
            expDate: item.expTime,
            expCompany: item.expCompany,
            expRole: item.expRole,
            expBullets: item.expBullets,
            expDesc: '<ul>' + item.expBullets.map(function (b) { return '<li>' + b + '</li>'; }).join('') + '</ul>',
            skills: item.skills,
            certs: item.certs
        };
    }

    function getLabels(lang) {
        return (lang === 'en') ? LABELS.en : LABELS.vi;
    }

    function buildPositionOptionsHtml(selectedKey) {
        var sel = selectedKey || 'it_dotnet';
        if (sel === 'it') sel = 'it_dotnet';
        return GROUPS.map(function (g) {
            var opts = g.items.map(function (it) {
                var s = (it.key === sel) ? ' selected' : '';
                return '<option value="' + it.key + '"' + s + '>' + it.label + '</option>';
            }).join('');
            return '<optgroup label="' + g.group + '">' + opts + '</optgroup>';
        }).join('');
    }

    window.JM_CV_POSITIONS = {
        groups: GROUPS,
        getPreset: getPreset,
        getLabels: getLabels,
        buildOptionsHtml: buildPositionOptionsHtml
    };
})(window);
