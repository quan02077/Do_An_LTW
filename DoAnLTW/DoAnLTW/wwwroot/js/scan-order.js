(() => {
    const root = document.getElementById('scan-order');
    if (!root) return;
    const form = document.getElementById('scan-order-form');
    const input = document.getElementById('scan-order-code');
    const message = document.getElementById('scan-order-message');
    let busy = false;

    async function resolve(raw) {
        if (busy || !raw.trim()) return;
        busy = true;
        message.textContent = 'Đang kiểm tra mã đơn…';
        try {
            const body = new URLSearchParams({ raw });
            const response = await fetch(root.dataset.resolveUrl, {
                method: 'POST',
                headers: { RequestVerificationToken: form.querySelector('[name="__RequestVerificationToken"]').value,
                           'Content-Type': 'application/x-www-form-urlencoded' },
                body
            });
            if (!response.ok) throw new Error('Không thể kiểm tra mã đơn.');
            const result = await response.json();
            if (result.found && result.url) {
                if (window.scanOrderScanner) window.scanOrderScanner.clear().catch(() => {});
                window.location.assign(result.url);
                return;
            }
            message.textContent = result.message || 'Không tìm thấy đơn';
        } catch (error) {
            message.textContent = error.message;
        }
        busy = false;
    }

    form.addEventListener('submit', event => {
        event.preventDefault();
        resolve(input.value);
    });
    if (typeof Html5QrcodeScanner === 'undefined') {
        message.textContent = 'Không tải được trình quét. Bạn vẫn có thể nhập mã đơn.';
        return;
    }
    const scanner = new Html5QrcodeScanner('scan-order-reader', { fps: 10, qrbox: 250 }, false);
    window.scanOrderScanner = scanner;
    scanner.render(decodedText => resolve(decodedText), () => {});
})();
