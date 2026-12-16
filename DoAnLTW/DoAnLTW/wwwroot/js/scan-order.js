(() => {
    const root = document.getElementById('scan-order');
    if (!root) return;
    const form = document.getElementById('scan-order-form');
    const input = document.getElementById('scan-order-code');
    const message = document.getElementById('scan-order-message');
    const startCamBtn = document.getElementById('scan-order-start-cam');
    const stopCamBtn = document.getElementById('scan-order-stop-cam');
    const pickFileBtn = document.getElementById('scan-order-pick-file');
    const fileInput = document.getElementById('scan-order-file');
    let busy = false;
    let cameraActive = false;
    let qrCode = null;
    let lastCameraCode = '';
    let lastCameraCodeAt = 0;
    let lastCameraRequestAt = 0;

    function setCameraUi(active) {
        cameraActive = active;
        if (startCamBtn) startCamBtn.classList.toggle('d-none', active);
        if (stopCamBtn) stopCamBtn.classList.toggle('d-none', !active);
    }

    function ensureQrCode() {
        if (typeof Html5Qrcode === 'undefined') {
            message.textContent = 'Không tải được thư viện quét QR. Bạn vẫn có thể nhập mã đơn.';
            return null;
        }
        if (!qrCode) {
            qrCode = new Html5Qrcode('scan-order-reader');
            window.scanOrderScanner = qrCode;
        }
        return qrCode;
    }

    async function stopCamera() {
        if (!qrCode || !cameraActive) {
            setCameraUi(false);
            return;
        }
        try {
            await qrCode.stop();
            qrCode.clear();
        } catch {
        }
        setCameraUi(false);
    }

    async function startCamera() {
        const instance = ensureQrCode();
        if (!instance || cameraActive) return;
        if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
            message.textContent = 'Trình duyệt chỉ cho phép mở camera trên HTTPS hoặc localhost. Bạn có thể chọn ảnh QR hoặc nhập mã đơn.';
            return;
        }
        message.textContent = 'Đang mở camera…';
        const config = { fps: 10, qrbox: { width: 250, height: 250 } };
        const onSuccess = decodedText => resolve(decodedText, true);
        try {
            await instance.start({ facingMode: 'environment' }, config, onSuccess, () => {});
            setCameraUi(true);
            message.textContent = 'Đang quét… Đưa mã QR đơn hàng vào khung hình.';
            return;
        } catch {
        }
        try {
            const cameras = await Html5Qrcode.getCameras();
            if (!cameras || cameras.length === 0) {
                message.textContent = 'Không tìm thấy camera trên thiết bị. Bạn có thể chọn ảnh QR hoặc nhập mã đơn.';
                return;
            }
            await instance.start(cameras[0].id, config, onSuccess, () => {});
            setCameraUi(true);
            message.textContent = 'Đang quét… Đưa mã QR đơn hàng vào khung hình.';
        } catch {
            setCameraUi(false);
            message.textContent = 'Không thể mở camera (chưa cấp quyền hoặc camera đang bận). Bạn có thể chọn ảnh QR hoặc nhập mã đơn.';
        }
    }

    async function resolve(raw, fromCamera = false) {
        if (busy || !raw || !raw.trim()) return;
        if (fromCamera) {
            const now = Date.now();
            const code = raw.trim();
            if ((code === lastCameraCode && now - lastCameraCodeAt < 3000) || now - lastCameraRequestAt < 1000) return;
            lastCameraCode = code;
            lastCameraCodeAt = now;
            lastCameraRequestAt = now;
        }
        busy = true;
        message.textContent = 'Đang kiểm tra mã đơn…';
        try {
            const body = new URLSearchParams({ raw });
            const response = await fetch(root.dataset.resolveUrl, {
                method: 'POST',
                headers: {
                    RequestVerificationToken: form.querySelector('[name="__RequestVerificationToken"]').value,
                    'Content-Type': 'application/x-www-form-urlencoded'
                },
                body
            });
            if (!response.ok) throw new Error('Không thể kiểm tra mã đơn.');
            const result = await response.json();
            if (result.found && result.url) {
                await stopCamera();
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

    if (startCamBtn) {
        startCamBtn.addEventListener('click', () => startCamera());
    }

    if (stopCamBtn) {
        stopCamBtn.addEventListener('click', async () => {
            await stopCamera();
            message.textContent = 'Đã tắt camera.';
        });
    }

    if (pickFileBtn && fileInput) {
        pickFileBtn.addEventListener('click', () => {
            fileInput.value = '';
            fileInput.click();
        });
        fileInput.addEventListener('change', async () => {
            const file = fileInput.files && fileInput.files[0];
            if (!file) return;
            const instance = ensureQrCode();
            if (!instance) return;
            await stopCamera();
            message.textContent = 'Đang đọc mã QR từ ảnh…';
            try {
                const decodedText = await instance.scanFile(file, true);
                await resolve(decodedText);
            } catch {
                message.textContent = 'Không đọc được mã QR từ ảnh đã chọn.';
            }
        });
    }

    window.addEventListener('pagehide', () => {
        if (qrCode && cameraActive) qrCode.stop().catch(() => {});
    });
})();
