document.addEventListener('DOMContentLoaded', function () {
    const mapElement = document.getElementById('map');
    if (!mapElement) return;

    const oDiaChi = document.querySelector('textarea[name*="DiaChi"], input[name*="DiaChi"]');
    const defaultPlaceholder = oDiaChi ? (oDiaChi.getAttribute('placeholder') || '') : '';
    const GEOCODE_TIMEOUT_MS = 6000;

    // Vùng thông báo nhẹ dưới bản đồ để báo lỗi mạng/timeout mà không làm gián đoạn việc nhập địa chỉ tay.
    const statusNote = document.createElement('div');
    statusNote.className = 'small text-muted mt-1';
    statusNote.setAttribute('role', 'status');
    statusNote.setAttribute('aria-live', 'polite');
    statusNote.hidden = true;
    mapElement.insertAdjacentElement('afterend', statusNote);

    function setMapStatus(message) {
        if (!message) {
            statusNote.textContent = '';
            statusNote.hidden = true;
            return;
        }
        statusNote.textContent = message;
        statusNote.hidden = false;
    }

    function readSavedCoords() {
        try {
            const lat = parseFloat(sessionStorage.getItem('lat'));
            const lng = parseFloat(sessionStorage.getItem('lng'));
            if (Number.isFinite(lat) && Number.isFinite(lng)) {
                return [lat, lng];
            }
        } catch (_) {
            // Bỏ qua nếu trình duyệt chặn sessionStorage.
        }
        return [10.7769, 106.7009];
    }

    function saveCoords(lat, lng) {
        try {
            sessionStorage.setItem('lat', String(lat));
            sessionStorage.setItem('lng', String(lng));
        } catch (_) {
            // Không chặn luồng chính nếu lưu sessionStorage thất bại.
        }
    }

    if (typeof window.L === 'undefined') {
        setMapStatus('Không tải được thư viện bản đồ, bạn vẫn có thể nhập địa chỉ trực tiếp.');
        return;
    }

    let map;
    let marker;
    try {
        const toaDo = readSavedCoords();
        map = L.map('map').setView(toaDo, 14);

        const tileLayer = L.tileLayer('/api/geo/tile/{z}/{x}/{y}.png', {
            minZoom: 5,
            maxZoom: 18,
            attribution: '&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener noreferrer">OpenStreetMap contributors</a>'
        });
        let tileNoticeShown = false;
        tileLayer.on('tileerror', function () {
            if (!tileNoticeShown) {
                tileNoticeShown = true;
                setMapStatus('Bản đồ chưa tải được ảnh nền (mạng yếu hoặc ngoại tuyến). Bạn vẫn có thể nhập địa chỉ trực tiếp.');
            }
        });
        tileLayer.on('tileload', function () {
            if (tileNoticeShown) {
                tileNoticeShown = false;
                setMapStatus('');
            }
        });
        tileLayer.addTo(map);

        marker = L.marker(toaDo, { draggable: true }).addTo(map);
    } catch (err) {
        console.warn('Không khởi tạo được bản đồ:', err);
        setMapStatus('Không khởi tạo được bản đồ, bạn vẫn có thể nhập địa chỉ trực tiếp.');
        return;
    }

    let geoTimer = null;
    let lastGeoAt = 0;
    let activeGeoController = null;

    function capNhatViTri(lat, lng, zoom = null) {
        if (!Number.isFinite(lat) || !Number.isFinite(lng)) return;
        saveCoords(lat, lng);

        try {
            marker.setLatLng([lat, lng]);
            if (zoom) map.setView([lat, lng], zoom);
        } catch (err) {
            console.warn('Lỗi cập nhật điểm đánh dấu bản đồ:', err);
        }

        if (oDiaChi) oDiaChi.placeholder = 'Đang lấy địa chỉ...';
        clearTimeout(geoTimer);
        if (activeGeoController) {
            activeGeoController.abort();
            activeGeoController = null;
        }

        const wait = Math.max(0, 1100 - (Date.now() - lastGeoAt));
        geoTimer = setTimeout(async () => {
            lastGeoAt = Date.now();
            const controller = new AbortController();
            activeGeoController = controller;
            let timedOut = false;
            const timeoutId = setTimeout(() => {
                timedOut = true;
                controller.abort();
            }, GEOCODE_TIMEOUT_MS);

            try {
                const url = `/api/geo/reverse?lat=${encodeURIComponent(lat)}&lon=${encodeURIComponent(lng)}`;
                const res = await fetch(url, { signal: controller.signal });
                if (!res.ok) {
                    let msg = 'Không tự lấy được địa chỉ từ bản đồ (mạng lỗi hoặc ngoại tuyến). Bạn vẫn có thể nhập địa chỉ trực tiếp.';
                    try {
                        const errData = await res.json();
                        if (errData && typeof errData.error === 'string' && errData.error.trim()) {
                            msg = errData.error.trim();
                        }
                    } catch (_) {}
                    if (controller !== activeGeoController) return;
                    setMapStatus(msg);
                    return;
                }
                const data = await res.json();
                if (controller !== activeGeoController) return;
                if (data && typeof data.display_name === 'string' && data.display_name.trim() && oDiaChi) {
                    oDiaChi.value = data.display_name.trim();
                    setMapStatus('');
                } else {
                    setMapStatus('Không tìm thấy tên địa chỉ tại điểm đã chọn, bạn có thể nhập địa chỉ trực tiếp.');
                }
            } catch (err) {
                if (err && err.name === 'AbortError' && !timedOut) return;
                console.warn('Lỗi lấy địa chỉ từ dịch vụ bản đồ:', err);
                setMapStatus('Không tự lấy được địa chỉ từ bản đồ (mạng lỗi hoặc quá thời gian). Bạn vẫn có thể nhập địa chỉ trực tiếp.');
            } finally {
                clearTimeout(timeoutId);
                if (activeGeoController === controller) {
                    activeGeoController = null;
                    if (oDiaChi) oDiaChi.placeholder = defaultPlaceholder;
                }
            }
        }, wait);
    }

    map.on('click', e => capNhatViTri(e.latlng.lat, e.latlng.lng));

    marker.on('dragend', () => {
        const pos = marker.getLatLng();
        capNhatViTri(pos.lat, pos.lng);
    });

    const btnGPS = document.getElementById('btnViTriHienTai');
    if (btnGPS) {
        btnGPS.onclick = () => {
            if (!navigator.geolocation) {
                setMapStatus('Trình duyệt không hỗ trợ định vị, bạn vui lòng nhập địa chỉ trực tiếp.');
                return;
            }

            try {
                navigator.geolocation.getCurrentPosition(
                    pos => capNhatViTri(pos.coords.latitude, pos.coords.longitude, 16),
                    () => setMapStatus('Không lấy được vị trí hiện tại. Bạn vẫn có thể nhập địa chỉ trực tiếp.'),
                    { timeout: 8000 }
                );
            } catch (err) {
                console.warn('Lỗi định vị:', err);
                setMapStatus('Không lấy được vị trí hiện tại. Bạn vẫn có thể nhập địa chỉ trực tiếp.');
            }
        };
    }
});
