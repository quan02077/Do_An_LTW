import argparse
import getpass
import json
import os
import time
from pathlib import Path
from playwright.sync_api import sync_playwright
from scenes import SCENES

OUT = Path(__file__).parent / "out"


def credentials(role):
    prefix = "BASAU_VIDEO_" + role.upper() + "_"
    username = os.getenv(prefix + "USER") or input(f"{role} username (blank to skip login): ")
    if not username:
        return None
    return username, os.getenv(prefix + "PASSWORD") or getpass.getpass(f"{role} password: ")


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--url", default="http://127.0.0.1:5088")
    p.add_argument("--scene", choices=[s.key for s in SCENES])
    p.add_argument("--browser", choices=["chromium", "msedge"], default="chromium")
    p.add_argument("--smoke", action="store_true", help="Record a local pipeline test without the app")
    args = p.parse_args()
    OUT.mkdir(exist_ok=True)
    selected = [s for s in SCENES if not args.scene or s.key == args.scene]
    if args.smoke:
        from scenes import Scene
        selected = [Scene("smoke", "Kiểm tra pipeline", "Đây là cảnh thử quy trình quay và dựng video.", "anonymous", (("html", "<html><body style='font:64px Arial;background:#f5eee5;padding:100px'>BaSau video test</body></html>"),))]
    with sync_playwright() as pw:
        browser = pw.chromium.launch(headless=True, channel="msedge" if args.browser == "msedge" else None)
        try:
            manifest = []
            for scene in selected:
                context = browser.new_context(viewport={"width": 1920, "height": 1080})
                if scene.role != "anonymous":
                    creds = credentials(scene.role)
                    if creds:
                        page = context.new_page()
                        page.goto(args.url + "/Account/Login")
                        page.locator("[name=TenDangNhap]").fill(creds[0])
                        page.locator("[name=MatKhau]").fill(creds[1])
                        page.locator("button[type=submit]").click()
                        page.wait_for_load_state("domcontentloaded")
                        if "/Account/Login" in page.url:
                            raise RuntimeError(f"Login failed for {scene.role}")
                        page.close()
                storage = context.storage_state()
                context.close()
                context = browser.new_context(viewport={"width": 1920, "height": 1080}, storage_state=storage, record_video_dir=str(OUT), record_video_size={"width": 1920, "height": 1080})
                page = context.new_page()
                video = page.video
                try:
                    for action, target in scene.actions:
                        if action == "goto":
                            page.goto(args.url + target, wait_until="domcontentloaded")
                        elif action == "html":
                            page.set_content(target)
                        elif action == "click":
                            page.locator(target).first.click(timeout=3000)
                        page.wait_for_timeout(1700)
                    page.wait_for_timeout(800)
                finally:
                    page.close()
                    context.close()
                raw = Path(video.path())
                destination = OUT / f"{scene.key}.webm"
                raw.replace(destination)
                manifest.append({"key": scene.key, "title": scene.title, "narration": scene.narration, "video": str(destination)})
            (OUT / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")
        finally:
            browser.close()


if __name__ == "__main__":
    main()
