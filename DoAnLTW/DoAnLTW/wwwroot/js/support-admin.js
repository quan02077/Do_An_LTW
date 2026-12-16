/*
 * Phía nhân viên của chat khách hàng - nhân viên (SignalR /hubs/support-chat).
 * - Mọi trang admin: cập nhật huy hiệu "Hỗ trợ khách" ở menu theo số tin chưa đọc, theo thời gian thực.
 * - Trang /Admin/SupportChat (có #supportInbox): danh sách khách, nội dung cuộc trò chuyện, trả lời.
 * Mọi nội dung hiển thị bằng textContent (không innerHTML). Quyền do máy chủ kiểm tra: khách không gọi được các hàm này.
 */
(function () {
    'use strict';

    if (typeof signalR === 'undefined') return;

    var badge = document.getElementById('supportUnreadBadge');
    var inbox = document.getElementById('supportInbox');
    if (!badge && !inbox) return;

    var MAX_LENGTH = 1000;
    var connection = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/support-chat')
        .withAutomaticReconnect([0, 2000, 5000, 10000, 20000])
        .build();

    // ---------- Tiện ích ----------
    function el(tag, className, text) {
        var node = document.createElement(tag);
        if (className) node.className = className;
        if (text != null) node.textContent = text;
        return node;
    }

    function pad(n) { return String(n).padStart(2, '0'); }

    function formatTime(iso) {
        var d = iso ? new Date(iso) : new Date();
        if (Number.isNaN(d.getTime())) return '';
        var hhmm = pad(d.getHours()) + ':' + pad(d.getMinutes());
        return d.toDateString() === new Date().toDateString() ? hhmm : hhmm + ' ' + pad(d.getDate()) + '/' + pad(d.getMonth() + 1);
    }

    function friendlyError(err) {
        var msg = err && err.message ? String(err.message) : '';
        var i = msg.indexOf('HubException: ');
        if (i >= 0) return msg.slice(i + 'HubException: '.length);
        return 'Không gửi được tin nhắn. Vui lòng thử lại.';
    }

    async function getJson(url) {
        var res = await fetch(url, { credentials: 'same-origin', headers: { 'Accept': 'application/json' } });
        if (!res.ok) throw new Error('http ' + res.status);
        return res.json();
    }

    // ---------- Huy hiệu ở menu ----------
    function setBadge(n) {
        if (!badge) return;
        badge.textContent = n > 99 ? '99+' : String(n);
        badge.hidden = n <= 0;
    }

    async function refreshBadge() {
        try {
            var data = await getJson('/api/support-chat/unread');
            setBadge(Number(data.unread) || 0);
        } catch (_) { /* giữ nguyên số cũ */ }
    }

    // ---------- Trang hộp thư ----------
    var conversations = new Map();
    var selected = null;
    var seen = new Set();
    var sending = false;

    var ui = null;
    if (inbox) {
        ui = {
            list: document.getElementById('scList'),
            listEmpty: document.getElementById('scListEmpty'),
            search: document.getElementById('scSearch'),
            sort: document.getElementById('scSort'),
            title: document.getElementById('scTitle'),
            sub: document.getElementById('scSub'),
            log: document.getElementById('scLog'),
            error: document.getElementById('scError'),
            form: document.getElementById('scForm'),
            input: document.getElementById('scInput'),
            send: document.getElementById('scSend')
        };
    }

    function normalizeText(value) {
        if (value == null) return '';
        return String(value)
            .normalize('NFD')
            .replace(/[\u0300-\u036f]/g, '')
            .replace(/đ/g, 'd')
            .replace(/Đ/g, 'd')
            .toLowerCase();
    }

    function normalizeDigits(value) {
        if (value == null) return '';
        return String(value).replace(/\D/g, '');
    }

    function parseCustomerIdQuery(trimmed) {
        var match = /^(?:kh\s*)?(\d+)$/i.exec(trimmed);
        if (!match) return null;
        var id = Number(match[1]);
        return Number.isSafeInteger(id) && id > 0 ? id : null;
    }

    function parsePhoneQuery(trimmed) {
        var compact = trimmed.replace(/[\s.-]+/g, '');
        return /^\d{3,}$/.test(compact) ? compact : '';
    }

    function matchesQuery(c, rawQuery) {
        var trimmed = String(rawQuery || '').trim();
        if (!trimmed) return true;

        var normQuery = normalizeText(trimmed);
        if (normalizeText(c.tenKhach).indexOf(normQuery) >= 0) return true;
        if (normalizeText(c.email).indexOf(normQuery) >= 0) return true;

        var idQuery = parseCustomerIdQuery(trimmed);
        if (idQuery !== null && Number(c.maKh) === idQuery) return true;

        var phoneQuery = parsePhoneQuery(trimmed);
        if (phoneQuery && normalizeDigits(c.sdt).indexOf(phoneQuery) >= 0) return true;

        return false;
    }

    function timeOf(iso) {
        var t = new Date(iso).getTime();
        return Number.isNaN(t) ? 0 : t;
    }

    function compareConversations(a, b, sortMode) {
        if (sortMode === 'unread') {
            var aUnread = (a.chuaDoc || 0) > 0 ? 1 : 0;
            var bUnread = (b.chuaDoc || 0) > 0 ? 1 : 0;
            if (bUnread !== aUnread) return bUnread - aUnread;
            var unreadTimeDiff = timeOf(b.capNhatLuc) - timeOf(a.capNhatLuc);
            if (unreadTimeDiff !== 0) return unreadTimeDiff;
            return (b.chuaDoc || 0) - (a.chuaDoc || 0);
        }
        if (sortMode === 'name') {
            var cmp = String(a.tenKhach || '').localeCompare(String(b.tenKhach || ''), 'vi', { sensitivity: 'base' });
            if (cmp !== 0) return cmp;
        }
        return timeOf(b.capNhatLuc) - timeOf(a.capNhatLuc);
    }

    function formatContact(c) {
        var parts = [];
        if (c && c.sdt) parts.push(c.sdt);
        if (c && c.email) parts.push(c.email);
        return parts.join(' • ');
    }

    function showError(text) {
        if (!ui) return;
        ui.error.textContent = text;
        ui.error.hidden = false;
        setTimeout(function () { ui.error.hidden = true; }, 6000);
    }

    function renderList() {
        var query = ui.search ? ui.search.value : '';
        var sortMode = ui.sort ? ui.sort.value : 'newest';
        var items = Array.from(conversations.values())
            .filter(function (c) { return matchesQuery(c, query); })
            .sort(function (a, b) { return compareConversations(a, b, sortMode); });

        while (ui.list.firstChild) ui.list.removeChild(ui.list.firstChild);
        if (items.length === 0) {
            ui.listEmpty.textContent = conversations.size === 0
                ? 'Chưa có khách nào nhắn tin.'
                : 'Không tìm thấy khách phù hợp.';
            ui.list.appendChild(ui.listEmpty);
            return;
        }
        items.forEach(function (c) {
            var btn = el('button', 'sc-item' + (c.maKh === selected ? ' is-active' : '') + (c.chuaDoc > 0 ? ' has-unread' : ''));
            btn.type = 'button';
            btn.addEventListener('click', function () { openConversation(c.maKh); });

            var top = el('div', 'sc-item-top');
            top.appendChild(el('span', 'sc-item-name', c.tenKhach));
            top.appendChild(el('span', 'sc-item-time', formatTime(c.capNhatLuc)));
            btn.appendChild(top);

            var contact = formatContact(c);
            if (contact) btn.appendChild(el('div', 'sc-item-meta', contact));

            var bottom = el('div', 'sc-item-bottom');
            bottom.appendChild(el('span', 'sc-item-snippet', (c.tinCuoiTuKhach ? '' : 'Bạn: ') + (c.tinCuoi || '')));
            if (c.chuaDoc > 0) bottom.appendChild(el('span', 'sc-item-badge', c.chuaDoc > 99 ? '99+' : String(c.chuaDoc)));
            btn.appendChild(bottom);
            ui.list.appendChild(btn);
        });
    }

    async function loadList() {
        try {
            var data = await getJson('/api/support-chat/conversations');
            conversations.clear();
            data.forEach(function (c) { conversations.set(c.maKh, c); });
            renderList();
            if (selected != null) {
                var current = conversations.get(selected);
                if (current) {
                    ui.title.textContent = current.tenKhach || 'Khách hàng';
                    ui.sub.textContent = formatContact(current) || 'Khách hàng của Basau Bags';
                }
            }
        } catch (_) {
            showError('Không tải được danh sách khách hàng.');
        }
    }

    function clearLog() {
        while (ui.log.firstChild) ui.log.removeChild(ui.log.firstChild);
        seen.clear();
    }

    function appendMessage(m) {
        if (seen.has(m.maTn)) return;
        seen.add(m.maTn);
        var empty = ui.log.querySelector('.sc-empty');
        if (empty) empty.remove();

        var fromStaff = !m.tuKhach;
        var row = el('div', 'sc-row ' + (fromStaff ? 'is-staff' : 'is-customer'));
        row.appendChild(el('div', 'sc-bubble', String(m.noiDung == null ? '' : m.noiDung)));
        var who = fromStaff ? (m.tenNhanVien ? 'Nhân viên ' + m.tenNhanVien : 'Nhân viên') : (m.tenKhach || 'Khách');
        row.appendChild(el('div', 'sc-time', who + ' • ' + formatTime(m.guiLuc)));
        ui.log.appendChild(row);
        ui.log.scrollTop = ui.log.scrollHeight;
    }

    async function openConversation(maKh) {
        selected = maKh;
        var c = conversations.get(maKh);
        ui.title.textContent = c ? c.tenKhach : 'Khách hàng';
        ui.sub.textContent = formatContact(c) || 'Khách hàng của Basau Bags';
        ui.input.disabled = false;
        ui.send.disabled = false;
        clearLog();
        renderList();

        try {
            var messages = await getJson('/api/support-chat/conversations/' + maKh);
            if (selected !== maKh) return;                // đã chuyển sang khách khác trong lúc tải
            if (messages.length === 0) ui.log.appendChild(el('div', 'sc-empty', 'Chưa có tin nhắn.'));
            messages.forEach(appendMessage);
            if (c && c.chuaDoc > 0) {
                c.chuaDoc = 0;
                renderList();
            }
            if (connection.state === signalR.HubConnectionState.Connected) {
                connection.invoke('MarkReadByStaff', maKh).catch(function () { });
            }
        } catch (_) {
            showError('Không tải được cuộc trò chuyện này.');
        }
        ui.input.focus();
    }

    async function sendReply() {
        if (sending || selected == null) return;
        var text = ui.input.value.trim();
        if (!text) return;
        if (connection.state !== signalR.HubConnectionState.Connected) {
            showError('Đang kết nối lại với máy chủ, vui lòng thử lại sau giây lát.');
            return;
        }
        sending = true;
        ui.send.disabled = true;
        try {
            await connection.invoke('SendToCustomer', selected, text);
            ui.input.value = '';
            ui.input.style.height = 'auto';
        } catch (err) {
            showError(friendlyError(err));
        } finally {
            sending = false;
            ui.send.disabled = false;
            ui.input.focus();
        }
    }

    if (ui) {
        ui.form.addEventListener('submit', function (e) { e.preventDefault(); sendReply(); });
        ui.input.addEventListener('keydown', function (e) {
            if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) {
                e.preventDefault();
                sendReply();
            }
        });
        ui.input.addEventListener('input', function () {
            ui.input.style.height = 'auto';
            ui.input.style.height = Math.min(ui.input.scrollHeight, 120) + 'px';
        });
        if (ui.search) ui.search.addEventListener('input', renderList);
        if (ui.sort) ui.sort.addEventListener('change', renderList);
    }

    // ---------- Sự kiện thời gian thực ----------
    connection.on('supportMessage', function (m) {
        if (!m) return;

        if (ui) {
            var isNew = !conversations.has(m.maKh);
            var c = conversations.get(m.maKh) || { maKh: m.maKh, tenKhach: m.tenKhach, email: null, sdt: null, chuaDoc: 0 };
            c.tenKhach = m.tenKhach || c.tenKhach;
            c.tinCuoi = String(m.noiDung || '').replace(/\n/g, ' ').slice(0, 80);
            c.tinCuoiTuKhach = !!m.tuKhach;
            c.capNhatLuc = m.guiLuc;
            var viewing = selected === m.maKh;
            if (m.tuKhach && !viewing) c.chuaDoc = (c.chuaDoc || 0) + 1;
            conversations.set(m.maKh, c);
            renderList();

            if (viewing) {
                appendMessage(m);
                if (m.tuKhach && connection.state === signalR.HubConnectionState.Connected) {
                    connection.invoke('MarkReadByStaff', m.maKh).catch(function () { });
                }
            }

            if (isNew) {
                loadList();
            }
        }

        refreshBadge();
    });

    // một nhân viên (tab này hoặc tab khác) đã đọc: đồng bộ số chưa đọc
    connection.on('supportRead', function (maKh) {
        if (ui && conversations.has(maKh)) {
            conversations.get(maKh).chuaDoc = 0;
            renderList();
        }
        refreshBadge();
    });

    connection.onreconnected(function () {
        refreshBadge();
        if (ui) {
            loadList();
            if (selected != null) openConversation(selected);
        }
    });

    async function start(attempt) {
        try {
            await connection.start();
            refreshBadge();
        } catch (_) {
            if (attempt < 5) setTimeout(function () { start(attempt + 1); }, 3000 * (attempt + 1));
        }
    }

    if (ui) loadList();
    refreshBadge();
    start(0);
})();
