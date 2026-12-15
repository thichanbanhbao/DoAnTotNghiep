(function (window, document) {
    'use strict';

    var currentModalTplId = 1;
    var currentModalColor = '#00b14f';
    var currentModalSource = 'sample';

    var TEMPLATE_META = {
        1: { name: 'Tiêu chuẩn ATS', desc: 'Bố cục 1 cột chuẩn hệ thống lọc ATS, rõ ràng, phù hợp mọi ngành nghề', colors: ['#00b14f', '#1e293b', '#2563eb', '#7c3aed', '#b91c1c'] },
        2: { name: 'Sáng tạo Sidebar', desc: 'Bố cục 2 cột Sidebar trái nổi bật kỹ năng & thông tin cá nhân', colors: ['#1e293b', '#0f766e', '#be123c', '#4338ca', '#0369a1'] },
        3: { name: 'Chuyên nghiệp Executive', desc: 'Phong cách quản lý cấp cao, tiêu đề căn giữa sang trọng, lịch lãm', colors: ['#1a4b6e', '#0f172a', '#15803d', '#7e22ce', '#9a3412'] },
        4: { name: 'Hiện đại Tech Timeline', desc: 'Header banner màu chủ đề kết hợp Timeline dọc 2 cột dành cho IT & Kỹ thuật', colors: ['#0284c7', '#00b14f', '#4f46e5', '#ea580c', '#0f172a'] },
        5: { name: 'Premium Luxury', desc: 'Header nền tối sang trọng điểm nhấn viền vàng/chủ đề & cột phụ bên phải', colors: ['#0f172a', '#1e3a8a', '#064e3b', '#701a75', '#7c2d12'] },
        6: { name: 'Premium Geometric', desc: 'Dải màu dọc bên trái cùng tiêu đề mục dạng Pill mạnh mẽ, thu hút', colors: ['#dc2626', '#d97706', '#059669', '#2563eb', '#7c3aed'] },
        7: { name: 'Modern Minimalist', desc: 'Thiết kế tối giản tinh tế, nhấn mạnh khoảng trắng và thanh tiêu đề', colors: ['#059669', '#2563eb', '#475569', '#d97706', '#9333ea'] },
        8: { name: 'Corporate Global', desc: 'Khung biểu mẫu chuẩn tập đoàn đa quốc gia & doanh nghiệp FDI/Nhật Bản', colors: ['#334155', '#1e3a8a', '#0f766e', '#854d0e', '#991b1b'] }
    };

    var INDUSTRY_DATA = {
        it: {
            name: 'NGUYỄN HOÀNG NAM',
            role: 'Senior Fullstack Developer (.NET / ReactJS)',
            dob: '15/08/1999',
            phone: '0912 345 678',
            email: 'nam.nguyen.dev@jobmarket.vn',
            address: 'Quận Cầu Giấy, Hà Nội',
            website: 'github.com/hoangnam-dev',
            objective: 'Kỹ sư Phần mềm với hơn 3.5 năm kinh nghiệm phát triển các hệ thống Web Application quy mô lớn trên nền tảng ASP.NET Core, Microservices và ReactJS. Mong muốn đóng góp kiến thức tối ưu hóa hiệu năng hệ thống và phát triển lên vị trí Technical Lead trong 2 năm tới.',
            eduTime: '2017 - 2021',
            eduSchool: 'Trường Đại học Bách Khoa Hà Nội',
            eduMajor: 'Kỹ thuật Phần mềm - GPA: 3.6/4.0 (Loại Giỏi)',
            expTime: '06/2022 - Hiện tại',
            expCompany: 'Công ty Cổ phần Công nghệ FPT Software',
            expRole: 'Fullstack Software Engineer',
            expBullets: [
                'Thiết kế và phát triển hệ thống quản trị doanh nghiệp phục vụ 50.000+ người dùng với ASP.NET Core 8, EF Core, Redis và SQL Server.',
                'Tối ưu hóa truy vấn cơ sở dữ liệu và cơ chế caching giúp giảm 42% thời gian phản hồi API.',
                'Tích hợp mô-đun AI gợi ý thông minh bằng Python FastAPI và Scikit-learn.'
            ],
            skills: ['C# / ASP.NET Core', 'ReactJS / TypeScript', 'SQL Server & Redis', 'Docker & CI/CD', 'System Design', 'Git / Agile Scrum'],
            certs: 'AWS Certified Developer Associate (2024) • TOEIC 850'
        },
        marketing: {
            name: 'TRẦN NGỌC MINH ANH',
            role: 'Digital Marketing & Growth Specialist',
            dob: '22/04/2000',
            phone: '0987 654 321',
            email: 'minhanh.mkt@jobmarket.vn',
            address: 'Quận 1, TP. Hồ Chí Minh',
            website: 'linkedin.com/in/minhanh-mkt',
            objective: 'Chuyên viên Digital Marketing với 3 năm kinh nghiệm hoạch định và triển khai các chiến dịch Performance Marketing đa kênh (Facebook, Google, TikTok, SEO). Hướng tới mục tiêu tối ưu hóa tỷ lệ chuyển đổi (CR) và gia tăng 35% doanh thu thương mại điện tử cho doanh nghiệp.',
            eduTime: '2018 - 2022',
            eduSchool: 'Trường Đại học Kinh tế Quốc dân (NEU)',
            eduMajor: 'Chuyên ngành Marketing Số - GPA: 3.75/4.0',
            expTime: '04/2022 - Hiện tại',
            expCompany: 'Tập đoàn Truyền thông & Thương mại NovaMedia',
            expRole: 'Performance Marketing Leader',
            expBullets: [
                'Quản lý ngân sách quảng cáo 500 triệu VNĐ/tháng trên Meta Ads, Google Ads và TikTok Ads với ROAS trung bình đạt 4.8.',
                'Xây dựng chiến lược Inbound Marketing & SEO đưa 150+ từ khóa lên Top 3 Google, tăng 210% lưu lượng truy cập tự nhiên.',
                'Phối hợp đội ngũ Content & Design triển khai 12 chiến dịch Mega Sale đạt 130% KPI.'
            ],
            skills: ['Facebook & Google Ads', 'SEO / SEM / GA4', 'Content Strategy', 'Marketing Automation', 'A/B Testing & Data', 'Canva / Premiere'],
            certs: 'Google Analytics 4 Certified • Meta Certified Media Buying Professional'
        },
        sales: {
            name: 'LÊ QUANG DŨNG',
            role: 'Business Development Manager (B2B)',
            dob: '06/12/1998',
            phone: '0909 112 233',
            email: 'quangdung.bd@jobmarket.vn',
            address: 'Quận Hoàng Mai, Hà Nội',
            website: 'linkedin.com/in/lequangdung',
            objective: 'Hơn 4 năm kinh nghiệm phát triển kinh doanh B2B và quản lý khách hàng doanh nghiệp trọng điểm (Key Accounts). Đã đóng góp tăng trưởng 25% doanh thu khu vực miền Bắc và hoàn thành vượt mức 125% KPI liên tiếp 6 quý.',
            eduTime: '2016 - 2020',
            eduSchool: 'Trường Đại học Ngoại Thương (FTU)',
            eduMajor: 'Quản trị Kinh doanh Quốc tế - Xếp loại Xuất sắc',
            expTime: '03/2021 - Hiện tại',
            expCompany: 'Công ty TNHH Giải pháp Doanh nghiệp TechBiz',
            expRole: 'Senior Business Development Executive',
            expBullets: [
                'Tìm kiếm, đàm phán và ký kết hợp đồng cung cấp giải pháp phần mềm cho hơn 85 khách hàng doanh nghiệp vừa và lớn.',
                'Xây dựng quy trình chăm sóc khách hàng trên HubSpot CRM giúp tăng tỷ lệ gia hạn hợp đồng từ 72% lên 91%.',
                'Đào tạo và dẫn dắt đội ngũ 6 nhân viên kinh doanh đạt danh hiệu Phòng Kinh doanh Xuất sắc năm 2025.'
            ],
            skills: ['Đàm phán & Chốt Sales B2B', 'Quản trị CRM (HubSpot)', 'Thuyết trình & Pitching', 'Phân tích thị trường', 'Chăm sóc Key Accounts', 'Tiếng Anh Thương mại'],
            certs: 'Chứng chỉ Lãnh đạo Kinh doanh B2B • IELTS 7.0'
        },
        finance: {
            name: 'ĐỖ THANH HẰNG',
            role: 'Chuyên viên Kế toán Tổng hợp / Phân tích Tài chính',
            dob: '10/11/1998',
            phone: '0933 445 566',
            email: 'thanhhang.fin@jobmarket.vn',
            address: 'Quận Đống Đa, Hà Nội',
            website: 'linkedin.com/in/thanhhang-cpa',
            objective: 'Chuyên viên Kế toán Tổng hợp với hơn 4 năm kinh nghiệm lập báo cáo tài chính, quyết toán thuế và kiểm soát dòng tiền tại doanh nghiệp sản xuất - thương mại. Am hiểu sâu chuẩn mực kế toán Việt Nam (VAS) và IFRS.',
            eduTime: '2016 - 2020',
            eduSchool: 'Học viện Tài chính (AOF)',
            eduMajor: 'Kế toán - Kiểm toán Doanh nghiệp (GPA: 3.68/4.0)',
            expTime: '01/2021 - Hiện tại',
            expCompany: 'Công ty Cổ phần Đầu tư & Sản xuất Á Châu',
            expRole: 'Kế toán Tổng hợp (General Accountant)',
            expBullets: [
                'Kiểm soát toàn bộ hạch toán doanh thu, chi phí, công nợ và lập Báo cáo tài chính định kỳ hàng tháng/quý/năm.',
                'Trực tiếp thực hiện quyết toán thuế TNDN, GTGT, TNCN với cơ quan thuế; tối ưu hóa chi phí hợp lệ tiết kiệm 15% ngân sách.',
                'Vận hành thành thạo phần mềm ERP SAP, MISA AMIS và lập mô hình dự báo dòng tiền trên Excel nâng cao.'
            ],
            skills: ['Lập Báo cáo Tài chính', 'Quyết toán Thuế (VAS/IFRS)', 'SAP ERP & MISA AMIS', 'Excel VBA & PowerBI', 'Kiểm soát Nội bộ', 'Phân tích Dòng tiền'],
            certs: 'Chứng chỉ Kế toán trưởng • ACCA F1-F7'
        },
        hr: {
            name: 'PHẠM THU TRANG',
            role: 'Chuyên viên Tuyển dụng & Quản trị Nhân sự (HRBP)',
            dob: '19/05/1999',
            phone: '0978 998 877',
            email: 'thutrang.hr@jobmarket.vn',
            address: 'Quận 3, TP. Hồ Chí Minh',
            website: 'linkedin.com/in/thutrang-hr',
            objective: 'Chuyên viên Nhân sự với hơn 3 năm kinh nghiệm trong lĩnh vực Talent Acquisition (Mass & Tech Recruitment) và xây dựng văn hóa doanh nghiệp. Đã tuyển dụng thành công hơn 180 vị trí từ Chuyên viên đến Quản lý với tỷ lệ gắn bó sau thử việc đạt 92%.',
            eduTime: '2017 - 2021',
            eduSchool: 'Trường Đại học Kinh tế TP. Hồ Chí Minh (UEH)',
            eduMajor: 'Quản trị Nhân lực - GPA: 3.55/4.0',
            expTime: '05/2021 - Hiện tại',
            expCompany: 'Công ty Cổ phần Công nghệ & Bán lẻ VinaGroup',
            expRole: 'Senior Talent Acquisition Specialist',
            expBullets: [
                'Chịu trách nhiệm toàn trình tuyển dụng (Full-cycle Recruitment) cho khối Công nghệ và Kinh doanh (30-40 vị trí/quý).',
                'Ứng dụng hệ thống ATS và AI CV Matching giúp rút ngắn thời gian tuyển dụng trung bình (Time-to-Hire) từ 28 ngày xuống 16 ngày.',
                'Tổ chức chương trình Onboarding, đánh giá năng lực KPI/OKR và xây dựng thương hiệu tuyển dụng (Employer Branding).'
            ],
            skills: ['Tuyển dụng IT & Non-IT', 'Phỏng vấn Hành vi (BEI)', 'Quản trị hệ thống ATS', 'Luật Lao động & C&B', 'Đánh giá OKR / KPI', 'Employer Branding'],
            certs: 'Chứng chỉ Quản trị Nhân sự Chuyên nghiệp SHRM • TOEIC 785'
        },
        fresher: {
            name: 'VÕ TUẤN VIỆT',
            role: 'Thực tập sinh / Fresher Phát triển Phần mềm',
            dob: '14/09/2004',
            phone: '0945 678 910',
            email: 'viet.vt@student.tdmu.edu.vn',
            address: 'TP. Thủ Dầu Một, Bình Dương',
            website: 'github.com/votuanviet',
            objective: 'Sinh viên năm cuối chuyên ngành Công nghệ Thông tin với nền tảng vững chắc về Lập trình Hướng đối tượng, ASP.NET Core MVC, SQL Server và Trí tuệ nhân tạo ứng dụng. Mong muốn làm việc ở vị trí Fresher/Intern để tham gia phát triển các dự án thực tế và gắn bó lâu dài với công ty.',
            eduTime: '2022 - 2026',
            eduSchool: 'Trường Đại học Thủ Dầu Một (TDMU)',
            eduMajor: 'Công nghệ Thông tin - GPA: 3.5/4.0',
            expTime: '01/2026 - Hiện tại',
            expCompany: 'Dự án Đồ án Chuyên ngành & Thực tập Doanh nghiệp',
            expRole: 'Fullstack Developer (ASP.NET Core & Python AI)',
            expBullets: [
                'Xây dựng nền tảng Tuyển dụng & Tìm việc làm thông minh JobMarket theo kiến trúc 3 tầng (DAL - BLL - Web MVC).',
                'Phát triển dịch vụ AI chấm điểm độ tương thích CV & JD sử dụng FastAPI, TF-IDF và thuật toán học máy.',
                'Tích hợp cổng thanh toán trực tuyến VNPAY, trình tạo CV đa mẫu và hệ thống quản trị CMS.'
            ],
            skills: ['C# / ASP.NET Core MVC', 'Entity Framework & SQL', 'HTML5 / CSS3 / JS', 'Python & FastAPI', 'Git / GitHub', 'Làm việc nhóm & Tự học'],
            certs: 'Giải Nhì Nghiên cứu Khoa học Sinh viên • Chứng chỉ Lập trình Web'
        },
        blank: {
            name: 'HỌ VÀ TÊN CỦA BẠN',
            role: 'Vị trí công việc ứng tuyển',
            dob: 'DD/MM/YYYY',
            phone: '0123 456 789',
            email: 'emailcuaban@domain.com',
            address: 'Quận/Huyện, Tỉnh/Thành phố',
            website: 'linkedin.com/in/hoso',
            objective: 'Mô tả ngắn gọn mục tiêu nghề nghiệp ngắn hạn (1-2 năm) và dài hạn (3-5 năm) cùng giá trị bạn có thể đóng góp cho doanh nghiệp.',
            eduTime: '2020 - 2024',
            eduSchool: 'Tên Trường Đại học / Cao đẳng',
            eduMajor: 'Chuyên ngành đào tạo - Xếp loại / GPA',
            expTime: '01/2024 - Hiện tại',
            expCompany: 'Tên Công ty / Tổ chức',
            expRole: 'Vị trí đảm nhiệm',
            expBullets: [
                'Mô tả nhiệm vụ chính và kết quả đạt được (kèm số liệu cụ thể nếu có).',
                'Các dự án hoặc cải tiến nổi bật bạn đã tham gia thực hiện.'
            ],
            skills: ['Kỹ năng chuyên môn 1', 'Kỹ năng chuyên môn 2', 'Kỹ năng mềm 1', 'Ngoại ngữ / Tin học'],
            certs: 'Tên chứng chỉ chuyên môn / Giải thưởng tiêu biểu (Năm)'
        }
    };

    window.changeCardColor = function (tplId, color, dotEl) {
        var card = document.querySelector('.cv-card[data-id="' + tplId + '"]');
        if (card) {
            card.style.setProperty('--card-accent', color);
            card.setAttribute('data-color', color);
            var directLink = card.querySelector('.btn-direct-cv');
            if (directLink) {
                directLink.href = '/CV/Create?templateId=' + tplId + '&color=' + encodeURIComponent(color);
            }
        }
        if (dotEl && dotEl.parentElement) {
            dotEl.parentElement.querySelectorAll('.color-dot').forEach(function (d) {
                d.classList.remove('active');
            });
            dotEl.classList.add('active');
        }
    };

    window.selectModalSource = function (el) {
        document.querySelectorAll('#modalSourceOptions .source-item').forEach(function (item) {
            item.classList.remove('active');
        });
        el.classList.add('active');
        currentModalSource = el.getAttribute('data-source') || 'sample';
        if (currentModalSource === 'blank') {
            document.getElementById('modalIndustrySelect').value = 'blank';
            renderModalTemplatePreview();
        }
    };

    window.openPreview = function (id) {
        currentModalTplId = id;
        var card = document.querySelector('.cv-card[data-id="' + id + '"]');
        var meta = TEMPLATE_META[id] || TEMPLATE_META[1];
        currentModalColor = (card && card.getAttribute('data-color')) || meta.colors[0];

        document.getElementById('modalTemplateName').innerText = 'Mẫu CV: ' + meta.name;
        document.getElementById('modalTemplateDesc').innerText = meta.desc;

        var dotsContainer = document.getElementById('modalColorDots');
        dotsContainer.innerHTML = '<span style="font-size:12px; color:#64748b; margin-right:4px;">Màu chủ đề:</span>' +
            meta.colors.map(function (c) {
                var active = c.toLowerCase() === currentModalColor.toLowerCase() ? ' active' : '';
                return '<span class="color-dot' + active + '" style="background-color:' + c + ';" onclick="changeModalColor(\'' + c + '\', this)"></span>';
            }).join('');

        renderModalTemplatePreview();

        var modal = document.getElementById('cvPreviewModal');
        modal.classList.add('open');
        document.body.style.overflow = 'hidden';

        document.getElementById('btnContinueEditor').onclick = function () {
            if (currentModalSource === 'manage') {
                window.location.href = '/CV/Manage';
                return;
            }
            var industry = currentModalSource === 'blank' ? 'blank' : document.getElementById('modalIndustrySelect').value;
            window.location.href = '/CV/Create?templateId=' + currentModalTplId +
                '&color=' + encodeURIComponent(currentModalColor) +
                '&industry=' + encodeURIComponent(industry);
        };
    };

    window.changeModalColor = function (color, dotEl) {
        currentModalColor = color;
        if (dotEl && dotEl.parentElement) {
            dotEl.parentElement.querySelectorAll('.color-dot').forEach(function (d) { d.classList.remove('active'); });
            dotEl.classList.add('active');
        }
        renderModalTemplatePreview();
    };

    window.closePreview = function () {
        var modal = document.getElementById('cvPreviewModal');
        if (modal) modal.classList.remove('open');
        document.body.style.overflow = 'auto';
    };

    window.addEventListener('click', function (e) {
        var modal = document.getElementById('cvPreviewModal');
        if (e.target === modal) window.closePreview();
    });

    window.renderModalTemplatePreview = function () {
        var indKey = document.getElementById('modalIndustrySelect').value || 'it';
        var d = INDUSTRY_DATA[indKey] || INDUSTRY_DATA.it;
        var c = currentModalColor;
        var container = document.getElementById('cvPaperContent');
        var bulletsHtml = d.expBullets.map(function (b) { return '<li style="margin-bottom:5px;">' + b + '</li>'; }).join('');
        var skillsTags = d.skills.map(function (s) {
            return '<span style="display:inline-block;padding:4px 10px;border-radius:6px;background:' + c + '15;color:' + c + ';border:1px solid ' + c + '40;font-size:12.5px;font-weight:600;margin:0 6px 6px 0;">' + s + '</span>';
        }).join('');

        if (currentModalTplId === 2) {
            container.innerHTML =
                '<div style="display:flex;min-height:960px;font-family:\'Inter\',sans-serif;">' +
                    '<div style="width:34%;background:' + c + ';color:#fff;padding:34px 24px;display:flex;flex-direction:column;gap:22px;">' +
                        '<div style="text-align:center;">' +
                            '<div style="width:110px;height:110px;border-radius:50%;background:rgba(255,255,255,0.2);border:3px solid #fff;margin:0 auto 14px;display:flex;align-items:center;justify-content:center;font-size:44px;"><i class="fas fa-user"></i></div>' +
                            '<h1 style="font-size:20px;font-weight:800;margin:0 0 6px;color:#fff;">' + d.name + '</h1>' +
                            '<p style="font-size:13px;opacity:0.9;margin:0;text-transform:uppercase;letter-spacing:0.5px;">' + d.role + '</p>' +
                        '</div>' +
                        '<div>' +
                            '<h3 style="font-size:13px;font-weight:800;border-bottom:1px solid rgba(255,255,255,0.35);padding-bottom:6px;margin-bottom:10px;text-transform:uppercase;">Thông tin liên hệ</h3>' +
                            '<div style="font-size:12.5px;line-height:1.9;opacity:0.95;">' +
                                '<div><i class="fas fa-calendar-alt" style="width:18px;"></i> ' + d.dob + '</div>' +
                                '<div><i class="fas fa-phone-alt" style="width:18px;"></i> ' + d.phone + '</div>' +
                                '<div><i class="fas fa-envelope" style="width:18px;"></i> ' + d.email + '</div>' +
                                '<div><i class="fas fa-map-marker-alt" style="width:18px;"></i> ' + d.address + '</div>' +
                                '<div><i class="fas fa-globe" style="width:18px;"></i> ' + d.website + '</div>' +
                            '</div>' +
                        '</div>' +
                        '<div>' +
                            '<h3 style="font-size:13px;font-weight:800;border-bottom:1px solid rgba(255,255,255,0.35);padding-bottom:6px;margin-bottom:10px;text-transform:uppercase;">Kỹ năng cốt lõi</h3>' +
                            d.skills.map(function (s) {
                                return '<div style="margin-bottom:8px;font-size:12.5px;"><div>' + s + '</div><div style="height:5px;background:rgba(255,255,255,0.25);border-radius:3px;margin-top:3px;"><div style="width:88%;height:100%;background:#fff;border-radius:3px;"></div></div></div>';
                            }).join('') +
                        '</div>' +
                        '<div>' +
                            '<h3 style="font-size:13px;font-weight:800;border-bottom:1px solid rgba(255,255,255,0.35);padding-bottom:6px;margin-bottom:8px;text-transform:uppercase;">Chứng chỉ</h3>' +
                            '<div style="font-size:12.5px;line-height:1.6;opacity:0.95;">' + d.certs + '</div>' +
                        '</div>' +
                    '</div>' +
                    '<div style="flex:1;padding:36px 32px;background:#fff;color:#1e293b;">' +
                        '<div style="margin-bottom:26px;">' +
                            '<h3 style="font-size:15px;font-weight:800;color:' + c + ';border-bottom:2px solid ' + c + ';padding-bottom:6px;margin-bottom:10px;text-transform:uppercase;">Mục tiêu nghề nghiệp</h3>' +
                            '<p style="font-size:13.5px;line-height:1.65;color:#334155;">' + d.objective + '</p>' +
                        '</div>' +
                        '<div style="margin-bottom:26px;">' +
                            '<h3 style="font-size:15px;font-weight:800;color:' + c + ';border-bottom:2px solid ' + c + ';padding-bottom:6px;margin-bottom:12px;text-transform:uppercase;">Kinh nghiệm làm việc</h3>' +
                            '<div style="margin-bottom:14px;">' +
                                '<div style="display:flex;justify-content:space-between;font-weight:700;font-size:14px;"><span>' + d.expCompany + '</span><span style="color:' + c + ';font-size:12.5px;">' + d.expTime + '</span></div>' +
                                '<div style="font-style:italic;color:#64748b;font-size:13px;margin:2px 0 8px;">' + d.expRole + '</div>' +
                                '<ul style="padding-left:18px;font-size:13.5px;line-height:1.6;color:#334155;">' + bulletsHtml + '</ul>' +
                            '</div>' +
                        '</div>' +
                        '<div>' +
                            '<h3 style="font-size:15px;font-weight:800;color:' + c + ';border-bottom:2px solid ' + c + ';padding-bottom:6px;margin-bottom:12px;text-transform:uppercase;">Học vấn</h3>' +
                            '<div style="display:flex;justify-content:space-between;font-weight:700;font-size:14px;"><span>' + d.eduSchool + '</span><span style="color:' + c + ';font-size:12.5px;">' + d.eduTime + '</span></div>' +
                            '<div style="font-size:13.5px;color:#475569;margin-top:4px;">' + d.eduMajor + '</div>' +
                        '</div>' +
                    '</div>' +
                '</div>';
            return;
        }

        if (currentModalTplId === 3) {
            container.innerHTML =
                '<div style="padding:36px 40px;font-family:\'Inter\',sans-serif;">' +
                    '<div style="height:8px;background:' + c + ';margin:-36px -40px 28px -40px;"></div>' +
                    '<div style="text-align:center;margin-bottom:28px;">' +
                        '<h1 style="font-size:28px;font-weight:800;color:' + c + ';letter-spacing:1px;margin:0 0 6px;">' + d.name + '</h1>' +
                        '<div style="font-size:15px;font-weight:600;color:#475569;text-transform:uppercase;letter-spacing:1.5px;margin-bottom:14px;">' + d.role + '</div>' +
                        '<div style="display:inline-flex;flex-wrap:wrap;gap:14px;justify-content:center;background:#f8fafc;border:1px solid #e2e8f0;padding:8px 20px;border-radius:20px;font-size:12.5px;color:#334155;">' +
                            '<span><i class="fas fa-phone-alt" style="color:' + c + '"></i> ' + d.phone + '</span>' +
                            '<span><i class="fas fa-envelope" style="color:' + c + '"></i> ' + d.email + '</span>' +
                            '<span><i class="fas fa-map-marker-alt" style="color:' + c + '"></i> ' + d.address + '</span>' +
                        '</div>' +
                    '</div>' +
                    '<div style="margin-bottom:24px;">' +
                        '<h3 style="text-align:center;font-size:14px;font-weight:800;color:' + c + ';border-top:1px solid #cbd5e1;border-bottom:2px solid ' + c + ';padding:6px 0;margin-bottom:12px;text-transform:uppercase;letter-spacing:1px;">Tóm tắt Chuyên môn &amp; Mục tiêu</h3>' +
                        '<p style="font-size:13.5px;line-height:1.7;color:#334155;text-align:justify;">' + d.objective + '</p>' +
                    '</div>' +
                    '<div style="margin-bottom:24px;">' +
                        '<h3 style="text-align:center;font-size:14px;font-weight:800;color:' + c + ';border-top:1px solid #cbd5e1;border-bottom:2px solid ' + c + ';padding:6px 0;margin-bottom:14px;text-transform:uppercase;letter-spacing:1px;">Kinh nghiệm Công tác</h3>' +
                        '<div style="display:flex;justify-content:space-between;font-weight:700;font-size:14.5px;"><span>' + d.expCompany + ' — ' + d.expRole + '</span><span style="color:' + c + ';">' + d.expTime + '</span></div>' +
                        '<ul style="padding-left:20px;margin-top:8px;font-size:13.5px;line-height:1.65;color:#334155;">' + bulletsHtml + '</ul>' +
                    '</div>' +
                    '<div style="margin-bottom:24px;">' +
                        '<h3 style="text-align:center;font-size:14px;font-weight:800;color:' + c + ';border-top:1px solid #cbd5e1;border-bottom:2px solid ' + c + ';padding:6px 0;margin-bottom:12px;text-transform:uppercase;letter-spacing:1px;">Trình độ Học vấn</h3>' +
                        '<div style="display:flex;justify-content:space-between;font-weight:700;font-size:14px;"><span>' + d.eduSchool + '</span><span style="color:' + c + ';">' + d.eduTime + '</span></div>' +
                        '<div style="font-size:13.5px;color:#475569;margin-top:4px;">' + d.eduMajor + '</div>' +
                    '</div>' +
                    '<div>' +
                        '<h3 style="text-align:center;font-size:14px;font-weight:800;color:' + c + ';border-top:1px solid #cbd5e1;border-bottom:2px solid ' + c + ';padding:6px 0;margin-bottom:12px;text-transform:uppercase;letter-spacing:1px;">Năng lực &amp; Chứng chỉ</h3>' +
                        '<div style="text-align:center;">' + skillsTags + '</div>' +
                    '</div>' +
                '</div>';
            return;
        }

        if (currentModalTplId === 4 || currentModalTplId === 5) {
            var isLuxury = currentModalTplId === 5;
            container.innerHTML =
                '<div style="font-family:\'Inter\',sans-serif;min-height:960px;display:flex;flex-direction:column;">' +
                    '<div style="background:' + c + ';color:#fff;padding:30px 36px;display:flex;justify-content:space-between;align-items:center;' + (isLuxury ? 'border-bottom:4px solid #fbbf24;' : '') + '">' +
                        '<div>' +
                            '<h1 style="font-size:25px;font-weight:800;margin:0 0 6px;color:#fff;">' + d.name + '</h1>' +
                            '<div style="font-size:14px;font-weight:600;color:' + (isLuxury ? '#fbbf24' : 'rgba(255,255,255,0.9)') + ';text-transform:uppercase;margin-bottom:12px;">' + d.role + '</div>' +
                            '<div style="display:flex;flex-wrap:wrap;gap:16px;font-size:12.5px;opacity:0.92;">' +
                                '<span><i class="fas fa-phone-alt"></i> ' + d.phone + '</span>' +
                                '<span><i class="fas fa-envelope"></i> ' + d.email + '</span>' +
                                '<span><i class="fas fa-map-marker-alt"></i> ' + d.address + '</span>' +
                            '</div>' +
                        '</div>' +
                        '<div style="width:88px;height:88px;border-radius:' + (isLuxury ? '50%' : '14px') + ';background:rgba(255,255,255,0.2);border:2px solid ' + (isLuxury ? '#fbbf24' : '#fff') + ';display:flex;align-items:center;justify-content:center;font-size:36px;"><i class="fas fa-user"></i></div>' +
                    '</div>' +
                    '<div style="display:flex;flex:1;">' +
                        '<div style="flex:1.65;padding:30px 32px;">' +
                            '<h3 style="font-size:15px;font-weight:800;color:' + c + ';border-bottom:2px solid ' + c + ';padding-bottom:6px;margin-bottom:10px;text-transform:uppercase;">Mục tiêu nghề nghiệp</h3>' +
                            '<p style="font-size:13.5px;line-height:1.65;color:#334155;margin-bottom:24px;">' + d.objective + '</p>' +
                            '<h3 style="font-size:15px;font-weight:800;color:' + c + ';border-bottom:2px solid ' + c + ';padding-bottom:6px;margin-bottom:14px;text-transform:uppercase;">Kinh nghiệm &amp; Dự án</h3>' +
                            '<div style="border-left:2.5px solid ' + c + ';padding-left:16px;margin-bottom:24px;">' +
                                '<div style="font-weight:700;font-size:14.5px;color:#0f172a;">' + d.expCompany + '</div>' +
                                '<div style="font-size:13px;color:' + c + ';font-weight:600;margin:2px 0 8px;">' + d.expRole + ' | ' + d.expTime + '</div>' +
                                '<ul style="padding-left:18px;font-size:13.5px;line-height:1.6;color:#334155;">' + bulletsHtml + '</ul>' +
                            '</div>' +
                            '<h3 style="font-size:15px;font-weight:800;color:' + c + ';border-bottom:2px solid ' + c + ';padding-bottom:6px;margin-bottom:12px;text-transform:uppercase;">Học vấn</h3>' +
                            '<div style="font-weight:700;font-size:14px;">' + d.eduSchool + ' (' + d.eduTime + ')</div>' +
                            '<div style="font-size:13.5px;color:#475569;margin-top:4px;">' + d.eduMajor + '</div>' +
                        '</div>' +
                        '<div style="flex:1;background:#f8fafc;border-left:1px solid #e2e8f0;padding:30px 24px;">' +
                            '<h3 style="font-size:14px;font-weight:800;color:' + c + ';border-bottom:2px solid ' + c + ';padding-bottom:6px;margin-bottom:12px;text-transform:uppercase;">Kỹ năng chuyên môn</h3>' +
                            '<div style="margin-bottom:24px;">' + skillsTags + '</div>' +
                            '<h3 style="font-size:14px;font-weight:800;color:' + c + ';border-bottom:2px solid ' + c + ';padding-bottom:6px;margin-bottom:10px;text-transform:uppercase;">Chứng chỉ &amp; Giải thưởng</h3>' +
                            '<p style="font-size:13px;line-height:1.65;color:#334155;">' + d.certs + '</p>' +
                        '</div>' +
                    '</div>' +
                '</div>';
            return;
        }

        // Templates 1, 6, 7, 8 variations
        var isGeo = currentModalTplId === 6;
        var isMin = currentModalTplId === 7;
        var isCorp = currentModalTplId === 8;

        var secStyle = isGeo
            ? 'display:inline-block;background:' + c + ';color:#fff;padding:5px 16px;border-radius:20px;font-size:13.5px;font-weight:700;margin-bottom:12px;text-transform:uppercase;'
            : isMin
            ? 'font-size:15px;font-weight:700;color:#0f172a;border-left:4px solid ' + c + ';padding-left:10px;margin-bottom:12px;'
            : isCorp
            ? 'background:#f1f5f9;border-left:4px solid ' + c + ';padding:7px 12px;font-size:14px;font-weight:800;color:' + c + ';margin-bottom:12px;text-transform:uppercase;'
            : 'font-size:15px;font-weight:800;color:' + c + ';border-bottom:2px solid ' + c + ';padding-bottom:5px;margin-bottom:12px;text-transform:uppercase;';

        container.innerHTML =
            '<div style="padding:36px 40px;font-family:\'Inter\',sans-serif;position:relative;' + (isCorp ? 'border:2px solid ' + c + ';margin:16px;' : '') + '">' +
                (isGeo ? '<div style="position:absolute;left:0;top:0;bottom:0;width:12px;background:' + c + ';"></div>' : '') +
                '<div style="display:flex;gap:24px;align-items:center;margin-bottom:28px;padding-bottom:20px;border-bottom:1px solid #e2e8f0;">' +
                    '<div style="width:105px;height:125px;background:' + c + '15;border:2px solid ' + c + ';border-radius:' + (isMin ? '50%' : '8px') + ';display:flex;align-items:center;justify-content:center;font-size:42px;color:' + c + ';flex-shrink:0;"><i class="fas fa-user"></i></div>' +
                    '<div style="flex:1;">' +
                        '<h1 style="font-size:24px;font-weight:800;color:' + (isMin ? '#0f172a' : c) + ';margin:0 0 5px;">' + d.name + '</h1>' +
                        '<p style="font-size:14.5px;font-weight:600;color:#475569;margin:0 0 12px;">' + d.role + '</p>' +
                        '<div style="display:grid;grid-template-columns:1fr 1fr;gap:6px 18px;font-size:12.5px;color:#334155;">' +
                            '<span><strong>Ngày sinh:</strong> ' + d.dob + '</span>' +
                            '<span><strong>Điện thoại:</strong> ' + d.phone + '</span>' +
                            '<span><strong>Email:</strong> ' + d.email + '</span>' +
                            '<span><strong>Website:</strong> ' + d.website + '</span>' +
                            '<span style="grid-column:span 2;"><strong>Địa chỉ:</strong> ' + d.address + '</span>' +
                        '</div>' +
                    '</div>' +
                '</div>' +
                '<div style="margin-bottom:24px;">' +
                    '<h3 style="' + secStyle + '">Mục tiêu nghề nghiệp</h3>' +
                    '<p style="font-size:13.5px;line-height:1.65;color:#334155;">' + d.objective + '</p>' +
                '</div>' +
                '<div style="margin-bottom:24px;">' +
                    '<h3 style="' + secStyle + '">Kinh nghiệm làm việc</h3>' +
                    '<div style="display:flex;gap:20px;">' +
                        '<div style="width:130px;font-size:13px;font-weight:600;color:' + c + ';flex-shrink:0;">' + d.expTime + '</div>' +
                        '<div style="flex:1;font-size:13.5px;">' +
                            '<strong>' + d.expCompany + '</strong> — <em>' + d.expRole + '</em>' +
                            '<ul style="padding-left:18px;margin-top:6px;line-height:1.6;color:#334155;">' + bulletsHtml + '</ul>' +
                        '</div>' +
                    '</div>' +
                '</div>' +
                '<div style="margin-bottom:24px;">' +
                    '<h3 style="' + secStyle + '">Trình độ học vấn</h3>' +
                    '<div style="display:flex;gap:20px;">' +
                        '<div style="width:130px;font-size:13px;font-weight:600;color:' + c + ';flex-shrink:0;">' + d.eduTime + '</div>' +
                        '<div style="flex:1;font-size:13.5px;">' +
                            '<strong>' + d.eduSchool + '</strong><br/>' +
                            '<span style="color:#475569;">' + d.eduMajor + '</span>' +
                        '</div>' +
                    '</div>' +
                '</div>' +
                '<div>' +
                    '<h3 style="' + secStyle + '">Kỹ năng &amp; Chứng chỉ</h3>' +
                    '<div style="margin-bottom:8px;">' + skillsTags + '</div>' +
                    '<div style="font-size:13px;color:#475569;"><strong>Chứng chỉ:</strong> ' + d.certs + '</div>' +
                '</div>' +
            '</div>';
    };
})(window, document);
