(function (window, document) {
    'use strict';

    var historyStack = [];
    var historyIndex = -1;
    var lastFocusedEditable = null;

    var DEFAULT_TPL_COLORS = {
        1: '#00b14f',
        2: '#1e293b',
        3: '#1a4b6e',
        4: '#0284c7',
        5: '#0f172a',
        6: '#dc2626',
        7: '#059669',
        8: '#334155'
    };

    var SUGGESTIONS = {
        objective: [
            'Áp dụng kiến thức chuyên môn và hơn 3 năm kinh nghiệm thực chiến để tối ưu hóa quy trình vận hành, đóng góp tăng trưởng doanh thu bền vững cho công ty.',
            'Mong muốn làm việc trong môi trường chuyên nghiệp, năng động để phát huy tối đa kỹ năng giải quyết vấn đề và phát triển lên vị trí Quản lý (Team Leader) trong 2-3 năm tới.',
            'Kỹ sư Phần mềm với nền tảng vững chắc về kiến trúc hệ thống, hướng tới xây dựng các sản phẩm công nghệ hiệu năng cao phục vụ hàng trăm nghìn người dùng.',
            'Sinh viên tốt nghiệp loại Giỏi với tinh thần cầu tiến, khả năng tự học nhanh và tư duy dữ liệu nhạy bén, sẵn sàng cống hiến lâu dài cùng doanh nghiệp.'
        ],
        experience: [
            'Quản lý và dẫn dắt đội ngũ 6 nhân sự hoàn thành vượt mức 125% KPI doanh số trong 4 quý liên tiếp.',
            'Thiết kế, phát triển và tối ưu hóa hệ thống Web API giúp giảm 40% thời gian phản hồi và chịu tải 50.000+ người dùng.',
            'Xây dựng quy trình chăm sóc khách hàng trên hệ thống CRM giúp tăng tỷ lệ khách hàng quay lại (Retention Rate) từ 68% lên 89%.',
            'Lập kế hoạch và triển khai 15+ chiến dịch Digital Marketing đa kênh (Facebook, Google, SEO) với ROAS trung bình đạt 4.6.'
        ],
        projects: [
            'Vai trò: Fullstack Developer — Xây dựng kiến trúc 3 tầng với ASP.NET Core MVC, Entity Framework Core, SQL Server và tích hợp AI chấm điểm hồ sơ.',
            'Vai trò: Project Leader — Điều phối nhóm 4 thành viên theo mô hình Agile/Scrum, bàn giao sản phẩm đúng hạn với độ phủ kiểm thử đạt 90%.',
            'Kết quả dự án: Tự động hóa 70% quy trình nhập liệu thủ công, tiết kiệm 25 giờ làm việc mỗi tuần cho bộ phận nghiệp vụ.'
        ],
        skills: [
            'Phân tích dữ liệu, lập kế hoạch chiến lược và quản trị dự án theo mô hình Agile / Scrum.',
            'Giao tiếp, đàm phán thương lượng B2B và thuyết trình trước đám đông xuất sắc.',
            'Thành thạo C#, ASP.NET Core, SQL Server, ReactJS, Git, Docker và các công cụ AI hiện đại.',
            'Sử dụng thành thạo bộ công cụ văn phòng nâng cao (Excel Pivot/VBA, PowerBI, Canva, Google Analytics).'
        ],
        education: [
            'Tốt nghiệp loại Giỏi — Điểm trung bình tích lũy (GPA): 3.65/4.0 (Top 5% toàn khóa).',
            'Đạt Học bổng Khuyến khích Học tập xuất sắc trong 4 học kỳ liên tiếp.',
            'Đề tài Khóa luận / Đồ án tốt nghiệp đạt điểm A+ (9.5/10) được Hội đồng đánh giá cao tính ứng dụng.'
        ],
        activity: [
            'Trưởng Ban Tổ chức sự kiện Ngày hội Việc làm & Công nghệ quy tụ hơn 1.200 sinh viên và 30 doanh nghiệp tham gia.',
            'Tình nguyện viên tích cực trong chiến dịch Mùa hè xanh, hỗ trợ chuyển đổi số cộng đồng tại địa phương.'
        ],
        certificates: [
            'Chứng chỉ Tiếng Anh Quốc tế TOEIC 850 / IELTS 7.0 (2025).',
            'Chứng chỉ AWS Certified Solutions Architect / Google Data Analytics Professional (2025).'
        ]
    };

    var INDUSTRY_PRESETS = {
        it: {
            title: 'CV Fullstack Software Engineer',
            name: 'NGUYỄN HOÀNG NAM',
            role: 'Senior Fullstack Developer (.NET & ReactJS)',
            dob: '15/08/1999',
            phone: '0912 345 678',
            email: 'nam.nguyen.dev@jobmarket.vn',
            gender: 'Nam',
            address: 'Quận Cầu Giấy, Hà Nội',
            website: 'github.com/hoangnam-dev',
            objective: 'Kỹ sư Phần mềm với hơn 3.5 năm kinh nghiệm phát triển các hệ thống Web Application quy mô lớn trên nền tảng ASP.NET Core, Microservices và ReactJS. Mong muốn đóng góp kiến thức tối ưu hóa hiệu năng hệ thống và phát triển lên vị trí Technical Lead trong 2 năm tới.',
            expDate: '06/2022 - Hiện tại',
            expCompany: 'Công ty Cổ phần Công nghệ FPT Software',
            expRole: 'Fullstack Software Engineer',
            expDesc: '<ul><li>Thiết kế và phát triển hệ thống quản trị doanh nghiệp phục vụ 50.000+ người dùng với ASP.NET Core, EF Core, Redis và SQL Server.</li><li>Tối ưu hóa truy vấn cơ sở dữ liệu và cơ chế caching giúp giảm 42% thời gian phản hồi API.</li><li>Tích hợp mô-đun AI gợi ý thông minh bằng Python FastAPI và Scikit-learn.</li></ul>',
            eduDate: '2017 - 2021',
            eduSchool: 'Trường Đại học Bách Khoa Hà Nội',
            eduMajor: 'Kỹ thuật Phần mềm',
            eduDesc: 'Tốt nghiệp loại Giỏi — GPA: 3.62/4.0. Nghiên cứu chuyên sâu về Hệ phân tán & Trí tuệ nhân tạo.',
            skills: ['C# / ASP.NET Core Web API', 'ReactJS / TypeScript / Next.js', 'SQL Server & Redis Caching', 'Docker / CI-CD / Git']
        },
        marketing: {
            title: 'CV Digital Marketing Specialist',
            name: 'TRẦN NGỌC MINH ANH',
            role: 'Digital Marketing & Growth Leader',
            dob: '22/04/2000',
            phone: '0987 654 321',
            email: 'minhanh.mkt@jobmarket.vn',
            gender: 'Nữ',
            address: 'Quận 1, TP. Hồ Chí Minh',
            website: 'linkedin.com/in/minhanh-mkt',
            objective: 'Chuyên viên Digital Marketing với 3 năm kinh nghiệm hoạch định và triển khai các chiến dịch Performance Marketing đa kênh (Facebook, Google, TikTok, SEO). Hướng tới mục tiêu tối ưu hóa tỷ lệ chuyển đổi (CR) và gia tăng 35% doanh thu thương mại điện tử cho doanh nghiệp.',
            expDate: '04/2022 - Hiện tại',
            expCompany: 'Tập đoàn Truyền thông NovaMedia',
            expRole: 'Performance Marketing Team Lead',
            expDesc: '<ul><li>Quản lý ngân sách quảng cáo 500 triệu VNĐ/tháng trên Meta Ads, Google Ads và TikTok Ads với ROAS trung bình đạt 4.8.</li><li>Xây dựng chiến lược Inbound Marketing & SEO đưa 150+ từ khóa lên Top 3 Google, tăng 210% lưu lượng truy cập tự nhiên.</li></ul>',
            eduDate: '2018 - 2022',
            eduSchool: 'Trường Đại học Kinh tế Quốc dân (NEU)',
            eduMajor: 'Chuyên ngành Marketing Số',
            eduDesc: 'Tốt nghiệp loại Giỏi — GPA: 3.75/4.0. Chủ nhiệm CLB Marketing Trẻ.',
            skills: ['Facebook / Google / TikTok Ads', 'SEO / SEM & Google Analytics 4', 'Content Strategy & Copywriting', 'A/B Testing & CRM Automation']
        },
        sales: {
            title: 'CV Business Development Manager',
            name: 'LÊ QUANG DŨNG',
            role: 'Business Development Manager (B2B)',
            dob: '06/12/1998',
            phone: '0909 112 233',
            email: 'quangdung.bd@jobmarket.vn',
            gender: 'Nam',
            address: 'Quận Hoàng Mai, Hà Nội',
            website: 'linkedin.com/in/lequangdung',
            objective: 'Hơn 4 năm kinh nghiệm phát triển kinh doanh B2B và quản lý khách hàng doanh nghiệp trọng điểm (Key Accounts). Đã đóng góp tăng trưởng 25% doanh thu khu vực miền Bắc và hoàn thành vượt mức 125% KPI liên tiếp 6 quý.',
            expDate: '03/2021 - Hiện tại',
            expCompany: 'Công ty TNHH Giải pháp Doanh nghiệp TechBiz',
            expRole: 'Senior Business Development Executive',
            expDesc: '<ul><li>Tìm kiếm, đàm phán và ký kết hợp đồng cung cấp giải pháp phần mềm cho hơn 85 khách hàng doanh nghiệp vừa và lớn.</li><li>Xây dựng quy trình chăm sóc khách hàng trên HubSpot CRM giúp tăng tỷ lệ gia hạn hợp đồng từ 72% lên 91%.</li></ul>',
            eduDate: '2016 - 2020',
            eduSchool: 'Trường Đại học Ngoại Thương (FTU)',
            eduMajor: 'Quản trị Kinh doanh Quốc tế',
            eduDesc: 'Tốt nghiệp loại Xuất sắc — GPA: 3.7/4.0.',
            skills: ['Đàm phán & Chốt Sales B2B', 'Quản trị hệ thống HubSpot CRM', 'Thuyết trình & Xây dựng Proposal', 'Phân tích Thị trường & Đối thủ']
        },
        finance: {
            title: 'CV Chuyên viên Kế toán - Tài chính',
            name: 'ĐỖ THANH HẰNG',
            role: 'Kế toán Tổng hợp / Chuyên viên Phân tích Tài chính',
            dob: '10/11/1998',
            phone: '0933 445 566',
            email: 'thanhhang.fin@jobmarket.vn',
            gender: 'Nữ',
            address: 'Quận Đống Đa, Hà Nội',
            website: 'linkedin.com/in/thanhhang-cpa',
            objective: 'Chuyên viên Kế toán Tổng hợp với hơn 4 năm kinh nghiệm lập báo cáo tài chính, quyết toán thuế và kiểm soát dòng tiền tại doanh nghiệp sản xuất - thương mại. Am hiểu sâu chuẩn mực kế toán Việt Nam (VAS) và IFRS.',
            expDate: '01/2021 - Hiện tại',
            expCompany: 'Công ty Cổ phần Đầu tư & Sản xuất Á Châu',
            expRole: 'Kế toán Tổng hợp (General Accountant)',
            expDesc: '<ul><li>Kiểm soát toàn bộ hạch toán doanh thu, chi phí, công nợ và lập Báo cáo tài chính định kỳ hàng tháng/quý/năm.</li><li>Trực tiếp thực hiện quyết toán thuế TNDN, GTGT, TNCN với cơ quan thuế; tối ưu hóa chi phí hợp lệ tiết kiệm 15% ngân sách.</li></ul>',
            eduDate: '2016 - 2020',
            eduSchool: 'Học viện Tài chính (AOF)',
            eduMajor: 'Kế toán - Kiểm toán Doanh nghiệp',
            eduDesc: 'Tốt nghiệp loại Giỏi — GPA: 3.68/4.0.',
            skills: ['Lập Báo cáo Tài chính & Thuế', 'Phần mềm SAP ERP & MISA AMIS', 'Phân tích Dòng tiền & Ngân sách', 'Excel VBA & PowerBI Báo cáo']
        },
        hr: {
            title: 'CV Chuyên viên Nhân sự & Tuyển dụng',
            name: 'PHẠM THU TRANG',
            role: 'Senior Talent Acquisition & HRBP',
            dob: '19/05/1999',
            phone: '0978 998 877',
            email: 'thutrang.hr@jobmarket.vn',
            gender: 'Nữ',
            address: 'Quận 3, TP. Hồ Chí Minh',
            website: 'linkedin.com/in/thutrang-hr',
            objective: 'Chuyên viên Nhân sự với hơn 3 năm kinh nghiệm trong lĩnh vực Talent Acquisition (Mass & Tech Recruitment) và xây dựng văn hóa doanh nghiệp. Đã tuyển dụng thành công hơn 180 vị trí từ Chuyên viên đến Quản lý với tỷ lệ gắn bó sau thử việc đạt 92%.',
            expDate: '05/2021 - Hiện tại',
            expCompany: 'Công ty Cổ phần Công nghệ & Bán lẻ VinaGroup',
            expRole: 'Senior Talent Acquisition Specialist',
            expDesc: '<ul><li>Chịu trách nhiệm toàn trình tuyển dụng (Full-cycle Recruitment) cho khối Công nghệ và Kinh doanh (30-40 vị trí/quý).</li><li>Ứng dụng hệ thống ATS và AI CV Matching giúp rút ngắn thời gian tuyển dụng trung bình (Time-to-Hire) từ 28 ngày xuống 16 ngày.</li></ul>',
            eduDate: '2017 - 2021',
            eduSchool: 'Trường Đại học Kinh tế TP. Hồ Chí Minh (UEH)',
            eduMajor: 'Quản trị Nhân lực',
            eduDesc: 'Tốt nghiệp loại Giỏi — GPA: 3.55/4.0.',
            skills: ['Tuyển dụng IT & Mass Recruitment', 'Phỏng vấn Hành vi (BEI) & Đánh giá', 'Quản trị ATS & Employer Branding', 'Luật Lao động & Đánh giá OKR/KPI']
        },
        fresher: {
            title: 'CV Fresher / Thực tập sinh Công nghệ',
            name: 'VÕ TUẤN VIỆT',
            role: 'Fresher / Intern Fullstack Software Developer',
            dob: '14/09/2004',
            phone: '0945 678 910',
            email: 'viet.vt@student.tdmu.edu.vn',
            gender: 'Nam',
            address: 'TP. Thủ Dầu Một, Bình Dương',
            website: 'github.com/votuanviet',
            objective: 'Sinh viên năm cuối chuyên ngành Công nghệ Thông tin với nền tảng vững chắc về Lập trình Hướng đối tượng, ASP.NET Core MVC, SQL Server và Trí tuệ nhân tạo ứng dụng. Mong muốn làm việc ở vị trí Fresher/Intern để tham gia phát triển các dự án thực tế và gắn bó lâu dài với công ty.',
            expDate: '01/2026 - Hiện tại',
            expCompany: 'Dự án Đồ án Chuyên ngành & Thực tập Doanh nghiệp',
            expRole: 'Fullstack & AI Developer',
            expDesc: '<ul><li>Xây dựng nền tảng Tuyển dụng & Tìm việc làm thông minh JobMarket theo kiến trúc 3 tầng (DAL - BLL - Web MVC).</li><li>Phát triển dịch vụ AI chấm điểm độ tương thích CV & JD sử dụng FastAPI, TF-IDF và thuật toán học máy.</li></ul>',
            eduDate: '2022 - 2026',
            eduSchool: 'Trường Đại học Thủ Dầu Một (TDMU)',
            eduMajor: 'Cử nhân Công nghệ Thông tin',
            eduDesc: 'Xếp loại học tập: Giỏi (GPA: 3.5/4.0).',
            skills: ['C# / ASP.NET Core MVC & EF Core', 'SQL Server & Thiết kế CSDL', 'JavaScript / HTML5 / CSS3 / Bootstrap', 'Python FastAPI & Machine Learning']
        }
    };

    function recordHistory() {
        var paper = document.getElementById('cvPaper');
        if (!paper) return;
        var snap = paper.innerHTML;
        if (historyIndex >= 0 && historyStack[historyIndex] === snap) return;
        historyStack = historyStack.slice(0, historyIndex + 1);
        historyStack.push(snap);
        if (historyStack.length > 30) historyStack.shift();
        historyIndex = historyStack.length - 1;
    }

    function restoreSavedWrapperIfPresent() {
        var paper = document.getElementById('cvPaper');
        if (!paper) return;
        var savedRoot = paper.querySelector('.cv-saved-state');
        if (savedRoot) {
            var tpl = savedRoot.getAttribute('data-tpl') || '1';
            var layout = savedRoot.getAttribute('data-layout') || '';
            var theme = savedRoot.getAttribute('data-theme') || '#00b14f';
            var font = savedRoot.getAttribute('data-font') || "'Be Vietnam Pro', sans-serif";
            var fsize = savedRoot.getAttribute('data-fontsize') || '14';
            var lh = savedRoot.getAttribute('data-lineheight') || '1.6';
            var lang = savedRoot.getAttribute('data-lang') || 'vi';

            paper.innerHTML = savedRoot.innerHTML;
            paper.setAttribute('data-lang', lang);
            switchTemplate(parseInt(tpl, 10), true);
            if (layout && layout !== 'auto') {
                setLayoutMode(layout);
            }
            applyThemeColor(theme);
            applyFontFamily(font);
            applyFontSize(fsize);
            applyLineHeight(lh);
        }

        ensureInteractiveControlsRestored();
    }

    function ensureInteractiveControlsRestored() {
        var paper = document.getElementById('cvPaper');
        if (!paper) return;

        paper.querySelectorAll('.cv-paper-section').forEach(function (sec) {
            var header = sec.querySelector('.section-header');
            if (header && !header.querySelector('.section-actions')) {
                var secType = sec.getAttribute('data-section') || '';
                var hasEntries = !!sec.querySelector('.entries-container');
                var isSkills = secType === 'skills';
                var addBtnHtml = isSkills
                    ? '<button type="button" class="btn-add-entry" onclick="addSkillItem()"><i class="fas fa-plus-circle"></i> Thêm kỹ năng</button>'
                    : hasEntries
                    ? '<button type="button" class="btn-add-entry" onclick="addItem(\'' + secType + '\')"><i class="fas fa-plus-circle"></i> Thêm</button>'
                    : '';

                var actDiv = document.createElement('div');
                actDiv.className = 'section-actions';
                actDiv.innerHTML = addBtnHtml +
                    '<button type="button" class="btn-sec-act" onclick="moveSectionUp(this)" title="Đưa mục lên"><i class="fas fa-chevron-up"></i></button>' +
                    '<button type="button" class="btn-sec-act" onclick="moveSectionDown(this)" title="Đưa mục xuống"><i class="fas fa-chevron-down"></i></button>' +
                    '<button type="button" class="btn-sec-act danger" onclick="hideSection(this)" title="Ẩn mục này"><i class="fas fa-eye-slash"></i></button>';
                header.appendChild(actDiv);
            }
        });

        paper.querySelectorAll('.entry-wrapper').forEach(function (entry) {
            if (!entry.querySelector('.entry-toolbar')) {
                var isSkill = entry.classList.contains('skill-chip-item');
                var tb = document.createElement('div');
                tb.className = 'entry-toolbar';
                tb.innerHTML = isSkill
                    ? '<button type="button" class="btn-tool-move" onclick="adjustSkillLevel(this, 10)" title="Tăng %">+</button>' +
                      '<button type="button" class="btn-tool-move" onclick="adjustSkillLevel(this, -10)" title="Giảm %">-</button>' +
                      '<button type="button" class="btn-tool-delete" onclick="deleteItem(this)">Xóa</button>'
                    : '<button type="button" class="btn-tool-move move-up" onclick="moveUp(this)"><i class="fas fa-arrow-up"></i></button>' +
                      '<button type="button" class="btn-tool-move move-down" onclick="moveDown(this)"><i class="fas fa-arrow-down"></i></button>' +
                      '<button type="button" class="btn-tool-delete" onclick="deleteItem(this)">Xóa</button>';
                entry.insertBefore(tb, entry.firstChild);
            }
        });
    }

    function applyThemeColor(color) {
        if (!color) return;
        document.documentElement.style.setProperty('--cv-theme', color);
        var paper = document.getElementById('cvPaper');
        if (paper) {
            paper.style.setProperty('--cv-theme', color);
            paper.setAttribute('data-theme', color);
        }
        var picker = document.getElementById('customColorPicker');
        if (picker && /^#[0-9a-fA-F]{6}$/.test(color)) {
            picker.value = color;
        }
        document.querySelectorAll('#themeColorPresets .color-preset').forEach(function (p) {
            p.classList.toggle('active', (p.getAttribute('data-color') || '').toLowerCase() === color.toLowerCase());
        });
    }

    function applyFontFamily(fontVal) {
        document.documentElement.style.setProperty('--cv-font', fontVal);
        var paper = document.getElementById('cvPaper');
        if (paper) {
            paper.style.setProperty('--cv-font', fontVal);
            paper.setAttribute('data-font', fontVal);
        }
        var sel = document.getElementById('cvFontSelect');
        if (sel) sel.value = fontVal;
    }

    function applyFontSize(pxVal) {
        var formatted = pxVal + 'px';
        document.documentElement.style.setProperty('--cv-font-size', formatted);
        var paper = document.getElementById('cvPaper');
        if (paper) {
            paper.style.setProperty('--cv-font-size', formatted);
            paper.setAttribute('data-fontsize', pxVal);
        }
        var label = document.getElementById('fontSizeVal');
        if (label) label.innerText = formatted;
        var range = document.getElementById('cvFontSizeRange');
        if (range) range.value = pxVal;
    }

    function applyLineHeight(lhVal) {
        document.documentElement.style.setProperty('--cv-line-height', lhVal);
        var paper = document.getElementById('cvPaper');
        if (paper) {
            paper.style.setProperty('--cv-line-height', lhVal);
            paper.setAttribute('data-lineheight', lhVal);
        }
        var label = document.getElementById('lineHeightVal');
        if (label) label.innerText = lhVal;
    }

    function switchTemplate(tplId, keepCurrentColor) {
        var paper = document.getElementById('cvPaper');
        if (!paper) return;

        for (var i = 1; i <= 8; i++) {
            paper.classList.remove('cv-tpl-' + i);
        }
        paper.classList.add('cv-tpl-' + tplId);
        paper.setAttribute('data-tpl', tplId);

        var badge = document.getElementById('currentTplBadge');
        if (badge) badge.innerText = 'Mẫu #' + tplId;

        document.querySelectorAll('#tplSwitchGrid .tpl-switch-item').forEach(function (item) {
            item.classList.toggle('active', parseInt(item.getAttribute('data-tpl'), 10) === tplId);
        });

        if (!keepCurrentColor && DEFAULT_TPL_COLORS[tplId]) {
            applyThemeColor(DEFAULT_TPL_COLORS[tplId]);
        }
        recordHistory();
    }

    function setLayoutMode(layoutClass) {
        var paper = document.getElementById('cvPaper');
        if (!paper) return;
        paper.classList.remove('layout-1col', 'layout-sidebar-left', 'layout-sidebar-right');
        if (layoutClass && layoutClass !== 'auto') {
            paper.classList.add(layoutClass);
        }
        paper.setAttribute('data-layout', layoutClass || 'auto');

        document.querySelectorAll('#layoutModeGroup .btn-chip').forEach(function (btn) {
            btn.classList.toggle('active', btn.getAttribute('data-layout') === layoutClass);
        });
    }

    function refreshSectionsManagerUI() {
        var paper = document.getElementById('cvPaper');
        var togglesContainer = document.getElementById('sectionTogglesList');
        var orderContainer = document.getElementById('sectionOrderList');
        if (!paper || !togglesContainer || !orderContainer) return;

        togglesContainer.innerHTML = '';
        orderContainer.innerHTML = '';

        // Dòng bật/tắt Ảnh đại diện ngay đầu bảng "Thêm / Ẩn mục" (đồng bộ với nút Khung ảnh đại diện ở Thiết kế & Font)
        var avatarBox = document.getElementById('cvAvatarBox') || paper.querySelector('.cv-avatar-box');
        if (avatarBox) {
            var avatarVisible = !avatarBox.classList.contains('shape-hidden');
            var avRow = document.createElement('label');
            avRow.className = 'sec-toggle-row';
            avRow.style.cursor = 'pointer';
            avRow.innerHTML =
                '<span>Ảnh đại diện (Avatar)</span>' +
                '<input type="checkbox" ' + (avatarVisible ? 'checked' : '') + ' />';
            avRow.querySelector('input').addEventListener('change', function () {
                setAvatarShape(this.checked ? 'rounded' : 'hidden');
            });
            togglesContainer.appendChild(avRow);
        }

        var sections = paper.querySelectorAll('.cv-paper-section');
        sections.forEach(function (sec) {
            var secKey = sec.getAttribute('data-section') || '';
            var titleEl = sec.querySelector('.section-title');
            var label = sec.getAttribute('data-title') || (titleEl ? titleEl.innerText : secKey);
            var isVisible = !sec.classList.contains('section-hidden');

            var row = document.createElement('label');
            row.className = 'sec-toggle-row';
            row.style.cursor = 'pointer';
            row.innerHTML =
                '<span>' + label + '</span>' +
                '<input type="checkbox" ' + (isVisible ? 'checked' : '') + ' />';

            row.querySelector('input').addEventListener('change', function () {
                sec.classList.toggle('section-hidden', !this.checked);
                refreshSectionsManagerUI();
                recordHistory();
            });
            togglesContainer.appendChild(row);

            if (isVisible) {
                var ordRow = document.createElement('div');
                ordRow.className = 'sec-order-row';
                ordRow.innerHTML =
                    '<span>' + label + '</span>' +
                    '<div style="display:flex;gap:4px;">' +
                        '<button type="button" class="btn-sec-act" title="Lên"><i class="fas fa-arrow-up"></i></button>' +
                        '<button type="button" class="btn-sec-act" title="Xuống"><i class="fas fa-arrow-down"></i></button>' +
                    '</div>';

                var btns = ordRow.querySelectorAll('button');
                btns[0].addEventListener('click', function () {
                    moveSectionNode(sec, -1);
                });
                btns[1].addEventListener('click', function () {
                    moveSectionNode(sec, 1);
                });
                orderContainer.appendChild(ordRow);
            }
        });
    }

    function moveSectionNode(sec, dir) {
        if (!sec || !sec.parentNode) return;
        if (dir < 0) {
            var prev = sec.previousElementSibling;
            while (prev && !prev.classList.contains('cv-paper-section')) {
                prev = prev.previousElementSibling;
            }
            if (prev) {
                sec.parentNode.insertBefore(sec, prev);
            }
        } else {
            var next = sec.nextElementSibling;
            while (next && !next.classList.contains('cv-paper-section')) {
                next = next.nextElementSibling;
            }
            if (next) {
                sec.parentNode.insertBefore(next, sec);
            }
        }
        refreshSectionsManagerUI();
        recordHistory();
    }

    window.moveSectionUp = function (btn) {
        var sec = btn.closest('.cv-paper-section');
        moveSectionNode(sec, -1);
    };

    window.moveSectionDown = function (btn) {
        var sec = btn.closest('.cv-paper-section');
        moveSectionNode(sec, 1);
    };

    window.hideSection = function (btn) {
        var sec = btn.closest('.cv-paper-section');
        if (sec) {
            sec.classList.add('section-hidden');
            refreshSectionsManagerUI();
            recordHistory();
        }
    };

    window.addCustomSectionPrompt = function () {
        var title = window.prompt('Nhập tên mục mới bạn muốn thêm vào CV (VD: Công trình nghiên cứu, Giải pháp kỹ thuật...):', 'THÔNG TIN BỔ SUNG');
        if (!title || !title.trim()) return;

        var paper = document.getElementById('cvPaper');
        var secKey = 'custom_' + Date.now();
        var sec = document.createElement('div');
        sec.className = 'cv-paper-section';
        sec.setAttribute('data-section', secKey);
        sec.setAttribute('data-col', 'main');
        sec.setAttribute('data-title', title.trim());
        sec.innerHTML =
            '<div class="section-header">' +
                '<h2 class="section-title" contenteditable="true">' + title.trim().toUpperCase() + '</h2>' +
                '<div class="section-actions">' +
                    '<button type="button" class="btn-add-entry" onclick="addItem(\'' + secKey + '\')"><i class="fas fa-plus-circle"></i> Thêm</button>' +
                    '<button type="button" class="btn-sec-act" onclick="moveSectionUp(this)"><i class="fas fa-chevron-up"></i></button>' +
                    '<button type="button" class="btn-sec-act" onclick="moveSectionDown(this)"><i class="fas fa-chevron-down"></i></button>' +
                    '<button type="button" class="btn-sec-act danger" onclick="hideSection(this)"><i class="fas fa-eye-slash"></i></button>' +
                '</div>' +
            '</div>' +
            '<div class="entries-container">' +
                '<div class="experience-item entry-wrapper">' +
                    '<div class="entry-toolbar">' +
                        '<button type="button" class="btn-tool-move move-up" onclick="moveUp(this)"><i class="fas fa-arrow-up"></i></button>' +
                        '<button type="button" class="btn-tool-move move-down" onclick="moveDown(this)"><i class="fas fa-arrow-down"></i></button>' +
                        '<button type="button" class="btn-tool-delete" onclick="deleteItem(this)">Xóa</button>' +
                    '</div>' +
                    '<div class="exp-date" contenteditable="true">Thời gian</div>' +
                    '<div class="exp-content">' +
                        '<strong contenteditable="true">Tiêu đề hạng mục</strong> | <span contenteditable="true">Chi tiết bổ sung</span><br/>' +
                        '<div contenteditable="true" class="exp-desc">Nhập mô tả chi tiết cho mục này...</div>' +
                    '</div>' +
                '</div>' +
            '</div>';

        paper.appendChild(sec);
        refreshSectionsManagerUI();
        recordHistory();
        sec.scrollIntoView({ behavior: 'smooth', block: 'center' });
    };

    window.addItem = function (sectionType) {
        var section = document.querySelector('.cv-paper-section[data-section="' + sectionType + '"]');
        if (!section) return;

        var container = section.querySelector('.entries-container');
        var firstEntry = container ? container.querySelector('.entry-wrapper') : null;

        if (firstEntry) {
            var newEntry = firstEntry.cloneNode(true);
            container.appendChild(newEntry);
            recordHistory();
        }
    };

    window.addSkillItem = function () {
        var container = document.getElementById('cvFieldSkills') || document.querySelector('.skills-container');
        if (!container) return;

        var div = document.createElement('div');
        div.className = 'skill-chip-item entry-wrapper';
        div.setAttribute('data-level', '85');
        div.innerHTML =
            '<div class="entry-toolbar">' +
                '<button type="button" class="btn-tool-move" onclick="adjustSkillLevel(this, 10)" title="Tăng % thành thạo">+%</button>' +
                '<button type="button" class="btn-tool-move" onclick="adjustSkillLevel(this, -10)" title="Giảm % thành thạo">-%</button>' +
                '<button type="button" class="btn-tool-delete" onclick="deleteItem(this)">Xóa</button>' +
            '</div>' +
            '<span class="skill-name" contenteditable="true">Kỹ năng mới</span>' +
            '<div class="skill-level-bar"><div class="skill-level-fill" style="width:85%"></div></div>';
        container.appendChild(div);
        recordHistory();
    };

    window.adjustSkillLevel = function (btn, delta) {
        var item = btn.closest('.skill-chip-item');
        if (!item) return;
        var container = item.closest('.skills-container');
        if (container && !container.classList.contains('skill-mode-bars')) {
            container.classList.remove('skill-mode-list', 'skill-mode-tags');
            container.classList.add('skill-mode-bars');
            document.querySelectorAll('#skillStyleGroup .btn-chip').forEach(function (b) {
                b.classList.toggle('active', b.getAttribute('data-skillstyle') === 'bars');
            });
        }
        var cur = parseInt(item.getAttribute('data-level') || '80', 10);
        var next = Math.min(100, Math.max(20, cur + delta));
        item.setAttribute('data-level', next);
        var fill = item.querySelector('.skill-level-fill');
        if (fill) fill.style.width = next + '%';
        var pctBadge = item.querySelector('.skill-level-text');
        if (!pctBadge) {
            var nameEl = item.querySelector('.skill-name');
            if (nameEl) {
                pctBadge = document.createElement('span');
                pctBadge.className = 'skill-level-text';
                nameEl.insertAdjacentElement('afterend', pctBadge);
            }
        }
        if (pctBadge) pctBadge.textContent = next + '%';
        recordHistory();
    };

    window.deleteItem = function (btn) {
        var entry = btn.closest('.entry-wrapper');
        if (!entry || !entry.parentElement) return;
        if (entry.parentElement.children.length > 1) {
            entry.remove();
            recordHistory();
        } else {
            window.alert('Mục này cần giữ tối thiểu 1 dòng. Bạn có thể bấm nút Ẩn mục trên góc phải tiêu đề mục nếu muốn ẩn toàn bộ mục.');
        }
    };

    function showCvToast(msg) {
        var toast = document.getElementById('jmCvToast');
        if (!toast) {
            toast = document.createElement('div');
            toast.id = 'jmCvToast';
            toast.style.cssText = 'position:fixed;bottom:24px;left:50%;transform:translateX(-50%);background:#0f172a;color:#fff;padding:10px 18px;border-radius:10px;font-size:13px;font-weight:600;z-index:99999;box-shadow:0 10px 25px rgba(0,0,0,0.25);transition:opacity 0.25s;max-width:90vw;text-align:center;';
            document.body.appendChild(toast);
        }
        toast.textContent = msg;
        toast.style.opacity = '1';
        clearTimeout(toast._timer);
        toast._timer = setTimeout(function () { toast.style.opacity = '0'; }, 2800);
    }

    window.moveUp = function (btn) {
        var entry = btn.closest('.entry-wrapper');
        var prev = entry ? entry.previousElementSibling : null;
        if (prev) {
            entry.parentNode.insertBefore(entry, prev);
            recordHistory();
        } else {
            showCvToast('Dòng này đã ở vị trí trên cùng trong mục (cần ≥ 2 dòng để đổi thứ tự).');
        }
    };

    window.moveDown = function (btn) {
        var entry = btn.closest('.entry-wrapper');
        var next = entry ? entry.nextElementSibling : null;
        if (next) {
            entry.parentNode.insertBefore(next, entry);
            recordHistory();
        } else {
            showCvToast('Dòng này đã ở vị trí dưới cùng trong mục (cần ≥ 2 dòng để đổi thứ tự).');
        }
    };

    window.execFormat = function (cmd) {
        document.execCommand(cmd, false, null);
        recordHistory();
    };

    window.showSuggestionsFor = function (sectionKey) {
        var content = document.getElementById('suggestionsContent');
        var select = document.getElementById('suggestionTopicSelect');
        if (!content) return;

        var key = SUGGESTIONS[sectionKey] ? sectionKey : 'objective';
        if (select) select.value = key;

        content.innerHTML = '<ul>' + SUGGESTIONS[key].map(function (s) {
            return '<li onclick="useSuggestion(this)"><i class="fas fa-plus-circle text-success" style="margin-right:6px;"></i>' + s + '</li>';
        }).join('') + '</ul>';
    };

    window.useSuggestion = function (li) {
        var text = li.innerText.trim();
        var target = lastFocusedEditable || document.querySelector('#cvFieldObjective');
        if (target) {
            if (!target.innerText.trim()) {
                target.innerText = text;
            } else {
                target.innerHTML += '<br/>' + text;
            }
            recordHistory();
        }
    };

    var currentEditorLang = 'vi';

    window.setEditorSampleLang = function (lang, btnEl) {
        currentEditorLang = (lang === 'en') ? 'en' : 'vi';
        var group = document.getElementById('editorLangPills');
        if (group) {
            group.querySelectorAll('.btn-chip').forEach(function (b) {
                b.classList.toggle('active', b.getAttribute('data-lang') === currentEditorLang);
            });
        } else if (btnEl) {
            btnEl.classList.add('active');
        }
    };

    window.applySelectedEditorPosition = function () {
        var sel = document.getElementById('editorPositionSelect');
        var posKey = (sel && sel.value) ? sel.value : 'it_dotnet';
        window.applyIndustryPreset(posKey, false, currentEditorLang);
    };

    window.applyIndustryPreset = function (industryKey, silent, langOpt) {
        var lg = (langOpt || currentEditorLang) === 'en' ? 'en' : 'vi';
        var preset = (window.JM_CV_POSITIONS && window.JM_CV_POSITIONS.getPreset)
            ? window.JM_CV_POSITIONS.getPreset(industryKey, lg)
            : INDUSTRY_PRESETS[industryKey];
        if (!preset) return;

        var confirmMsg = (industryKey === 'blank')
            ? 'Làm trống khung CV về trạng thái bắt đầu từ đầu? Nội dung mẫu trên giấy hiện tại sẽ được xóa bỏ.'
            : 'Sinh nội dung CV mẫu theo vị trí & ngôn ngữ đã chọn? Nội dung trên trang giấy hiện tại sẽ được cập nhật theo mẫu mới.';

        if (!silent && !window.confirm(confirmMsg)) {
            return;
        }

        var paper = document.getElementById('cvPaper');
        if (paper) {
            paper.setAttribute('data-lang', lg);
        }

        var posSelect = document.getElementById('editorPositionSelect');
        if (posSelect && industryKey && industryKey !== 'blank') {
            var normalizedKey = (industryKey === 'it') ? 'it_dotnet' : industryKey;
            if (posSelect.querySelector('option[value="' + normalizedKey + '"]')) {
                posSelect.value = normalizedKey;
            }
        }

        var titleEl = document.getElementById('cvTitleEditable');
        if (titleEl) {
            titleEl.innerText = (industryKey === 'blank')
                ? ((lg === 'en') ? 'Untitled CV' : 'CV Mới (Tạo từ đầu)')
                : (preset.title || titleEl.innerText);
        }

        var isBlank = (industryKey === 'blank');
        var setField = function (id, fallbackSelector, val, ph) {
            var el = document.getElementById(id) || (paper ? paper.querySelector(fallbackSelector) : null);
            if (!el) return;
            if (isBlank) {
                el.innerHTML = '';
                el.setAttribute('data-placeholder', ph || val || 'Nhập nội dung...');
            } else {
                el.removeAttribute('data-placeholder');
                el.innerHTML = val;
            }
        };

        setField('cvFieldName', '.cv-name', preset.name, (lg === 'en') ? 'YOUR FULL NAME' : 'HỌ VÀ TÊN CỦA BẠN');
        setField('cvFieldRole', '.cv-job-title', preset.role, (lg === 'en') ? 'Target Job Title' : 'Vị trí công việc ứng tuyển');
        setField('cvFieldDob', '.cv-contact-grid .contact-item:nth-child(1) span', preset.dob, 'DD/MM/YYYY');
        setField('cvFieldPhone', '.cv-contact-grid .contact-item:nth-child(2) span', preset.phone, (lg === 'en') ? 'Phone number' : 'Số điện thoại');
        setField('cvFieldEmail', '.cv-contact-grid .contact-item:nth-child(3) span', preset.email, 'Email');
        setField('cvFieldGender', '.cv-contact-grid .contact-item:nth-child(4) span', preset.gender, (lg === 'en') ? 'Gender' : 'Giới tính');
        setField('cvFieldAddress', '.cv-contact-grid .contact-item:nth-child(5) span', preset.address, (lg === 'en') ? 'City / Address' : 'Địa chỉ / Thành phố');
        setField('cvFieldWebsite', '.cv-contact-grid .contact-item:nth-child(6) span', preset.website, 'Website / LinkedIn / GitHub');
        setField('cvFieldObjective', '.cv-paper-section[data-section="objective"] .section-content', preset.objective, (lg === 'en') ? 'Write a short career summary & goals...' : 'Nhập mục tiêu nghề nghiệp ngắn hạn và dài hạn...');

        if (paper && window.JM_CV_POSITIONS && window.JM_CV_POSITIONS.getLabels) {
            var L = window.JM_CV_POSITIONS.getLabels(lg);
            var sectionTitleMap = {
                objective: L.objective,
                experience: L.experience,
                projects: L.projects,
                education: L.education,
                skills: L.skills,
                certificates: L.certs,
                languages: L.languages,
                activity: L.activities,
                awards: L.awards,
                interests: L.interests,
                references: L.references
            };
            Object.keys(sectionTitleMap).forEach(function (secKey) {
                var secEl = paper.querySelector('.cv-paper-section[data-section="' + secKey + '"]');
                if (secEl) {
                    var h2 = secEl.querySelector('.section-title');
                    if (h2) h2.innerText = sectionTitleMap[secKey];
                    secEl.setAttribute('data-title', sectionTitleMap[secKey]);
                }
            });
        }

        var delLabel = (lg === 'en') ? 'Delete' : 'Xóa';

        var edAttr = function (ph, val) {
            return isBlank ? (' data-placeholder="' + ph + '">') : ('>' + val);
        };

        var expContainer = document.getElementById('cvFieldExperience') || (paper ? paper.querySelector('.cv-paper-section[data-section="experience"] .entries-container') : null);
        if (expContainer) {
            expContainer.innerHTML =
                '<div class="experience-item entry-wrapper">' +
                    '<div class="entry-toolbar">' +
                        '<button type="button" class="btn-tool-move move-up" onclick="moveUp(this)"><i class="fas fa-arrow-up"></i></button>' +
                        '<button type="button" class="btn-tool-move move-down" onclick="moveDown(this)"><i class="fas fa-arrow-down"></i></button>' +
                        '<button type="button" class="btn-tool-delete" onclick="deleteItem(this)">' + delLabel + '</button>' +
                    '</div>' +
                    '<div class="exp-date" contenteditable="true"' + edAttr(lg === 'en' ? 'MM/YYYY - MM/YYYY' : 'Từ - Đến', preset.expDate) + '</div>' +
                    '<div class="exp-content">' +
                        '<strong contenteditable="true"' + edAttr(lg === 'en' ? 'Company Name' : 'Tên công ty', preset.expCompany) + '</strong> | <span contenteditable="true" class="exp-role-highlight"' + edAttr(lg === 'en' ? 'Job Title' : 'Vị trí công việc', preset.expRole) + '</span>' +
                        '<div contenteditable="true" class="exp-desc"' + edAttr(lg === 'en' ? 'Describe your responsibilities & achievements...' : 'Nhập mô tả công việc và thành tích đạt được...', preset.expDesc) + '</div>' +
                    '</div>' +
                '</div>';
        }

        var eduContainer = document.getElementById('cvFieldEducation') || (paper ? paper.querySelector('.cv-paper-section[data-section="education"] .entries-container') : null);
        if (eduContainer) {
            eduContainer.innerHTML =
                '<div class="experience-item entry-wrapper">' +
                    '<div class="entry-toolbar">' +
                        '<button type="button" class="btn-tool-move move-up" onclick="moveUp(this)"><i class="fas fa-arrow-up"></i></button>' +
                        '<button type="button" class="btn-tool-move move-down" onclick="moveDown(this)"><i class="fas fa-arrow-down"></i></button>' +
                        '<button type="button" class="btn-tool-delete" onclick="deleteItem(this)">' + delLabel + '</button>' +
                    '</div>' +
                    '<div class="exp-date" contenteditable="true"' + edAttr(lg === 'en' ? 'YYYY - YYYY' : 'Từ - Đến', preset.eduDate) + '</div>' +
                    '<div class="exp-content">' +
                        '<strong contenteditable="true"' + edAttr(lg === 'en' ? 'School / University' : 'Tên trường học', preset.eduSchool) + '</strong> | <span contenteditable="true" class="exp-role-highlight"' + edAttr(lg === 'en' ? 'Major' : 'Chuyên ngành', preset.eduMajor) + '</span>' +
                        '<div contenteditable="true" class="exp-desc"' + edAttr(lg === 'en' ? 'GPA, honors or coursework...' : 'GPA, xếp loại hoặc môn học tiêu biểu...', preset.eduDesc) + '</div>' +
                    '</div>' +
                '</div>';
        }

        var skillsContainer = document.getElementById('cvFieldSkills') || (paper ? paper.querySelector('.cv-paper-section[data-section="skills"] .skills-container') : null);
        if (skillsContainer && preset.skills) {
            var skillList = isBlank ? ['', ''] : preset.skills;
            skillsContainer.innerHTML = skillList.map(function (sk, idx) {
                return '<div class="skill-chip-item entry-wrapper" data-level="85">' +
                    '<div class="entry-toolbar">' +
                        '<button type="button" class="btn-tool-move" onclick="adjustSkillLevel(this, 10)" title="Tăng %">+</button>' +
                        '<button type="button" class="btn-tool-move" onclick="adjustSkillLevel(this, -10)" title="Giảm %">-</button>' +
                        '<button type="button" class="btn-tool-delete" onclick="deleteItem(this)">' + delLabel + '</button>' +
                    '</div>' +
                    '<span class="skill-name" contenteditable="true"' + edAttr((lg === 'en' ? 'Skill ' : 'Kỹ năng ') + (idx + 1), sk) + '</span>' +
                    '<div class="skill-level-bar"><div class="skill-level-fill" style="width:85%"></div></div>' +
                '</div>';
            }).join('');
        }

        var certContainer = document.getElementById('cvFieldCertificates') || (paper ? paper.querySelector('.cv-paper-section[data-section="certificates"] .entries-container') : null);
        if (certContainer && preset.certs) {
            var certItems = isBlank ? [''] : String(preset.certs).split('•').map(function (x) { return x.trim(); }).filter(Boolean);
            if (certItems.length === 0) certItems = [preset.certs];
            var certYear = isBlank ? '' : '2025';
            certContainer.innerHTML = certItems.map(function (ct) {
                return '<div class="experience-item entry-wrapper">' +
                    '<div class="entry-toolbar">' +
                        '<button type="button" class="btn-tool-move move-up" onclick="moveUp(this)"><i class="fas fa-arrow-up"></i></button>' +
                        '<button type="button" class="btn-tool-move move-down" onclick="moveDown(this)"><i class="fas fa-arrow-down"></i></button>' +
                        '<button type="button" class="btn-tool-delete" onclick="deleteItem(this)">' + delLabel + '</button>' +
                    '</div>' +
                    '<div class="exp-date" contenteditable="true"' + edAttr('YYYY', certYear) + '</div>' +
                    '<div class="exp-content"><strong contenteditable="true"' + edAttr(lg === 'en' ? 'Certificate name...' : 'Tên chứng chỉ / khóa học...', ct) + '</strong></div>' +
                '</div>';
            }).join('');
        }

        if (paper) {
            var langSec = paper.querySelector('.cv-paper-section[data-section="languages"]');
            var langContent = langSec ? langSec.querySelector('.section-content') : null;
            if (langContent) {
                if (isBlank) {
                    langContent.innerHTML = '';
                    langContent.setAttribute('data-placeholder', (lg === 'en') ? 'e.g. English (IELTS 7.0)...' : 'Ví dụ: Tiếng Anh (TOEIC 750 / Giao tiếp tốt)...');
                } else if (lg === 'en') {
                    langContent.removeAttribute('data-placeholder');
                    langContent.innerHTML = '• <strong>English:</strong> Professional working proficiency in communication and documentation.<br/>• <strong>Vietnamese:</strong> Native proficiency.';
                } else {
                    langContent.removeAttribute('data-placeholder');
                    langContent.innerHTML = '• <strong>Tiếng Anh:</strong> Giao tiếp công việc và đọc hiểu tài liệu chuyên ngành tốt.';
                }
            }

            // Đồng bộ mục Dự án & Hoạt động để không rò rỉ nội dung IT mặc định sang các ngành khác hoặc khung CV trắng
            var projSec = paper.querySelector('.cv-paper-section[data-section="projects"]');
            var actSec = paper.querySelector('.cv-paper-section[data-section="activity"]');
            if (projSec) {
                var projContainer = projSec.querySelector('.entries-container');
                var projPlaceholderTitle = isBlank ? '' : ((lg === 'en') ? ('Key Initiative — ' + preset.role) : ('Dự án tiêu biểu — ' + preset.role));
                var projPlaceholderRole = isBlank ? '' : preset.expRole;
                var projPlaceholderDesc = isBlank ? '' : (preset.expBullets && preset.expBullets[0] ? preset.expBullets[0] : preset.objective);
                if (projContainer) {
                    projContainer.innerHTML =
                        '<div class="experience-item entry-wrapper">' +
                            '<div class="entry-toolbar">' +
                                '<button type="button" class="btn-tool-move move-up" onclick="moveUp(this)"><i class="fas fa-arrow-up"></i></button>' +
                                '<button type="button" class="btn-tool-move move-down" onclick="moveDown(this)"><i class="fas fa-arrow-down"></i></button>' +
                                '<button type="button" class="btn-tool-delete" onclick="deleteItem(this)">' + delLabel + '</button>' +
                            '</div>' +
                            '<div class="exp-date" contenteditable="true"' + edAttr(lg === 'en' ? 'MM/YYYY - MM/YYYY' : 'Từ - Đến', preset.expDate) + '</div>' +
                            '<div class="exp-content">' +
                                '<strong contenteditable="true"' + edAttr(lg === 'en' ? 'Project Name' : 'Tên dự án', projPlaceholderTitle) + '</strong> | <span contenteditable="true" class="exp-role-highlight"' + edAttr(lg === 'en' ? 'Your Role' : 'Vai trò của bạn', projPlaceholderRole) + '</span>' +
                                '<div contenteditable="true" class="exp-desc"' + edAttr(lg === 'en' ? 'Project summary & results...' : 'Mô tả ngắn gọn dự án & kết quả...', projPlaceholderDesc) + '</div>' +
                            '</div>' +
                        '</div>';
                }
                if (isBlank) {
                    projSec.classList.add('section-hidden');
                }
            }

            if (actSec) {
                var actContainer = actSec.querySelector('.entries-container');
                if (actContainer) {
                    var actTitle = isBlank ? '' : ((lg === 'en') ? 'Professional Community & Volunteering' : 'Hoạt động Chuyên môn & Cộng đồng');
                    var actRole = isBlank ? '' : ((lg === 'en') ? 'Active Member' : 'Thành viên tích cực');
                    var actDesc = isBlank ? '' : ((lg === 'en') ? 'Participated in industry workshops, mentoring programs, and team-building initiatives.' : 'Tham gia các hội thảo chuyên ngành, chia sẻ kinh nghiệm thực tiễn và hoạt động gắn kết đội ngũ.');
                    actContainer.innerHTML =
                        '<div class="experience-item entry-wrapper">' +
                            '<div class="entry-toolbar">' +
                                '<button type="button" class="btn-tool-move move-up" onclick="moveUp(this)"><i class="fas fa-arrow-up"></i></button>' +
                                '<button type="button" class="btn-tool-move move-down" onclick="moveDown(this)"><i class="fas fa-arrow-down"></i></button>' +
                                '<button type="button" class="btn-tool-delete" onclick="deleteItem(this)">' + delLabel + '</button>' +
                            '</div>' +
                            '<div class="exp-date" contenteditable="true"' + edAttr(lg === 'en' ? 'YYYY - YYYY' : 'Từ - Đến', preset.eduDate) + '</div>' +
                            '<div class="exp-content">' +
                                '<strong contenteditable="true"' + edAttr(lg === 'en' ? 'Organization / Club' : 'Tên tổ chức / CLB', actTitle) + '</strong> | <span contenteditable="true"' + edAttr(lg === 'en' ? 'Role' : 'Vai trò', actRole) + '</span><br/>' +
                                '<span contenteditable="true"' + edAttr(lg === 'en' ? 'Describe your activities...' : 'Mô tả hoạt động...', actDesc) + '</span>' +
                            '</div>' +
                        '</div>';
                }
                if (isBlank) {
                    actSec.classList.add('section-hidden');
                }
            }
        }

        if (typeof refreshSectionsManagerUI === 'function') {
            refreshSectionsManagerUI();
        }
        recordHistory();
    };

    function setAvatarShape(shape) {
        var paper = document.getElementById('cvPaper');
        var box = document.getElementById('cvAvatarBox') || (paper ? paper.querySelector('.cv-avatar-box') : document.querySelector('.cv-avatar-box'));
        if (box) {
            box.classList.remove('shape-rounded', 'shape-circle', 'shape-square', 'shape-hidden');
            box.classList.add('shape-' + shape);
        }
        document.querySelectorAll('#avatarShapeGroup .btn-chip').forEach(function (b) {
            b.classList.toggle('active', b.getAttribute('data-shape') === shape);
        });
        refreshSectionsManagerUI();
        recordHistory();
    }

    window.pickAvatarWithCKFinder = function () {
        if (window.JM_CK && window.JM_CK.openFinder) {
            var holder = document.getElementById('ckFinderAvatarHolder');
            if (holder) {
                holder.onchange = function () {
                    if (holder.value) {
                        var preview = document.getElementById('avatarPreview') || document.querySelector('.avatar-placeholder');
                        if (preview) {
                            preview.innerHTML = '<img src="' + holder.value + '" style="width:100%;height:100%;object-fit:cover;" />';
                            var box = document.getElementById('cvAvatarBox') || document.querySelector('.cv-avatar-box');
                            if (box && box.classList.contains('shape-hidden')) {
                                setAvatarShape('rounded');
                            } else {
                                recordHistory();
                            }
                        }
                    }
                };
                window.JM_CK.openFinder('ckFinderAvatarHolder', null, 'Images', 'Images:/avatars/');
            }
        }
    };

    async function saveCV() {
        var paper = document.getElementById('cvPaper');
        var titleObj = document.getElementById('cvTitleEditable') || document.querySelector('.cv-status');
        var title = titleObj ? titleObj.innerText.trim() : 'CV Chuyên nghiệp';

        var clone = paper.cloneNode(true);
        clone.querySelectorAll('.entry-toolbar, .section-actions').forEach(function (el) { el.remove(); });

        var tpl = paper.getAttribute('data-tpl') || '1';
        var layout = paper.getAttribute('data-layout') || 'auto';
        var theme = paper.getAttribute('data-theme') || getComputedStyle(paper).getPropertyValue('--cv-theme').trim() || '#00b14f';
        var font = paper.getAttribute('data-font') || "'Be Vietnam Pro', sans-serif";
        var fsize = paper.getAttribute('data-fontsize') || '14';
        var lh = paper.getAttribute('data-lineheight') || '1.6';
        var lang = paper.getAttribute('data-lang') || currentEditorLang || 'vi';

        var wrappedHtml =
            '<div class="cv-saved-state" data-tpl="' + tpl + '" data-layout="' + layout + '" data-theme="' + theme + '" data-font="' + font + '" data-fontsize="' + fsize + '" data-lineheight="' + lh + '" data-lang="' + lang + '">' +
                clone.innerHTML +
            '</div>';

        var data = {
            Id: window.currentResumeId || 0,
            Title: title,
            HtmlContent: wrappedHtml
        };

        function getXsrfToken() {
            var m = document.cookie.match(/(?:^|; )XSRF-TOKEN=([^;]*)/);
            if (m) return decodeURIComponent(m[1]);
            var inp = document.querySelector('input[name="__RequestVerificationToken"]');
            return inp ? inp.value : '';
        }

        try {
            var headers = { 'Content-Type': 'application/json' };
            var xsrf = getXsrfToken();
            if (xsrf) {
                headers['X-XSRF-TOKEN'] = xsrf;
                headers['RequestVerificationToken'] = xsrf;
            }
            var response = await fetch('/CV/Save', {
                method: 'POST',
                headers: headers,
                body: JSON.stringify(data)
            });

            if (!response.ok) {
                window.alert('Không thể lưu CV (mã lỗi ' + response.status + '). Vui lòng tải lại trang và thử lại.');
                return;
            }
            var result = await response.json();
            if (result.success) {
                if (result.id) {
                    window.currentResumeId = result.id;
                }
                window.alert(result.message);
                window.location.href = '/CV/Manage';
            } else {
                window.alert('Thông báo: ' + result.message);
            }
        } catch (error) {
            window.alert('Đã xảy ra lỗi khi kết nối với máy chủ.');
        }
    }

    async function uploadCV(file) {
        var formData = new FormData();
        formData.append('cvFile', file);

        try {
            var upHeaders = {};
            var m = document.cookie.match(/(?:^|; )XSRF-TOKEN=([^;]*)/);
            if (m) upHeaders['X-XSRF-TOKEN'] = decodeURIComponent(m[1]);
            var response = await fetch('/CV/Upload', {
                method: 'POST',
                headers: upHeaders,
                body: formData
            });

            var result = await response.json();
            window.alert(result.message || 'Đã xử lý tệp tải lên.');
            if (result.success) {
                window.location.href = '/CV/Manage';
            }
        } catch (error) {
            window.alert('Đã xảy ra lỗi khi tải lên file.');
        }
    }

    async function uploadAvatar(file) {
        var formData = new FormData();
        formData.append('avatar', file);

        try {
            var response = await fetch('/CV/UploadAvatar', {
                method: 'POST',
                body: formData
            });

            var result = await response.json();
            if (result.success) {
                var preview = document.getElementById('avatarPreview') || document.querySelector('.avatar-placeholder');
                if (preview) {
                    preview.innerHTML = '<img src="' + result.imageUrl + '" style="width: 100%; height: 100%; object-fit: cover;" />';
                    var box = document.getElementById('cvAvatarBox') || document.querySelector('.cv-avatar-box');
                    if (box && box.classList.contains('shape-hidden')) {
                        setAvatarShape('rounded');
                    } else {
                        recordHistory();
                    }
                }
            } else {
                window.alert(result.message);
            }
        } catch (error) {
            window.alert('Đã xảy ra lỗi khi tải lên ảnh đại diện.');
        }
    }

    document.addEventListener('DOMContentLoaded', function () {
        restoreSavedWrapperIfPresent();

        var paperEl = document.getElementById('cvPaper');
        var initLang = (window.initialLang === 'en') ? 'en' : ((paperEl && paperEl.getAttribute('data-lang') === 'en') ? 'en' : 'vi');
        window.setEditorSampleLang(initLang);

        var editorPosSel = document.getElementById('editorPositionSelect');
        if (editorPosSel && window.JM_CV_POSITIONS && window.JM_CV_POSITIONS.buildOptionsHtml) {
            editorPosSel.innerHTML = window.JM_CV_POSITIONS.buildOptionsHtml(window.initialIndustry || 'it_dotnet');
        }

        if (!window.currentResumeId || window.currentResumeId === 0) {
            var initTpl = window.initialTemplateId || 1;
            switchTemplate(initTpl, false);

            if (window.initialThemeColor) {
                applyThemeColor(window.initialThemeColor);
            }
            if (!window.isClonedFromExisting && (window.initialIndustry || window.initialLang === 'en')) {
                window.applyIndustryPreset(window.initialIndustry || 'it_dotnet', true, initLang);
            }
        }

        refreshSectionsManagerUI();
        window.showSuggestionsFor('objective');
        recordHistory();

        // Sidebar Panel Switching
        var sidebarItems = document.querySelectorAll('.sidebar-item');
        var panels = document.querySelectorAll('.cv-panel-container .cv-panel');

        sidebarItems.forEach(function (item) {
            item.addEventListener('click', function () {
                var targetId = this.getAttribute('data-panel');
                var targetPanel = document.getElementById(targetId);
                var wasActive = this.classList.contains('active') && targetPanel && targetPanel.style.display !== 'none';

                sidebarItems.forEach(function (i) { i.classList.remove('active'); });
                panels.forEach(function (p) { p.style.display = 'none'; });

                if (!wasActive && targetPanel) {
                    this.classList.add('active');
                    targetPanel.style.display = 'flex';
                    if (targetId === 'sectionsPanel' || targetId === 'layoutPanel') {
                        refreshSectionsManagerUI();
                    }
                }
            });
        });

        document.querySelectorAll('.close-panel').forEach(function (btn) {
            btn.addEventListener('click', function () {
                panels.forEach(function (p) { p.style.display = 'none'; });
                sidebarItems.forEach(function (i) { i.classList.remove('active'); });
            });
        });

        // Font Family, Font Size, Line Height
        var fontSelect = document.getElementById('cvFontSelect');
        if (fontSelect) {
            fontSelect.addEventListener('change', function () {
                applyFontFamily(this.value);
            });
        }

        var fontSizeRange = document.getElementById('cvFontSizeRange');
        if (fontSizeRange) {
            fontSizeRange.addEventListener('input', function () {
                applyFontSize(this.value);
            });
        }

        var lineHeightRange = document.getElementById('cvLineHeightRange');
        if (lineHeightRange) {
            lineHeightRange.addEventListener('input', function () {
                var lh = (parseInt(this.value, 10) / 10).toFixed(1);
                applyLineHeight(lh);
            });
        }

        // Theme Colors
        document.querySelectorAll('#themeColorPresets .color-preset').forEach(function (preset) {
            preset.addEventListener('click', function () {
                var color = this.getAttribute('data-color');
                applyThemeColor(color);
            });
        });

        var customPicker = document.getElementById('customColorPicker');
        if (customPicker) {
            customPicker.addEventListener('input', function () {
                applyThemeColor(this.value);
            });
        }

        // Avatar Shape
        document.querySelectorAll('#avatarShapeGroup .btn-chip').forEach(function (btn) {
            btn.addEventListener('click', function () {
                setAvatarShape(this.getAttribute('data-shape') || 'rounded');
            });
        });

        // Skill Display Mode
        document.querySelectorAll('#skillStyleGroup .btn-chip').forEach(function (btn) {
            btn.addEventListener('click', function () {
                document.querySelectorAll('#skillStyleGroup .btn-chip').forEach(function (b) { b.classList.remove('active'); });
                this.classList.add('active');
                var mode = this.getAttribute('data-skillstyle');
                var skContainer = document.getElementById('cvFieldSkills') || document.querySelector('.skills-container');
                if (skContainer) {
                    skContainer.classList.remove('skill-mode-list', 'skill-mode-tags', 'skill-mode-bars');
                    skContainer.classList.add('skill-mode-' + mode);
                    recordHistory();
                }
            });
        });

        // Template Switching inside Editor
        document.querySelectorAll('#tplSwitchGrid .tpl-switch-item').forEach(function (item) {
            item.addEventListener('click', function () {
                var tplId = parseInt(this.getAttribute('data-tpl'), 10);
                switchTemplate(tplId, false);
            });
        });

        // Layout Mode Switching
        document.querySelectorAll('#layoutModeGroup .btn-chip').forEach(function (btn) {
            btn.addEventListener('click', function () {
                setLayoutMode(this.getAttribute('data-layout'));
            });
        });

        // Track focused editable for suggestions
        var paper = document.getElementById('cvPaper');
        if (paper) {
            paper.addEventListener('focusin', function (e) {
                if (e.target && e.target.getAttribute('contenteditable') === 'true') {
                    lastFocusedEditable = e.target;
                    var sec = e.target.closest('.cv-paper-section');
                    if (sec && sec.getAttribute('data-section')) {
                        window.showSuggestionsFor(sec.getAttribute('data-section'));
                    }
                }
            });
            paper.addEventListener('focusout', function () {
                recordHistory();
            });
        }

        // Undo / Redo
        var btnUndo = document.getElementById('btnUndo');
        var btnRedo = document.getElementById('btnRedo');
        if (btnUndo) {
            btnUndo.addEventListener('click', function () {
                if (historyIndex > 0) {
                    historyIndex--;
                    paper.innerHTML = historyStack[historyIndex];
                    refreshSectionsManagerUI();
                }
            });
        }
        if (btnRedo) {
            btnRedo.addEventListener('click', function () {
                if (historyIndex < historyStack.length - 1) {
                    historyIndex++;
                    paper.innerHTML = historyStack[historyIndex];
                    refreshSectionsManagerUI();
                }
            });
        }

        // Zoom Controls
        var zoom = 100;
        var zoomLevel = document.getElementById('zoomLevel');
        var updateZoom = function () {
            paper.style.transform = 'scale(' + (zoom / 100) + ')';
            if (zoomLevel) zoomLevel.innerText = zoom + '%';
        };
        document.getElementById('zoomIn')?.addEventListener('click', function () {
            if (zoom < 140) { zoom += 10; updateZoom(); }
        });
        document.getElementById('zoomOut')?.addEventListener('click', function () {
            if (zoom > 60) { zoom -= 10; updateZoom(); }
        });

        // Close Tip
        document.querySelector('.close-tip')?.addEventListener('click', function () {
            this.parentElement.style.display = 'none';
        });

        // Save, Print, Upload
        document.getElementById('btnSaveCv')?.addEventListener('click', saveCV);
        document.getElementById('btnTogglePreview')?.addEventListener('click', function () {
            window.print();
        });
        document.getElementById('cvUploadInput')?.addEventListener('change', function () {
            if (this.files && this.files[0]) uploadCV(this.files[0]);
        });
        document.getElementById('avatarInput')?.addEventListener('change', function () {
            if (this.files && this.files[0]) uploadAvatar(this.files[0]);
        });
    });
})(window, document);
