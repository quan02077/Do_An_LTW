// Hero trang chủ: vòng 3D xoay các sản phẩm. CSS dựng hình 3D; file này chỉ đặt góc xoay (--ry), tự xoay, kéo chuột/vuốt,
// nút trước/sau, phím mũi tên và đổi chữ giới thiệu theo sản phẩm đang ở giữa.
(function () {
    'use strict';

    var root = document.querySelector('.rg');
    if (!root) return;

    var stage = root.querySelector('.rg-stage');
    var ring = root.querySelector('.rg-ring');
    var panels = Array.prototype.slice.call(root.querySelectorAll('.rg-panel'));
    var text = root.querySelector('.rg-text');
    var title = root.querySelector('.rg-title');
    var desc = root.querySelector('.rg-desc');
    var btn = root.querySelector('.rg-btn');
    var counter = root.querySelector('.rg-counter');
    var prev = root.querySelector('[data-rg="prev"]');
    var next = root.querySelector('[data-rg="next"]');
    if (!stage || !ring || panels.length === 0) return;

    var n = panels.length;
    var step = 360 / n;
    var AUTO_MS = 4500;
    var DRAG_DEG_PER_PX = 0.3;          // kéo 100px xoay khoảng 30 độ
    var reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    var index = 0;                      // số nguyên, có thể âm hoặc lớn hơn n (xoay liên tục không giật khi vòng lại)
    var timer = null;
    var hovering = false;
    var dragging = false;
    var startX = 0;
    var moved = 0;

    function frontIndex() {
        return ((index % n) + n) % n;
    }

    function pad(v) {
        return v < 10 ? '0' + v : String(v);
    }

    function render() {
        ring.style.setProperty('--ry', (-index * step) + 'deg');

        var f = frontIndex();
        panels.forEach(function (p, i) {
            p.classList.toggle('is-front', i === f);
            p.setAttribute('aria-hidden', i === f ? 'false' : 'true');
        });

        var d = panels[f].dataset;
        if (title) title.textContent = d.title || '';
        if (desc) desc.textContent = d.desc || '';
        if (btn && d.href) btn.setAttribute('href', d.href);
        if (counter) counter.textContent = pad(f + 1) + ' / ' + pad(n);

        // chạy lại hiệu ứng chữ trượt vào (bỏ rồi gắn lại lớp, ép trình duyệt tính lại bố cục giữa hai lần)
        if (text && !reduceMotion) {
            text.classList.remove('is-swap');
            void text.offsetWidth;
            text.classList.add('is-swap');
        }
    }

    function go(delta) {
        index += delta;
        render();
    }

    function toPanel(target) {
        // quay theo đường ngắn nhất tới tấm được chọn
        var diff = target - frontIndex();
        if (diff > n / 2) diff -= n;
        if (diff < -n / 2) diff += n;
        if (diff !== 0) go(diff);
    }

    function stopAuto() {
        if (timer) {
            clearInterval(timer);
            timer = null;
        }
    }

    function startAuto() {
        stopAuto();
        if (reduceMotion || hovering || dragging || document.hidden) return;
        timer = setInterval(function () { go(1); }, AUTO_MS);
    }

    // nút trước/sau và phím mũi tên
    if (prev) prev.addEventListener('click', function () { go(-1); startAuto(); });
    if (next) next.addEventListener('click', function () { go(1); startAuto(); });
    stage.addEventListener('keydown', function (e) {
        if (e.key === 'ArrowLeft') { e.preventDefault(); go(-1); startAuto(); }
        else if (e.key === 'ArrowRight') { e.preventDefault(); go(1); startAuto(); }
    });

    // rê chuột hoặc đang thao tác bàn phím trong hero thì dừng tự xoay
    root.addEventListener('mouseenter', function () { hovering = true; stopAuto(); });
    root.addEventListener('mouseleave', function () { hovering = false; startAuto(); });
    root.addEventListener('focusin', function () { hovering = true; stopAuto(); });
    root.addEventListener('focusout', function () { hovering = false; startAuto(); });
    document.addEventListener('visibilitychange', function () {
        if (document.hidden) stopAuto(); else startAuto();
    });

    // kéo chuột hoặc vuốt ngang để xoay; thả ra thì khớp vào tấm gần nhất; bấm (gần như không kéo) vào một tấm thì quay tới tấm đó
    stage.addEventListener('pointerdown', function (e) {
        if (e.pointerType === 'mouse' && e.button !== 0) return;
        dragging = true;
        moved = 0;
        startX = e.clientX;
        ring.classList.add('is-dragging');
        if (stage.setPointerCapture) stage.setPointerCapture(e.pointerId);
        stopAuto();
    });

    stage.addEventListener('pointermove', function (e) {
        if (!dragging) return;
        var dx = e.clientX - startX;
        moved = Math.max(moved, Math.abs(dx));
        ring.style.setProperty('--ry', (-index * step + dx * DRAG_DEG_PER_PX) + 'deg');
    });

    function endDrag(e) {
        if (!dragging) return;
        dragging = false;
        ring.classList.remove('is-dragging');
        var dx = e.clientX - startX;

        if (moved < 6) {
            // coi là bấm chứ không phải kéo
            var panel = e.target && e.target.closest ? e.target.closest('.rg-panel') : null;
            if (panel) {
                toPanel(panels.indexOf(panel));
            } else {
                render();
            }
        } else {
            index -= Math.round((dx * DRAG_DEG_PER_PX) / step);
            render();
        }
        startAuto();
    }

    stage.addEventListener('pointerup', endDrag);
    stage.addEventListener('pointercancel', endDrag);

    render();
    startAuto();
})();
