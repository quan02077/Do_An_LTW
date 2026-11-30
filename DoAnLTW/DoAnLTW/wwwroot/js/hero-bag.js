// Hero trang chủ: túi lớn tách nền trượt qua lại. CSS lo chuyển động (theo thuộc tính data-pos của từng túi);
// file này chỉ tính data-pos, tự chuyển, kéo chuột/vuốt ngang, nút trước/sau, phím mũi tên và đổi chữ giới thiệu.
(function () {
    'use strict';

    var root = document.querySelector('.hb');
    if (!root) return;

    var stage = root.querySelector('.hb-stage');
    var items = Array.prototype.slice.call(root.querySelectorAll('.hb-item'));
    var text = root.querySelector('.hb-text');
    var title = root.querySelector('.hb-title');
    var desc = root.querySelector('.hb-desc');
    var btn = root.querySelector('.hb-btn');
    var counter = root.querySelector('.hb-counter');
    var prev = root.querySelector('[data-hb="prev"]');
    var next = root.querySelector('[data-hb="next"]');
    if (!stage || items.length === 0) return;

    var n = items.length;
    var AUTO_MS = 5000;
    var SWIPE_PX = 60;                  // kéo quá ngưỡng này thì đổi sang túi kế bên
    var reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    var index = 0;                      // túi đang ở giữa
    var timer = null;
    var hovering = false;
    var dragging = false;
    var startX = 0;
    var moved = 0;

    function pad(v) {
        return v < 10 ? '0' + v : String(v);
    }

    // vị trí tương đối so với túi ở giữa, quy về khoảng (-n/2, n/2]: 0 giữa, -1 trái, 1 phải, xa hơn thì ẩn ở hai phía
    function posOf(i) {
        var off = (((i - index) % n) + n) % n;
        if (off > n / 2) off -= n;
        if (off === 0) return '0';
        if (off === 1) return '1';
        if (off === -1) return '-1';
        return off > 0 ? 'far-right' : 'far-left';
    }

    function render() {
        items.forEach(function (el, i) {
            var p = posOf(i);
            el.setAttribute('data-pos', p);
            el.setAttribute('aria-hidden', p === '0' ? 'false' : 'true');
        });

        var d = items[index].dataset;
        if (title) title.textContent = d.title || '';
        if (desc) desc.textContent = d.desc || '';
        if (btn && d.href) btn.setAttribute('href', d.href);
        if (counter) counter.textContent = pad(index + 1) + ' / ' + pad(n);

        // chạy lại hiệu ứng chữ trượt vào (bỏ rồi gắn lại lớp, ép trình duyệt tính lại bố cục giữa hai lần)
        if (text && !reduceMotion) {
            text.classList.remove('is-swap');
            void text.offsetWidth;
            text.classList.add('is-swap');
        }
    }

    function go(delta) {
        index = (((index + delta) % n) + n) % n;
        render();
    }

    function toItem(target) {
        // đi theo đường ngắn nhất tới túi được chọn
        var diff = target - index;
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

    // rê chuột hoặc đang thao tác bàn phím trong hero thì dừng tự chuyển
    root.addEventListener('mouseenter', function () { hovering = true; stopAuto(); });
    root.addEventListener('mouseleave', function () { hovering = false; startAuto(); });
    root.addEventListener('focusin', function () { hovering = true; stopAuto(); });
    root.addEventListener('focusout', function () { hovering = false; startAuto(); });
    document.addEventListener('visibilitychange', function () {
        if (document.hidden) stopAuto(); else startAuto();
    });

    // kéo chuột hoặc vuốt ngang: túi chạy theo tay; thả ra quá ngưỡng thì sang túi kế bên, chưa quá thì trượt về chỗ cũ;
    // bấm (gần như không kéo) vào túi nhỏ ở hai bên thì chuyển tới túi đó
    stage.addEventListener('pointerdown', function (e) {
        if (e.pointerType === 'mouse' && e.button !== 0) return;
        dragging = true;
        moved = 0;
        startX = e.clientX;
        stage.classList.add('is-dragging');
        if (stage.setPointerCapture) stage.setPointerCapture(e.pointerId);
        stopAuto();
    });

    stage.addEventListener('pointermove', function (e) {
        if (!dragging) return;
        var dx = e.clientX - startX;
        moved = Math.max(moved, Math.abs(dx));
        stage.style.setProperty('--drag', dx + 'px');
    });

    function endDrag(e) {
        if (!dragging) return;
        dragging = false;
        stage.classList.remove('is-dragging');
        stage.style.setProperty('--drag', '0px');
        var dx = e.clientX - startX;

        if (moved < 6) {
            var item = e.target && e.target.closest ? e.target.closest('.hb-item') : null;
            if (item) toItem(items.indexOf(item));
        } else if (dx <= -SWIPE_PX) {
            go(1);
        } else if (dx >= SWIPE_PX) {
            go(-1);
        }
        startAuto();
    }

    stage.addEventListener('pointerup', endDrag);
    stage.addEventListener('pointercancel', endDrag);

    render();
    startAuto();
})();
