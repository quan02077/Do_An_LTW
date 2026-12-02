(function () {
    'use strict';

    var banners = Array.prototype.slice.call(document.querySelectorAll('[data-promotion-banner]'));
    if (!banners.length) return;
    var refreshing = false;

    function countdown(root) {
        var box = root.querySelector('[data-banner-countdown]');
        if (!box) return;
        var until = Date.parse(root.dataset.countdownUntil || '');
        box.hidden = !Number.isFinite(until);
        if (!Number.isFinite(until)) return;
        var remaining = Math.max(0, Math.floor((until - Date.now()) / 1000));
        var parts = [Math.floor(remaining / 86400), Math.floor(remaining / 3600) % 24,
            Math.floor(remaining / 60) % 60, remaining % 60];
        ['fs-days', 'fs-hours', 'fs-minutes', 'fs-seconds'].forEach(function (id, index) {
            var el = root.querySelector('#' + id);
            if (el) el.textContent = String(parts[index]).padStart(2, '0');
        });
        if (remaining === 0 && root.dataset.refreshedUntil !== root.dataset.countdownUntil) {
            root.dataset.refreshedUntil = root.dataset.countdownUntil;
            refresh();
        }
    }

    async function refresh() {
        if (refreshing || document.hidden) return;
        refreshing = true;
        try {
            var response = await fetch('/api/promotions/banner', { cache: 'no-store' });
            if (!response.ok) return;
            var data = await response.json();
            banners.forEach(function (root) {
                var title = root.querySelector('[data-banner-title]');
                var description = root.querySelector('[data-banner-description]');
                var label = root.querySelector('[data-banner-label]');
                var link = root.querySelector('[data-banner-link]');
                var credit = root.querySelector('[data-banner-credit]');
                if (title) title.textContent = data.title;
                if (description) description.textContent = data.description;
                if (label) label.textContent = data.label;
                if (link) { link.textContent = data.callToAction; link.href = data.url; }
                if (data.imageUrl && data.imageUrl.startsWith('/images/')) {
                    root.style.setProperty('--banner-image', 'url("' + data.imageUrl + '")');
                }
                root.classList.toggle('has-banner-image', !!data.imageCreditUrl || (data.label || '').startsWith('Ngày lễ'));
                if (credit) {
                    credit.hidden = !data.imageCreditUrl;
                    if (data.imageCreditUrl) credit.href = data.imageCreditUrl;
                }
                root.dataset.countdownUntil = data.countdownUntil || '';
                if (root.dataset.refreshedUntil !== root.dataset.countdownUntil) root.dataset.refreshedUntil = '';
                countdown(root);
            });
        } catch (_) {
            // Giữ nội dung server đã render nếu mạng tạm thời mất kết nối.
        } finally {
            refreshing = false;
        }
    }

    banners.forEach(countdown);
    setInterval(function () { banners.forEach(countdown); }, 1000);
    setInterval(refresh, 60000);
    document.addEventListener('visibilitychange', function () { if (!document.hidden) refresh(); });
})();
