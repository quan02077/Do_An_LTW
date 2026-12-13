// Đo nút bấm: dán nguyên file này vào console/`orca eval` trên trang cùng origin (vd http://localhost:5840).
// Gọi: await measureButtons(['/Cart','/Catalog'], [1280, 390])  -> mảng kết quả {url,width,total,sizes,bad,radii,buttons[]}
// Mỗi URL được nạp trong iframe đúng độ rộng (giả lập viewport), đo getBoundingClientRect/getComputedStyle mọi nút đang hiển thị.
window.measureButtons = async function (urls, widths) {
  const ALLOWED = [32, 44, 52];
  const SEL = 'button, .btn, .tf-button, input[type=submit], input[type=button], input[type=reset], a[role=button], .page-btn, .page-link, .brand-tab, [class*="-btn"]:not(.btn-close)';
  const out = [];  // h/w = px CSS (đã chia zoom của body nếu có)
  for (const w of widths) for (const url of urls) {
    const fr = document.createElement('iframe');
    fr.style.cssText = `position:fixed;left:0;top:0;width:${w}px;height:900px;border:0;background:#fff;z-index:99999`;
    document.body.appendChild(fr);
    // app chặn nhúng iframe (X-Frame-Options) nên nạp HTML bằng fetch rồi đưa vào srcdoc (cùng origin, script/CSS vẫn chạy)
    const html = await (await fetch(url, { credentials: 'same-origin' })).text();
    await new Promise(r => { fr.onload = r; fr.srcdoc = html.replace('<head>', '<head><base href="' + new URL(url, location.href).href + '">'); });
    await new Promise(r => setTimeout(r, 900));
    const d = fr.contentDocument, win = fr.contentWindow, seen = new Set(), rows = [];
    d.querySelectorAll(SEL).forEach(el => {
      if (seen.has(el)) return; seen.add(el);
      if (el.matches('.btn-close,.swal2-close,.navbar-toggler,[type=hidden],.nav-tabs .nav-link,.nav-pills .nav-link,.carousel-control-prev,.carousel-control-next,.carousel-indicators button')) return;
      const r0 = el.getBoundingClientRect(); if (r0.width < 2 || r0.height < 2) return;
      // Admin có body{zoom:90%} (custom.css): chia lại để ra kích thước THEO CSS (px bố cục), không phải px sau zoom
      const z = parseFloat(win.getComputedStyle(d.body).zoom) || 1;
      const r = { width: r0.width / z, height: r0.height / z };
      const cs = win.getComputedStyle(el); if (cs.visibility === 'hidden' || cs.display === 'none') return;
      if (el.closest('[hidden],.modal:not(.show),.offcanvas:not(.show),.dropdown-menu:not(.show),.d-none')) return;
      rows.push({ tag: el.tagName.toLowerCase(), cls: (el.getAttribute('class') || '').replace(/\s+/g, ' ').slice(0, 60),
        txt: (el.innerText || el.value || el.getAttribute('aria-label') || '').trim().replace(/\s+/g, ' ').slice(0, 24),
        w: Math.round(r.width * 10) / 10, h: Math.round(r.height * 10) / 10, radius: cs.borderTopLeftRadius,
        fs: cs.fontSize, ov: el.scrollWidth > el.clientWidth + 1 });
    });
    const sizes = {}; let bad = 0;
    rows.forEach(b => { sizes[b.h] = (sizes[b.h] || 0) + 1; if (!ALLOWED.includes(Math.round(b.h))) { bad++; b.bad = true; } });
    out.push({ url, width: w, total: rows.length, sizes, bad, radii: [...new Set(rows.map(b => b.radius))], overflow: rows.filter(b => b.ov).length, buttons: rows });
    fr.remove();
  }
  return out;
};
