(function (window, document) {
    'use strict';

    var TEMPLATES = {
        job_description: '<ul>' +
            '<li>Tham gia phát triển, vận hành và tối ưu hóa các dự án/sản phẩm trọng điểm của công ty theo phân công của Quản lý trực tiếp.</li>' +
            '<li>Phối hợp chặt chẽ với các bộ phận liên quan để phân tích yêu cầu, lập kế hoạch và triển khai công việc đúng tiến độ, đảm bảo chất lượng.</li>' +
            '<li>Theo dõi, đánh giá hiệu quả công việc định kỳ, chủ động đề xuất các giải pháp cải tiến quy trình chuyên môn.</li>' +
            '<li>Báo cáo tiến độ và kết quả thực hiện công việc định kỳ hoặc đột xuất theo yêu cầu của Trưởng bộ phận.</li>' +
            '</ul>',
        job_requirements: '<ul>' +
            '<li>Tốt nghiệp Cao đẳng / Đại học trở lên các chuyên ngành có liên quan.</li>' +
            '<li>Nắm vững kiến thức chuyên môn, có tư duy logic tốt và tinh thần trách nhiệm cao trong công việc.</li>' +
            '<li>Kỹ năng giao tiếp, làm việc nhóm và giải quyết vấn đề độc lập hiệu quả.</li>' +
            '<li>Chủ động học hỏi công nghệ/quy trình mới, chịu được áp lực công việc và hướng tới kết quả.</li>' +
            '</ul>',
        job_benefits: '<ul>' +
            '<li><strong>Thu nhập hấp dẫn:</strong> Lương cứng cạnh tranh + Thưởng hiệu quả công việc (KPI) + Lương tháng 13, 14.</li>' +
            '<li><strong>Chế độ đãi ngộ:</strong> Đóng BHXH, BHYT, BHTN đầy đủ theo Luật Lao động ngay sau khi ký hợp đồng chính thức; khám sức khỏe định kỳ hàng năm.</li>' +
            '<li><strong>Môi trường & Đào tạo:</strong> Môi trường làm việc trẻ trung, hiện đại; được tham gia các khóa đào tạo nâng cao chuyên môn miễn phí; xét tăng lương định kỳ 1-2 lần/năm.</li>' +
            '<li><strong>Hoạt động ngoại khóa:</strong> Du lịch công ty (Company Trip), Team Building, thưởng các dịp Lễ/Tết, sinh nhật đầy đủ.</li>' +
            '</ul>',
        company_description: '<p><strong>Giới thiệu chung:</strong></p>' +
            '<p>Chúng tôi là doanh nghiệp tiên phong trong lĩnh vực cung cấp các giải pháp và dịch vụ chất lượng cao tại thị trường Việt Nam. Với đội ngũ nhân sự tài năng, nhiệt huyết cùng quy trình vận hành chuyên nghiệp, công ty không ngừng mở rộng quy mô và khẳng định vị thế vững chắc.</p>' +
            '<p><strong>Tầm nhìn &amp; Văn hóa doanh nghiệp:</strong></p>' +
            '<ul>' +
            '<li>Lấy con người làm trọng tâm phát triển bền vững, khuyến khích sự sáng tạo và chủ động.</li>' +
            '<li>Môi trường làm việc cởi mở, minh bạch, lộ trình thăng tiến rõ ràng cho mọi nhân sự.</li>' +
            '<li>Chế độ phúc lợi toàn diện, đảm bảo sự cân bằng giữa công việc và cuộc sống.</li>' +
            '</ul>'
    };

    var editorInstances = {};

    function ensureStudioStyles() {
        if (document.getElementById('jmStudioStyles')) return;
        var link = document.createElement('link');
        link.id = 'jmStudioStyles';
        link.rel = 'stylesheet';
        link.href = '/css/jm-studio.css';
        document.head.appendChild(link);
    }

    function getCookie(name) {
        var match = document.cookie.match(new RegExp('(?:^|; )' + name.replace(/([.$?*|{}()[\]\\/+^])/g, '\\$1') + '=([^;]*)'));
        return match ? decodeURIComponent(match[1]) : '';
    }

    function escapeHtml(str) {
        return String(str || '')
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }

    function countTextStats(html) {
        var tmp = document.createElement('div');
        tmp.innerHTML = html || '';
        var text = (tmp.textContent || tmp.innerText || '').replace(/\s+/g, ' ').trim();
        var words = text ? text.split(' ').length : 0;
        return { words: words, chars: text.length };
    }

    function syncAllEditors() {
        Object.keys(editorInstances).forEach(function (id) {
            if (editorInstances[id] && editorInstances[id].updateElement) {
                editorInstances[id].updateElement();
            }
        });
    }

    function initEditor(elementId, options) {
        ensureStudioStyles();
        var ta = document.getElementById(elementId);
        if (!ta) return null;
        if (editorInstances[elementId]) return editorInstances[elementId];

        options = options || {};
        var minHeight = Math.max(150, parseInt(options.height || 230, 10));
        var isCompact = options.compact === true;
        var placeholder = ta.getAttribute('placeholder') || 'Nhập nội dung tại đây...';

        ta.style.display = 'none';

        var wrapper = document.createElement('div');
        wrapper.className = 'jm-editor';
        wrapper.setAttribute('data-jm-editor-for', elementId);

        var toolbar = document.createElement('div');
        toolbar.className = 'jm-editor-toolbar';

        var linkPopoverHtml =
            '<div class="jm-editor-popover" data-role="link-popover">' +
                '<input type="url" data-role="link-url" placeholder="https://..." />' +
                '<button type="button" class="jm-pop-btn primary" data-role="link-apply">Chèn link</button>' +
                '<button type="button" class="jm-pop-btn ghost" data-role="link-cancel">Đóng</button>' +
            '</div>';

        toolbar.innerHTML =
            '<div class="jm-tb-group">' +
                '<button type="button" class="jm-tb-btn" data-cmd="undo" title="Hoàn tác (Ctrl+Z)"><i class="fas fa-undo"></i></button>' +
                '<button type="button" class="jm-tb-btn" data-cmd="redo" title="Làm lại (Ctrl+Y)"><i class="fas fa-redo"></i></button>' +
            '</div>' +
            '<div class="jm-tb-group">' +
                '<select class="jm-tb-select" data-role="block-format" title="Định dạng đoạn">' +
                    '<option value="P">Đoạn văn</option>' +
                    '<option value="H2">Tiêu đề H2</option>' +
                    '<option value="H3">Tiêu đề H3</option>' +
                    '<option value="H4">Tiêu đề H4</option>' +
                    '<option value="BLOCKQUOTE">Trích dẫn</option>' +
                '</select>' +
            '</div>' +
            '<div class="jm-tb-group">' +
                '<button type="button" class="jm-tb-btn" data-cmd="bold" title="In đậm (Ctrl+B)"><i class="fas fa-bold"></i></button>' +
                '<button type="button" class="jm-tb-btn" data-cmd="italic" title="In nghiêng (Ctrl+I)"><i class="fas fa-italic"></i></button>' +
                '<button type="button" class="jm-tb-btn" data-cmd="underline" title="Gạch chân (Ctrl+U)"><i class="fas fa-underline"></i></button>' +
                '<button type="button" class="jm-tb-btn" data-cmd="strikeThrough" title="Gạch ngang"><i class="fas fa-strikethrough"></i></button>' +
                '<button type="button" class="jm-tb-btn" data-cmd="removeFormat" title="Xóa định dạng"><i class="fas fa-eraser"></i></button>' +
            '</div>' +
            '<div class="jm-tb-group">' +
                '<span class="jm-tb-color-wrap" title="Màu chữ">' +
                    '<button type="button" class="jm-tb-btn"><i class="fas fa-font" style="border-bottom:3px solid #00b14f;"></i></button>' +
                    '<input type="color" class="jm-tb-color-input" data-role="fore-color" value="#0f172a" />' +
                '</span>' +
            '</div>' +
            '<div class="jm-tb-group">' +
                '<button type="button" class="jm-tb-btn" data-cmd="insertUnorderedList" title="Danh sách gạch đầu dòng"><i class="fas fa-list-ul"></i></button>' +
                '<button type="button" class="jm-tb-btn" data-cmd="insertOrderedList" title="Danh sách đánh số"><i class="fas fa-list-ol"></i></button>' +
                '<button type="button" class="jm-tb-btn" data-cmd="justifyLeft" title="Căn trái"><i class="fas fa-align-left"></i></button>' +
                '<button type="button" class="jm-tb-btn" data-cmd="justifyCenter" title="Căn giữa"><i class="fas fa-align-center"></i></button>' +
                (isCompact ? '' : '<button type="button" class="jm-tb-btn" data-cmd="justifyRight" title="Căn phải"><i class="fas fa-align-right"></i></button>') +
            '</div>' +
            '<div class="jm-tb-group">' +
                '<button type="button" class="jm-tb-btn" data-action="link" title="Chèn liên kết"><i class="fas fa-link"></i></button>' +
                '<button type="button" class="jm-tb-btn" data-cmd="unlink" title="Gỡ liên kết"><i class="fas fa-unlink"></i></button>' +
                '<button type="button" class="jm-tb-btn" data-action="image" title="Chèn hình ảnh từ Thư viện Media"><i class="fas fa-image"></i></button>' +
                '<button type="button" class="jm-tb-btn" data-action="table" title="Chèn bảng 3x3"><i class="fas fa-table"></i></button>' +
                '<button type="button" class="jm-tb-btn" data-cmd="insertHorizontalRule" title="Đường kẻ ngang"><i class="fas fa-minus"></i></button>' +
            '</div>' +
            '<div class="jm-tb-group">' +
                '<button type="button" class="jm-tb-btn" data-action="source" title="Xem / sửa mã HTML"><i class="fas fa-code"></i></button>' +
                '<button type="button" class="jm-tb-btn" data-action="fullscreen" title="Toàn màn hình"><i class="fas fa-expand"></i></button>' +
            '</div>' +
            linkPopoverHtml;

        var surfaceWrap = document.createElement('div');
        surfaceWrap.className = 'jm-editor-surface-wrap';

        var body = document.createElement('div');
        body.className = 'jm-editor-body';
        body.contentEditable = 'true';
        body.style.minHeight = minHeight + 'px';
        body.setAttribute('data-placeholder', placeholder);
        body.innerHTML = ta.value || '';

        var sourceArea = document.createElement('textarea');
        sourceArea.className = 'jm-editor-source';
        sourceArea.style.minHeight = minHeight + 'px';
        sourceArea.value = ta.value || '';

        var footer = document.createElement('div');
        footer.className = 'jm-editor-footer';
        footer.innerHTML =
            '<span class="jm-editor-stats">0 từ • 0 ký tự</span>' +
            '<span class="jm-editor-badge"><i class="fas fa-sparkles"></i> JobMarket RichText</span>';

        surfaceWrap.appendChild(body);
        surfaceWrap.appendChild(sourceArea);
        wrapper.appendChild(toolbar);
        wrapper.appendChild(surfaceWrap);
        wrapper.appendChild(footer);

        ta.parentNode.insertBefore(wrapper, ta.nextSibling);

        var savedRange = null;
        var isSourceMode = false;
        var statsEl = footer.querySelector('.jm-editor-stats');
        var linkPopover = toolbar.querySelector('[data-role="link-popover"]');
        var linkUrlInput = toolbar.querySelector('[data-role="link-url"]');
        var blockSelect = toolbar.querySelector('[data-role="block-format"]');

        function saveSelection() {
            var sel = window.getSelection();
            if (sel && sel.rangeCount > 0) {
                var r = sel.getRangeAt(0);
                if (body.contains(r.commonAncestorContainer)) {
                    savedRange = r.cloneRange();
                }
            }
        }

        function restoreSelection() {
            body.focus();
            if (savedRange) {
                var sel = window.getSelection();
                sel.removeAllRanges();
                sel.addRange(savedRange);
            }
        }

        function updateStats(html) {
            var stats = countTextStats(html);
            statsEl.textContent = stats.words + ' từ • ' + stats.chars + ' ký tự';
        }

        function updateActiveButtons() {
            if (isSourceMode) return;
            ['bold', 'italic', 'underline', 'strikeThrough', 'insertUnorderedList', 'insertOrderedList'].forEach(function (cmd) {
                var btn = toolbar.querySelector('[data-cmd="' + cmd + '"]');
                if (!btn) return;
                try {
                    btn.classList.toggle('is-active', document.queryCommandState(cmd));
                } catch (e) { }
            });
        }

        function updateElement() {
            var html = isSourceMode ? sourceArea.value : body.innerHTML;
            if (html === '<br>' || html === '<p><br></p>') {
                html = '';
            }
            ta.value = html;
            updateStats(html);
        }

        function setData(html) {
            body.innerHTML = html || '';
            sourceArea.value = html || '';
            updateElement();
        }

        function getData() {
            updateElement();
            return ta.value;
        }

        body.addEventListener('input', function () {
            updateElement();
            ta.dispatchEvent(new Event('input', { bubbles: true }));
        });
        body.addEventListener('blur', function () {
            saveSelection();
            updateElement();
            ta.dispatchEvent(new Event('change', { bubbles: true }));
        });
        body.addEventListener('keyup', function () {
            saveSelection();
            updateActiveButtons();
        });
        body.addEventListener('mouseup', function () {
            saveSelection();
            updateActiveButtons();
        });

        sourceArea.addEventListener('input', function () {
            ta.value = sourceArea.value;
            updateStats(sourceArea.value);
        });

        toolbar.addEventListener('mousedown', function (e) {
            if (e.target.closest('select, input')) return;
            saveSelection();
        });

        toolbar.addEventListener('click', function (e) {
            var btn = e.target.closest('.jm-tb-btn');
            if (!btn) return;

            var cmd = btn.getAttribute('data-cmd');
            var action = btn.getAttribute('data-action');

            if (cmd) {
                if (isSourceMode) return;
                restoreSelection();
                document.execCommand(cmd, false, null);
                updateElement();
                updateActiveButtons();
                return;
            }

            if (action === 'link') {
                if (isSourceMode) return;
                saveSelection();
                linkPopover.classList.toggle('is-open');
                if (linkPopover.classList.contains('is-open')) {
                    linkUrlInput.value = 'https://';
                    linkUrlInput.focus();
                }
            } else if (action === 'image') {
                saveSelection();
                openMediaManager({
                    resourceType: 'Images',
                    startupPath: 'Images:/blog/',
                    onSelect: function (url) {
                        if (isSourceMode) {
                            sourceArea.value += '<p><img src="' + url + '" alt="Image" /></p>';
                            updateElement();
                        } else {
                            restoreSelection();
                            document.execCommand('insertHTML', false, '<img src="' + escapeHtml(url) + '" alt="Image" />');
                            updateElement();
                        }
                    }
                });
            } else if (action === 'table') {
                if (isSourceMode) return;
                restoreSelection();
                var tableHtml =
                    '<table><thead><tr><th>Tiêu đề 1</th><th>Tiêu đề 2</th><th>Tiêu đề 3</th></tr></thead>' +
                    '<tbody><tr><td>Nội dung</td><td>Nội dung</td><td>Nội dung</td></tr>' +
                    '<tr><td>Nội dung</td><td>Nội dung</td><td>Nội dung</td></tr></tbody></table><p><br></p>';
                document.execCommand('insertHTML', false, tableHtml);
                updateElement();
            } else if (action === 'source') {
                isSourceMode = !isSourceMode;
                btn.classList.toggle('is-active', isSourceMode);
                wrapper.classList.toggle('is-source-mode', isSourceMode);
                if (isSourceMode) {
                    sourceArea.value = body.innerHTML;
                    sourceArea.focus();
                } else {
                    body.innerHTML = sourceArea.value;
                    updateElement();
                    body.focus();
                }
            } else if (action === 'fullscreen') {
                var fs = wrapper.classList.toggle('jm-editor-fullscreen');
                btn.classList.toggle('is-active', fs);
                var icon = btn.querySelector('i');
                if (icon) {
                    icon.className = fs ? 'fas fa-compress' : 'fas fa-expand';
                }
            }
        });

        blockSelect.addEventListener('change', function () {
            if (isSourceMode) return;
            restoreSelection();
            document.execCommand('formatBlock', false, '<' + blockSelect.value + '>');
            updateElement();
        });

        var colorInput = toolbar.querySelector('[data-role="fore-color"]');
        colorInput.addEventListener('input', function () {
            if (isSourceMode) return;
            restoreSelection();
            document.execCommand('foreColor', false, colorInput.value);
            updateElement();
        });

        toolbar.querySelector('[data-role="link-apply"]').addEventListener('click', function () {
            var url = (linkUrlInput.value || '').trim();
            linkPopover.classList.remove('is-open');
            if (!url || url === 'https://') return;
            restoreSelection();
            document.execCommand('createLink', false, url);
            updateElement();
        });

        toolbar.querySelector('[data-role="link-cancel"]').addEventListener('click', function () {
            linkPopover.classList.remove('is-open');
        });

        var form = ta.closest('form');
        if (form && !form.dataset.jmEditorBound) {
            form.dataset.jmEditorBound = '1';
            form.addEventListener('submit', function () {
                syncAllEditors();
            });
        }

        updateStats(ta.value || '');

        var inst = {
            id: elementId,
            getData: getData,
            setData: setData,
            updateElement: updateElement
        };
        editorInstances[elementId] = inst;
        return inst;
    }

    function insertTemplate(editorId, templateKey) {
        var html = TEMPLATES[templateKey];
        if (!html) return;

        var inst = editorInstances[editorId];
        if (inst) {
            var cur = (inst.getData() || '').trim();
            if (cur && !window.confirm('Bạn muốn thay thế nội dung hiện tại bằng mẫu gợi ý chuẩn?')) {
                return;
            }
            inst.setData(html);
        } else {
            var el = document.getElementById(editorId);
            if (el) el.value = html;
        }
    }

    /* ===========================
       JM Media Manager (Modal)
       =========================== */
    var mediaState = {
        currentFolder: '/',
        resourceType: 'Images',
        viewMode: 'grid',
        search: '',
        selectedFile: null,
        onSelectCallback: null
    };

    var FOLDER_LABELS = {
        blog: 'Bài viết Blog',
        banners: 'Banner quảng cáo',
        companies: 'Logo & Giấy phép Cty',
        partners: 'Đối tác',
        avatars: 'Ảnh đại diện',
        certificates: 'Chứng chỉ',
        cvs: 'Hồ sơ CV',
        files: 'Tài liệu chung'
    };

    function parseStartupFolder(startupPath) {
        if (!startupPath) return '/';
        var clean = String(startupPath).replace(/^[A-Za-z]+:/, '');
        if (!clean.startsWith('/')) clean = '/' + clean;
        if (!clean.endsWith('/')) clean += '/';
        return clean;
    }

    function ensureMediaModal() {
        ensureStudioStyles();
        var overlay = document.getElementById('jmMediaModal');
        if (overlay) return overlay;

        overlay = document.createElement('div');
        overlay.id = 'jmMediaModal';
        overlay.className = 'jm-media-overlay';
        overlay.innerHTML =
            '<div class="jm-media-dialog" role="dialog" aria-modal="true" aria-label="Thư viện Media JobMarket">' +
                '<div class="jm-media-header">' +
                    '<div class="jm-media-title">' +
                        '<span class="jm-media-title-icon"><i class="fas fa-photo-video"></i></span>' +
                        '<span>Thư viện Media &amp; Quản lý Tệp JobMarket</span>' +
                    '</div>' +
                    '<button type="button" class="jm-media-close" data-role="close" title="Đóng">&times;</button>' +
                '</div>' +
                '<div class="jm-media-body">' +
                    '<aside class="jm-media-sidebar">' +
                        '<div class="jm-media-sidebar-title">Thư mục lưu trữ</div>' +
                        '<div class="jm-media-folder-list" data-role="folder-list"></div>' +
                        '<div class="jm-media-newfolder-box">' +
                            '<div class="jm-media-sidebar-title">Tạo thư mục mới</div>' +
                            '<div class="jm-media-newfolder-row">' +
                                '<input type="text" data-role="new-folder-name" placeholder="Tên thư mục..." />' +
                                '<button type="button" data-role="create-folder-btn" title="Tạo thư mục">+</button>' +
                            '</div>' +
                        '</div>' +
                    '</aside>' +
                    '<div class="jm-media-main">' +
                        '<div class="jm-media-toolbar">' +
                            '<div class="jm-media-crumb" data-role="breadcrumb">/uploads/</div>' +
                            '<div class="jm-media-actions">' +
                                '<input type="search" class="jm-media-search" data-role="search" placeholder="Tìm tên tệp..." />' +
                                '<button type="button" class="jm-media-view-btn is-active" data-view="grid" title="Dạng lưới"><i class="fas fa-th-large"></i></button>' +
                                '<button type="button" class="jm-media-view-btn" data-view="list" title="Dạng danh sách"><i class="fas fa-list"></i></button>' +
                                '<button type="button" class="jm-media-upload-btn" data-role="upload-btn"><i class="fas fa-cloud-upload-alt"></i> Tải tệp lên</button>' +
                                '<input type="file" multiple data-role="file-input" style="display:none;" />' +
                            '</div>' +
                        '</div>' +
                        '<div class="jm-media-dropzone" data-role="dropzone">' +
                            '<div class="jm-media-grid" data-role="file-grid"></div>' +
                        '</div>' +
                    '</div>' +
                '</div>' +
                '<div class="jm-media-footer">' +
                    '<div class="jm-media-selected-url" data-role="selected-info">Chọn một tệp hoặc kéo thả ảnh vào khung trên để tải lên</div>' +
                    '<div class="jm-media-footer-btns">' +
                        '<button type="button" class="jm-pop-btn ghost" data-role="close">Hủy</button>' +
                        '<button type="button" class="jm-pop-btn primary" data-role="confirm-select" disabled>Chèn tệp đã chọn</button>' +
                    '</div>' +
                '</div>' +
            '</div>';

        document.body.appendChild(overlay);

        var fileInput = overlay.querySelector('[data-role="file-input"]');
        var dropzone = overlay.querySelector('[data-role="dropzone"]');
        var searchInput = overlay.querySelector('[data-role="search"]');
        var confirmBtn = overlay.querySelector('[data-role="confirm-select"]');

        overlay.querySelectorAll('[data-role="close"]').forEach(function (btn) {
            btn.addEventListener('click', closeMediaModal);
        });
        overlay.addEventListener('click', function (e) {
            if (e.target === overlay) closeMediaModal();
        });

        overlay.querySelector('[data-role="upload-btn"]').addEventListener('click', function () {
            fileInput.click();
        });

        fileInput.addEventListener('change', function () {
            if (fileInput.files && fileInput.files.length > 0) {
                uploadMediaFiles(fileInput.files);
                fileInput.value = '';
            }
        });

        dropzone.addEventListener('dragover', function (e) {
            e.preventDefault();
            dropzone.classList.add('is-dragover');
        });
        dropzone.addEventListener('dragleave', function () {
            dropzone.classList.remove('is-dragover');
        });
        dropzone.addEventListener('drop', function (e) {
            e.preventDefault();
            dropzone.classList.remove('is-dragover');
            if (e.dataTransfer && e.dataTransfer.files && e.dataTransfer.files.length > 0) {
                uploadMediaFiles(e.dataTransfer.files);
            }
        });

        var searchTimer = null;
        searchInput.addEventListener('input', function () {
            mediaState.search = searchInput.value;
            clearTimeout(searchTimer);
            searchTimer = setTimeout(loadMediaList, 200);
        });

        overlay.querySelectorAll('[data-view]').forEach(function (btn) {
            btn.addEventListener('click', function () {
                mediaState.viewMode = btn.getAttribute('data-view');
                overlay.querySelectorAll('[data-view]').forEach(function (b) {
                    b.classList.toggle('is-active', b === btn);
                });
                var grid = overlay.querySelector('[data-role="file-grid"]');
                grid.classList.toggle('is-list', mediaState.viewMode === 'list');
            });
        });

        overlay.querySelector('[data-role="create-folder-btn"]').addEventListener('click', function () {
            var input = overlay.querySelector('[data-role="new-folder-name"]');
            var name = (input.value || '').trim();
            if (!name) return;
            var headers = { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' };
            var xsrf = getCookie('XSRF-TOKEN');
            if (xsrf) headers['X-XSRF-TOKEN'] = xsrf;

            fetch('/FileUpload/MediaCreateFolder', {
                method: 'POST',
                headers: headers,
                body: 'folder=' + encodeURIComponent(mediaState.currentFolder) + '&name=' + encodeURIComponent(name)
            })
                .then(function (r) { return r.json(); })
                .then(function (data) {
                    if (data && data.success) {
                        input.value = '';
                        mediaState.currentFolder = data.path;
                        loadMediaList();
                    } else {
                        window.alert((data && data.message) || 'Không thể tạo thư mục.');
                    }
                });
        });

        confirmBtn.addEventListener('click', function () {
            if (!mediaState.selectedFile) return;
            var url = mediaState.selectedFile.url;
            closeMediaModal();
            if (typeof mediaState.onSelectCallback === 'function') {
                mediaState.onSelectCallback(url, mediaState.selectedFile);
            }
        });

        return overlay;
    }

    function closeMediaModal() {
        var overlay = document.getElementById('jmMediaModal');
        if (overlay) overlay.classList.remove('is-open');
    }

    function updateSelectedFooter() {
        var overlay = document.getElementById('jmMediaModal');
        if (!overlay) return;
        var infoEl = overlay.querySelector('[data-role="selected-info"]');
        var confirmBtn = overlay.querySelector('[data-role="confirm-select"]');
        if (mediaState.selectedFile) {
            infoEl.textContent = 'Đã chọn: ' + mediaState.selectedFile.url + ' (' + mediaState.selectedFile.sizeDisplay + ')';
            confirmBtn.disabled = false;
        } else {
            infoEl.textContent = 'Chọn một tệp hoặc kéo thả ảnh vào khung trên để tải lên';
            confirmBtn.disabled = true;
        }
    }

    function uploadMediaFiles(fileList) {
        var overlay = document.getElementById('jmMediaModal');
        var infoEl = overlay.querySelector('[data-role="selected-info"]');
        infoEl.textContent = 'Đang tải lên ' + fileList.length + ' tệp...';

        var fd = new FormData();
        for (var i = 0; i < fileList.length; i++) {
            fd.append('files', fileList[i]);
        }

        var headers = {};
        var xsrf = getCookie('XSRF-TOKEN');
        if (xsrf) headers['X-XSRF-TOKEN'] = xsrf;

        fetch('/FileUpload/MediaUpload?folder=' + encodeURIComponent(mediaState.currentFolder) + '&type=' + encodeURIComponent(mediaState.resourceType), {
            method: 'POST',
            headers: headers,
            body: fd
        })
            .then(function (r) { return r.json(); })
            .then(function (data) {
                if (data && data.success) {
                    if (data.uploaded && data.uploaded.length > 0) {
                        mediaState.selectedFile = data.uploaded[0];
                    }
                    loadMediaList();
                } else {
                    window.alert((data && data.message) || 'Tải tệp lên thất bại.');
                    updateSelectedFooter();
                }
            })
            .catch(function () {
                window.alert('Lỗi kết nối khi tải tệp.');
                updateSelectedFooter();
            });
    }

    function deleteMediaFile(fileName) {
        if (!window.confirm('Bạn có chắc muốn xóa tệp "' + fileName + '"?')) return;
        var headers = { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' };
        var xsrf = getCookie('XSRF-TOKEN');
        if (xsrf) headers['X-XSRF-TOKEN'] = xsrf;

        fetch('/FileUpload/MediaDelete', {
            method: 'POST',
            headers: headers,
            body: 'folder=' + encodeURIComponent(mediaState.currentFolder) + '&fileName=' + encodeURIComponent(fileName)
        })
            .then(function (r) { return r.json(); })
            .then(function (data) {
                if (data && data.success) {
                    if (mediaState.selectedFile && mediaState.selectedFile.name === fileName) {
                        mediaState.selectedFile = null;
                    }
                    loadMediaList();
                }
            });
    }

    function loadMediaList() {
        var overlay = ensureMediaModal();
        var folderListEl = overlay.querySelector('[data-role="folder-list"]');
        var gridEl = overlay.querySelector('[data-role="file-grid"]');
        var crumbEl = overlay.querySelector('[data-role="breadcrumb"]');

        crumbEl.innerHTML = '<i class="fas fa-folder-open" style="color:var(--primary, #2563eb);"></i> ' + escapeHtml(mediaState.currentFolder);
        gridEl.innerHTML = '<div class="jm-media-empty"><i class="fas fa-spinner fa-spin fa-2x"></i><p style="margin-top:10px;">Đang tải danh sách tệp...</p></div>';

        var url = '/FileUpload/MediaList?folder=' + encodeURIComponent(mediaState.currentFolder) +
            '&type=' + encodeURIComponent(mediaState.resourceType) +
            '&q=' + encodeURIComponent(mediaState.search || '');

        fetch(url)
            .then(function (r) { return r.json(); })
            .then(function (data) {
                if (!data || !data.success) return;

                mediaState.currentFolder = data.currentFolder || '/';
                crumbEl.innerHTML = '<i class="fas fa-folder-open" style="color:var(--primary, #2563eb);"></i> <span>' +
                    escapeHtml(data.scopeLabel || 'Thư viện') + ':</span> <code>' +
                    escapeHtml((data.baseUrl || '/uploads') + mediaState.currentFolder) + '</code>';

                var rootLabel = data.isAdmin ? 'Tất cả (/uploads)' : 'Tất cả tệp của tôi';
                var foldersHtml = '<button type="button" class="jm-media-folder-btn' + (mediaState.currentFolder === '/' ? ' is-active' : '') + '" data-folder="/">' +
                    '<i class="fas fa-home"></i> <span>' + rootLabel + '</span></button>';

                (data.rootFolders || []).forEach(function (f) {
                    var active = mediaState.currentFolder === f.path || mediaState.currentFolder.indexOf(f.path) === 0;
                    var label = FOLDER_LABELS[f.name] || f.name;
                    foldersHtml += '<button type="button" class="jm-media-folder-btn' + (active ? ' is-active' : '') + '" data-folder="' + escapeHtml(f.path) + '">' +
                        '<i class="fas fa-folder"></i> <span>' + escapeHtml(label) + '</span></button>';
                });
                folderListEl.innerHTML = foldersHtml;

                folderListEl.querySelectorAll('[data-folder]').forEach(function (btn) {
                    btn.addEventListener('click', function () {
                        mediaState.currentFolder = btn.getAttribute('data-folder');
                        mediaState.selectedFile = null;
                        loadMediaList();
                    });
                });

                var itemsHtml = '';
                (data.subFolders || []).forEach(function (sf) {
                    if (mediaState.currentFolder === '/') return;
                    itemsHtml += '<div class="jm-media-card" data-subfolder="' + escapeHtml(sf.path) + '">' +
                        '<div class="jm-media-thumb"><i class="fas fa-folder fa-3x" style="color:#f59e0b;"></i></div>' +
                        '<div class="jm-media-info"><div class="jm-media-name">' + escapeHtml(sf.name) + '</div><div class="jm-media-meta">Thư mục</div></div>' +
                    '</div>';
                });

                var files = data.files || [];
                files.forEach(function (file) {
                    var isSel = mediaState.selectedFile && mediaState.selectedFile.url === file.url;
                    var thumbHtml = file.isImage
                        ? '<img src="' + escapeHtml(file.url) + '" alt="' + escapeHtml(file.name) + '" loading="lazy" />'
                        : '<i class="fas fa-file-alt jm-media-file-icon"></i>';

                    itemsHtml +=
                        '<div class="jm-media-card' + (isSel ? ' is-selected' : '') + '" data-file-url="' + escapeHtml(file.url) + '">' +
                            '<button type="button" class="jm-media-card-del" data-del-file="' + escapeHtml(file.name) + '" title="Xóa tệp"><i class="fas fa-trash"></i></button>' +
                            '<div class="jm-media-thumb">' + thumbHtml + '</div>' +
                            '<div class="jm-media-info">' +
                                '<div class="jm-media-name" title="' + escapeHtml(file.name) + '">' + escapeHtml(file.name) + '</div>' +
                                '<div class="jm-media-meta">' + escapeHtml(file.sizeDisplay) + ' • ' + escapeHtml(file.modifiedAt) + '</div>' +
                            '</div>' +
                        '</div>';
                });

                if (!itemsHtml) {
                    gridEl.innerHTML =
                        '<div class="jm-media-empty" style="grid-column:1/-1;">' +
                            '<i class="fas fa-cloud-upload-alt fa-3x" style="color:#94a3b8;margin-bottom:10px;"></i>' +
                            '<p style="font-weight:700;color:#334155;margin:0 0 4px;">Thư mục này chưa có tệp nào</p>' +
                            '<p style="font-size:13px;margin:0;">Kéo thả tệp vào đây hoặc bấm nút <strong>Tải tệp lên</strong> ở góc trên bên phải.</p>' +
                        '</div>';
                } else {
                    gridEl.innerHTML = itemsHtml;
                }

                gridEl.querySelectorAll('[data-subfolder]').forEach(function (el) {
                    el.addEventListener('click', function () {
                        mediaState.currentFolder = el.getAttribute('data-subfolder');
                        mediaState.selectedFile = null;
                        loadMediaList();
                    });
                });

                gridEl.querySelectorAll('[data-file-url]').forEach(function (card, idx) {
                    var fileObj = files[idx];
                    card.addEventListener('click', function (e) {
                        if (e.target.closest('[data-del-file]')) return;
                        mediaState.selectedFile = fileObj;
                        gridEl.querySelectorAll('.jm-media-card').forEach(function (c) { c.classList.remove('is-selected'); });
                        card.classList.add('is-selected');
                        updateSelectedFooter();
                    });
                    card.addEventListener('dblclick', function (e) {
                        if (e.target.closest('[data-del-file]')) return;
                        mediaState.selectedFile = fileObj;
                        closeMediaModal();
                        if (typeof mediaState.onSelectCallback === 'function') {
                            mediaState.onSelectCallback(fileObj.url, fileObj);
                        }
                    });
                });

                gridEl.querySelectorAll('[data-del-file]').forEach(function (btn) {
                    btn.addEventListener('click', function (e) {
                        e.stopPropagation();
                        deleteMediaFile(btn.getAttribute('data-del-file'));
                    });
                });

                updateSelectedFooter();
            });
    }

    function openMediaManager(opts) {
        opts = opts || {};
        mediaState.resourceType = opts.resourceType || 'Images';
        mediaState.currentFolder = parseStartupFolder(opts.startupPath);
        mediaState.search = '';
        mediaState.selectedFile = null;
        mediaState.onSelectCallback = opts.onSelect || null;

        var overlay = ensureMediaModal();
        var searchInput = overlay.querySelector('[data-role="search"]');
        if (searchInput) searchInput.value = '';
        overlay.classList.add('is-open');
        loadMediaList();
    }

    function openFinder(targetInputId, previewElementId, resourceType, startupPath) {
        var input = document.getElementById(targetInputId);
        var preview = previewElementId ? document.getElementById(previewElementId) : null;

        openMediaManager({
            resourceType: resourceType || 'Images',
            startupPath: startupPath,
            onSelect: function (fileUrl) {
                if (input) {
                    input.value = fileUrl;
                    input.dispatchEvent(new Event('input', { bubbles: true }));
                    input.dispatchEvent(new Event('change', { bubbles: true }));
                }
                if (preview) {
                    if (preview.tagName === 'IMG') {
                        preview.src = fileUrl;
                        preview.style.display = 'block';
                    } else {
                        preview.innerHTML = '<img src="' + escapeHtml(fileUrl) + '" alt="Preview" style="max-width:100%;max-height:160px;object-fit:contain;border-radius:8px;" />';
                    }
                }
            }
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        document.querySelectorAll('textarea[data-ckeditor="true"]').forEach(function (ta) {
            if (!ta.id) {
                ta.id = 'jm_' + Math.random().toString(36).substring(2, 9);
            }
            var height = parseInt(ta.getAttribute('data-ck-height') || '220', 10);
            var compact = ta.getAttribute('data-ck-compact') === 'true';
            initEditor(ta.id, { height: height, compact: compact });
        });
    });

    function setContent(editorId, html) {
        var inst = editorInstances[editorId];
        if (inst) {
            inst.setData(html || '');
        } else {
            var el = document.getElementById(editorId);
            if (el) el.value = html || '';
        }
    }

    window.JM_CK = {
        initEditor: initEditor,
        insertTemplate: insertTemplate,
        setContent: setContent,
        openFinder: openFinder,
        openMediaManager: openMediaManager,
        syncAll: syncAllEditors
    };
})(window, document);
