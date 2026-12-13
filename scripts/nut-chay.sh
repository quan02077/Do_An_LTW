#!/bin/sh
# Dùng: scripts/nut-chay.sh "/,/Catalog" "1280,390" [--full]   -> đo + tóm tắt
D="$(dirname "$0")"
"$D/do-nut.sh" "$1" "$2" | python "$D/do-nut-tom-tat.py" $3
