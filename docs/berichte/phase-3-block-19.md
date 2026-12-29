# Phase 3, Block 19: Stimmung, Messung und Prüfung der Tests (29.12.2026)

An Regeln, Zahlen und Aussehen des Spiels hat sich ohne Schalter nichts geändert.

## Neu

- **Proben:** Atem, Kristalle, Nebel, Glow und Tonwertkurve, `game/src/Atmosphere.cs`. [Bilder, Zeiten und Vorschlag](../vergleich/stimmung.md).
- **Messung:** `tools/pruefen/leistung.py` mit drei Szenen in `game/src/Testing/GameTests.cs`. Die Nacht steht dabei an einer festen Stelle.
- **Textprüfung:** `--spieltest=texte` prüft sieben Seiten auf Deutsch und Englisch, läuft jetzt auch in der CI.
- **Absichtliche Fehler:** `tools/mutanten.py` baut 16 Fehler in Kopien ein, je einer Regel zugeordnet.
- **Dokumente:** [Werkzeuge](../werkzeuge-bewertung.md), [Bildbewertung](../bildbewertung.md), [Plan für die Bewegungen](../riese-bewegungen.md).

## Was die absichtlichen Fehler gezeigt haben

| Regel | Fehler | anfangs unbemerkt | jetzt |
| --- | --- | --- | --- |
| Unruhe und Erwachen | 4 | 1: Der Seufzer vor dem Traumstoß durfte auf 0,1 Sekunden schrumpfen. Nur ein Test mit anderem Zweck schlug zufällig an. | alle bemerkt |
| Zucken und Verlust | 5 | 0 | alle bemerkt |
| Rückzug und Abrechnung | 7 | 2: Während des Rückzugs hätte man Werkzeuge benutzen und Maschinen abbauen dürfen. | alle bemerkt |

Dazu kamen ein neuer Test (`Retreat_ForbidsToolsAndTakingMachines`) und eine genauere Prüfung in `Dream_SighComesFirstAndPulsesKeepTheirDistance`. Beide sind mit dem Fehler rot gewesen.

## Offen

- Sebastian entscheidet über jede Probe, die Bewegungen und die Vorschläge der Bildbewertung.
- Steam Deck ist nicht gemessen. Bei 1920×1080 liegt die Nacht auf der Grafik im Prozessor schon ohne Proben über 12 ms.
- Ilse, Orm und das Finale sind nicht gemessen.
- Ob die Proben im Spielen gefallen, kann nur ein Mensch sagen, geprüft sind Einzelbilder.
