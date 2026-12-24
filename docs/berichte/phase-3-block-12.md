# Phase 3, Block 12: Tasten und Bildrate (24.12.2026)

Regeln und Gründe stehen in `docs/entscheidungen.md`.

## Neu

- **Tasten:** `game/src/Keys.cs` kennt Aktionen, Vorgaben und Beschriftung. Leiste, Knöpfe und Anleitung zeigen immer die geltende Taste.
- **Einstellungen:** Seite „Tasten“ und Knopf „Bildrate“ in `Options.cs`. Beides steht in `user://einstellungen.cfg`.
- **Klick-Test:** belegt Bohrer und Wagen neu, prüft Tausch, Abbruch, Speichern und Bildrate und spielt dann mit den neuen Tasten.
- **Bohrer:** Die Schleife sucht jetzt auch den besten Anfang. Die Naht passt zu 0,69 statt 0,44.

## Offen

- Eine echte andere Tastatur (etwa AZERTY) ist nicht ausprobiert.
- Die Naht des Bohrers hat noch niemand angehört.
