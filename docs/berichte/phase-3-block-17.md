# Phase 3, Block 17: Finale und Abspann (24.12.2026)

Regeln und Gründe stehen in `docs/entscheidungen.md`.

## Neu

- **Horn und Herzkammer:** Regeln in `core/Run/Horn.cs` und `RunEngine`, Zahlen unter `horn` in `game/data/voll.json`. Die Demo enthält davon nichts.
- **Anzeige:** `ChamberView.cs` zeigt Loch, Herz und Rippen, die kurz vor dem Schließen zittern. Statt der Werkzeuge steht unten, wie viel schon draußen ist.
- **Abspann:** `CreditsScene.cs` mit `scenes/Abspann.tscn`, danach geht es zurück in die Werkstatt.
- **Spielstand:** merkt sich Horn, Abspann und schnellste Flucht. Alte Stände laden weiter.
- **Simulator:** `--nur=finale` spielt das Finale mit sicheren, mutigen, langsamen und blinden Spielern.
- **Prüflauf:** `--horn-test` spielt das Finale mit echten Tasten und Mausklicks bis zurück in die Werkstatt.

## Offen

- Von Hand gespielt hat das noch niemand, auch der Hornklang ist nicht angehört.
- Im Abspann steht noch kein Name, weder Person noch Studio.
- Herausforderungen mit festen Startwerten und Bestenliste fehlen noch.
