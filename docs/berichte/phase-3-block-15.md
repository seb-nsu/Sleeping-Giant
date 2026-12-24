# Phase 3, Block 15: Ilse (24.12.2026)

Regeln und Gründe stehen in `docs/entscheidungen.md`.

## Neu

- **Ilse:** eigene Schlafdaten in `game/data/giants/ilse.json`, eigenes Modell aus `tools/modelle/ilse.py`, eigene Zone Zopf. Die Demo enthält davon weder Daten noch Modell.
- **Werkstatt:** Karten für Brom und Ilse. Der Weg zu ihr wird einmal gekauft, danach wählt man vor jeder Nacht.
- **Spielstand:** merkt sich offene Riesen und die Wahl. Alte Stände laden weiter und beginnen bei Brom.
- **Ausgabe:** `ausgeben.py` kann jetzt auch gedrehte Teile, Gruppen und weiche Kanten, ein Riese braucht also kein offenes Blockbench mehr.
- **Simulator:** `--nur=riesen` vergleicht jeden Riesen mit Brom.
- **Tests:** Kauf und Wahl, Zonen je Riese, alte Spielstände, letzte Aufstellung. Der Klick-Test wechselt in der Werkstatt zu Ilse.

## Offen

- Von Hand gespielt hat das noch niemand.
- Ilse schnarcht und brüllt mit Broms Stimme.
- Die Symbole für Hand, Bein, Herz und Ohr zeigen Broms Haut.
