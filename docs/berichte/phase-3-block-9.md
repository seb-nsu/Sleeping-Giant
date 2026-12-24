# Phase 3, Block 9: Protokoll und Titelmenü (24.12.2026)

Regeln und Gründe stehen in `docs/entscheidungen.md`.

## Neu

- **Protokoll:** `core/Run/NightLog.cs`, geschrieben von `game/src/NightRecorder.cs`.
- **Auswertung:** `dotnet run -c Release --project tools/Protokoll -- protokoll.zip`.
- **Titelmenü:** `game/src/TitleScene.cs`, Einstellungen mit Sprache und Regler für Geräusche in `Options.cs`.
- **Klick-Test:** beginnt im Titelmenü und prüft zusätzlich die Pause ohne Fokus.
- **Prüflauf:** neue Optionen `--titel` und `--protokoll`.

## Behoben

- **Launen:** Im Spiel wurde seit Block 7 nie eine Laune gewürfelt, nur im Simulator. Jetzt erledigt das `Workshop.AfterNight` am Ende
  jeder Nacht. `--bot --spaeter-lauf` schlägt fehl, wenn danach keine Laune feststeht.

## Geprüft

Alle Prüfungen aus der `CLAUDE.md` und die exportierte Windows-Fassung. Ein Prüflauf schrieb ein echtes Protokoll, das Werkzeug hat es
aus der Zip-Datei gelesen und die Nacht genau nachgespielt. Der Simulator lief nicht neu, weil sich keine Regel und keine Spielzahl geändert hat.

## Offen

- Der Knopf „Protokoll für Tester“ und die Frage vor „Neues Spiel“ sind gebaut, aber nicht von Hand ausprobiert.
- Der Titel im Menü ist der Arbeitstitel (E-01 offen).
- Als Nächstes laut Konzept, Abschnitt 7: Ende der Demo, Ton, Technik.
- Weiter ungeprüft: echtes Gamepad, Steam Deck, schwache Hardware, Linux.
