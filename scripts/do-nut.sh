#!/bin/sh
# Dùng: scripts/do-nut.sh "/Cart,/Catalog" "1280,390"   (cần trình duyệt Orca đang mở http://localhost:5840 và đã đăng nhập nếu trang cần)
URLS=$(echo "$1" | sed "s/[^,]*/'&'/g")
WIDTHS="$2"
EXPR="$(cat "$(dirname "$0")/do-nut.js")
measureButtons([$URLS],[$WIDTHS]).then(r=>JSON.stringify(r))"
orca eval --expression "$EXPR"
