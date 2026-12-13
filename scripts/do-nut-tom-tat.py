# Tóm tắt kết quả do-nut.sh (stdin JSON) thành bảng: mỗi trang/độ rộng -> số nút, phân bố chiều cao, bán kính, nút lệch.
import sys, json
raw = sys.stdin.read(); raw = raw[raw.index('['):]
data = json.loads(raw)
full = '--full' in sys.argv
for p in data:
    print(f"{p['url']:<34} w={p['width']:<5} n={p['total']:<3} h={json.dumps(p['sizes'])} r={p['radii']} ovf={p['overflow']} bad={p['bad']}")
    for b in p['buttons']:
        if b.get('bad') or full or b['ov']:
            print(f"    {'!' if b.get('bad') else ' '} {b['tag']:<6} {b['h']:<5} {b['w']:<6} fs={b['fs']:<5} r={b['radius']} .{b['cls'][:50]} | {b['txt']}")
