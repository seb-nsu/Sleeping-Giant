# Phase 3, Block 14: Vier neue Zonen auf Brom (24.12.2026)

Regeln und Gründe stehen in `docs/entscheidungen.md`.

## Neu

- **Zonen:** Bart, Herz und Ohr in der Werkstatt, die Augen nach dem Kletterseil. Nur im fertigen Spiel, Zahlen in `game/data/voll.json`.
- **Anzeige:** Bretter an Brust, Bart und Stirn, Seilzüge, Rampe, Turm zum Ohr, Gleise und Lampen bis vor den Kopf, vier Symbole.
- **Simulator:** `--nur=zonen` misst jede Zone mit später Ausrüstung, `--nur=weg` den Weg bis zum letzten Kauf. Beide lassen sich gleichzeitig starten.
- **Tests:** Zonen nur im fertigen Spiel, Kristalle im Ohr, Herztakt, Augen. Der Klick-Test benutzt die Feder auf dem Brett über dem Herzen.

## Offen

- Von Hand gespielt hat das noch niemand. Ob acht Zonen zu viel auf einmal sind, zeigt erst das Spielen.
- Im Fenster mit dem Gesicht sieht man jetzt auch Brett, Seil und Turm. Augen und Lid bleiben frei.
- Die Zonen am Kopf haben kein eigenes Geräusch.
