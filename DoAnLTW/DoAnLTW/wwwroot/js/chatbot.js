(function () {
    'use strict';

    var API_URL = '/api/chat';
    var HANDOFF_API_URL = '/api/chat/handoff';
    var LEGACY_STORAGE_KEY = 'basau_chatbot_history_v1';
    var STORAGE_KEY_PREFIX = 'basau_chatbot_history_v2_';
    var MAX_MESSAGE_LENGTH = 500;
    var MAX_HISTORY = 6;
    var MAX_LINKS = 3;
    var MAX_SUGGESTIONS = 4;
    var MAX_SUGGESTION_LENGTH = 40;
    var REQUEST_TIMEOUT_MS = 30000;
    var HANDOFF_TIMEOUT_MS = 15000;

    // chatbot chỉ dành cho khách đã đăng nhập: trang (layout) báo trạng thái đăng nhập, mã tài khoản, token CSRF và đường dẫn đăng nhập qua thẻ meta
    function readMeta(name) {
        var el = document.querySelector('meta[name="' + name + '"]');
        return el ? (el.getAttribute('content') || '') : '';
    }
    var IS_AUTHENTICATED = readMeta('chat-auth') === '1';
    var IS_STAFF = readMeta('chat-staff') === '1';
    var CHAT_USER_ID = IS_AUTHENTICATED ? readMeta('chat-user').trim() : '';
    var STORAGE_KEY = CHAT_USER_ID ? (STORAGE_KEY_PREFIX + CHAT_USER_ID) : '';
    var CSRF_TOKEN = readMeta('csrf-token');
    var LOGIN_URL = readMeta('chat-login-url');
    var LOGIN_REQUIRED_MESSAGE = 'Bạn cần đăng nhập để trò chuyện với trợ lý tư vấn.';

    var WELCOME_MESSAGE =
        'Xin chào! Mình là trợ lý của Basau Bags. Bạn có thể hỏi về mẫu túi phù hợp, đơn hàng, khuyến mãi, thanh toán hoặc bảo hành — chọn nhanh gợi ý bên dưới hoặc nhắn cho mình nhé!';
    var WELCOME_GUEST_MESSAGE =
        'Xin chào! Mình là trợ lý của Basau Bags.';
    // khách nhờ gặp người thật hoặc nêu vấn đề mà bot không xử lý được: gợi ý chuyển sang nhân viên
    var WANTS_HUMAN = /nhân viên|người thật|tư vấn viên|chủ shop|quản trị|khiếu nại|hoàn tiền|đổi trả|liên hệ|gặp người|gọi cho/i;
    var FALLBACK_NOTICE = 'Trợ lý AI đang bận, đây là gợi ý nhanh từ cửa hàng';
    var BUSINESS_BADGE_TEXT = 'Thông tin từ hệ thống cửa hàng';
    var RATE_LIMIT_MESSAGE = 'Bạn gửi hơi nhanh, vui lòng thử lại sau ít giây.';
    var HANDOFF_RATE_LIMIT_MESSAGE = 'Bạn thao tác chuyển nhân viên hơi nhanh, vui lòng thử lại sau ít giây.';
    var QUICK_SUGGESTIONS = [
        'Tư vấn túi tote dưới 700k',
        'Đơn hàng của tôi',
        'Khuyến mãi đang chạy',
        'Thanh toán thế nào?',
        'Bảo hành'
    ];

    // Kiểm tra URL tương đối an toàn (bắt đầu bằng '/' và không phải '//' hoặc '/\')
    function isSafeRelativeUrl(url) {
        if (typeof url !== 'string') return false;
        var trimmed = url.trim();
        if (!trimmed || !trimmed.startsWith('/') || trimmed.startsWith('//') || trimmed.startsWith('/\\')) {
            return false;
        }
        if (/[\u0000-\u001f\u007f]/.test(trimmed)) {
            return false;
        }
        return true;
    }

    // Định dạng giá tiền kiểu Việt Nam
    function formatCurrency(value) {
        var num = Number(value);
        if (!Number.isFinite(num) || num < 0) return '0 đ';
        return Math.round(num).toLocaleString('vi-VN') + ' đ';
    }

    // Chuẩn hóa một đối tượng sản phẩm nhận từ API hoặc sessionStorage
    function sanitizeProduct(raw) {
        if (!raw || typeof raw !== 'object') return null;

        var tenTui = typeof raw.tenTui === 'string' && raw.tenTui.trim()
            ? raw.tenTui.trim()
            : 'Sản phẩm túi xách';
        var donGia = Number(raw.donGia);
        var giaGoc = Number(raw.giaGoc);
        var phanTramGiam = Number(raw.phanTramGiam);

        return {
            maTui: Number.isFinite(Number(raw.maTui)) ? Number(raw.maTui) : 0,
            tenTui: tenTui,
            donGia: Number.isFinite(donGia) && donGia >= 0 ? donGia : 0,
            giaGoc: Number.isFinite(giaGoc) && giaGoc >= 0 ? giaGoc : 0,
            dangGiam: Boolean(raw.dangGiam),
            phanTramGiam: Number.isFinite(phanTramGiam) && phanTramGiam > 0 ? Math.round(phanTramGiam) : 0,
            anhUrl: isSafeRelativeUrl(raw.anhUrl) ? raw.anhUrl.trim() : '',
            linkChiTiet: isSafeRelativeUrl(raw.linkChiTiet) ? raw.linkChiTiet.trim() : '',
            conHang: raw.conHang !== false
        };
    }

    function sanitizeProducts(list) {
        if (!Array.isArray(list)) return [];
        var result = [];
        for (var i = 0; i < list.length; i++) {
            var item = sanitizeProduct(list[i]);
            if (item) result.push(item);
        }
        return result;
    }

    function normalizeSource(raw) {
        if (raw === 'fallback' || raw === 'business' || raw === 'guard' || raw === 'llm') {
            return raw;
        }
        return 'llm';
    }

    // Lọc danh sách liên kết nội bộ hợp lệ (bắt đầu bằng '/', không '//', tối đa 3)
    function sanitizeLinks(list) {
        if (!Array.isArray(list)) return [];
        var result = [];
        for (var i = 0; i < list.length && result.length < MAX_LINKS; i++) {
            var item = list[i];
            if (!item || typeof item !== 'object') continue;
            var label = typeof item.label === 'string' ? item.label.trim() : '';
            var url = isSafeRelativeUrl(item.url) ? item.url.trim() : '';
            if (!label || !url) continue;
            result.push({ label: label, url: url });
        }
        return result;
    }

    // Lọc danh sách câu gợi ý bấm nhanh (tối đa 4, mỗi câu <= 40 ký tự)
    function sanitizeSuggestions(list) {
        if (!Array.isArray(list)) return [];
        var result = [];
        var seen = {};
        for (var i = 0; i < list.length && result.length < MAX_SUGGESTIONS; i++) {
            var raw = list[i];
            if (typeof raw !== 'string') continue;
            var text = raw.trim().slice(0, MAX_SUGGESTION_LENGTH).trim();
            if (!text) continue;
            var key = text.toLowerCase();
            if (seen[key]) continue;
            seen[key] = true;
            result.push(text);
        }
        return result;
    }

    // Xóa lịch sử cũ không gắn tài khoản hoặc thuộc tài khoản khác trên cùng tab (kể cả khi đã đăng xuất)
    function purgeForeignHistory() {
        try {
            sessionStorage.removeItem(LEGACY_STORAGE_KEY);
            var keysToRemove = [];
            for (var i = 0; i < sessionStorage.length; i++) {
                var key = sessionStorage.key(i);
                if (key && key.indexOf(STORAGE_KEY_PREFIX) === 0 && key !== STORAGE_KEY) {
                    keysToRemove.push(key);
                }
            }
            for (var j = 0; j < keysToRemove.length; j++) {
                sessionStorage.removeItem(keysToRemove[j]);
            }
        } catch (_) {
            // Bỏ qua lỗi quyền truy cập storage
        }
    }

    // Đọc lịch sử hội thoại gần nhất từ sessionStorage (gắn theo mã tài khoản hiện tại, tối đa 6 tin)
    function loadHistory() {
        purgeForeignHistory();
        if (!STORAGE_KEY) return [];
        try {
            var raw = sessionStorage.getItem(STORAGE_KEY);
            if (!raw) return [];
            var parsed = JSON.parse(raw);
            if (!Array.isArray(parsed)) return [];

            var valid = [];
            for (var i = 0; i < parsed.length; i++) {
                var item = parsed[i];
                if (!item || typeof item !== 'object') continue;
                if (item.role !== 'user' && item.role !== 'assistant') continue;
                if (typeof item.content !== 'string' || !item.content.trim()) continue;

                var entry = {
                    role: item.role,
                    content: item.content
                };

                if (item.role === 'assistant') {
                    entry.source = normalizeSource(item.source);
                    entry.products = sanitizeProducts(item.products);
                    entry.links = sanitizeLinks(item.links);
                    entry.suggestions = sanitizeSuggestions(item.suggestions);
                    entry.offerStaff = Boolean(item.offerStaff);
                }

                valid.push(entry);
            }

            return valid.slice(-MAX_HISTORY);
        } catch (_) {
            return [];
        }
    }

    // Lưu tối đa 6 tin gần nhất vào sessionStorage theo mã tài khoản hiện tại
    function saveHistory(items) {
        if (!STORAGE_KEY) return;
        try {
            var trimmed = Array.isArray(items) ? items.slice(-MAX_HISTORY) : [];
            sessionStorage.setItem(STORAGE_KEY, JSON.stringify(trimmed));
        } catch (_) {
            // Bỏ qua nếu trình duyệt chặn sessionStorage hoặc bộ nhớ đầy
        }
    }

    function clearHistoryStorage() {
        if (!STORAGE_KEY) return;
        try {
            sessionStorage.removeItem(STORAGE_KEY);
        } catch (_) {
            // Bỏ qua lỗi quyền truy cập storage
        }
    }

    // Chuẩn bị mảng history gửi lên POST /api/chat theo đúng hợp đồng API
    function buildHistoryPayload(items) {
        var recent = Array.isArray(items) ? items.slice(-MAX_HISTORY) : [];
        var payload = [];
        for (var i = 0; i < recent.length; i++) {
            var item = recent[i];
            if (!item || (item.role !== 'user' && item.role !== 'assistant')) continue;
            var content = typeof item.content === 'string'
                ? item.content.trim().slice(0, MAX_MESSAGE_LENGTH)
                : '';
            if (!content) continue;
            payload.push({
                role: item.role,
                content: content
            });
        }
        return payload;
    }

    // Xóa toàn bộ phần tử con của một node bằng DOM API
    function clearChildren(node) {
        while (node.firstChild) {
            node.removeChild(node.firstChild);
        }
    }

    // Tạo phần tử icon placeholder khi không có ảnh hợp lệ hoặc ảnh lỗi
    function createThumbPlaceholder() {
        var icon = document.createElement('i');
        icon.className = 'bi bi-bag cb-product-placeholder';
        icon.setAttribute('aria-hidden', 'true');
        return icon;
    }

    // Tạo thẻ sản phẩm bằng createElement/textContent (an toàn XSS)
    function createProductCard(product) {
        var card = document.createElement('div');
        card.className = 'cb-product-card';

        // Khung ảnh sản phẩm
        var thumb = document.createElement('div');
        thumb.className = 'cb-product-thumb';

        if (isSafeRelativeUrl(product.anhUrl)) {
            var img = document.createElement('img');
            img.className = 'cb-product-img';
            img.src = product.anhUrl;
            img.alt = product.tenTui;
            img.loading = 'lazy';
            img.addEventListener('error', function () {
                clearChildren(thumb);
                thumb.appendChild(createThumbPlaceholder());
            });
            thumb.appendChild(img);
        } else {
            thumb.appendChild(createThumbPlaceholder());
        }

        // Khung thông tin sản phẩm
        var info = document.createElement('div');
        info.className = 'cb-product-info';

        var nameEl = document.createElement('div');
        nameEl.className = 'cb-product-name';
        nameEl.textContent = product.tenTui;
        info.appendChild(nameEl);

        // Giá hiện tại và giá gốc khi giảm giá
        var pricesEl = document.createElement('div');
        pricesEl.className = 'cb-product-prices';

        var currentPriceEl = document.createElement('span');
        currentPriceEl.className = product.dangGiam
            ? 'cb-price-current is-sale'
            : 'cb-price-current';
        currentPriceEl.textContent = formatCurrency(product.donGia);
        pricesEl.appendChild(currentPriceEl);

        if (product.dangGiam && product.giaGoc > product.donGia) {
            var originalPriceEl = document.createElement('span');
            originalPriceEl.className = 'cb-price-original';
            originalPriceEl.textContent = formatCurrency(product.giaGoc);
            pricesEl.appendChild(originalPriceEl);
        }
        info.appendChild(pricesEl);

        // Nhãn giảm giá / hết hàng và nút Xem chi tiết
        var footerEl = document.createElement('div');
        footerEl.className = 'cb-product-footer';

        var badgesEl = document.createElement('div');
        badgesEl.className = 'cb-product-badges';

        if (product.dangGiam && product.phanTramGiam > 0) {
            var saleBadge = document.createElement('span');
            saleBadge.className = 'cb-badge cb-badge-sale';
            saleBadge.textContent = '-' + product.phanTramGiam + '%';
            badgesEl.appendChild(saleBadge);
        }

        if (product.conHang === false) {
            var outBadge = document.createElement('span');
            outBadge.className = 'cb-badge cb-badge-out';
            outBadge.textContent = 'Hết hàng';
            badgesEl.appendChild(outBadge);
        }

        footerEl.appendChild(badgesEl);

        if (isSafeRelativeUrl(product.linkChiTiet)) {
            var linkEl = document.createElement('a');
            linkEl.className = 'cb-product-link';
            linkEl.href = product.linkChiTiet;
            linkEl.textContent = 'Xem chi tiết';
            footerEl.appendChild(linkEl);
        }

        if (badgesEl.childNodes.length > 0 || footerEl.childNodes.length > 1) {
            info.appendChild(footerEl);
        }

        card.appendChild(thumb);
        card.appendChild(info);
        return card;
    }

    function initChatbot() {
        if (!document.body || document.getElementById('cbChatbotRoot')) return;

        var history = loadHistory();
        var isOpen = false;
        var isLoading = false;
        var isHandingOff = false;
        var typingNode = null;
        var chipButtons = [];
        var retryButtons = [];
        var handoffButtons = [];

        // Khởi tạo toàn bộ cây DOM bằng createElement
        var root = document.createElement('div');
        root.id = 'cbChatbotRoot';
        root.className = 'cb-root';

        // Cửa sổ chat
        var chatWindow = document.createElement('section');
        chatWindow.id = 'cbChatWindow';
        chatWindow.className = 'cb-window';
        chatWindow.setAttribute('role', 'dialog');
        chatWindow.setAttribute('aria-label', 'Trợ lý tư vấn túi');
        chatWindow.setAttribute('aria-hidden', 'true');

        // Header cửa sổ chat
        var header = document.createElement('div');
        header.className = 'cb-header';

        var headerInfo = document.createElement('div');
        headerInfo.className = 'cb-header-info';

        var avatar = document.createElement('div');
        avatar.className = 'cb-header-avatar';
        var avatarIcon = document.createElement('i');
        avatarIcon.className = 'bi bi-bag-heart-fill';
        avatarIcon.setAttribute('aria-hidden', 'true');
        avatar.appendChild(avatarIcon);

        var headerText = document.createElement('div');
        headerText.className = 'cb-header-text';

        var title = document.createElement('h2');
        title.className = 'cb-title';
        title.textContent = 'Trợ lý tư vấn túi';

        var subtitle = document.createElement('p');
        subtitle.className = 'cb-subtitle';
        subtitle.textContent = 'Basau Bags • Gợi ý mẫu phù hợp';

        headerText.appendChild(title);
        headerText.appendChild(subtitle);
        headerInfo.appendChild(avatar);
        headerInfo.appendChild(headerText);

        var headerActions = document.createElement('div');
        headerActions.className = 'cb-header-actions';

        var clearBtn = document.createElement('button');
        clearBtn.type = 'button';
        clearBtn.className = 'cb-clear-btn';
        clearBtn.setAttribute('aria-label', 'Xóa hội thoại');
        clearBtn.title = 'Xóa hội thoại';
        var clearIcon = document.createElement('i');
        clearIcon.className = 'bi bi-trash3';
        clearIcon.setAttribute('aria-hidden', 'true');
        var clearLabel = document.createElement('span');
        clearLabel.textContent = 'Xóa hội thoại';
        clearBtn.appendChild(clearIcon);
        clearBtn.appendChild(clearLabel);

        var closeBtn = document.createElement('button');
        closeBtn.type = 'button';
        closeBtn.className = 'cb-close-btn';
        closeBtn.setAttribute('aria-label', 'Đóng khung chat');
        closeBtn.title = 'Đóng';
        var closeIcon = document.createElement('i');
        closeIcon.className = 'bi bi-x-lg';
        closeIcon.setAttribute('aria-hidden', 'true');
        closeBtn.appendChild(closeIcon);

        headerActions.appendChild(clearBtn);
        headerActions.appendChild(closeBtn);
        header.appendChild(headerInfo);
        header.appendChild(headerActions);

        // Vùng tin nhắn cuộn
        var messagesEl = document.createElement('div');
        messagesEl.className = 'cb-messages';
        messagesEl.setAttribute('role', 'log');
        messagesEl.setAttribute('aria-live', 'polite');
        messagesEl.setAttribute('aria-relevant', 'additions');

        // Khu vực nhập tin nhắn
        var footer = document.createElement('div');
        footer.className = 'cb-footer';

        var form = document.createElement('form');
        form.className = 'cb-form';
        form.setAttribute('novalidate', 'novalidate');

        var input = document.createElement('textarea');
        input.className = 'cb-input';
        input.rows = 1;
        input.maxLength = MAX_MESSAGE_LENGTH;
        input.placeholder = 'Nhập nhu cầu tìm túi của bạn...';
        input.setAttribute('aria-label', 'Nhập tin nhắn tư vấn túi');

        var sendBtn = document.createElement('button');
        sendBtn.type = 'submit';
        sendBtn.className = 'cb-send-btn';
        sendBtn.setAttribute('aria-label', 'Gửi tin nhắn');
        var sendIcon = document.createElement('i');
        sendIcon.className = 'bi bi-send-fill';
        sendIcon.setAttribute('aria-hidden', 'true');
        var sendLabel = document.createElement('span');
        sendLabel.textContent = 'Gửi';
        sendBtn.appendChild(sendIcon);
        sendBtn.appendChild(sendLabel);

        form.appendChild(input);
        form.appendChild(sendBtn);

        var metaBar = document.createElement('div');
        metaBar.className = 'cb-meta-bar';

        var hintEl = document.createElement('span');
        hintEl.className = 'cb-hint';
        hintEl.textContent = 'Enter để gửi • Shift+Enter xuống dòng';

        var counterEl = document.createElement('span');
        counterEl.className = 'cb-counter';
        counterEl.textContent = '0/' + MAX_MESSAGE_LENGTH;

        metaBar.appendChild(hintEl);
        metaBar.appendChild(counterEl);

        footer.appendChild(form);
        footer.appendChild(metaBar);

        chatWindow.appendChild(header);
        chatWindow.appendChild(messagesEl);
        chatWindow.appendChild(footer);

        // Nút tròn nổi mở/đóng ở góc dưới bên phải
        var fabBtn = document.createElement('button');
        fabBtn.type = 'button';
        fabBtn.className = 'cb-fab';
        fabBtn.setAttribute('aria-label', 'Mở trợ lý tư vấn túi');
        fabBtn.setAttribute('aria-expanded', 'false');
        fabBtn.setAttribute('aria-controls', 'cbChatWindow');

        var fabIcon = document.createElement('i');
        fabIcon.className = 'bi bi-chat-dots-fill';
        fabIcon.setAttribute('aria-hidden', 'true');
        fabBtn.appendChild(fabIcon);

        root.appendChild(chatWindow);
        root.appendChild(fabBtn);
        document.body.appendChild(root);

        function scrollToBottom() {
            messagesEl.scrollTop = messagesEl.scrollHeight;
        }

        function updateCounterAndResize() {
            var len = input.value.length;
            counterEl.textContent = len + '/' + MAX_MESSAGE_LENGTH;
            if (len >= MAX_MESSAGE_LENGTH - 50) {
                counterEl.classList.add('is-near-limit');
            } else {
                counterEl.classList.remove('is-near-limit');
            }

            input.style.height = 'auto';
            var nextHeight = Math.min(input.scrollHeight, 96);
            input.style.height = (nextHeight > 38 ? nextHeight : 38) + 'px';
        }

        function setLoadingState(loading) {
            isLoading = loading;
            input.disabled = loading;
            sendBtn.disabled = loading;
            clearBtn.disabled = loading;
            for (var i = 0; i < chipButtons.length; i++) {
                chipButtons[i].disabled = loading;
            }
            for (var j = 0; j < retryButtons.length; j++) {
                retryButtons[j].disabled = loading;
            }
        }

        // Ẩn các chip gợi ý cũ khi có tin nhắn mới để tránh rối khung chat
        function clearActiveSuggestions() {
            var oldWraps = messagesEl.querySelectorAll('.cb-chips-dynamic');
            for (var i = 0; i < oldWraps.length; i++) {
                if (oldWraps[i].parentNode) {
                    oldWraps[i].parentNode.removeChild(oldWraps[i]);
                }
            }
            chipButtons = [];
        }

        function setHandoffBusy(busy, activeBtn) {
            isHandingOff = busy;
            for (var i = 0; i < handoffButtons.length; i++) {
                var btn = handoffButtons[i];
                btn.disabled = busy;
                if (busy && btn === activeBtn) {
                    btn.classList.add('is-loading');
                    btn.setAttribute('aria-busy', 'true');
                    renderStaffButtonContent(btn, 'Đang chuyển...', 'bi-hourglass-split');
                } else if (!busy) {
                    btn.classList.remove('is-loading');
                    btn.removeAttribute('aria-busy');
                    renderStaffButtonContent(btn, 'Chat với nhân viên', 'bi-headset');
                }
            }
        }

        function renderStaffButtonContent(btn, label, iconClass) {
            clearChildren(btn);
            var icon = document.createElement('i');
            icon.className = 'bi ' + iconClass;
            icon.setAttribute('aria-hidden', 'true');
            var textNode = document.createElement('span');
            textNode.textContent = label;
            btn.appendChild(icon);
            btn.appendChild(textNode);
        }

        // Gửi ngữ cảnh 6 lượt gần nhất sang nhân viên qua POST /api/chat/handoff rồi mở tab Nhân viên
        async function requestStaffHandoff(triggerBtn) {
            if (isHandingOff) return;
            if (!IS_AUTHENTICATED) {
                appendLoginPrompt();
                return;
            }
            if (!window.BasauSupportChat) {
                appendErrorMessage('Tính năng chat với nhân viên chưa sẵn sàng. Bạn vui lòng tải lại trang và thử lại.');
                return;
            }

            setHandoffBusy(true, triggerBtn);

            var controller = typeof AbortController !== 'undefined' ? new AbortController() : null;
            var timeoutId = null;
            if (controller) {
                timeoutId = setTimeout(function () {
                    controller.abort();
                }, HANDOFF_TIMEOUT_MS);
            }

            try {
                var fetchOptions = {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'RequestVerificationToken': CSRF_TOKEN
                    },
                    credentials: 'same-origin',
                    body: JSON.stringify({
                        history: buildHistoryPayload(history)
                    })
                };
                if (controller) {
                    fetchOptions.signal = controller.signal;
                }

                var response = await fetch(HANDOFF_API_URL, fetchOptions);
                var data = null;
                try {
                    var bodyText = await response.text();
                    if (bodyText) {
                        data = JSON.parse(bodyText);
                    }
                } catch (_) {
                    data = null;
                }

                if (response.status === 401) {
                    appendLoginPrompt();
                    return;
                }

                if (response.status === 429) {
                    var rateErr = data && typeof data.error === 'string' && data.error.trim()
                        ? data.error.trim()
                        : HANDOFF_RATE_LIMIT_MESSAGE;
                    appendErrorMessage(rateErr);
                    return;
                }

                if (!response.ok || (data && data.ok === false)) {
                    var serverErr = data && typeof data.error === 'string' && data.error.trim()
                        ? data.error.trim()
                        : 'Không thể chuyển cuộc trò chuyện sang nhân viên lúc này. Bạn vui lòng thử lại hoặc mở tab Nhân viên phía trên.';
                    appendErrorMessage(serverErr);
                    return;
                }

                // Thành công (kể cả { ok: true, duplicate: true }): mở tab Nhân viên và tải lại lịch sử
                window.BasauSupportChat.open();
            } catch (err) {
                if (err && err.name === 'AbortError') {
                    appendErrorMessage('Yêu cầu chuyển nhân viên mất quá nhiều thời gian. Bạn vui lòng thử lại nhé.');
                } else {
                    appendErrorMessage('Không thể kết nối tới máy chủ để chuyển nhân viên. Vui lòng kiểm tra mạng và thử lại.');
                }
            } finally {
                if (timeoutId !== null) {
                    clearTimeout(timeoutId);
                }
                setHandoffBusy(false, null);
            }
        }

        function createSuggestionChips(suggestions) {
            var chipsWrap = document.createElement('div');
            chipsWrap.className = 'cb-chips cb-chips-dynamic';

            for (var i = 0; i < suggestions.length; i++) {
                (function (suggestionText) {
                    var chip = document.createElement('button');
                    chip.type = 'button';
                    chip.className = 'cb-chip';
                    chip.textContent = suggestionText;
                    chip.disabled = isLoading;
                    chip.addEventListener('click', function () {
                        if (!isLoading) {
                            sendMessage(suggestionText);
                        }
                    });
                    chipButtons.push(chip);
                    chipsWrap.appendChild(chip);
                })(suggestions[i]);
            }

            return chipsWrap;
        }

        function showTypingIndicator() {
            removeTypingIndicator();

            var wrapper = document.createElement('div');
            wrapper.className = 'cb-msg cb-msg-assistant';

            var indicator = document.createElement('div');
            indicator.className = 'cb-typing';

            var dots = document.createElement('span');
            dots.className = 'cb-typing-dots';
            dots.setAttribute('aria-hidden', 'true');
            for (var i = 0; i < 3; i++) {
                dots.appendChild(document.createElement('span'));
            }

            var label = document.createElement('span');
            label.textContent = 'Đang trả lời…';

            indicator.appendChild(dots);
            indicator.appendChild(label);
            wrapper.appendChild(indicator);

            typingNode = wrapper;
            messagesEl.appendChild(wrapper);
            scrollToBottom();
        }

        function removeTypingIndicator() {
            if (typingNode && typingNode.parentNode) {
                typingNode.parentNode.removeChild(typingNode);
            }
            typingNode = null;
        }

        function appendUserMessage(text) {
            var wrapper = document.createElement('div');
            wrapper.className = 'cb-msg cb-msg-user';

            var bubble = document.createElement('div');
            bubble.className = 'cb-bubble';
            bubble.textContent = text;

            wrapper.appendChild(bubble);
            messagesEl.appendChild(wrapper);
            scrollToBottom();
        }

        function appendAssistantMessage(text, source, products, offerStaff, links, suggestions, showSuggestions) {
            var normalizedSource = normalizeSource(source);
            var wrapper = document.createElement('div');
            wrapper.className = 'cb-msg cb-msg-assistant' + (normalizedSource === 'business' ? ' cb-msg-business' : '');

            // Nhãn tinh gọn phân biệt câu trả lời đọc trực tiếp từ dữ liệu hệ thống cửa hàng (không hiện cho guard/llm)
            if (normalizedSource === 'business') {
                var sourceBadge = document.createElement('div');
                sourceBadge.className = 'cb-source-badge cb-source-business';
                var badgeIcon = document.createElement('i');
                badgeIcon.className = 'bi bi-patch-check-fill';
                badgeIcon.setAttribute('aria-hidden', 'true');
                var badgeText = document.createElement('span');
                badgeText.textContent = BUSINESS_BADGE_TEXT;
                sourceBadge.appendChild(badgeIcon);
                sourceBadge.appendChild(badgeText);
                wrapper.appendChild(sourceBadge);
            }

            var bubble = document.createElement('div');
            bubble.className = 'cb-bubble';
            bubble.textContent = text;
            wrapper.appendChild(bubble);

            // Hiện thông báo nhỏ khi backend dùng chế độ gợi ý nhanh dự phòng
            if (normalizedSource === 'fallback') {
                var fallbackEl = document.createElement('div');
                fallbackEl.className = 'cb-fallback-note';
                var infoIcon = document.createElement('i');
                infoIcon.className = 'bi bi-info-circle';
                infoIcon.setAttribute('aria-hidden', 'true');
                var fallbackText = document.createElement('span');
                fallbackText.textContent = FALLBACK_NOTICE;
                fallbackEl.appendChild(infoIcon);
                fallbackEl.appendChild(fallbackText);
                wrapper.appendChild(fallbackEl);
            }

            // Hiển thị danh sách thẻ sản phẩm gợi ý nếu có
            var safeProducts = sanitizeProducts(products);
            if (safeProducts.length > 0) {
                var listEl = document.createElement('div');
                listEl.className = 'cb-products';
                for (var i = 0; i < safeProducts.length; i++) {
                    listEl.appendChild(createProductCard(safeProducts[i]));
                }
                wrapper.appendChild(listEl);
            }

            // Hiển thị các liên kết nội bộ an toàn (tối đa 3, mở cùng tab)
            var safeLinks = sanitizeLinks(links);
            if (safeLinks.length > 0) {
                var linksEl = document.createElement('div');
                linksEl.className = 'cb-links';
                for (var j = 0; j < safeLinks.length; j++) {
                    var linkItem = safeLinks[j];
                    var linkEl = document.createElement('a');
                    linkEl.className = 'cb-link-btn';
                    linkEl.href = linkItem.url;
                    var linkLabel = document.createElement('span');
                    linkLabel.textContent = linkItem.label;
                    var linkIcon = document.createElement('i');
                    linkIcon.className = 'bi bi-arrow-right-short';
                    linkIcon.setAttribute('aria-hidden', 'true');
                    linkEl.appendChild(linkLabel);
                    linkEl.appendChild(linkIcon);
                    linksEl.appendChild(linkEl);
                }
                wrapper.appendChild(linksEl);
            }

            // Chuyển sang nhân viên thật kèm ngữ cảnh hội thoại (chỉ khách đã đăng nhập)
            var canOpenStaff = Boolean(window.BasauSupportChat || (IS_AUTHENTICATED && !IS_STAFF));
            if (offerStaff && canOpenStaff) {
                var staffBtn = document.createElement('button');
                staffBtn.type = 'button';
                staffBtn.className = 'cb-chip cb-staff-offer';
                renderStaffButtonContent(staffBtn, 'Chat với nhân viên', 'bi-headset');
                staffBtn.disabled = isHandingOff;
                staffBtn.addEventListener('click', function () {
                    requestStaffHandoff(staffBtn);
                });
                handoffButtons.push(staffBtn);
                wrapper.appendChild(staffBtn);
            }

            // Hiển thị chip gợi ý bấm nhanh cho tin nhắn mới nhất (tối đa 4)
            var safeSuggestions = showSuggestions !== false ? sanitizeSuggestions(suggestions) : [];
            if (safeSuggestions.length > 0) {
                clearActiveSuggestions();
                wrapper.appendChild(createSuggestionChips(safeSuggestions));
            }

            messagesEl.appendChild(wrapper);
            scrollToBottom();
        }

        function appendErrorMessage(text, retryText) {
            var wrapper = document.createElement('div');
            wrapper.className = 'cb-msg cb-msg-assistant cb-msg-error';

            var bubble = document.createElement('div');
            bubble.className = 'cb-bubble';
            bubble.textContent = text;
            wrapper.appendChild(bubble);

            if (typeof retryText === 'string' && retryText.trim()) {
                var retryBtn = document.createElement('button');
                retryBtn.type = 'button';
                retryBtn.className = 'cb-retry-btn';
                var retryIcon = document.createElement('i');
                retryIcon.className = 'bi bi-arrow-clockwise';
                retryIcon.setAttribute('aria-hidden', 'true');
                var retryLabel = document.createElement('span');
                retryLabel.textContent = 'Thử lại';
                retryBtn.appendChild(retryIcon);
                retryBtn.appendChild(retryLabel);
                retryBtn.disabled = isLoading;
                retryBtn.addEventListener('click', function () {
                    if (isLoading) return;
                    if (wrapper.parentNode) {
                        wrapper.parentNode.removeChild(wrapper);
                    }
                    sendMessage(retryText, { skipAppendUser: true });
                });
                retryButtons.push(retryBtn);
                wrapper.appendChild(retryBtn);
            }

            messagesEl.appendChild(wrapper);
            scrollToBottom();
        }

        // Hiển thị lời chào ban đầu; chỉ hiện chip gợi ý mở đầu khi đã đăng nhập và chưa có lịch sử
        function appendWelcomeBlock(showOpeningChips) {
            var wrapper = document.createElement('div');
            wrapper.className = 'cb-msg cb-msg-assistant';

            var bubble = document.createElement('div');
            bubble.className = 'cb-bubble';
            bubble.textContent = IS_AUTHENTICATED ? WELCOME_MESSAGE : WELCOME_GUEST_MESSAGE;
            wrapper.appendChild(bubble);

            if (IS_AUTHENTICATED && showOpeningChips) {
                wrapper.appendChild(createSuggestionChips(QUICK_SUGGESTIONS));
            }

            messagesEl.appendChild(wrapper);

            if (!IS_AUTHENTICATED) {
                appendLoginPrompt();
            }
        }

        // Vẽ lại toàn bộ vùng tin nhắn (lời chào + lịch sử đã lưu)
        function renderConversation() {
            clearChildren(messagesEl);
            chipButtons = [];
            retryButtons = [];
            handoffButtons = [];

            appendWelcomeBlock(history.length === 0);

            for (var i = 0; i < history.length; i++) {
                var entry = history[i];
                var isLastEntry = i === history.length - 1;
                if (entry.role === 'user') {
                    appendUserMessage(entry.content);
                } else if (entry.role === 'assistant') {
                    appendAssistantMessage(
                        entry.content,
                        entry.source,
                        entry.products,
                        entry.offerStaff,
                        entry.links,
                        entry.suggestions,
                        isLastEntry
                    );
                }
            }

            scrollToBottom();
        }

        function setOpen(nextOpen) {
            isOpen = Boolean(nextOpen);
            if (isOpen) {
                root.classList.add('is-open');
                chatWindow.setAttribute('aria-hidden', 'false');
                fabBtn.setAttribute('aria-expanded', 'true');
                fabBtn.setAttribute('aria-label', 'Đóng trợ lý tư vấn túi');
                fabIcon.className = 'bi bi-x-lg';
                scrollToBottom();
                if (!isLoading) {
                    input.focus();
                }
            } else {
                root.classList.remove('is-open');
                chatWindow.setAttribute('aria-hidden', 'true');
                fabBtn.setAttribute('aria-expanded', 'false');
                fabBtn.setAttribute('aria-label', 'Mở trợ lý tư vấn túi');
                fabIcon.className = 'bi bi-chat-dots-fill';
            }
            // báo cho tab "Nhân viên" (support-chat.js) biết khung chat đóng/mở để đánh dấu tin đã đọc
            document.dispatchEvent(new CustomEvent('cb:toggle', { detail: { open: isOpen } }));
        }

        // lời mời đăng nhập (kèm liên kết), dùng cho khách chưa đăng nhập hoặc phiên đã hết hạn (HTTP 401)
        function appendLoginPrompt() {
            var wrapper = document.createElement('div');
            wrapper.className = 'cb-msg cb-msg-assistant';

            var bubble = document.createElement('div');
            bubble.className = 'cb-bubble';
            bubble.appendChild(document.createTextNode(LOGIN_REQUIRED_MESSAGE + ' '));

            var loginUrl = isSafeRelativeUrl(LOGIN_URL) ? LOGIN_URL : '/Account/Login';
            var link = document.createElement('a');
            link.href = loginUrl;
            link.textContent = 'Đăng nhập ngay';
            link.style.fontWeight = '600';
            bubble.appendChild(link);

            wrapper.appendChild(bubble);
            messagesEl.appendChild(wrapper);
            scrollToBottom();
        }

        // Gửi tin nhắn đến POST /api/chat kèm timeout 30 giây
        async function sendMessage(rawText, options) {
            if (isLoading) return;

            // chưa đăng nhập: không gọi API, giữ nguyên nội dung đã gõ để khách đăng nhập rồi gửi lại
            if (!IS_AUTHENTICATED) {
                appendLoginPrompt();
                return;
            }

            var text = typeof rawText === 'string'
                ? rawText.trim().slice(0, MAX_MESSAGE_LENGTH)
                : '';
            if (!text) return;

            var skipAppendUser = Boolean(options && options.skipAppendUser);

            // Lấy tối đa 6 tin gần nhất trước lượt hiện tại để gửi làm history
            var historyPayload = buildHistoryPayload(history);

            clearActiveSuggestions();
            if (!skipAppendUser) {
                appendUserMessage(text);
                input.value = '';
                updateCounterAndResize();
            }

            setLoadingState(true);
            showTypingIndicator();

            var controller = typeof AbortController !== 'undefined' ? new AbortController() : null;
            var timeoutId = null;
            if (controller) {
                timeoutId = setTimeout(function () {
                    controller.abort();
                }, REQUEST_TIMEOUT_MS);
            }

            try {
                var fetchOptions = {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': CSRF_TOKEN },
                    credentials: 'same-origin',
                    body: JSON.stringify({
                        message: text,
                        history: historyPayload
                    })
                };

                if (controller) {
                    fetchOptions.signal = controller.signal;
                }

                var response = await fetch(API_URL, fetchOptions);

                // Đọc và parse JSON an toàn phòng trường hợp server trả HTML/rỗng
                var data = null;
                try {
                    var bodyText = await response.text();
                    if (bodyText) {
                        data = JSON.parse(bodyText);
                    }
                } catch (_) {
                    data = null;
                }

                removeTypingIndicator();

                if (response.status === 401) {
                    appendLoginPrompt();
                    return;
                }

                if (response.status === 429) {
                    var rateErr = data && typeof data.error === 'string' && data.error.trim()
                        ? data.error.trim()
                        : RATE_LIMIT_MESSAGE;
                    appendErrorMessage(rateErr);
                    return;
                }

                if (!response.ok) {
                    var serverErr = data && typeof data.error === 'string' && data.error.trim()
                        ? data.error.trim()
                        : '';
                    if (serverErr) {
                        appendErrorMessage(serverErr, response.status >= 500 ? text : null);
                    } else if (response.status >= 500) {
                        appendErrorMessage('Hệ thống tư vấn đang tạm bận. Bạn vui lòng thử lại sau ít phút nhé.', text);
                    } else {
                        appendErrorMessage('Yêu cầu chưa thể xử lý lúc này. Bạn vui lòng kiểm tra lại và thử lại nhé.');
                    }
                    return;
                }

                var safeData = data && typeof data === 'object' ? data : {};
                var products = sanitizeProducts(safeData.products);
                var links = sanitizeLinks(safeData.links);
                var suggestions = sanitizeSuggestions(safeData.suggestions);
                var source = normalizeSource(safeData.source);
                var replyText = typeof safeData.reply === 'string' ? safeData.reply.trim() : '';

                if (!replyText) {
                    if (products.length > 0) {
                        replyText = 'Mình gợi ý một số mẫu túi phù hợp cho bạn:';
                    } else if (links.length > 0) {
                        replyText = 'Bạn có thể xem nhanh thông tin qua liên kết bên dưới:';
                    } else {
                        replyText = 'Xin lỗi, mình chưa nhận được nội dung trả lời phù hợp. Bạn vui lòng thử lại nhé.';
                    }
                }

                var hasExplicitOffer = typeof safeData.offerStaff === 'boolean';
                var shouldOfferStaff = hasExplicitOffer
                    ? (safeData.offerStaff || source === 'fallback')
                    : (source === 'fallback' || WANTS_HUMAN.test(text));

                // Cập nhật lịch sử trước khi render để nút chuyển nhân viên gửi đủ lượt mới nhất
                history.push({ role: 'user', content: text });
                history.push({
                    role: 'assistant',
                    content: replyText,
                    source: source,
                    products: products,
                    links: links,
                    suggestions: suggestions,
                    offerStaff: shouldOfferStaff
                });
                history = history.slice(-MAX_HISTORY);
                saveHistory(history);

                appendAssistantMessage(replyText, source, products, shouldOfferStaff, links, suggestions, true);
            } catch (err) {
                removeTypingIndicator();
                if (err && err.name === 'AbortError') {
                    appendErrorMessage('Yêu cầu mất quá nhiều thời gian (quá 30 giây). Bạn vui lòng thử lại nhé.', text);
                } else {
                    appendErrorMessage('Không thể kết nối tới máy chủ. Vui lòng kiểm tra kết nối mạng và thử lại.', text);
                }
            } finally {
                if (timeoutId !== null) {
                    clearTimeout(timeoutId);
                }
                setLoadingState(false);
                if (isOpen) {
                    input.focus();
                }
            }
        }

        // Gắn sự kiện tương tác
        fabBtn.addEventListener('click', function () {
            setOpen(!isOpen);
        });

        closeBtn.addEventListener('click', function () {
            setOpen(false);
            fabBtn.focus();
        });

        clearBtn.addEventListener('click', function () {
            if (isLoading) return;
            history = [];
            clearHistoryStorage();
            renderConversation();
            if (isOpen) {
                input.focus();
            }
        });

        input.addEventListener('input', updateCounterAndResize);

        input.addEventListener('keydown', function (e) {
            if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) {
                e.preventDefault();
                if (!isLoading) {
                    sendMessage(input.value);
                }
            }
        });

        form.addEventListener('submit', function (e) {
            e.preventDefault();
            if (!isLoading) {
                sendMessage(input.value);
            }
        });

        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && isOpen) {
                setOpen(false);
                fabBtn.focus();
            }
        });

        renderConversation();
        updateCounterAndResize();

        // giao diện công khai cho support-chat.js (tab chat với nhân viên): dùng chung cửa sổ, tiêu đề và nút mở/đóng
        var api = {
            root: root,
            chatWindow: chatWindow,
            header: header,
            messagesEl: messagesEl,
            footer: footer,
            fabBtn: fabBtn,
            setOpen: setOpen,
            isOpen: function () { return isOpen; }
        };
        window.BasauChatbot = api;
        document.dispatchEvent(new CustomEvent('cb:ready', { detail: api }));
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initChatbot);
    } else {
        initChatbot();
    }
})();
