(function () {
    'use strict';

    var banners = Array.prototype.slice.call(document.querySelectorAll('[data-promotion-banner]'));
    if (!banners.length) return;
    var refreshing = false;
    var nextRetryAt = 0;

    function isSafeRelativeUrl(url) {
        return typeof url === 'string' && url.startsWith('/') && !url.startsWith('//') && !url.startsWith('/\\') && !/[\t\r\n]/.test(url);
    }

    function isSafeHttpsUrl(url) {
        return typeof url === 'string' && url.startsWith('https://');
    }

    function isSafeBannerImageUrl(url) {
        return typeof url === 'string' && url.startsWith('/images/') && !/["\)\\\r\n]/.test(url);
    }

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
        if (remaining === 0 && root.dataset.refreshedUntil !== root.dataset.countdownUntil && Date.now() >= nextRetryAt) {
            refresh();
        }
    }

    async function refresh() {
        if (refreshing || document.hidden) return;
        refreshing = true;
        try {
            var response = await fetch('/api/promotions/banner', { cache: 'no-store' });
            if (!response.ok) {
                nextRetryAt = Date.now() + 5000;
                return;
            }
            var data = await response.json();
            if (!data || typeof data !== 'object' || Array.isArray(data)) {
                nextRetryAt = Date.now() + 5000;
                return;
            }
            nextRetryAt = 0;
            banners.forEach(function (root) {
                var title = root.querySelector('[data-banner-title]');
                var description = root.querySelector('[data-banner-description]');
                var label = root.querySelector('[data-banner-label]');
                var link = root.querySelector('[data-banner-link]');
                var credit = root.querySelector('[data-banner-credit]');
                if (title && typeof data.title === 'string') title.textContent = data.title;
                if (description && typeof data.description === 'string') description.textContent = data.description;
                if (label && typeof data.label === 'string') label.textContent = data.label;
                if (link) {
                    if (typeof data.callToAction === 'string') link.textContent = data.callToAction;
                    if (isSafeRelativeUrl(data.url)) link.href = data.url;
                }
                if (isSafeBannerImageUrl(data.imageUrl)) {
                    root.style.setProperty('--banner-image', 'url("' + data.imageUrl + '")');
                }
                var safeCreditUrl = isSafeHttpsUrl(data.imageCreditUrl) ? data.imageCreditUrl : null;
                var labelText = typeof data.label === 'string' ? data.label : (label ? label.textContent || '' : '');
                root.classList.toggle('has-banner-image', !!safeCreditUrl || labelText.startsWith('Ngày lễ'));
                if (credit) {
                    credit.hidden = !safeCreditUrl;
                    if (safeCreditUrl) credit.href = safeCreditUrl;
                }
                if ('countdownUntil' in data) {
                    root.dataset.countdownUntil = typeof data.countdownUntil === 'string' ? data.countdownUntil : '';
                }
                var currentUntil = root.dataset.countdownUntil || '';
                var parsedUntil = Date.parse(currentUntil);
                if (currentUntil && Number.isFinite(parsedUntil) && parsedUntil <= Date.now()) {
                    root.dataset.refreshedUntil = currentUntil;
                } else if (root.dataset.refreshedUntil !== currentUntil) {
                    root.dataset.refreshedUntil = '';
                }
                countdown(root);
            });
        } catch (_) {
            // Giữ nội dung server đã render nếu mạng tạm thời mất kết nối.
            nextRetryAt = Date.now() + 5000;
        } finally {
            refreshing = false;
        }
    }

    banners.forEach(countdown);
    setInterval(function () { banners.forEach(countdown); }, 1000);
    setInterval(refresh, 60000);
    document.addEventListener('visibilitychange', function () {
        if (!document.hidden) {
            nextRetryAt = 0;
            refresh();
        }
    });
})();
