/*
 * Đồng bộ tự động mọi biểu đồ Chart.js (Radar / Bar / Line / Doughnut)
 * hỗ trợ đồng thời cả html.dark (Ứng viên & HR) và [data-theme="dark"] (Admin).
 */
(function () {
    'use strict';

    function syncAllCharts() {
        var root = document.documentElement;
        var dark = root.classList.contains('dark') || root.getAttribute('data-theme') === 'dark';

        var C = window.Chart;
        if (!C || !C.instances) return;

        var textColor = dark ? '#e2e8f0' : '#334155';
        var strongText = dark ? '#f1f5f9' : '#0f172a';
        var gridColor = dark ? 'rgba(148, 163, 184, 0.24)' : 'rgba(100, 116, 139, 0.16)';
        var radarGrid = dark ? 'rgba(148, 163, 184, 0.35)' : 'rgba(100, 116, 139, 0.22)';

        C.defaults.color = textColor;
        C.defaults.borderColor = gridColor;

        Object.keys(C.instances).forEach(function (key) {
            var ch = C.instances[key];
            if (!ch || !ch.options) return;

            var scales = ch.options.scales || {};
            Object.keys(scales).forEach(function (sk) {
                var s = scales[sk];
                if (!s) return;

                if (sk === 'r' || (ch.config && ch.config.type === 'radar')) {
                    s.grid = Object.assign({}, s.grid, { color: radarGrid, lineWidth: 1.2 });
                    s.angleLines = Object.assign({}, s.angleLines, { color: radarGrid, lineWidth: 1.2 });
                    s.pointLabels = Object.assign({}, s.pointLabels, {
                        color: strongText,
                        font: { family: "'Inter', sans-serif", size: 13, weight: '700' }
                    });
                    s.ticks = Object.assign({}, s.ticks, {
                        color: textColor,
                        backdropColor: dark ? 'rgba(26, 37, 58, 0.88)' : 'rgba(255, 255, 255, 0.90)',
                        backdropPadding: 3
                    });
                    if (ch.data && ch.data.datasets && ch.data.datasets[0]) {
                        var ds = ch.data.datasets[0];
                        ds.borderColor = dark ? '#38bdf8' : '#2563eb';
                        ds.backgroundColor = dark ? 'rgba(56, 189, 248, 0.28)' : 'rgba(37, 99, 235, 0.20)';
                        ds.pointBackgroundColor = dark ? '#7dd3fc' : '#2563eb';
                        ds.pointBorderColor = dark ? '#0f172a' : '#ffffff';
                        ds.borderWidth = 2.5;
                        ds.pointRadius = 4.5;
                    }
                } else {
                    s.ticks = Object.assign({}, s.ticks, { color: textColor });
                    if (!s.grid || s.grid.display !== false) {
                        s.grid = Object.assign({}, s.grid, { color: gridColor });
                    }
                }
            });

            if (ch.options.plugins && ch.options.plugins.legend && ch.options.plugins.legend.labels) {
                ch.options.plugins.legend.labels.color = textColor;
            }
            ch.update('none');
        });
    }

    document.addEventListener('DOMContentLoaded', function () { setTimeout(syncAllCharts, 60); });
    window.addEventListener('load', function () { setTimeout(syncAllCharts, 60); });
    document.addEventListener('jm-theme-changed', syncAllCharts);
    document.addEventListener('admin-theme-changed', syncAllCharts);

    if (window.MutationObserver && document.documentElement) {
        new MutationObserver(syncAllCharts).observe(document.documentElement, {
            attributes: true,
            attributeFilter: ['class', 'data-theme']
        });
    }
})();
