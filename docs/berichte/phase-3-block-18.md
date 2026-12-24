# Phase 3, Block 18: Herausforderungen und Bestenliste (24.12.2026)

Regeln und Gründe stehen in `docs/entscheidungen.md`.

## Neu

- **Regeln:** `core/Meta/Challenge.cs` (Herausforderung, Medaillen, Bestenliste), Zahlen unter `challenges` in `game/data/voll.json`. Die Demo enthält davon nichts.
- **Anzeige:** `ChallengeScene.cs` mit `scenes/Herausforderungen.tscn`, dazu Platz und Medaille auf der Tafel nach der Nacht.
- **Protokolle:** nennen die Herausforderung, `tools/Protokoll` zeigt sie statt der Nummer der Nacht.
- **Simulator:** `--nur=fest` misst die Medaillengrenzen.
- **Prüflauf:** `--fest-test` wählt mit Mausklicks eine Nacht, spielt sie und prüft Liste und Spielstand.
- **Nebenbei:** Das Schild „Gesicht“ zeigte auf Ilse und Orm noch Broms Kopf.

## Offen

- Von Hand gespielt hat das noch niemand, die Medaillen beruhen nur auf Bots.
- Das Speichern der Bestenliste auf die Platte läuft in Prüfläufen nicht mit, weil sie nichts schreiben. Geprüft sind Lesen und Schreiben des Formats in den Tests.
- Eine Bestenliste im Netz gibt es nicht.
