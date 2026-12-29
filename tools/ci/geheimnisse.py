#!/usr/bin/env python3
"""Liest den Bericht von Gitleaks und nennt je Fund nur Datei, Zeile, Commit und Regel, nie den Wert.

    python3 tools/ci/geheimnisse.py funde.json

Rückgabe 1 bei einem Fund. Dann den Schlüssel beim Anbieter tauschen. Die Historie nicht umschreiben: In einem öffentlichen Repo gilt ein
Schlüssel ab dem ersten Push als bekannt.
"""
import json
import sys
from pathlib import Path

funde = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8"))
for f in funde:
    print(f"{f['File']}:{f['StartLine']}  Commit {f['Commit'][:10]}  Regel {f['RuleID']}")
print(f"Funde: {len(funde)}" if funde else "Kein Geheimnis gefunden")
sys.exit(1 if funde else 0)
