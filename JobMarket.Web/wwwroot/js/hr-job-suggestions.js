(function () {
    const COMMON_BENEFITS =
        '<ul>' +
        '<li>Lương thưởng cạnh tranh theo năng lực, thưởng KPI &amp; lương tháng 13.</li>' +
        '<li>Đóng đầy đủ BHXH, BHYT, BHTN theo quy định; khám sức khỏe định kỳ hàng năm.</li>' +
        '<li>Môi trường làm việc chuyên nghiệp, lộ trình thăng tiến rõ ràng, đào tạo nội bộ.</li>' +
        '<li>Nghỉ phép năm 12 ngày, du lịch công ty &amp; team building hàng năm.</li>' +
        '</ul>';

    function makeTemplate(title, salary, exp, descItems, reqItems) {
        return {
            title: title,
            salary: salary,
            exp: exp,
            description: '<ul>' + descItems.map(function (i) { return '<li>' + i + '</li>'; }).join('') + '</ul>',
            requirements: '<ul>' + reqItems.map(function (i) { return '<li>' + i + '</li>'; }).join('') + '</ul>',
            benefits: COMMON_BENEFITS
        };
    }

    const CATALOG = {
        'IT - Phần mềm': [
            makeTemplate('Frontend Developer (ReactJS / TypeScript)', '15 - 25 Triệu', '1-2',
                ['Phát triển giao diện web responsive với ReactJS, TypeScript, Next.js.', 'Phối hợp UI/UX và Backend tích hợp RESTful API, tối ưu tốc độ tải trang.', 'Viết code sạch, dễ bảo trì và tham gia code review định kỳ.'],
                ['Từ 1 năm kinh nghiệm ReactJS / HTML5 / CSS3 / JavaScript ES6+.', 'Hiểu biết về state management (Redux/Zustand) và Git workflow.', 'Tư duy logic tốt, chủ động cập nhật công nghệ mới.']),
            makeTemplate('Backend Developer (.NET / C#)', '18 - 30 Triệu', '1-2',
                ['Thiết kế và xây dựng REST API trên nền tảng ASP.NET Core &amp; Entity Framework Core.', 'Thiết kế cơ sở dữ liệu SQL Server, tối ưu câu truy vấn và hiệu năng hệ thống.', 'Đảm bảo bảo mật, viết Unit Test và phối hợp triển khai CI/CD.'],
                ['Thành thạo C#, ASP.NET Core, SQL Server.', 'Hiểu rõ OOP, Design Patterns và cấu trúc dữ liệu.', 'Có kinh nghiệm Redis/Docker là một lợi thế.']),
            makeTemplate('QA / Software Tester', '12 - 20 Triệu', '1-2',
                ['Lập test plan, viết test case và thực hiện kiểm thử chức năng, hồi quy.', 'Kiểm thử API với Postman và báo cáo lỗi chi tiết cho đội phát triển.', 'Phối hợp đảm bảo chất lượng sản phẩm trước mỗi đợt phát hành.'],
                ['Hiểu quy trình kiểm thử phần mềm (STLC) và viết test case chuẩn.', 'Biết sử dụng Postman, SQL cơ bản để kiểm tra dữ liệu.', 'Cẩn thận, tỉ mỉ, có kỹ năng phân tích vấn đề tốt.']),
            makeTemplate('Business Analyst (BA)', '15 - 25 Triệu', '1-2',
                ['Khảo sát nghiệp vụ, phân tích yêu cầu khách hàng và viết tài liệu SRS / User Story.', 'Vẽ wireframe, flowchart, use case diagram và truyền đạt rõ ràng cho đội Dev/QA.', 'Hỗ trợ nghiệm thu sản phẩm và đào tạo người dùng cuối.'],
                ['Kỹ năng phân tích nghiệp vụ, giao tiếp và viết tài liệu tốt.', 'Thành thạo công cụ vẽ sơ đồ (Figma, Draw.io, Jira).', 'Ưu tiên ứng viên có kiến thức về quy trình phát triển phần mềm.'])
        ],
        'Marketing': [
            makeTemplate('Chuyên viên Digital Marketing', '12 - 20 Triệu', '1-2',
                ['Lập kế hoạch và triển khai chiến dịch quảng cáo Facebook Ads, Google Ads, TikTok Ads.', 'Theo dõi, đo lường KPI (CPA, ROAS, CTR) và tối ưu ngân sách hàng tuần.', 'Phối hợp bộ phận Content/Design xây dựng landing page và nội dung chuyển đổi.'],
                ['Từ 1 năm kinh nghiệm chạy quảng cáo đa kênh.', 'Biết sử dụng Google Analytics, Meta Business Suite.', 'Tư duy số liệu nhạy bén, chịu được áp lực KPI.']),
            makeTemplate('Content Marketing / Copywriter', '10 - 16 Triệu', 'Junior',
                ['Sáng tạo nội dung cho Fanpage, Website chuẩn SEO, Email Marketing và kịch bản video ngắn.', 'Xây dựng lịch biên tập nội dung hàng tháng bám sát chiến dịch thương hiệu.', 'Phối hợp thiết kế hình ảnh truyền thông thu hút tương tác.'],
                ['Khả năng viết lách linh hoạt, đúng chính tả, bắt trend tốt.', 'Hiểu cơ bản về SEO On-page và insight khách hàng.', 'Sáng tạo, chủ động và đúng deadline.']),
            makeTemplate('SEO Specialist', '12 - 18 Triệu', '1-2',
                ['Nghiên cứu từ khóa, phân tích đối thủ và lập kế hoạch SEO tổng thể.', 'Tối ưu On-page, Technical SEO và xây dựng hệ thống backlink chất lượng.', 'Theo dõi thứ hạng từ khóa và lượng truy cập tự nhiên qua Search Console.'],
                ['Kinh nghiệm SEO từ 1 năm, sử dụng thành thạo Ahrefs/SEMrush, GA4.', 'Hiểu cấu trúc HTML cơ bản và thuật toán tìm kiếm của Google.'])
        ],
        'Kinh doanh / Bán hàng': [
            makeTemplate('Nhân viên Kinh doanh B2B', '12 - 25 Triệu', 'Junior',
                ['Tìm kiếm, tiếp cận và tư vấn giải pháp sản phẩm/dịch vụ cho khách hàng doanh nghiệp.', 'Lập báo giá, đàm phán hợp đồng và theo dõi tiến độ thanh toán.', 'Chăm sóc khách hàng sau bán, duy trì tỷ lệ gia hạn và mở rộng doanh số.'],
                ['Kỹ năng giao tiếp, thuyết phục và xử lý từ chối tốt.', 'Có tinh thần cầu tiến, đam mê kinh doanh và thu nhập theo năng lực.', 'Ưu tiên ứng viên có kinh nghiệm B2B hoặc telesales.']),
            makeTemplate('Trưởng nhóm Kinh doanh (Sales Team Lead)', '20 - 35 Triệu', '3-5',
                ['Quản lý, đào tạo và thúc đẩy đội ngũ nhân viên kinh doanh đạt mục tiêu doanh số.', 'Xây dựng kịch bản bán hàng, phân bổ chỉ tiêu KPI và theo dõi pipeline.', 'Trực tiếp tham gia đàm phán các hợp đồng giá trị lớn.'],
                ['Tối thiểu 2 năm kinh nghiệm quản lý nhóm kinh doanh.', 'Kỹ năng lãnh đạo, huấn luyện nhân sự và phân tích báo cáo doanh thu.'])
        ],
        'Kế toán / Kiểm toán': [
            makeTemplate('Kế toán Tổng hợp', '12 - 20 Triệu', '1-2',
                ['Hạch toán các nghiệp vụ kinh tế phát sinh, kiểm tra chứng từ thu chi hợp lệ.', 'Lập báo cáo thuế GTGT, TNCN, TNDN định kỳ và báo cáo tài chính cuối năm.', 'Đối chiếu công nợ phải thu/phải trả và làm việc với cơ quan thuế khi có yêu cầu.'],
                ['Tốt nghiệp chuyên ngành Kế toán/Kiểm toán/Tài chính.', 'Thành thạo phần mềm kế toán (MISA/FAST) và Excel.', 'Trung thực, cẩn thận, nắm vững chuẩn mực kế toán hiện hành.']),
            makeTemplate('Kế toán Thuế / Nội bộ', '10 - 15 Triệu', 'Junior',
                ['Xuất hóa đơn điện tử, kiểm tra tính hợp pháp của hóa đơn đầu vào/đầu ra.', 'Theo dõi quỹ tiền mặt, ngân hàng và lập báo cáo dòng tiền hàng tuần.', 'Lưu trữ chứng từ kế toán khoa học, gọn gàng.'],
                ['Nắm vững nghiệp vụ kế toán cơ bản và luật thuế hiện hành.', 'Sử dụng tốt tin học văn phòng và phần mềm kế toán.'])
        ],
        'Hành chính / Nhân sự': [
            makeTemplate('Chuyên viên Tuyển dụng (Talent Acquisition)', '12 - 18 Triệu', '1-2',
                ['Tiếp nhận nhu cầu tuyển dụng từ các phòng ban, đăng tin và tìm kiếm ứng viên đa kênh.', 'Sàng lọc hồ sơ, sắp xếp lịch phỏng vấn và tham gia đánh giá ứng viên.', 'Quản lý quy trình onboarding nhân sự mới và xây dựng thương hiệu tuyển dụng.'],
                ['Từ 1 năm kinh nghiệm tuyển dụng hoặc nhân sự.', 'Kỹ năng giao tiếp, phỏng vấn và sử dụng mạng xã hội tuyển dụng tốt.']),
            makeTemplate('Nhân viên Hành chính Nhân sự (HR Admin)', '10 - 14 Triệu', 'Junior',
                ['Chấm công, tính lương, quản lý hồ sơ nhân sự, hợp đồng lao động và bảo hiểm.', 'Quản lý văn phòng phẩm, tài sản công ty và tổ chức sự kiện nội bộ.', 'Hỗ trợ giải đáp thắc mắc về chế độ phúc lợi cho nhân viên.'],
                ['Cẩn thận, chu đáo, thành thạo Excel và văn bản hành chính.', 'Am hiểu cơ bản Bộ luật Lao động và quy trình BHXH.'])
        ],
        'Thiết kế đồ họa / UI-UX': [
            makeTemplate('UI/UX Designer', '15 - 25 Triệu', '1-2',
                ['Thiết kế wireframe, prototype và giao diện hoàn chỉnh trên Figma cho Web/Mobile App.', 'Xây dựng Design System đồng nhất và phối hợp chặt chẽ với đội Frontend.', 'Nghiên cứu hành vi người dùng để tối ưu trải nghiệm sử dụng.'],
                ['Thành thạo Figma, có Portfolio các sản phẩm đã thiết kế.', 'Hiểu nguyên lý bố cục, màu sắc, typography và responsive design.']),
            makeTemplate('Graphic Designer (Thiết kế Đồ họa)', '10 - 16 Triệu', 'Junior',
                ['Thiết kế ấn phẩm truyền thông: banner, poster, social post, brochure, tài liệu bán hàng.', 'Chỉnh sửa hình ảnh, video ngắn phục vụ chiến dịch Marketing.', 'Đảm bảo nhận diện thương hiệu nhất quán trên mọi ấn phẩm.'],
                ['Sử dụng thành thạo Adobe Photoshop, Illustrator (biết Premiere/CapCut là lợi thế).', 'Gu thẩm mỹ hiện đại, sáng tạo và đúng tiến độ.'])
        ],
        'Tài chính / Ngân hàng': [
            makeTemplate('Chuyên viên Quan hệ Khách hàng Cá nhân / Doanh nghiệp', '12 - 25 Triệu', 'Junior',
                ['Tư vấn các sản phẩm tín dụng, thẻ, tiền gửi và dịch vụ ngân hàng cho khách hàng.', 'Thẩm định hồ sơ vay vốn sơ bộ và hoàn thiện thủ tục giải ngân.', 'Chăm sóc danh mục khách hàng hiện hữu và mở rộng mạng lưới mới.'],
                ['Tốt nghiệp chuyên ngành Tài chính, Ngân hàng, Kinh tế.', 'Ngoại hình thanh lịch, giao tiếp tự tin và chịu được chỉ tiêu kinh doanh.'])
        ],
        'Logistics / Xuất nhập khẩu': [
            makeTemplate('Nhân viên Chứng từ Xuất nhập khẩu', '10 - 16 Triệu', 'Junior',
                ['Chuẩn bị bộ chứng từ XNK (Invoice, Packing List, Bill of Lading, C/O) và khai báo hải quan.', 'Làm việc với hãng tàu, forwarder để theo dõi lịch trình giao nhận hàng hóa.', 'Kiểm tra chi phí logistics và đối chiếu công nợ với đối tác.'],
                ['Tốt nghiệp chuyên ngành Kinh doanh quốc tế, Ngoại thương, Logistics.', 'Đọc hiểu tiếng Anh chuyên ngành tốt, sử dụng phần mềm khai hải quan VNACCS.'])
        ],
        'Chăm sóc khách hàng': [
            makeTemplate('Chuyên viên Chăm sóc Khách hàng (CSKH)', '9 - 14 Triệu', 'None',
                ['Tiếp nhận và giải đáp thắc mắc của khách hàng qua Hotline, Email, Live Chat và Fanpage.', 'Xử lý khiếu nại khéo léo, ghi nhận phản hồi để cải thiện chất lượng dịch vụ.', 'Hướng dẫn khách hàng sử dụng sản phẩm/dịch vụ hiệu quả.'],
                ['Giọng nói dễ nghe, kiên nhẫn, thái độ phục vụ chuyên nghiệp.', 'Kỹ năng tin học văn phòng cơ bản, ưu tiên biết sử dụng phần mềm CRM.'])
        ],
        'Giáo dục / Đào tạo': [
            makeTemplate('Giảng viên / Giáo viên Tiếng Anh', '15 - 28 Triệu', '1-2',
                ['Giảng dạy theo giáo trình chuẩn của trung tâm, theo sát tiến độ từng học viên.', 'Soạn bài giảng, chấm bài và tổ chức hoạt động tương tác trong lớp học.', 'Phối hợp tư vấn lộ trình học phù hợp cho phụ huynh/học viên.'],
                ['Tốt nghiệp Sư phạm Anh / Ngôn ngữ Anh hoặc có chứng chỉ IELTS 7.0+ / TESOL.', 'Phát âm chuẩn, truyền cảm hứng và yêu thích giảng dạy.'])
        ],
        'Y tế / Dược phẩm': [
            makeTemplate('Trình dược viên / Dược sĩ Tư vấn', '12 - 22 Triệu', 'Junior',
                ['Giới thiệu, tư vấn danh mục sản phẩm dược phẩm/thực phẩm chức năng tới nhà thuốc &amp; phòng khám.', 'Chăm sóc khách hàng cũ, mở rộng điểm bán mới và đạt chỉ tiêu doanh số khu vực.', 'Cập nhật thông tin thị trường và đối thủ cạnh tranh.'],
                ['Tốt nghiệp Trung cấp/Cao đẳng/Đại học Dược hoặc ngành liên quan.', 'Giao tiếp tốt, trung thực, sẵn sàng di chuyển thị trường.'])
        ],
        'Xây dựng / Kiến trúc': [
            makeTemplate('Kỹ sư Giám sát Công trình Xây dựng', '15 - 25 Triệu', '1-2',
                ['Giám sát thi công tại công trình, kiểm tra chất lượng vật tư và tiến độ theo bản vẽ.', 'Lập biên bản nghiệm thu, nhật ký công trình và báo cáo tiến độ hàng tuần.', 'Phối hợp với nhà thầu phụ xử lý các phát sinh kỹ thuật tại hiện trường.'],
                ['Tốt nghiệp Đại học chuyên ngành Xây dựng dân dụng &amp; công nghiệp.', 'Đọc hiểu bản vẽ AutoCAD thành thạo, có chứng chỉ giám sát là lợi thế.'])
        ],
        'Sản xuất / Vận hành': [
            makeTemplate('Nhân viên Quản lý Chất lượng (QA/QC)', '10 - 16 Triệu', 'Junior',
                ['Kiểm tra chất lượng nguyên liệu đầu vào, bán thành phẩm và thành phẩm trên dây chuyền.', 'Lập báo cáo kiểm tra chất lượng, ghi nhận lỗi sản xuất và đề xuất khắc phục.', 'Đảm bảo quy trình sản xuất tuân thủ tiêu chuẩn ISO / an toàn lao động.'],
                ['Tốt nghiệp Cao đẳng/Đại học khối Kỹ thuật, Công nghệ.', 'Cẩn thận, trung thực, sẵn sàng làm việc theo ca nếu nhà máy yêu cầu.'])
        ],
        'Du lịch / Nhà hàng - Khách sạn': [
            makeTemplate('Nhân viên Lễ tân Khách sạn / Điều hành Tour', '9 - 15 Triệu', 'Junior',
                ['Đón tiếp khách, làm thủ tục check-in/check-out và hỗ trợ thông tin lưu trú.', 'Phối hợp các bộ phận Buồng phòng/Nhà hàng đảm bảo trải nghiệm tốt nhất cho khách.', 'Xử lý đặt phòng qua các kênh OTA và giải đáp yêu cầu phát sinh.'],
                ['Giao tiếp tiếng Anh tốt, ngoại hình thân thiện, tác phong chuyên nghiệp.', 'Ưu tiên ứng viên từng làm việc tại khách sạn 3–5 sao hoặc tốt nghiệp Du lịch.'])
        ],
        'Luật / Pháp lý': [
            makeTemplate('Chuyên viên Pháp chế Doanh nghiệp', '14 - 22 Triệu', '1-2',
                ['Soạn thảo, rà soát hợp đồng thương mại, hợp đồng lao động và văn bản nội bộ.', 'Tư vấn tuân thủ pháp luật cho các phòng ban và thực hiện thủ tục pháp lý doanh nghiệp.', 'Đại diện xử lý tranh chấp hoặc làm việc với cơ quan nhà nước khi được ủy quyền.'],
                ['Tốt nghiệp Đại học Luật, nắm vững Luật Doanh nghiệp, Luật Lao động, Luật Thương mại.', 'Kỹ năng phân tích rủi ro pháp lý và soạn thảo văn bản chặt chẽ.'])
        ],
        'Bất động sản': [
            makeTemplate('Chuyên viên Tư vấn Môi giới Bất động sản', '15 - 40 Triệu', 'None',
                ['Tìm kiếm khách hàng tiềm năng, tư vấn thông tin dự án căn hộ/đất nền phù hợp nhu cầu.', 'Dẫn khách tham quan thực tế dự án, hỗ trợ thủ tục đặt cọc và ký hợp đồng mua bán.', 'Cập nhật rổ hàng, chính sách bán hàng và xu hướng thị trường.'],
                ['Nhiệt huyết, giao tiếp tự tin, không ngại thử thách thu nhập không giới hạn.', 'Chưa có kinh nghiệm sẽ được đào tạo bài bản từ đầu.'])
        ]
    };

    const INDUSTRY_ALIAS = {
        'IT': 'IT - Phần mềm',
        'Finance': 'Kế toán / Kiểm toán',
        'Sales': 'Kinh doanh / Bán hàng',
        'HR': 'Hành chính / Nhân sự'
    };

    function resolveIndustryKey(val) {
        if (!val) return '';
        if (CATALOG[val]) return val;
        if (INDUSTRY_ALIAS[val]) return INDUSTRY_ALIAS[val];
        const lower = val.toLowerCase();
        for (const k of Object.keys(CATALOG)) {
            if (k.toLowerCase().includes(lower) || lower.includes(k.toLowerCase())) return k;
        }
        return '';
    }

    function applyPositionTemplate(item) {
        const titleEl = document.getElementById('Title');
        const salaryEl = document.getElementById('salaryRangeInput');
        const expEl = document.getElementById('Experience');

        const currentDesc = (document.getElementById('Description')?.value || '').trim();
        if (currentDesc && !window.confirm('Áp dụng mẫu vị trí "' + item.title + '" sẽ điền sẵn Tiêu đề, Mức lương, Mô tả, Yêu cầu và Quyền lợi. Tiếp tục?')) {
            return;
        }

        if (titleEl) titleEl.value = item.title;
        if (salaryEl) salaryEl.value = item.salary;
        if (expEl && item.exp) expEl.value = item.exp;

        if (window.JM_CK && typeof window.JM_CK.setContent === 'function') {
            window.JM_CK.setContent('Description', item.description);
            window.JM_CK.setContent('Requirements', item.requirements);
            window.JM_CK.setContent('Benefits', item.benefits);
        } else {
            const d = document.getElementById('Description');
            const r = document.getElementById('Requirements');
            const b = document.getElementById('Benefits');
            if (d) d.value = item.description;
            if (r) r.value = item.requirements;
            if (b) b.value = item.benefits;
        }
    }

    function renderSuggestions(industryVal) {
        const box = document.getElementById('hrPositionSuggestions');
        if (!box) return;

        const key = resolveIndustryKey(industryVal);
        const list = key ? CATALOG[key] : [
            CATALOG['IT - Phần mềm'][0],
            CATALOG['Marketing'][0],
            CATALOG['Kinh doanh / Bán hàng'][0],
            CATALOG['Kế toán / Kiểm toán'][0],
            CATALOG['Hành chính / Nhân sự'][0]
        ];

        const label = key
            ? '<i class="fas fa-lightbulb" style="color:#f59e0b;"></i> Gợi ý vị trí ngành <strong>' + key + '</strong> (bấm để tự điền sẵn Tiêu đề, Mô tả, Yêu cầu &amp; Quyền lợi):'
            : '<i class="fas fa-lightbulb" style="color:#f59e0b;"></i> Chọn ngành nghề hoặc bấm nhanh vị trí phổ biến bên dưới để tự động điền mẫu JD chuẩn:';

        box.innerHTML = '';
        const header = document.createElement('div');
        header.className = 'hr-suggest-title';
        header.innerHTML = label;
        box.appendChild(header);

        const chips = document.createElement('div');
        chips.className = 'hr-suggest-chips';
        list.forEach(function (item) {
            const btn = document.createElement('button');
            btn.type = 'button';
            btn.className = 'btn-quick-salary hr-pos-chip';
            btn.innerHTML = '<i class="fas fa-magic"></i> ' + item.title;
            btn.addEventListener('click', function () { applyPositionTemplate(item); });
            chips.appendChild(btn);
        });
        box.appendChild(chips);
    }

    document.addEventListener('DOMContentLoaded', function () {
        const indSel = document.getElementById('industrySelect');
        if (!indSel) return;
        renderSuggestions(indSel.value);
        indSel.addEventListener('change', function () {
            renderSuggestions(indSel.value);
        });
    });
})();
