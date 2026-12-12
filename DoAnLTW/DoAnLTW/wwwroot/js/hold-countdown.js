// Đếm ngược "giữ hàng đến" cho đơn chuyển khoản chưa thanh toán. Không phụ thuộc thư viện.
(function () {
    var boxes = document.querySelectorAll('[data-hold-until]');
    if (!boxes.length) return;

    function pad(n) { return n < 10 ? '0' + n : '' + n; }

    function tick() {
        var now = Date.now();
        boxes.forEach(function (box) {
            var left = Date.parse(box.dataset.holdUntil) - now;
            var counter = box.querySelector('[data-hold-remaining]');
            var expired = box.querySelector('[data-hold-expired]');
            var live = box.querySelector('[data-hold-live]');
            if (left <= 0) {
                if (live) live.hidden = true;
                if (expired) expired.hidden = false;
                document.querySelectorAll('[data-hold-action="' + (box.dataset.holdFor || '') + '"]').forEach(function (b) { b.disabled = true; });
                return;
            }
            var total = Math.floor(left / 1000);
            if (counter) counter.textContent = pad(Math.floor(total / 60)) + ':' + pad(total % 60);
        });
    }

    tick();
    setInterval(tick, 1000);
})();
