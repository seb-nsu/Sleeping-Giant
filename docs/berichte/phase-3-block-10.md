# Phase 3, Block 10: Ende der Demo (24.12.2026)

Regeln und Gründe stehen in `docs/entscheidungen.md`.

## Neu

- **Kletterseil:** Preis in `game/data/balance.json` unter `finale`, Kauf in `Workshop.cs`, im Spielstand als `climbed`.
- **Abschluss:** `game/src/FinaleScene.cs`. Kristalle sitzen dort, wo ein Strahl der Kamera das Gesicht trifft (`GiantView.FaceHit`).
- **Simulator:** Tabelle „Nacht, nach der das Kletterseil bezahlt ist“, mit Ziel für die Länge der Demo.
- **Prüflauf:** `--finale` für Bilder, `--finale-test` kauft das Seil, überspringt den Abschluss und kehrt in die Werkstatt zurück. Läuft auch in der CI.

## Offen

- Die Länge ist nur mit Bots gemessen. Menschen brauchen vermutlich länger.
- Wer vorsichtig spielt, braucht 8 bis 9 Nächte. Dazu passt der offene Punkt „Vorsicht für Anfänger weniger arm“.
- Den Abschluss hat noch niemand in Bewegung und mit Ton beurteilt, geprüft sind Einzelbilder.
- Als Nächstes laut Konzept, Abschnitt 7: Vorsicht für Anfänger, dann Ton und Technik.
