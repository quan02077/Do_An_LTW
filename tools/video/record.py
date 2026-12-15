"""Record the three real BaSau demo flows; credentials come from environment."""
import json
import os
from pathlib import Path
from playwright.sync_api import sync_playwright

OUT = Path(__file__).parent / "out"
BASE = "http://127.0.0.1:5088"


def login(browser, role):
    ctx = browser.new_context()
    p = ctx.new_page()
    p.goto(BASE + "/Account/Login")
    p.locator("[name=TenDangNhap]").fill(os.environ[f"BASAU_VIDEO_{role}_USER"])
    p.locator("[name=MatKhau]").fill(os.environ[f"BASAU_VIDEO_{role}_PASSWORD"])
    p.get_by_role("button", name="ĐĂNG NHẬP").click()
    p.wait_for_load_state("domcontentloaded")
    if "/Account/Login" in p.url: raise RuntimeError(f"{role} login failed")
    state = ctx.storage_state()
    ctx.close()
    return state


def main():
    OUT.mkdir(exist_ok=True)
    entries = []
    with sync_playwright() as pw:
        browser = pw.chromium.launch(headless=True)
        states = {"CUSTOMER": login(browser, "CUSTOMER"), "ADMIN": login(browser, "ADMIN")}

        def capture(key, title, narration, role, action):
            ctx = browser.new_context(viewport={"width": 1440, "height": 900}, storage_state=states[role], record_video_dir=str(OUT), record_video_size={"width": 1440, "height": 900})
            p = ctx.new_page()
            p.on("dialog", lambda d: d.accept())
            p.add_init_script("""document.addEventListener('DOMContentLoaded',()=>{let s=document.createElement('style');s.textContent='input[type=email],input[type=tel],input[name*=Sdt],input[name*=sdt],input[name*=DiaChi],textarea[name*=DiaChi]{filter:blur(12px)!important}';document.head.appendChild(s);let clean=()=>{let w=document.createTreeWalker(document.body,NodeFilter.SHOW_TEXT),n;while(n=w.nextNode()){if(n.parentElement?.closest('script,style'))continue;n.textContent=n.textContent.replace(/minhquan@gmail\\.com/gi,'demo@example.invalid').replace(/0901234567/g,'09xxxxxxxx').replace(/Nguyễn Nhật Minh Quân/g,'Khách Demo')}};clean();new MutationObserver(clean).observe(document.body,{childList:true,subtree:true})})""")
            try:
                action(p)
                p.wait_for_timeout(1800)
            finally:
                states[role] = ctx.storage_state()
                video = p.video
                p.close()
                ctx.close()
            path = OUT / f"{key}.webm"
            Path(video.path()).replace(path)
            entries.append({"key": key, "title": title, "narration": narration, "video": str(path)})

        def promotion(p):
            p.goto(BASE + "/Admin/Promotion/Add")
            p.locator("[name=TenKM]").fill("Ưu đãi demo")
            p.locator("[name=PhanTramGiam]").fill("10")
            p.locator("[name=MaGiamGia]").fill("DEMO10")
            p.locator("form[action*='Promotion/Add'] button[type=submit]").click()
            p.wait_for_url("**/Admin/Promotion**")
        capture("promotion", "Khuyến mãi", "Quản trị tạo mã DEMO10 giảm mười phần trăm cho toàn đơn.", "ADMIN", promotion)

        capture("search", "Tìm túi", "Khách tìm túi trong danh mục và xem các mẫu đang bán.", "CUSTOMER", lambda p: p.goto(BASE + "/Catalog?keyword=tui"))

        def compare(p):
            p.goto(BASE + "/Catalog/Compare?add=1")
            p.goto(BASE + "/Catalog/Compare?add=2")
            if p.locator("img").count() < 2: raise RuntimeError("Compare has no images")
        capture("compare", "So sánh", "Hai mẫu túi được đặt cạnh nhau để so sánh ảnh và thông số.", "CUSTOMER", compare)

        def cart(p):
            p.goto(BASE + "/Catalog/Detail/1")
            p.get_by_role("button", name="THÊM VÀO GIỎ HÀNG").click()
            p.goto(BASE + "/Cart")
            if "Giỏ hàng đang trống" in p.locator("body").inner_text(): raise RuntimeError("Cart empty")
        capture("cart", "Chi tiết và giỏ hàng", "Khách xem chi tiết sản phẩm, thêm túi vào giỏ và kiểm tra tổng tiền.", "CUSTOMER", cart)

        def checkout(p):
            p.goto(BASE + "/Orders/Checkout?selected=1")
            p.locator("[name='Checkout.TenNguoiNhan']").fill("Khách Demo")
            p.locator("[name='Checkout.SdtNguoiNhan']").fill("0900000000")
            p.locator("[name='Checkout.DiaChiNhan']").fill("Địa chỉ demo, Quận 1, TP. Hồ Chí Minh")
            p.locator("[name='Checkout.MaGiamGia']").fill("DEMO10")
            p.locator("#ddlShippingProvince").select_option(index=1)
            p.locator("#ddlShippingZone").select_option(index=1)
            p.locator("#payment-COD").check()
            p.locator("form[action*='Orders/Checkout'] button[type=submit]").click()
            p.wait_for_load_state("domcontentloaded")
            if "/Orders/Checkout" in p.url: raise RuntimeError("Checkout validation: " + str(p.locator(".text-danger").all_inner_texts()))
        capture("checkout", "Đặt hàng COD", "Khách nhập mã DEMO10, chọn giao hàng và đặt đơn COD.", "CUSTOMER", checkout)

        def orders(p):
            p.goto(BASE + "/Admin/AdminOrder")
            p.locator("a[href*='AdminOrder/Detail']").first.click()
            for status in ("Đang giao", "Hoàn tất"):
                p.locator("select[name=trangThai]").last.select_option(label=status)
                p.locator("form[action*='UpdateStatus'] button[type=submit]").click()
                p.wait_for_load_state("domcontentloaded")
        capture("orders", "Xử lý đơn", "Quản trị chuyển đơn sang đang giao rồi hoàn tất.", "ADMIN", orders)
        capture("revenue", "Doanh thu", "Dashboard quản trị hiển thị doanh thu sau khi hoàn tất đơn.", "ADMIN", lambda p: p.goto(BASE + "/Admin"))

        def validation(p):
            p.goto(BASE + "/Account/Register")
            p.locator("form[action*='Account/Register'] button[type=submit]").click()
            if not p.locator(".text-danger:visible").count(): raise RuntimeError("No validation shown")
        capture("validation", "Kiểm tra biểu mẫu", "Biểu mẫu đăng ký báo lỗi tiếng Việt khi thiếu dữ liệu.", "CUSTOMER", validation)

        def access(p):
            p.goto(BASE + "/Admin")
            if "AccessDenied" not in p.url: raise RuntimeError("Customer not denied admin")
        capture("access", "Phân quyền", "Khách không được truy cập khu vực quản trị.", "CUSTOMER", access)
        (OUT / "manifest.json").write_text(json.dumps(entries, ensure_ascii=False, indent=2), encoding="utf-8")
        browser.close()


if __name__ == "__main__": main()
