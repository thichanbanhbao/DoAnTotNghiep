/*
 * [quality-docs] CSRF helper: tự động đính kèm header "RequestVerificationToken" vào mọi request
 * ghi dữ liệu (POST/PUT/PATCH/DELETE) cùng origin: fetch, XMLHttpRequest, jQuery.ajax/$.post.
 * Token lấy từ cookie "XSRF-TOKEN" (do middleware trong Program.cs cấp) hoặc input __RequestVerificationToken.
 */
(function () {
    'use strict';
    function readCookie(name) {
        var m = document.cookie.match(new RegExp('(?:^|; )' + name + '=([^;]*)'));
        return m ? decodeURIComponent(m[1]) : null;
    }
    function getToken() {
        var t = readCookie('XSRF-TOKEN');
        if (t) return t;
        var el = document.querySelector('input[name="__RequestVerificationToken"]');
        return el ? el.value : null;
    }
    function isSafeMethod(m) { return /^(GET|HEAD|OPTIONS|TRACE)$/i.test(m || 'GET'); }
    function isSameOrigin(url) {
        try { return new URL(url, window.location.href).origin === window.location.origin; }
        catch (e) { return true; }
    }
    window.getCsrfToken = getToken;

    // fetch
    if (window.fetch) {
        var _fetch = window.fetch;
        window.fetch = function (input, init) {
            init = init || {};
            var method = init.method || (input && input.method) || 'GET';
            var url = typeof input === 'string' ? input : (input && input.url) || '';
            if (!isSafeMethod(method) && isSameOrigin(url)) {
                var token = getToken();
                if (token) {
                    var headers = new Headers(init.headers || (input && input.headers) || {});
                    if (!headers.has('RequestVerificationToken')) headers.set('RequestVerificationToken', token);
                    init.headers = headers;
                    if (!init.credentials) init.credentials = 'same-origin';
                }
            }
            return _fetch.call(this, input, init);
        };
    }

    // XMLHttpRequest
    var _open = XMLHttpRequest.prototype.open, _send = XMLHttpRequest.prototype.send, _setHeader = XMLHttpRequest.prototype.setRequestHeader;
    XMLHttpRequest.prototype.open = function (method, url) {
        this.__csrfMethod = method; this.__csrfUrl = url; this.__csrfHasHeader = false;
        return _open.apply(this, arguments);
    };
    XMLHttpRequest.prototype.setRequestHeader = function (k, v) {
        if (k && String(k).toLowerCase() === 'requestverificationtoken') this.__csrfHasHeader = true;
        return _setHeader.apply(this, arguments);
    };
    XMLHttpRequest.prototype.send = function () {
        try {
            if (!this.__csrfHasHeader && !isSafeMethod(this.__csrfMethod) && isSameOrigin(this.__csrfUrl)) {
                var token = getToken();
                if (token) this.setRequestHeader('RequestVerificationToken', token);
            }
        } catch (e) { /* bỏ qua */ }
        return _send.apply(this, arguments);
    };

    // jQuery (nếu có, nạp sau)
    function hookJquery() {
        if (!window.jQuery || window.jQuery.__csrfHooked) return;
        window.jQuery.__csrfHooked = true;
        window.jQuery.ajaxPrefilter(function (options, orig, jqXHR) {
            if (!isSafeMethod(options.type || options.method) && isSameOrigin(options.url)) {
                var token = getToken();
                if (token) jqXHR.setRequestHeader('RequestVerificationToken', token);
            }
        });
    }
    hookJquery();
    document.addEventListener('DOMContentLoaded', hookJquery);
    window.addEventListener('load', hookJquery);
})();
