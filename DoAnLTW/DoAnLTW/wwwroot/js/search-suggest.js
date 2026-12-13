// Gợi ý tìm kiếm: combobox ARIA, mũi tên/Enter/Esc. Nội dung chèn bằng textContent (không innerHTML) nên an toàn XSS.
(function () {
    var input = document.querySelector('input[data-search-suggest]');
    if (!input) return;
    var list = document.createElement('ul');
    list.id = 'searchSuggestList'; list.setAttribute('role', 'listbox'); list.setAttribute('aria-label', 'Gợi ý sản phẩm');
    list.className = 'list-group position-absolute shadow-sm'; list.style.cssText = 'z-index:1050;min-width:320px;max-height:360px;overflow:auto;display:none';
    input.parentNode.style.position = 'relative'; input.parentNode.appendChild(list);
    input.setAttribute('role', 'combobox'); input.setAttribute('aria-autocomplete', 'list');
    input.setAttribute('aria-controls', list.id); input.setAttribute('aria-expanded', 'false'); input.setAttribute('autocomplete', 'off');
    var items = [], active = -1, timer = null, controller = null;
    function close() { list.style.display = 'none'; input.setAttribute('aria-expanded', 'false'); input.removeAttribute('aria-activedescendant'); active = -1; }
    function setActive(i) {
        active = i;
        items.forEach(function (li, idx) { li.setAttribute('aria-selected', idx === i ? 'true' : 'false'); li.classList.toggle('active', idx === i); });
        if (i >= 0) input.setAttribute('aria-activedescendant', items[i].id); else input.removeAttribute('aria-activedescendant');
    }
    function render(data) {
        list.textContent = ''; items = [];
        if (!data.length) { close(); return; }
        data.forEach(function (d, idx) {
            var li = document.createElement('li'); li.id = 'suggest-' + idx; li.setAttribute('role', 'option'); li.setAttribute('aria-selected', 'false');
            li.className = 'list-group-item list-group-item-action'; li.style.cursor = 'pointer';
            var a = document.createElement('a'); a.href = d.url; a.tabIndex = -1; a.className = 'text-decoration-none text-dark d-block';
            a.textContent = d.name + ' — ' + Number(d.price).toLocaleString('vi-VN') + ' ₫';
            li.appendChild(a); li.addEventListener('mousedown', function (e) { e.preventDefault(); window.location.href = d.url; });
            list.appendChild(li); items.push(li);
        });
        list.style.display = 'block'; input.setAttribute('aria-expanded', 'true');
    }
    input.addEventListener('input', function () {
        clearTimeout(timer);
        if (controller) controller.abort();
        var q = input.value.trim();
        if (q.length < 2) { close(); return; }
        timer = setTimeout(function () {
            controller = new AbortController();
            fetch('/api/search/suggest?q=' + encodeURIComponent(q), { signal: controller.signal, headers: { 'Accept': 'application/json' } })
                .then(function (r) { return r.ok ? r.json() : []; }).then(render).catch(function () { });
        }, 200);
    });
    input.addEventListener('keydown', function (e) {
        if (e.key === 'ArrowDown' && items.length) { e.preventDefault(); setActive((active + 1) % items.length); }
        else if (e.key === 'ArrowUp' && items.length) { e.preventDefault(); setActive((active - 1 + items.length) % items.length); }
        else if (e.key === 'Enter' && active >= 0) { e.preventDefault(); items[active].querySelector('a').click(); }
        else if (e.key === 'Escape' || e.key === 'Tab') { close(); }
    });
    input.addEventListener('blur', close);
    document.addEventListener('click', function (e) { if (e.target !== input) close(); });
})();
