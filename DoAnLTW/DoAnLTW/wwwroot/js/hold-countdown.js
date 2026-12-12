(function () {
    var boxes = document.querySelectorAll('[data-hold-until]');
    if (!boxes.length) return;

    function pad(n) { return n < 10 ? '0' + n : '' + n; }

    var timerId = null;

    function tick() {
        var now = Date.now();
        var active = 0;
        boxes.forEach(function (box) {
            var deadline = Date.parse(box.dataset.holdUntil);
            if (isNaN(deadline)) return;
            var left = deadline - now;
            var counter = box.querySelector('[data-hold-remaining]');
            var expired = box.querySelector('[data-hold-expired]');
            var live = box.querySelector('[data-hold-live]');
            if (left <= 0) {
                if (live) live.hidden = true;
                if (expired) expired.hidden = false;
                document.querySelectorAll('[data-hold-action="' + (box.dataset.holdFor || '') + '"]').forEach(function (b) { b.disabled = true; });
                return;
            }
            active++;
            var total = Math.ceil(left / 1000);
            if (counter) counter.textContent = pad(Math.floor(total / 60)) + ':' + pad(total % 60);
        });
        if (active === 0 && timerId !== null) {
            clearInterval(timerId);
            timerId = null;
        }
    }

    tick();
    timerId = setInterval(tick, 1000);
})();
