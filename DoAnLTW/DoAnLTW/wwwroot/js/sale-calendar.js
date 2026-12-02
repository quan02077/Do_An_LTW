(function () {
    'use strict';
    var list = document.querySelector('[data-sale-calendar]');
    if (!list) return;

    function element(tag, className, text) {
        var node = document.createElement(tag);
        if (className) node.className = className;
        if (text) node.textContent = text;
        return node;
    }

    async function refresh() {
        if (document.hidden) return;
        try {
            var response = await fetch('/api/promotions/sale-cards', { cache: 'no-store' });
            if (!response.ok) return;
            var cards = await response.json();
            var nodes = cards.map(function (card) {
                var column = element('div', 'col-xl-4 col-md-6');
                var link = element('a', 'sale-event-card');
                link.href = card.url && card.url.startsWith('/') && !card.url.startsWith('//') ? card.url : '/Catalog';
                var date = card.date.split('-');
                link.appendChild(element('span', 'sale-event-date', date[2] + '/' + date[1]));
                var content = element('span', 'sale-event-content');
                content.appendChild(element('span', 'sale-event-kind', card.kind + ' · ' +
                    (card.daysUntil === 0 ? 'Hôm nay' : 'Còn ' + card.daysUntil + ' ngày')));
                content.appendChild(element('strong', '', card.title));
                content.appendChild(element('span', card.discountPercent == null ? 'sale-event-pending' : 'sale-event-offer',
                    card.discountPercent == null ? 'Chưa công bố ưu đãi' :
                        'Giảm ' + card.discountPercent + '%' + (card.couponCode ? ' · mã ' + card.couponCode : '')));
                link.appendChild(content);
                column.appendChild(link);
                return column;
            });
            list.replaceChildren.apply(list, nodes);
        } catch (_) {
            // Giữ dữ liệu đã render từ máy chủ khi API tạm thời không hoạt động.
        }
    }

    setInterval(refresh, 60000);
    document.addEventListener('visibilitychange', function () { if (!document.hidden) refresh(); });
})();
