/* Admin UI behaviours: sidebar, theme, search, toast, table enhance */
(function () {
    'use strict';
    var root = document.documentElement;

    // Sidebar collapse (desktop) / drawer (mobile)
    var toggle = document.getElementById('sidebarToggle');
    var backdrop = document.getElementById('sidebarBackdrop');
    if (toggle) toggle.addEventListener('click', function () {
        if (window.innerWidth <= 992) {
            root.classList.toggle('sidebar-open');
        } else {
            var c = root.classList.toggle('sidebar-collapsed');
            try { localStorage.setItem('admin-collapsed', c ? '1' : '0'); } catch (e) { }
        }
    });
    if (backdrop) backdrop.addEventListener('click', function () { root.classList.remove('sidebar-open'); });

    // Dark mode
    var themeBtn = document.getElementById('themeToggle');
    function syncThemeIcon() {
        if (!themeBtn) return;
        var dark = root.getAttribute('data-theme') === 'dark';
        themeBtn.innerHTML = '<i class="fas ' + (dark ? 'fa-sun' : 'fa-moon') + '"></i>';
        document.dispatchEvent(new CustomEvent('admin-theme-changed', { detail: { dark: dark } }));
    }
    if (themeBtn) themeBtn.addEventListener('click', function () {
        var dark = root.getAttribute('data-theme') === 'dark';
        if (dark) root.removeAttribute('data-theme'); else root.setAttribute('data-theme', 'dark');
        try { localStorage.setItem('admin-theme', dark ? 'light' : 'dark'); } catch (e) { }
        syncThemeIcon();
    });
    syncThemeIcon();

    // Menu search
    var search = document.getElementById('adminSearch');
    if (search) {
        search.addEventListener('input', function () {
            var q = search.value.trim().toLowerCase();
            document.querySelectorAll('#adminMenu li[data-menu-text]').forEach(function (li) {
                li.style.display = !q || li.getAttribute('data-menu-text').indexOf(q) >= 0 ? '' : 'none';
            });
            document.querySelectorAll('#adminMenu .admin-menu-header').forEach(function (h) { h.style.display = q ? 'none' : ''; });
        });
        search.addEventListener('keydown', function (e) {
            if (e.key === 'Enter') {
                var first = Array.prototype.find.call(document.querySelectorAll('#adminMenu li[data-menu-text]'), function (li) { return li.style.display !== 'none'; });
                if (first) window.location = first.querySelector('a').href;
            }
        });
        document.addEventListener('keydown', function (e) {
            if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
                e.preventDefault();
                search.focus();
                search.select();
                return;
            }
            if (e.key === '/' && !/INPUT|TEXTAREA|SELECT/.test((document.activeElement || {}).tagName || '')) { e.preventDefault(); search.focus(); }
        });
    }

    // Toast
    window.adminToast = function (msg, type) {
        var host = document.getElementById('toastHost');
        if (!host) return;
        var el = document.createElement('div');
        el.className = 'toast-item ' + (type || 'success');
        var icon = document.createElement('i');
        icon.className = 'fas ' + (type === 'error' ? 'fa-exclamation-circle' : 'fa-check-circle');
        var span = document.createElement('span');
        span.textContent = msg;
        var close = document.createElement('button');
        close.type = 'button'; close.textContent = '×'; close.setAttribute('aria-label', 'Đóng');
        close.onclick = function () { el.remove(); };
        el.appendChild(icon); el.appendChild(span); el.appendChild(close);
        host.appendChild(el);
        setTimeout(function () { el.classList.add('hide'); setTimeout(function () { el.remove(); }, 300); }, 5000);
    };
    document.querySelectorAll('.toast-data').forEach(function (d) { window.adminToast(d.getAttribute('data-msg'), d.getAttribute('data-type')); });

    // Table enhancement: search + sort + pagination (client side). Opt out: data-no-enhance
    var PAGE = 10;
    function cellText(tr, i) { var c = tr.cells[i]; return c ? c.textContent.trim().toLowerCase() : ''; }
    function parseVal(s) {
        var d = s.match(/^(\d{1,2})\/(\d{1,2})\/(\d{4})(?:\s+(\d{1,2}):(\d{2}))?/);
        if (d) return new Date(d[3], d[2] - 1, d[1], d[4] || 0, d[5] || 0).getTime();
        var n = s.replace(/[.,\s₫đvndVND%]/g, '');
        if (n !== '' && !isNaN(n)) return parseFloat(n);
        return s;
    }
    function enhance(table) {
        if (table.hasAttribute('data-no-enhance') || !table.tBodies.length) return;
        var tbody = table.tBodies[0];
        var all = Array.prototype.slice.call(tbody.rows);
        if (all.some(function (r) { return r.cells.length === 1 || (r.cells[0] && r.cells[0].colSpan > 1); })) return;
        if (all.length < 2) return;
        var state = { q: '', page: 1, col: -1, dir: 1 };
        var wrap = table.parentElement;
        var bar = document.createElement('div'); bar.className = 'table-toolbar';
        bar.innerHTML = '<div class="table-search"><i class="fas fa-search"></i><input type="search" placeholder="Tìm trong bảng..." aria-label="Tìm trong bảng"></div><span class="table-count"></span>';
        wrap.insertBefore(bar, table);
        var pager = document.createElement('div'); pager.className = 'table-pager';
        wrap.appendChild(pager);
        var input = bar.querySelector('input');
        function applyFilter() { state.q = input.value.trim().toLowerCase(); state.page = 1; render(); }
        input.addEventListener('input', applyFilter);
        input.addEventListener('change', applyFilter);
        input.addEventListener('search', applyFilter);
        input.addEventListener('keydown', function (e) { if (e.key === 'Enter') { e.preventDefault(); applyFilter(); } });

        var heads = table.tHead ? table.tHead.rows[0].cells : [];
        Array.prototype.forEach.call(heads, function (th, i) {
            if (/hành động|thao tác|^$/i.test(th.textContent.trim())) return;
            th.classList.add('sortable');
            th.addEventListener('click', function () {
                state.dir = state.col === i ? -state.dir : 1; state.col = i;
                Array.prototype.forEach.call(heads, function (h) { h.classList.remove('asc', 'desc'); });
                th.classList.add(state.dir === 1 ? 'asc' : 'desc');
                render();
            });
        });

        // Khóa tỷ lệ độ rộng cột dựa trên toàn bộ dữ liệu trước khi phân trang để Trang 1, Trang 2... không bị nhảy lệch cột
        if (heads.length > 1 && !table.querySelector('colgroup') && window.innerWidth >= 900) {
            var totalW = table.getBoundingClientRect().width;
            if (totalW > 200) {
                var colgroup = document.createElement('colgroup');
                Array.prototype.forEach.call(heads, function (th) {
                    var col = document.createElement('col');
                    var w = th.getBoundingClientRect().width;
                    col.style.width = ((w / totalW) * 100).toFixed(2) + '%';
                    colgroup.appendChild(col);
                });
                table.insertBefore(colgroup, table.firstChild);
                table.classList.add('is-col-locked');
            }
        }

        function render() {
            var rows = all.filter(function (r) { return !state.q || r.textContent.toLowerCase().indexOf(state.q) >= 0; });
            if (state.col >= 0) {
                rows.sort(function (a, b) {
                    var x = parseVal(cellText(a, state.col)), y = parseVal(cellText(b, state.col));
                    if (typeof x === 'number' && typeof y === 'number') return (x - y) * state.dir;
                    return String(x).localeCompare(String(y), 'vi') * state.dir;
                });
            }
            var pages = Math.max(1, Math.ceil(rows.length / PAGE));
            if (state.page > pages) state.page = pages;
            var start = (state.page - 1) * PAGE;
            var lastVisIdx = Math.min(rows.length, start + PAGE) - 1;
            all.forEach(function (r) {
                r.style.display = 'none';
                r.classList.remove('is-last-visible');
            });
            rows.forEach(function (r, i) {
                tbody.appendChild(r);
                var vis = (i >= start && i < start + PAGE);
                r.style.display = vis ? '' : 'none';
                if (vis && i === lastVisIdx) r.classList.add('is-last-visible');
            });
            bar.querySelector('.table-count').textContent = rows.length + ' / ' + all.length + ' dòng';
            pager.innerHTML = '';
            if (pages > 1) {
                var mk = function (label, p, dis, act) {
                    var b = document.createElement('button'); b.type = 'button'; b.textContent = label; b.disabled = !!dis;
                    if (act) b.className = 'active';
                    b.onclick = function () { state.page = p; render(); };
                    pager.appendChild(b);
                };
                mk('‹', state.page - 1, state.page === 1);
                for (var p = 1; p <= pages; p++) {
                    if (p === 1 || p === pages || Math.abs(p - state.page) <= 1) mk(p, p, false, p === state.page);
                    else if (Math.abs(p - state.page) === 2) { var s = document.createElement('span'); s.textContent = '…'; pager.appendChild(s); }
                }
                mk('›', state.page + 1, state.page === pages);
            }
        }
        render();
    }
    document.querySelectorAll('table.admin-table').forEach(enhance);
})();

// Confirm modal: <form data-confirm="..."> (tự chuyển từ onsubmit="return confirm('...')")
(function () {
    'use strict';
    document.querySelectorAll('form[onsubmit*="confirm("]').forEach(function (f) {
        var m = /confirm\((['"])(.*?)\1\)/.exec(f.getAttribute('onsubmit') || '');
        if (m) { f.setAttribute('data-confirm', m[2]); f.removeAttribute('onsubmit'); }
    });
    var overlay = null, pending = null, pendingSubmitter = null;
    function build() {
        overlay = document.createElement('div'); overlay.className = 'confirm-overlay';
        overlay.innerHTML = '<div class="confirm-box" role="dialog" aria-modal="true"><div class="confirm-icon"><i class="fas fa-question-circle"></i></div><h4>Xác nhận thao tác</h4><p class="confirm-msg"></p><div class="confirm-actions"><button type="button" class="btn-outline-round c-cancel">Hủy</button><button type="button" class="btn-primary-round c-ok">Đồng ý</button></div></div>';
        document.body.appendChild(overlay);
        overlay.querySelector('.c-cancel').onclick = close;
        overlay.addEventListener('click', function (e) { if (e.target === overlay) close(); });
        overlay.querySelector('.c-ok').onclick = function () {
            var f = pending, sub = pendingSubmitter;
            close();
            if (f) {
                f.setAttribute('data-confirmed', '1');
                if (f.requestSubmit) {
                    if (sub) f.requestSubmit(sub); else f.requestSubmit();
                } else {
                    f.submit();
                }
            }
        };
        document.addEventListener('keydown', function (e) { if (e.key === 'Escape') close(); });
    }
    function close() { if (overlay) overlay.classList.remove('show'); pending = null; pendingSubmitter = null; }
    document.addEventListener('submit', function (e) {
        var f = e.target;
        if (!f.getAttribute || !f.getAttribute('data-confirm') || f.getAttribute('data-confirmed') === '1') return;
        e.preventDefault();
        if (!overlay) build();
        pending = f;
        pendingSubmitter = e.submitter || null;
        overlay.querySelector('.confirm-msg').textContent = f.getAttribute('data-confirm');
        overlay.classList.add('show');
        overlay.querySelector('.c-ok').focus();
    }, true);

    // Tự động lưu ngay khi đổi dropdown trạng thái / chức vụ (không cần bấm nút Lưu thủ công)
    document.addEventListener('change', function (e) {
        var sel = e.target;
        if (!sel || !sel.classList || !sel.classList.contains('js-auto-submit-select')) return;
        var form = sel.closest('form');
        if (!form) return;
        sel.disabled = false;
        if (form.requestSubmit) form.requestSubmit(); else form.submit();
    });
})();

// Collapsible creation drawers & Admin modals
(function () {
    'use strict';

    // Drawers: [data-drawer-toggle="id"] and [data-drawer-close="id"]
    document.addEventListener('click', function (e) {
        var toggleBtn = e.target.closest('[data-drawer-toggle]');
        if (toggleBtn) {
            var id = toggleBtn.getAttribute('data-drawer-toggle');
            var el = document.getElementById(id);
            if (!el) return;
            var collapsed = el.classList.toggle('is-collapsed');
            toggleBtn.setAttribute('aria-expanded', collapsed ? 'false' : 'true');
            if (!collapsed) {
                var firstInput = el.querySelector('input:not([type="hidden"]):not([type="file"]), select, textarea');
                if (firstInput) setTimeout(function () { firstInput.focus(); }, 60);
            }
            return;
        }
        var closeBtn = e.target.closest('[data-drawer-close]');
        if (closeBtn) {
            var cid = closeBtn.getAttribute('data-drawer-close');
            var cel = document.getElementById(cid);
            if (!cel) return;
            cel.classList.add('is-collapsed');
            document.querySelectorAll('[data-drawer-toggle="' + cid + '"]').forEach(function (b) {
                b.setAttribute('aria-expanded', 'false');
            });
            return;
        }

        // Modals: [data-modal-open="id"] and [data-modal-close]
        var openModalBtn = e.target.closest('[data-modal-open]');
        if (openModalBtn) {
            var mid = openModalBtn.getAttribute('data-modal-open');
            var modal = document.getElementById(mid);
            if (!modal) return;
            var staffId = openModalBtn.getAttribute('data-staff-id');
            var staffName = openModalBtn.getAttribute('data-staff-name');
            var staffEmail = openModalBtn.getAttribute('data-staff-email');
            if (staffId) {
                modal.querySelectorAll('[data-modal-field="userId"]').forEach(function (idField) {
                    idField.value = staffId;
                });
            }
            if (staffName || staffEmail) {
                var labelText = (staffName ? staffName + ' — ' : '') + (staffEmail || '');
                modal.querySelectorAll('[data-modal-field="staffLabel"]').forEach(function (desc) {
                    desc.textContent = labelText;
                });
            }
            modal.classList.add('show');
            var focusEl = modal.querySelector('input:not([type="hidden"]), button[type="submit"]');
            if (focusEl) setTimeout(function () { focusEl.focus(); }, 60);
            return;
        }
        var closeModalBtn = e.target.closest('[data-modal-close]');
        if (closeModalBtn) {
            var host = closeModalBtn.closest('.admin-modal-overlay');
            if (host) host.classList.remove('show');
            return;
        }
        if (e.target.classList && e.target.classList.contains('admin-modal-overlay')) {
            e.target.classList.remove('show');
        }
    });

    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') {
            document.querySelectorAll('.admin-modal-overlay.show').forEach(function (m) { m.classList.remove('show'); });
        }
    });
})();