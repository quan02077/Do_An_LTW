# Gỡ utility lệch cỡ (py-*, px-*, rounded-*, fw-*, shadow-*, fs-*, small) khỏi mọi thẻ có class "btn" (trừ btn-close). Dùng 1 lần khi chuẩn hóa nút.
import re, sys, pathlib
DROP = re.compile(r'^(rounded(-\w+)?|py-\d|px-\d|pt-\d|pb-\d|fw-\w+|shadow(-\w+)?|fs-\d|small|text-uppercase|border-0|btn-xs|lh-\d|p-0|p-1|p-2)$')
root = pathlib.Path(sys.argv[1]); n = 0
for f in root.rglob('*.cshtml'):
    s = f.read_text(encoding='utf-8'); o = s
    def fix(m):
        cls = m.group(1)
        toks = cls.split()
        if 'btn' not in toks: return m.group(0)
        keep = [t for t in toks if not DROP.match(t)]
        if 'btn-link' in toks: keep = [t for t in toks if not re.match(r'^(rounded(-\w+)?|py-\d|px-\d|fw-\w+|shadow(-\w+)?|fs-\d|small|text-uppercase|lh-\d)$', t)]
        return 'class="' + ' '.join(keep) + '"'
    s = re.sub(r'class="([^"@]*)"', fix, s)
    if s != o:
        f.write_text(s, encoding='utf-8', newline=''); n += 1; print(f)
print(n)
