// Đăng nhập trong trình duyệt Orca: dán và gọi await dangNhap('minhquan','123456') (tài khoản demo trong DbInitializer; chỉ dùng ở môi trường dev)
window.dangNhap = async function (user, pass) {
  // đăng xuất đúng cách (POST + antiforgery lấy từ trang chủ) để đổi tài khoản được
  const home = new DOMParser().parseFromString(await (await fetch('/', { credentials: 'same-origin' })).text(), 'text/html');
  const lo = home.querySelector('form[action*="Logout"]');
  if (lo) await fetch('/Account/Logout', { method: 'POST', body: new FormData(lo), credentials: 'same-origin' });
  const html = await (await fetch('/Account/Login', { credentials: 'same-origin' })).text();
  const doc = new DOMParser().parseFromString(html, 'text/html');
  const form = doc.querySelector('form[action*="Login"], form[method=post]');
  const fd = new FormData(form);
  const names = [...form.querySelectorAll('input')].map(i => i.name);
  const uname = names.find(n => /user|tai|ten/i.test(n)), pname = names.find(n => /pass|mat/i.test(n));
  fd.set(uname, user); fd.set(pname, pass);
  const r = await fetch(form.getAttribute('action') || '/Account/Login', { method: 'POST', body: fd, credentials: 'same-origin', redirect: 'follow' });
  return r.status + ' ' + r.url;
};
