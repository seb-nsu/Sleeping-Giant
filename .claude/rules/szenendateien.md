---
paths:
  - "**/*.tscn"
  - "**/*.tres"
  - "**/*.uid"
---

# Szenen- und Ressourcendateien (Godot)

Diese Dateien schreibt der Godot-Editor. Eine kaputte Handänderung kann verhindern, dass eine Szene lädt, oder
Verweise ohne Fehlermeldung verlieren. Wenn der Editor erreichbar ist (godot-ai), Änderungen über ihn machen.

Bei einer Änderung von Hand:

- Den Wert `format=` im Kopf `[gd_scene]` bzw. `[gd_resource]` nie ändern.
- Keine `id` doppelt vergeben: Jede `[ext_resource]`- und `[sub_resource]`-id ist in ihrer Datei eindeutig.
- Einen Knotenblock nie mit seinem `unique_id=` kopieren (Godot 4.6+). In der Kopie weglassen.
- Nie einen `uid://`-Wert erfinden. Bei neuen Verweisen `uid=` weglassen und vom Editor oder von
  `godot --headless --path . --import` vergeben lassen.
- Zellendaten von TileMapLayer und GridMap nie von Hand ändern. Sie sind kodiert, also im Editor ändern.
- `.uid`-Dateien nie bearbeiten oder löschen und immer mit ihrem Skript oder Shader einchecken. Wird ein
  Skript oder Shader außerhalb des Editors verschoben oder umbenannt, die `.uid` mitnehmen.
- Danach `godot --headless --path . --import` laufen lassen und die Szene einmal öffnen oder starten, um zu
  sehen, dass sie fehlerfrei lädt.

Quelle: `.claude/rules/scene-files.md` aus claude-code-game-studios (MIT, Commit `abc0de7`), auf Godot gekürzt
und übersetzt, Spiele-Basis 04.12.2026.
