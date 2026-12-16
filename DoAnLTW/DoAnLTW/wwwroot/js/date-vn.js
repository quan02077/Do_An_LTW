(function () {
    'use strict';

    const MESSAGE = 'Ngày không hợp lệ. Nhập theo dd/mm/yyyy';
    const ISO_RE = /^(\d{4})-(\d{2})-(\d{2})$/;
    const DISPLAY_RE = /^(\d{2})\/(\d{2})\/(\d{4})$/;
    const nativeValue = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value');

    function isLeap(y) {
        return (y % 4 === 0 && y % 100 !== 0) || y % 400 === 0;
    }

    function daysInMonth(y, m) {
        return [31, isLeap(y) ? 29 : 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31][m - 1];
    }

    function toDisplay(iso) {
        const m = ISO_RE.exec(iso || '');
        return m ? m[3] + '/' + m[2] + '/' + m[1] : '';
    }

    // Trả về chuỗi ISO yyyy-MM-dd nếu dd/mm/yyyy là ngày có thật và nằm trong min/max; ngược lại ''.
    function toIso(display, original) {
        const m = DISPLAY_RE.exec(display);
        if (!m) return '';
        const day = Number(m[1]), month = Number(m[2]), year = Number(m[3]);
        if (year < 1 || month < 1 || month > 12 || day < 1 || day > daysInMonth(year, month)) return '';
        const iso = m[3] + '-' + m[2] + '-' + m[1];
        if ((original.min && iso < original.min) || (original.max && iso > original.max)) return '';
        return iso;
    }

    function format(text) {
        const digits = text.replace(/\D/g, '').slice(0, 8);
        return [digits.slice(0, 2), digits.slice(2, 4), digits.slice(4)].filter(Boolean).join('/');
    }

    function enhance(original) {
        if (original.dataset.nativeDate !== undefined || original.dataset.vnDateReady !== undefined) return;
        original.dataset.vnDateReady = '';

        const wrapper = document.createElement('span');
        wrapper.className = 'vn-date-wrap';

        const visible = document.createElement('input');
        visible.type = 'text';
        visible.inputMode = 'numeric';
        visible.placeholder = 'dd/mm/yyyy';
        visible.maxLength = 10;
        visible.autocomplete = 'off';
        visible.required = original.required;
        visible.disabled = original.disabled;
        visible.readOnly = original.readOnly;
        const label = original.labels && original.labels[0];
        visible.setAttribute('aria-label', label ? label.textContent.trim() : (original.getAttribute('aria-label') || 'Ngày (dd/mm/yyyy)'));
        const describedBy = original.getAttribute('aria-describedby');
        if (describedBy) visible.setAttribute('aria-describedby', describedBy);

        const button = document.createElement('button');
        button.type = 'button';
        button.className = 'vn-date-picker';
        button.setAttribute('aria-label', 'Chọn ngày từ lịch');
        button.innerHTML = '<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><rect x="3" y="5" width="18" height="16" rx="2"/><path d="M7 3v4m10-4v4M3 10h18"/></svg>';
        button.disabled = original.disabled || original.readOnly;

        original.before(wrapper);
        wrapper.append(visible, button, original);
        original.classList.add('vn-date-original');
        original.tabIndex = -1;
        original.setAttribute('aria-hidden', 'true');

        function copyClasses() {
            visible.className = original.className.split(/\s+/)
                .filter(c => c && c !== 'vn-date-original').join(' ');
        }
        copyClasses();
        new MutationObserver(function () {
            copyClasses();
            visible.disabled = original.disabled;
            visible.readOnly = original.readOnly;
            visible.required = original.required;
            button.disabled = original.disabled || original.readOnly;
        }).observe(original, { attributes: true, attributeFilter: ['class', 'disabled', 'readonly', 'required'] });

        let updating = false;

        // Ô gốc đổi giá trị: do lịch native, do reset, hoặc do script khác gán .value (kể cả jQuery .val()).
        function syncFromOriginal() {
            if (updating) return;
            visible.value = toDisplay(original.value);
            visible.setCustomValidity('');
        }
        Object.defineProperty(original, 'value', {
            configurable: true,
            get() { return nativeValue.get.call(this); },
            set(v) { nativeValue.set.call(this, v); syncFromOriginal(); }
        });

        // Đọc ô hiển thị và đẩy ISO sang ô gốc. final=true khi rời ô hoặc khi submit: báo lỗi cả khi còn dở dang.
        function commit(final) {
            const text = visible.value;
            const iso = text ? toIso(text, original) : '';
            const invalid = !!text && !iso && (final || text.length === 10);
            visible.setCustomValidity(invalid ? MESSAGE : '');
            if (nativeValue.get.call(original) !== iso) {
                updating = true;
                nativeValue.set.call(original, iso);
                original.dispatchEvent(new Event('input', { bubbles: true }));
                original.dispatchEvent(new Event('change', { bubbles: true }));
                updating = false;
            }
        }

        visible.addEventListener('input', function () {
            visible.value = format(visible.value);
            commit(false);
        });
        visible.addEventListener('blur', function () { commit(true); });
        original.addEventListener('input', syncFromOriginal);
        original.addEventListener('change', syncFromOriginal);

        // Nhãn (label for=id) và focus trỏ vào ô gốc ẩn: chuyển focus sang ô hiển thị.
        original.addEventListener('focus', function () { visible.focus(); });

        // Ràng buộc native trên ô gốc ẩn (required, min, max) không thể hiện thông báo: báo lên ô hiển thị.
        original.addEventListener('invalid', function (event) {
            event.preventDefault();
            visible.setCustomValidity(visible.value ? MESSAGE : '');
            visible.focus();
            visible.reportValidity();
        });

        if (original.form) {
            original.form.addEventListener('reset', function () { setTimeout(syncFromOriginal, 0); });
            original.form.addEventListener('submit', function (event) {
                commit(true);
                if (!visible.checkValidity()) {
                    event.preventDefault();
                    visible.reportValidity();
                }
            });
        }

        button.addEventListener('click', function () {
            try {
                if (typeof original.showPicker === 'function') original.showPicker();
                else original.focus();
            } catch (e) {
                original.focus();
            }
        });

        syncFromOriginal();
    }

    function scan(root) {
        if (root.nodeType !== 1) return;
        if (root.matches('input[type="date"]')) enhance(root);
        root.querySelectorAll('input[type="date"]').forEach(enhance);
    }

    function start() {
        scan(document.body);
        new MutationObserver(function (records) {
            records.forEach(function (record) { record.addedNodes.forEach(scan); });
        }).observe(document.body, { childList: true, subtree: true });
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
    else start();
})();
