(function () {
    'use strict';
    var list = document.querySelector('[data-sale-calendar]');
    if (!list) return;
    var refreshing = false;
    var datePattern = /^\d{4}-\d{2}-\d{2}$/;

    function element(tag, className, text) {
        var node = document.createElement(tag);
        if (className) node.className = className;
        if (text) node.textContent = text;
        return node;
    }

    function isSafeRelativeUrl(url) {
        return typeof url === 'string' && url.startsWith('/') && !url.startsWith('//') && !url.startsWith('/\\') && !/[\t\r\n]/.test(url);
    }

    function formatDate(value) {
        if (typeof value !== 'string' || !datePattern.test(value)) return null;
        var parts = value.split('-');
        var year = Number(parts[0]);
        var month = Number(parts[1]);
        var day = Number(parts[2]);
        var parsed = new Date(Date.UTC(year, month - 1, day));
        if (parsed.getUTCFullYear() !== year || parsed.getUTCMonth() !== month - 1 || parsed.getUTCDate() !== day) {
            return null;
        }
        return parts[2] + '/' + parts[1];
    }

    function renderEmpty() {
        var col = element('div', 'col-12');
        col.appendChild(element('div', 'text-center text-secondary py-4 border rounded-3 bg-light', 'Hiện chưa có sự kiện hoặc ngày lễ sắp tới.'));
        list.replaceChildren(col);
    }

    async function refresh() {
        if (refreshing || document.hidden) return;
        refreshing = true;
        try {
            var response = await fetch('/api/promotions/sale-cards', { cache: 'no-store' });
            if (!response.ok) return;
            var cards = await response.json();
            if (!Array.isArray(cards)) return;

            var nodes = [];
            cards.forEach(function (card) {
                if (!card || typeof card !== 'object') return;
                var formattedDate = formatDate(card.date);
                if (!formattedDate) return;
                if (typeof card.daysUntil !== 'number' || !Number.isFinite(card.daysUntil) || card.daysUntil < 0) return;

                var column = element('div', 'col-xl-4 col-md-6');
                var link = element('a', 'sale-event-card');
                link.href = isSafeRelativeUrl(card.url) ? card.url : '/Catalog';
                link.appendChild(element('span', 'sale-event-date', formattedDate));
                var content = element('span', 'sale-event-content');
                var kind = typeof card.kind === 'string' && card.kind ? card.kind : 'Sự kiện';
                var title = typeof card.title === 'string' ? card.title : '';
                content.appendChild(element('span', 'sale-event-kind', kind + ' · ' +
                    (card.daysUntil === 0 ? 'Hôm nay' : 'Còn ' + Math.floor(card.daysUntil) + ' ngày')));
                content.appendChild(element('strong', '', title));
                var hasDiscount = typeof card.discountPercent === 'number' && Number.isFinite(card.discountPercent);
                var coupon = typeof card.couponCode === 'string' && card.couponCode ? ' · mã ' + card.couponCode : '';
                content.appendChild(element('span', hasDiscount ? 'sale-event-offer' : 'sale-event-pending',
                    hasDiscount ? 'Giảm ' + card.discountPercent + '%' + coupon : 'Chưa công bố ưu đãi'));
                link.appendChild(content);
                column.appendChild(link);
                nodes.push(column);
            });

            if (nodes.length === 0) {
                renderEmpty();
                return;
            }
            list.replaceChildren.apply(list, nodes);
        } catch (_) {
            // Giữ dữ liệu đã render từ máy chủ khi API tạm thời không hoạt động.
        } finally {
            refreshing = false;
        }
    }

    setInterval(refresh, 60000);
    document.addEventListener('visibilitychange', function () { if (!document.hidden) refresh(); });
})();
