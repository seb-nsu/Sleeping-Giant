# Phase 3, Block 7: Abwechslung in den Nächten (24.12.2026)

Launen und Zufallsereignisse, dazu neue Aufgaben für Glocke, Spieluhr, Hand und Bein. Regeln und Gründe stehen in `docs/entscheidungen.md`.

## Neu

- **Launen:** drei Stück, Zahlen in `game/data/giants/brom.json` (`moods`).
- **Ereignisse:** Eule, Sternschnuppe, Reden im Schlaf, Zahlen in `game/data/balance.json` (`night`). Regeln in `core/Run/NightEvents.cs`, Anzeige in `game/src/NightView.cs`.
- **Ton:** Eulenruf, Sternschnuppe und Gemurmel berechnet `SynthAudio.cs`.
- **Klick-Test:** verscheucht zusätzlich eine Eule.
- **Prüflauf:** neue Option `--laune=` und Bilder bei `eule`, `stern`, `kristallader`.

## Geprüft

Alle Prüfungen aus der `CLAUDE.md` und die exportierte Windows-Fassung (ein Prüflauf ohne Bild).

Simulator, 300 Nächte je Strategie. Alle Ziele erfüllt. Glocke und Spieluhr: Mehrertrag gegenüber dem besten Spiel ohne sie.


| Wagen | Seilbahnen | Zonen | beste Bohrgrenze | Gold/min | Erwachen | Rückzug bei | Gehen statt bleiben | Nichtstun | vorsichtig (40) | blinde Gier | Gier: Erwachen | Glocke | Spieluhr |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 3 | 0 | 2 | 85 | 1925 | 8 % | 600 s | +18 % | 55 % | 19 % | 45 % | 100 % | +10 % | +3 % |
| 3 | 0 | 4 | 85 | 1866 | 7 % | 600 s | +16 % | 54 % | 19 % | 47 % | 100 % | +8 % | 0 % |
| 4 | 0 | 2 | 85 | 2128 | 15 % | 600 s | +17 % | 53 % | 17 % | 30 % | 100 % | +10 % | +3 % |
| 4 | 0 | 4 | 85 | 2092 | 14 % | 600 s | +16 % | 55 % | 17 % | 32 % | 100 % | +9 % | +3 % |
| 5 | 0 | 2 | 80 | 2217 | 4 % | 600 s | +16 % | 51 % | 16 % | 32 % | 100 % | +9 % | +4 % |
| 5 | 0 | 4 | 85 | 2270 | 20 % | 600 s | +15 % | 51 % | 15 % | 32 % | 100 % | +9 % | +3 % |
| 3 | 1 | 4 | 85 | 2077 | 7 % | 600 s | +16 % | 56 % | 17 % | 48 % | 100 % | +8 % | +1 % |
| 3 | 2 | 4 | 85 | 2384 | 9 % | 600 s | +18 % | 58 % | 15 % | 47 % | 100 % | +7 % | +2 % |

| Laune | beste Bohrgrenze | Gold/min | Erwachen | Nichtstun |
|---|---:|---:|---:|---:|
| keine | 85 | 1925 | 8 % | 55 % |
| satt | 90 | 2038 | 20 % | 73 % |
| vollmond | 85 | 2227 | 20 % | 44 % |
| erkaeltet | 85 | 1898 | 10 % | 55 % |


## Offen

- Kein Mensch hat die Ereignisse gespielt oder gehört. Der Bot verscheucht die Eule nur, wenn es eng wird, und stellt für die Sternschnuppe nichts um.
- Die Spieluhr bringt dem Bot 0 bis 4 %. Sie bleibt vor allem eine Rettung.
- Bei der Laune „zu viel gegessen“ bringt Nichtstun 73 % (sonst 44 bis 55 %). Das Ziel dort ist höchstens 80 %, ohne Laune 70 %.
- Eule und Sternschnuppe entstehen im Code, weil Blockbench nicht erreichbar war.
- Der volle Simulatorlauf dauert jetzt rund 12 Minuten.
- Als Nächstes laut Konzept, Abschnitt 7: Zeichen deutlicher, Protokoll für Tester, Titelmenü.
- Weiter ungeprüft: echtes Gamepad, Steam Deck, schwache Hardware, Linux.
