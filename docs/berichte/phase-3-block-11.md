# Phase 3, Block 11: Vorsichtige Anfänger, Ton und Technik (24.12.2026)

Regeln und Gründe stehen in `docs/entscheidungen.md`.

## Messung

Bei Bohrgrenze 40 liefen die Bohrer nur rund 5 % der Nacht. Fast der ganze Ertrag kam aus dem schlecht bezahlten Tiefschlaf.

| Simulator, 300 Läufe je Strategie | vorher | jetzt | Ziel |
| --- | ---: | ---: | ---: |
| vorsichtig (40), Anteil an der besten Spielweise | 15–19 % | 21–26 % | höchstens 70 % |
| Nichtstun | | 53–59 % | höchstens 70 % |
| Nichtstun in der Laune „satt“ | | 73 % | höchstens 80 % |
| Glocke | | +9 bis +12 % | mindestens +5 % |
| Seil, mutig, vier Nächte Einkauf | 6 Nächte | 6,0 Nächte | 5 bis 6 |
| Seil, vorsichtig | 8 bis 9 Nächte | 6,2 bis 9,1 Nächte | |

Alle Ziele im Simulator sind erfüllt.

## Neu

- **Ton:** `tools/ton/geraeusche.py` schneidet und macht den Bohrer zur Schleife. Es pflegt das KI-Protokoll, statt Zeilen doppelt anzuhängen.
- **Musik:** `Music.LayerAt` teilt die Nacht in drei Abschnitte (bis 35 %, bis 70 %, Rest).
- **Symbol:** `tools/oberflaeche/symbole.py programm` schreibt `game/icon.png`. Fassung 0.4.0.

## Offen

- Den neuen Ton hat noch niemand angehört. Ausgesucht ist er nach Messwerten.
- Beim Bohrer passen Anfang und Ende nur mäßig zusammen (0,44 von 1). Die Naht ist überblendet, kann aber hörbar sein.
- Das Grollen liegt um 100 Hz und ist auf kleinen Lautsprechern womöglich kaum zu hören.
- Vorsichtige Spieler verdienen weiter deutlich weniger als mutige. Ob es sich noch arm anfühlt, zeigt erst das Spielen.
- Im KI-Protokoll fehlen Freigabe und Ähnlichkeitsprüfung, beides macht Sebastian.
