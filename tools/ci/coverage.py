#!/usr/bin/env python3
"""Testabdeckung aus coverlet (Cobertura-XML) zusammenfassen.
Herkunft: Two behind the wheel (tools/ci/coverage.py), übernommen am 10.12.2026, unverändert.

  python3 tools/ci/coverage.py <coverage.cobertura.xml> [--min=85]

Gibt eine Markdown-Tabelle je Ordner aus und endet mit Fehler, wenn die Zeilenabdeckung unter --min fällt.
"""
import sys
import xml.etree.ElementTree as ET

path = next(a for a in sys.argv[1:] if not a.startswith("--"))
minimum = next((float(a.split("=", 1)[1]) for a in sys.argv[1:] if a.startswith("--min=")), 85.0)
root = ET.parse(path).getroot()
folders = {}
for c in root.iter("class"):
    parts = c.get("filename").replace("\\", "/").split("/")
    folder = parts[-2] if len(parts) > 1 else "?"
    lines = c.findall("./lines/line")
    hit = sum(1 for l in lines if l.get("hits") != "0")
    f = folders.setdefault(folder, [0, 0])
    f[0] += hit
    f[1] += len(lines)
total = float(root.get("line-rate")) * 100
branches = float(root.get("branch-rate")) * 100
print("| Ordner | Zeilen getroffen | Abdeckung |")
print("|---|---:|---:|")
for name, (hit, n) in sorted(folders.items()):
    print(f"| {name} | {hit}/{n} | {100 * hit / max(n, 1):.0f} % |")
print(f"| **Kern gesamt** | | **{total:.1f} %** (Zweige {branches:.1f} %) |")
if total < minimum:
    print(f"\nZeilenabdeckung {total:.1f} % liegt unter der Schwelle {minimum:.0f} %.", file=sys.stderr)
    sys.exit(1)
