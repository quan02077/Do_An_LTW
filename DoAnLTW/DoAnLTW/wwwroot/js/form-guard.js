// Chống bấm gửi form hai lần: sau khi form hợp lệ được gửi đi, khóa các nút submit một lúc.
// Bỏ qua form GET, form mở tab mới, form đã bị chặn (preventDefault: xác nhận hủy, jQuery Validate báo lỗi, gửi bằng fetch)
// và form có data-no-guard. Tự mở khóa sau 8 giây (phòng form tải file CSV không rời trang) và khi quay lại bằng nút Back.
(function () {
    'use strict';
    var RELEASE_MS = 8000;

    function lock(form) {
        var buttons = form.querySelectorAll('button[type="submit"], button:not([type]), input[type="submit"]');
        var locked = [];
        buttons.forEach(function (b) {
            if (b.disabled) return;
            b.disabled = true;
            b.setAttribute('aria-busy', 'true');
            locked.push(b);
        });
        if (!locked.length) return;
        function release() {
            locked.forEach(function (b) { b.disabled = false; b.removeAttribute('aria-busy'); });
        }
        setTimeout(release, RELEASE_MS);
        window.addEventListener('pageshow', release, { once: true });
    }

    document.addEventListener('submit', function (event) {
        var form = event.target;
        if (!(form instanceof HTMLFormElement)) return;
        if (event.defaultPrevented) return;
        if ((form.method || 'get').toLowerCase() === 'get') return;
        if (form.target && form.target !== '_self') return;
        if (form.hasAttribute('data-no-guard')) return;
        // khóa sau khi trình duyệt đã đọc xong dữ liệu form (nút bấm vẫn gửi kèm name/value của nó)
        setTimeout(function () { lock(form); }, 0);
    });
})();
