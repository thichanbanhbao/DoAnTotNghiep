(function () {
    function attachPasswordToggles() {
        var inputs = document.querySelectorAll('input[type="password"]');
        inputs.forEach(function (input) {
            if (input.dataset.pwToggleAttached) return;
            input.dataset.pwToggleAttached = '1';

            var parent = input.parentElement;
            if (!parent) return;

            var wrapper = parent;
            var needsWrap = !parent.classList.contains('er-input-with-icon') && !parent.classList.contains('jm-pw-wrap');
            if (needsWrap) {
                wrapper = document.createElement('div');
                wrapper.className = 'jm-pw-wrap';
                parent.insertBefore(wrapper, input);
                wrapper.appendChild(input);
            } else {
                parent.classList.add('jm-pw-wrap');
            }

            input.style.paddingRight = '42px';

            var btn = document.createElement('button');
            btn.type = 'button';
            btn.className = 'jm-pw-toggle';
            btn.setAttribute('aria-label', 'Hiện hoặc ẩn mật khẩu');
            btn.innerHTML = '<i class="fas fa-eye"></i>';

            btn.addEventListener('click', function () {
                var isPassword = input.type === 'password';
                input.type = isPassword ? 'text' : 'password';
                btn.innerHTML = isPassword ? '<i class="fas fa-eye-slash"></i>' : '<i class="fas fa-eye"></i>';
            });

            wrapper.appendChild(btn);
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', attachPasswordToggles);
    } else {
        attachPasswordToggles();
    }
})();
