(function (window, document) {
    'use strict';

    var currentModalTplId = 1;
    var currentModalColor = '#00b14f';
    var currentModalSource = 'sample';
    var currentModalLang = 'vi';

    var TEMPLATE_META = {
        1: { name: 'Tiêu chuẩn ATS', desc: 'Bố cục 1 cột chuẩn hệ thống lọc ATS, rõ ràng, phù hợp mọi ngành nghề', colors: ['#00b14f', '#1e293b', '#2563eb', '#7c3aed', '#b91c1c'], defaultPos: 'it_dotnet' },
        2: { name: 'Sáng tạo Sidebar', desc: 'Bố cục 2 cột Sidebar trái nổi bật kỹ năng & thông tin cá nhân', colors: ['#1e293b', '#0f766e', '#be123c', '#4338ca', '#0369a1'], defaultPos: 'marketing' },
        3: { name: 'Chuyên nghiệp Executive', desc: 'Phong cách quản lý cấp cao, tiêu đề căn giữa sang trọng, lịch lãm', colors: ['#1a4b6e', '#0f172a', '#15803d', '#7e22ce', '#9a3412'], defaultPos: 'banking' },
        4: { name: 'Hiện đại Tech Timeline', desc: 'Header banner màu chủ đề kết hợp Timeline dọc 2 cột dành cho IT & Kỹ thuật', colors: ['#0284c7', '#00b14f', '#4f46e5', '#ea580c', '#0f172a'], defaultPos: 'it_frontend' },
        5: { name: 'Premium Luxury', desc: 'Header nền tối sang trọng điểm nhấn viền vàng/chủ đề & cột phụ bên phải', colors: ['#0f172a', '#1e3a8a', '#064e3b', '#701a75', '#7c2d12'], defaultPos: 'logistics' },
        6: { name: 'Premium Geometric', desc: 'Dải màu dọc bên trái cùng tiêu đề mục dạng Pill mạnh mẽ, thu hút', colors: ['#dc2626', '#d97706', '#059669', '#2563eb', '#7c3aed'], defaultPos: 'sales' },
        7: { name: 'Modern Minimalist', desc: 'Thiết kế tối giản tinh tế, nhấn mạnh khoảng trắng và thanh tiêu đề', colors: ['#059669', '#2563eb', '#475569', '#d97706', '#9333ea'], defaultPos: 'fresher' },
        8: { name: 'Corporate Global', desc: 'Khung biểu mẫu chuẩn tập đoàn đa quốc gia & doanh nghiệp FDI', colors: ['#334155', '#1e3a8a', '#0f766e', '#854d0e', '#991b1b'], defaultPos: 'finance' }
    };

    var hasUserChangedPos = false;

    function ensurePositionOptionsInitialized(defaultKey) {
        var posSelect = document.getElementById('modalPositionSelect');
        if (!posSelect || !window.JM_CV_POSITIONS) return;
        if (!posSelect.options || posSelect.options.length === 0) {
            posSelect.innerHTML = window.JM_CV_POSITIONS.buildOptionsHtml(defaultKey || 'it_dotnet');
            posSelect.addEventListener('change', function () {
                hasUserChangedPos = true;
            });
        } else if (!hasUserChangedPos && defaultKey) {
            posSelect.value = defaultKey;
        }
    }

    document.addEventListener('DOMContentLoaded', function () {
        ensurePositionOptionsInitialized('it_dotnet');
    });

    window.changeCardColor = function (tplId, color, dotEl) {
        var card = document.querySelector('.cv-card[data-id="' + tplId + '"]');
        if (card) {
            card.style.setProperty('--card-accent', color);
            card.setAttribute('data-color', color);
            card.querySelectorAll('.btn-direct-cv').forEach(function (directLink) {
                directLink.href = '/CV/Create?templateId=' + tplId + '&color=' + encodeURIComponent(color);
            });
        }
        if (dotEl && dotEl.parentElement) {
            dotEl.parentElement.querySelectorAll('.color-dot').forEach(function (d) {
                d.classList.remove('active');
            });
            dotEl.classList.add('active');
        }
    };

    window.selectModalSource = function (el) {
        document.querySelectorAll('#modalSourceOptions .jm-cv-source-card').forEach(function (item) {
            item.classList.remove('active');
        });
        el.classList.add('active');
        currentModalSource = el.getAttribute('data-source') || 'sample';
        renderModalTemplatePreview();
    };

    window.changeModalLang = function (lang, btnEl) {
        currentModalLang = (lang === 'en') ? 'en' : 'vi';
        if (btnEl && btnEl.parentElement) {
            btnEl.parentElement.querySelectorAll('.jm-lang-pill').forEach(function (b) {
                b.classList.remove('active');
            });
            btnEl.classList.add('active');
        }
        updateModalHeaderTitle();
        renderModalTemplatePreview();
    };

    function updateModalHeaderTitle() {
        var meta = TEMPLATE_META[currentModalTplId] || TEMPLATE_META[1];
        var langText = (currentModalLang === 'en') ? 'Tiếng Anh' : 'Tiếng Việt';
        var titleEl = document.getElementById('modalTemplateName');
        var descEl = document.getElementById('modalTemplateDesc');
        if (titleEl) titleEl.innerText = 'Mẫu CV ' + langText + ' - ' + meta.name;
        if (descEl) descEl.innerText = meta.desc;
    }

    window.openPreview = function (id) {
        currentModalTplId = id;
        var card = document.querySelector('.cv-card[data-id="' + id + '"]');
        var meta = TEMPLATE_META[id] || TEMPLATE_META[1];
        currentModalColor = (card && card.getAttribute('data-color')) || meta.colors[0];

        ensurePositionOptionsInitialized(meta.defaultPos);
        updateModalHeaderTitle();

        var dotsContainer = document.getElementById('modalColorDots');
        if (dotsContainer) {
            dotsContainer.innerHTML = '<span class="modal-color-label">Màu chủ đề:</span>' +
                meta.colors.map(function (c) {
                    var active = c.toLowerCase() === currentModalColor.toLowerCase() ? ' active' : '';
                    return '<span class="color-dot' + active + '" style="background-color:' + c + ';" onclick="changeModalColor(\'' + c + '\', this)"></span>';
                }).join('');
        }

        renderModalTemplatePreview();

        var modal = document.getElementById('cvPreviewModal');
        if (modal) {
            modal.classList.add('open');
            document.body.style.overflow = 'hidden';
        }

        var btnContinue = document.getElementById('btnContinueEditor');
        if (btnContinue) {
            btnContinue.onclick = function () {
                if (currentModalSource === 'existing') {
                    var existingSel = document.getElementById('modalExistingCvSelect');
                    if (existingSel && existingSel.value) {
                        window.location.href = '/CV/Create?templateId=' + currentModalTplId +
                            '&color=' + encodeURIComponent(currentModalColor) +
                            '&fromResumeId=' + encodeURIComponent(existingSel.value);
                        return;
                    }
                    var loginLink = document.querySelector('#modalSourceOptions [data-source="existing"] a[href*="/Account/Login"]');
                    if (loginLink) {
                        window.location.href = loginLink.getAttribute('href');
                        return;
                    }
                    window.alert('Bạn chưa có CV tự thiết kế nào được lưu. Hệ thống sẽ mở mẫu gợi ý theo vị trí để bạn tạo CV đầu tiên.');
                }

                var posSelect = document.getElementById('modalPositionSelect');
                var industry = (currentModalSource === 'blank')
                    ? 'blank'
                    : ((posSelect && posSelect.value) ? posSelect.value : 'it_dotnet');

                window.location.href = '/CV/Create?templateId=' + currentModalTplId +
                    '&color=' + encodeURIComponent(currentModalColor) +
                    '&industry=' + encodeURIComponent(industry) +
                    '&lang=' + encodeURIComponent(currentModalLang);
            };
        }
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
        if (!window.JM_CV_POSITIONS) return;
        var posSelect = document.getElementById('modalPositionSelect');
        var posKey = (currentModalSource === 'blank')
            ? 'blank'
            : ((posSelect && posSelect.value) ? posSelect.value : 'it_dotnet');

        var d = window.JM_CV_POSITIONS.getPreset(posKey, currentModalLang);
        var L = window.JM_CV_POSITIONS.getLabels(currentModalLang);
        var c = currentModalColor;
        var container = document.getElementById('cvPaperContent');
        if (!container) return;

        var bulletsHtml = d.expBullets.map(function (b) {
            return '<li style="margin-bottom:5px;color:#334155;">' + b + '</li>';
        }).join('');
        var skillsTags = d.skills.map(function (s) {
            return '<span style="display:inline-block;padding:4px 10px;border-radius:6px;background:' + c + '15;color:' + c + ';border:1px solid ' + c + '40;font-size:12.5px;font-weight:600;margin:0 6px 6px 0;">' + s + '</span>';
        }).join('');

        if (currentModalTplId === 2) {
            container.innerHTML =
                '<div style="display:flex;min-height:960px;font-family:\'Inter\',sans-serif;">' +
                    '<div style="width:34%;background:' + c + ';color:#fff;padding:34px 24px;display:flex;flex-direction:column;gap:22px;">' +
                        '<div style="text-align:center;">' +
                            '<div style="width:110px;height:110px;border-radius:50%;background:rgba(255,255,255,0.2);border:3px solid #fff;margin:0 auto 14px;display:flex;align-items:center;justify-content:center;font-size:44px;color:#fff;"><i class="fas fa-user"></i></div>' +
                            '<h1 style="font-size:20px;font-weight:800;margin:0 0 6px;color:#fff;">' + d.name + '</h1>' +
                            '<p style="font-size:13px;opacity:0.92;margin:0;text-transform:uppercase;letter-spacing:0.5px;color:#fff;">' + d.role + '</p>' +
                        '</div>' +
                        '<div>' +
                            '<h3 style="font-size:13px;font-weight:800;border-bottom:1px solid rgba(255,255,255,0.35);padding-bottom:6px;margin-bottom:10px;text-transform:uppercase;color:#fff;">' + L.contact + '</h3>' +
                            '<div style="font-size:12.5px;line-height:1.9;opacity:0.95;color:#fff;">' +
                                '<div><i class="fas fa-calendar-alt" style="width:18px;"></i> ' + d.dob + '</div>' +
                                '<div><i class="fas fa-phone-alt" style="width:18px;"></i> ' + d.phone + '</div>' +
                                '<div><i class="fas fa-envelope" style="width:18px;"></i> ' + d.email + '</div>' +
                                '<div><i class="fas fa-map-marker-alt" style="width:18px;"></i> ' + d.address + '</div>' +
                                '<div><i class="fas fa-globe" style="width:18px;"></i> ' + d.website + '</div>' +
                            '</div>' +
                        '</div>' +
                        '<div>' +
                            '<h3 style="font-size:13px;font-weight:800;border-bottom:1px solid rgba(255,255,255,0.35);padding-bottom:6px;margin-bottom:10px;text-transform:uppercase;color:#fff;">' + L.skills + '</h3>' +
                            d.skills.map(function (s) {
                                return '<div style="margin-bottom:8px;font-size:12.5px;color:#fff;"><div>' + s + '</div><div style="height:5px;background:rgba(255,255,255,0.25);border-radius:3px;margin-top:3px;"><div style="width:88%;height:100%;background:#fff;border-radius:3px;"></div></div></div>';
                            }).join('') +
                        '</div>' +
                        '<div>' +
                            '<h3 style="font-size:13px;font-weight:800;border-bottom:1px solid rgba(255,255,255,0.35);padding-bottom:6px;margin-bottom:8px;text-transform:uppercase;color:#fff;">' + L.certs + '</h3>' +
                            '<div style="font-size:12.5px;line-height:1.6;opacity:0.95;color:#fff;">' + d.certs + '</div>' +
                        '</div>' +
                    '</div>' +
                    '<div style="flex:1;padding:36px 32px;background:#fff;color:#1e293b;">' +
                        '<div style="margin-bottom:26px;">' +
                            '<h3 style="font-size:15px;font-weight:800;color:' + c + ';border-bottom:2px solid ' + c + ';padding-bottom:6px;margin-bottom:10px;text-transform:uppercase;">' + L.objective + '</h3>' +
                            '<p style="font-size:13.5px;line-height:1.65;color:#334155;">' + d.objective + '</p>' +
                        '</div>' +
                        '<div style="margin-bottom:26px;">' +
                            '<h3 style="font-size:15px;font-weight:800;color:' + c + ';border-bottom:2px solid ' + c + ';padding-bottom:6px;margin-bottom:12px;text-transform:uppercase;">' + L.experience + '</h3>' +
                            '<div style="margin-bottom:14px;">' +
                                '<div style="display:flex;justify-content:space-between;font-weight:700;font-size:14px;color:#0f172a;"><span>' + d.expCompany + '</span><span style="color:' + c + ';font-size:12.5px;">' + d.expTime + '</span></div>' +
                                '<div style="font-style:italic;color:#64748b;font-size:13px;margin:2px 0 8px;">' + d.expRole + '</div>' +
                                '<ul style="padding-left:18px;font-size:13.5px;line-height:1.6;color:#334155;">' + bulletsHtml + '</ul>' +
                            '</div>' +
                        '</div>' +
                        '<div>' +
                            '<h3 style="font-size:15px;font-weight:800;color:' + c + ';border-bottom:2px solid ' + c + ';padding-bottom:6px;margin-bottom:12px;text-transform:uppercase;">' + L.education + '</h3>' +
                            '<div style="display:flex;justify-content:space-between;font-weight:700;font-size:14px;color:#0f172a;"><span>' + d.eduSchool + '</span><span style="color:' + c + ';font-size:12.5px;">' + d.eduTime + '</span></div>' +
                            '<div style="font-size:13.5px;color:#475569;margin-top:4px;">' + d.eduMajor + ' — ' + d.eduDesc + '</div>' +
                        '</div>' +
                    '</div>' +
                '</div>';
            return;
        }

        if (currentModalTplId === 3) {
            container.innerHTML =
                '<div style="padding:36px 40px;font-family:\'Inter\',sans-serif;background:#fff;color:#1e293b;">' +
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
                        '<h3 style="text-align:center;font-size:14px;font-weight:800;color:' + c + ';border-top:1px solid #cbd5e1;border-bottom:2px solid ' + c + ';padding:6px 0;margin-bottom:12px;text-transform:uppercase;letter-spacing:1px;">' + L.objective + '</h3>' +
                        '<p style="font-size:13.5px;line-height:1.7;color:#334155;text-align:justify;">' + d.objective + '</p>' +
                    '</div>' +
                    '<div style="margin-bottom:24px;">' +
                        '<h3 style="text-align:center;font-size:14px;font-weight:800;color:' + c + ';border-top:1px solid #cbd5e1;border-bottom:2px solid ' + c + ';padding:6px 0;margin-bottom:14px;text-transform:uppercase;letter-spacing:1px;">' + L.experience + '</h3>' +
                        '<div style="display:flex;justify-content:space-between;font-weight:700;font-size:14.5px;color:#0f172a;"><span>' + d.expCompany + ' — ' + d.expRole + '</span><span style="color:' + c + ';">' + d.expTime + '</span></div>' +
                        '<ul style="padding-left:20px;margin-top:8px;font-size:13.5px;line-height:1.65;color:#334155;">' + bulletsHtml + '</ul>' +
                    '</div>' +
                    '<div style="margin-bottom:24px;">' +
                        '<h3 style="text-align:center;font-size:14px;font-weight:800;color:' + c + ';border-top:1px solid #cbd5e1;border-bottom:2px solid ' + c + ';padding:6px 0;margin-bottom:12px;text-transform:uppercase;letter-spacing:1px;">' + L.education + '</h3>' +
                        '<div style="display:flex;justify-content:space-between;font-weight:700;font-size:14px;color:#0f172a;"><span>' + d.eduSchool + '</span><span style="color:' + c + ';">' + d.eduTime + '</span></div>' +
                        '<div style="font-size:13.5px;color:#475569;margin-top:4px;">' + d.eduMajor + ' — ' + d.eduDesc + '</div>' +
                    '</div>' +
                    '<div>' +
                        '<h3 style="text-align:center;font-size:14px;font-weight:800;color:' + c + ';border-top:1px solid #cbd5e1;border-bottom:2px solid ' + c + ';padding:6px 0;margin-bottom:12px;text-transform:uppercase;letter-spacing:1px;">' + L.skills + ' &amp; ' + L.certs + '</h3>' +
                        '<div style="text-align:center;">' + skillsTags + '</div>' +
                    '</div>' +
                '</div>';
            return;
        }

        if (currentModalTplId === 4 || currentModalTplId === 5) {
            var isLuxury = currentModalTplId === 5;
            container.innerHTML =
                '<div style="font-family:\'Inter\',sans-serif;min-height:960px;display:flex;flex-direction:column;background:#fff;color:#1e293b;">' +
                    '<div style="background:' + c + ';color:#fff;padding:30px 36px;display:flex;justify-content:space-between;align-items:center;' + (isLuxury ? 'border-bottom:4px solid #fbbf24;' : '') + '">' +
                        '<div>' +
                            '<h1 style="font-size:25px;font-weight:800;margin:0 0 6px;color:#fff;">' + d.name + '</h1>' +
                            '<div style="font-size:14px;font-weight:600;color:' + (isLuxury ? '#fbbf24' : 'rgba(255,255,255,0.9)') + ';text-transform:uppercase;margin-bottom:12px;">' + d.role + '</div>' +
                            '<div style="display:flex;flex-wrap:wrap;gap:16px;font-size:12.5px;opacity:0.92;color:#fff;">' +
                                '<span><i class="fas fa-phone-alt"></i> ' + d.phone + '</span>' +
                                '<span><i class="fas fa-envelope"></i> ' + d.email + '</span>' +
                                '<span><i class="fas fa-map-marker-alt"></i> ' + d.address + '</span>' +
                            '</div>' +
                        '</div>' +
                        '<div style="width:88px;height:88px;border-radius:' + (isLuxury ? '50%' : '14px') + ';background:rgba(255,255,255,0.2);border:2px solid ' + (isLuxury ? '#fbbf24' : '#fff') + ';display:flex;align-items:center;justify-content:center;font-size:36px;color:#fff;"><i class="fas fa-user"></i></div>' +
                    '</div>' +
                    '<div style="display:flex;flex:1;">' +
                        '<div style="flex:1.65;padding:30px 32px;">' +
                            '<h3 style="font-size:15px;font-weight:800;color:' + c + ';border-bottom:2px solid ' + c + ';padding-bottom:6px;margin-bottom:10px;text-transform:uppercase;">' + L.objective + '</h3>' +
                            '<p style="font-size:13.5px;line-height:1.65;color:#334155;margin-bottom:24px;">' + d.objective + '</p>' +
                            '<h3 style="font-size:15px;font-weight:800;color:' + c + ';border-bottom:2px solid ' + c + ';padding-bottom:6px;margin-bottom:14px;text-transform:uppercase;">' + L.experience + '</h3>' +
                            '<div style="border-left:2.5px solid ' + c + ';padding-left:16px;margin-bottom:24px;">' +
                                '<div style="font-weight:700;font-size:14.5px;color:#0f172a;">' + d.expCompany + '</div>' +
                                '<div style="font-size:13px;color:' + c + ';font-weight:600;margin:2px 0 8px;">' + d.expRole + ' | ' + d.expTime + '</div>' +
                                '<ul style="padding-left:18px;font-size:13.5px;line-height:1.6;color:#334155;">' + bulletsHtml + '</ul>' +
                            '</div>' +
                            '<h3 style="font-size:15px;font-weight:800;color:' + c + ';border-bottom:2px solid ' + c + ';padding-bottom:6px;margin-bottom:12px;text-transform:uppercase;">' + L.education + '</h3>' +
                            '<div style="font-weight:700;font-size:14px;color:#0f172a;">' + d.eduSchool + ' (' + d.eduTime + ')</div>' +
                            '<div style="font-size:13.5px;color:#475569;margin-top:4px;">' + d.eduMajor + ' — ' + d.eduDesc + '</div>' +
                        '</div>' +
                        '<div style="flex:1;background:#f8fafc;border-left:1px solid #e2e8f0;padding:30px 24px;">' +
                            '<h3 style="font-size:14px;font-weight:800;color:' + c + ';border-bottom:2px solid ' + c + ';padding-bottom:6px;margin-bottom:12px;text-transform:uppercase;">' + L.skills + '</h3>' +
                            '<div style="margin-bottom:24px;">' + skillsTags + '</div>' +
                            '<h3 style="font-size:14px;font-weight:800;color:' + c + ';border-bottom:2px solid ' + c + ';padding-bottom:6px;margin-bottom:10px;text-transform:uppercase;">' + L.certs + '</h3>' +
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
            '<div style="padding:36px 40px;font-family:\'Inter\',sans-serif;position:relative;background:#fff;color:#1e293b;' + (isCorp ? 'border:2px solid ' + c + ';margin:16px;' : '') + '">' +
                (isGeo ? '<div style="position:absolute;left:0;top:0;bottom:0;width:12px;background:' + c + ';"></div>' : '') +
                '<div style="display:flex;gap:24px;align-items:center;margin-bottom:28px;padding-bottom:20px;border-bottom:1px solid #e2e8f0;">' +
                    '<div style="width:105px;height:125px;background:' + c + '15;border:2px solid ' + c + ';border-radius:' + (isMin ? '50%' : '8px') + ';display:flex;align-items:center;justify-content:center;font-size:42px;color:' + c + ';flex-shrink:0;"><i class="fas fa-user"></i></div>' +
                    '<div style="flex:1;">' +
                        '<h1 style="font-size:24px;font-weight:800;color:' + (isMin ? '#0f172a' : c) + ';margin:0 0 5px;">' + d.name + '</h1>' +
                        '<p style="font-size:14.5px;font-weight:600;color:#475569;margin:0 0 12px;">' + d.role + '</p>' +
                        '<div style="display:grid;grid-template-columns:1fr 1fr;gap:6px 18px;font-size:12.5px;color:#334155;">' +
                            '<span><strong style="color:#0f172a;">' + L.dob + ':</strong> ' + d.dob + '</span>' +
                            '<span><strong style="color:#0f172a;">' + L.phone + ':</strong> ' + d.phone + '</span>' +
                            '<span><strong style="color:#0f172a;">' + L.email + ':</strong> ' + d.email + '</span>' +
                            '<span><strong style="color:#0f172a;">' + L.website + ':</strong> ' + d.website + '</span>' +
                            '<span style="grid-column:span 2;"><strong style="color:#0f172a;">' + L.address + ':</strong> ' + d.address + '</span>' +
                        '</div>' +
                    '</div>' +
                '</div>' +
                '<div style="margin-bottom:24px;">' +
                    '<h3 style="' + secStyle + '">' + L.objective + '</h3>' +
                    '<p style="font-size:13.5px;line-height:1.65;color:#334155;">' + d.objective + '</p>' +
                '</div>' +
                '<div style="margin-bottom:24px;">' +
                    '<h3 style="' + secStyle + '">' + L.education + '</h3>' +
                    '<div style="display:flex;gap:20px;">' +
                        '<div style="width:130px;font-size:13px;font-weight:600;color:' + c + ';flex-shrink:0;">' + d.eduTime + '</div>' +
                        '<div style="flex:1;font-size:13.5px;color:#334155;">' +
                            '<strong style="color:#0f172a;">' + d.eduSchool + '</strong><br/>' +
                            '<span style="color:#475569;">' + d.eduMajor + '</span><br/>' +
                            '<span style="color:#64748b;font-size:12.5px;">' + d.eduDesc + '</span>' +
                        '</div>' +
                    '</div>' +
                '</div>' +
                '<div style="margin-bottom:24px;">' +
                    '<h3 style="' + secStyle + '">' + L.experience + '</h3>' +
                    '<div style="display:flex;gap:20px;">' +
                        '<div style="width:130px;font-size:13px;font-weight:600;color:' + c + ';flex-shrink:0;">' + d.expTime + '</div>' +
                        '<div style="flex:1;font-size:13.5px;color:#334155;">' +
                            '<strong style="color:#0f172a;">' + d.expCompany + '</strong> — <em>' + d.expRole + '</em>' +
                            '<ul style="padding-left:18px;margin-top:6px;line-height:1.6;color:#334155;">' + bulletsHtml + '</ul>' +
                        '</div>' +
                    '</div>' +
                '</div>' +
                '<div>' +
                    '<h3 style="' + secStyle + '">' + L.skills + ' &amp; ' + L.certs + '</h3>' +
                    '<div style="margin-bottom:8px;">' + skillsTags + '</div>' +
                    '<div style="font-size:13px;color:#475569;"><strong style="color:#0f172a;">' + L.certs + ':</strong> ' + d.certs + '</div>' +
                '</div>' +
            '</div>';
    };
})(window, document);
