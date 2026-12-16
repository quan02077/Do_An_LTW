"""Generate DATA_DICTIONARY.md from the current EF Core model snapshot.

Run from repository root: python Docs/generate_data_dictionary.py
"""
from pathlib import Path
import re

root = Path(__file__).resolve().parents[1]
snapshot = root / "DoAnLTW/DoAnLTW/Migrations/DbContext_TuiXachModelSnapshot.cs"
source = snapshot.read_text(encoding="utf-8-sig")
blocks = []
pattern = re.compile(r'modelBuilder\.Entity\("([^"]+)", b =>\s*\{')
for match in pattern.finditer(source):
    start = match.end()
    depth = 1
    pos = start
    while depth:
        if source[pos] == "{":
            depth += 1
        elif source[pos] == "}":
            depth -= 1
        pos += 1
    blocks.append((match.group(1), source[start:pos - 1]))

schema = {}
relations = {}
for entity, body in blocks:
    table_match = re.search(r'b\.ToTable\("([^"]+)"', body)
    if table_match:
        table = table_match.group(1)
        columns = []
        for prop in re.finditer(r'b\.Property<([^>]+)>\("([^"]+)"\)(.*?)(?=\n\s*(?:b\.|SqlServerPropertyBuilderExtensions|\}|$))', body, re.S):
            ctype = re.search(r'\.HasColumnType\("([^"]+)"\)', prop.group(3))
            if ctype:
                nonnullable_value = prop.group(1) in {"int", "long", "bool", "decimal", "DateTime", "Guid", "double", "float"}
                columns.append((prop.group(2), ctype.group(1), nonnullable_value or ".IsRequired()" in prop.group(3)))
        key = re.search(r'b\.HasKey\(([^;]+)\)', body)
        indexes = re.findall(r'b\.HasIndex\((.*?)\)(.*?);', body, re.S)
        checks = re.findall(r'HasCheckConstraint\("([^"]+)", "([^"]+)"\)', body)
        schema[entity] = (table, columns, key.group(1) if key else "", indexes, checks)
    else:
        found = []
        for rel in re.finditer(r'b\.HasOne\("([^"]+)"[^;]*?\.HasForeignKey\(([^)]+)\)([^;]*);', body, re.S):
            delete = re.search(r'\.OnDelete\(DeleteBehavior\.([A-Za-z]+)\)', rel.group(3))
            found.append((rel.group(1), rel.group(2), delete.group(1) if delete else "mặc định"))
        if found:
            relations.setdefault(entity, []).extend(found)

total_cols = sum(len(x[1]) for x in schema.values())
lines = [
    "# Từ điển dữ liệu",
    "",
    f"Sinh từ `DbContext_TuiXachModelSnapshot.cs` bằng `python Docs/generate_data_dictionary.py`. Mô hình gồm {len(schema) - 1} thực thể ({len(schema) - 1} `DbSet`) + 1 bảng nối nhiều–nhiều `TuiXachDipTang` = {len(schema)} bảng vật lý ({total_cols} cột). Kiểu và ràng buộc dưới đây phản ánh mô hình EF Core hiện tại; kiểm tra migration khi triển khai CSDL.",
    "",
]
for entity, (table, columns, key, indexes, checks) in sorted(schema.items(), key=lambda x: x[1][0].lower()):
    lines += [f"## `{table}`", "", f"Entity: `{entity.split('.')[-1]}`. Khóa chính: `{key.replace(chr(34), '')}`.", "", "| Cột | Kiểu SQL Server | Bắt buộc |", "| --- | --- | --- |"]
    lines += [f"| `{name}` | `{typ}` | {'Có' if required else 'Không'} |" for name, typ, required in columns]
    lines.append("")
    if indexes:
        index_text = []
        for cols, tail in indexes:
            unique = "duy nhất" if ".IsUnique()" in tail else "thường"
            filter_match = re.search(r'\.HasFilter\("([^"]+)"\)', tail)
            suffix = f", lọc `{filter_match.group(1)}`" if filter_match else ""
            index_text.append(f"`{cols.replace(chr(34), '')}` ({unique}{suffix})")
        lines += ["Chỉ mục: " + "; ".join(index_text) + ".", ""]
    if checks:
        lines += ["CHECK: " + "; ".join(f"`{name}`: `{expr}`" for name, expr in checks) + ".", ""]
    if entity in relations:
        lines += ["Quan hệ: " + "; ".join(f"`{fk.split(',')[-1].replace(chr(34), '').strip()}` → `{target.split('.')[-1]}` (xóa: {delete})" for target, fk, delete in relations[entity]) + ".", ""]

(root / "Docs/DATA_DICTIONARY.md").write_text("\n".join(lines), encoding="utf-8")
print(f"Generated {len(schema)} tables and {sum(len(x[1]) for x in schema.values())} columns")
