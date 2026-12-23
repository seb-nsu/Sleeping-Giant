---
paths:
  - "test/**"
  - "tests/**"
  - "**/*_test.gd"
  - "**/*Tests.cs"
  - "**/*Test.cs"
---

# Tests

Die Vorlagen testen mit **GdUnit4** (`addons/gdUnit4`). Ein eigener SceneTree-Testläufer (Skill
`godot-gdscript-headless-testing`) ist die Alternative; pro Projekt nur einen Weg nutzen.

- **Namen sagen Fall und Erwartung:** Datei `<system>_<funktion>_test.gd`, Funktion
  `test_<fall>_<erwartung>`, zum Beispiel `test_schaden_verringert_leben`.
- **Aufbau:** Vorbereiten, Ausführen, Prüfen, als Kommentare sichtbar.
- **Genaue Prüfungen:** `assert_int(x).is_equal(75)` statt `assert_bool(x < 100).is_true()`.
- **Keine Waisen:** Erzeugte Knoten mit `auto_free()` anlegen. Ein Knoten, der übrig bleibt, gilt bei GdUnit4
  als Waise (Exit 101).
- **Unabhängig:** keine Abhängigkeit von Dateisystem, Netz oder gemeinsamem veränderlichem Zustand.
  Testdaten im Test oder in eigenen Fixtures, Zufall mit festem Seed.
- **Jeder Fehlerfix bekommt einen Regressionstest, und den sieht man scheitern:** erst gegen den
  ungefixten Code laufen lassen und rot sehen, dann fixen und grün sehen. Ein Test, den man nur grün gesehen
  hat, prüft womöglich nichts.
- **Aufruf headless** (Exit-Codes: 0 bestanden, 100 Fehler, 101 Waisen, 105 Parse-Fehler):

      godot --headless -s -d --remote-debug tcp://127.0.0.1:0 res://addons/gdUnit4/bin/GdUnitCmdTool.gd -a res://test --ignoreHeadlessMode

  `--import` und `--quit-after` enden auch bei Parse-Fehlern mit 0 und sind keine Prüfung.

## C#

- Reine Logik ohne Godot-Typen in ein eigenes Projekt (z. B. `core/`) legen und mit xUnit unter `tests/`
  testen (`dotnet test`). So laufen die Tests schnell und ohne Engine, wie in Two behind the wheel.
- Testnamen `<Methode>_<Fall>_<Erwartung>` in PascalCase, Klasse `<System>Tests`.
- Für C#-Tests mit Godot-Typen braucht GdUnit4 die NuGet-Pakete `gdUnit4.api` und `gdUnit4.test.adapter`
  (siehe README der Vorlage).

Quelle: `.claude/rules/test-standards.md` aus claude-code-game-studios (MIT, Commit `abc0de7`), auf Godot und
GdUnit4 zugeschnitten und übersetzt, Spiele-Basis 04.12.2026.
