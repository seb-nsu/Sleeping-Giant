# Phase 3, Block 6: Risiko lohnend machen (24.12.2026)

Umsetzung der ersten drei Schritte aus den Lösungsvorschlägen zur Gesamtprüfung. Regeln und Gründe stehen in `docs/entscheidungen.md`.

## Neu

- **Regeln:** Kristalle in jeder Zone, tiefere Mine, leichter Morgenschlaf, leiser Rückzug mit Bonus.
- **Preise:** alles ab 400 Gold kostet das 2,5-Fache.
- **Anzeige:** Kristalle neben den Haufen und in den Wagen, Uhr beim Abzug, neue Abrechnung.
- **Einführung:** vier Sätze von Sebastian, jeder einmal je Spielstand.
- **Bedienung:** alle Bohrer mit einer Taste, „Wie letzte Nacht“, Rückzug durch Halten.
- **Simulator:** prüft zusätzlich Nichtstun und den Rückzug vor dem Morgen.
- **Prüflauf:** neue Optionen `--rueckzug=` und `--letzte-nacht` in `game/src/TestRun.cs`.

## Geprüft

Alle Prüfungen aus der `CLAUDE.md` und die exportierte Windows-Fassung (ein Prüflauf ohne Bild).

Simulator, 300 Nächte je Strategie, 2 Hacken und 3 Bohrer. Prozente gelten gegenüber dem besten Spiel derselben Zeile.

| Wagen | Seilbahnen | Zonen | beste Bohrgrenze | Gold/min | Erwachen | Rückzug bei | Gehen statt bleiben | Nichtstun | vorsichtig (40) | blinde Gier | Gier: Erwachen | Manipulator |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 3 | 0 | 2 | 85 | 1830 | 8 % | 600 s | +17 % | 65 % | 19 % | 52 % | 100 % | 101 % |
| 3 | 0 | 4 | 85 | 1760 | 7 % | 600 s | +17 % | 64 % | 19 % | 55 % | 100 % | 101 % |
| 4 | 0 | 2 | 85 | 2038 | 15 % | 600 s | +17 % | 64 % | 17 % | 32 % | 100 % | 102 % |
| 4 | 0 | 4 | 85 | 1999 | 14 % | 600 s | +17 % | 65 % | 17 % | 32 % | 100 % | 101 % |
| 5 | 0 | 2 | 80 | 2140 | 4 % | 600 s | +17 % | 60 % | 16 % | 33 % | 100 % | 101 % |
| 5 | 0 | 4 | 85 | 2176 | 20 % | 600 s | +17 % | 61 % | 15 % | 32 % | 100 % | 101 % |
| 3 | 1 | 4 | 85 | 1973 | 7 % | 600 s | +18 % | 65 % | 17 % | 55 % | 100 % | 101 % |
| 3 | 2 | 4 | 85 | 2172 | 9 % | 600 s | +18 % | 68 % | 16 % | 53 % | 100 % | 101 % |

## Offen

- Ob es Spaß macht, sagt kein Bot. Es braucht ein paar gespielte Nächte mit Ton.
- Kristalle entstehen im Code (`Look.Crystals`), weil Blockbench nicht erreichbar war. Ein Modell aus Blockbench kann sie ersetzen.
- Die Spieluhr bringt dem Bot weiterhin fast nichts (Spalte „Manipulator“).
- Später: Launen, Kristallader durch die Glocke, Hand und Bein aufwerten, Titelmenü, Ende der Demo.
- Weiter ungeprüft: echtes Gamepad, Steam Deck, schwache Hardware, Ton nur gemessen.
