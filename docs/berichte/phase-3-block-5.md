# Phase 3, Block 5: Kulisse und Steam-Material (23.12.2026)

## Neu

- **Kulisse:** Tannen, Fichten, tote Bäume, Felsen, Gras, Blumen, Pilze, Grubenlampen, zwei Bergketten mit Schnee und eine Wiese mit
  Trampelpfaden, gemalt wie Brom (`tools/modelle/kulisse.py`). Ersetzt die einfachen Blender-Modelle, `graubox.py` ist entfallen.
- **Kapselbild:** Entwurf in allen Steam-Formaten, gerendert aus den Spielmodellen (`tools/steam/kapsel.py`), Titel separat (`tools/steam/titel.py`).
  Zeigt den Arbeitsvorschlag „One More Cart“, ein anderer Titel ist ein Aufruf.
- **Screenshots:** sieben Bilder in 1080p mit englischer Oberfläche.
- **Linux-Fassung:** lässt sich bauen (`build/linux`).
- **ACE-Step-Lizenz:** geklärt, siehe `docs/entscheidungen.md`.

Kapselbilder und Screenshots liegen in `assets/sleeping-giant/referenzen/steam-entwurf-2026-12-23` (außerhalb des Repos).

## Geprüft

Alle Prüfungen aus der `CLAUDE.md`. Die exportierte Windows-Fassung läuft ohne Fehler, mit voller Ausstattung in 1080p rund 900 Bilder pro
Sekunde auf dem Spiele-PC. In Block 3 waren es rund 1700, die Ausstattung war aber nicht dieselbe.

## Offen

- Titel (E-01) und Urteil zu Kulisse und Kapselbild: Sebastian.
- Die Linux-Fassung ist nur gebaut, nicht gestartet. Auf dem Spiele-PC gibt es kein Linux.
- Einmal meldete ein Prüflauf „Handle is not initialized“, direkt nach dem ersten Import und mit drei Spielen gleichzeitig. Die Ursache ist
  nicht gefunden, danach trat es nicht wieder auf.
- Der Trailer zeigt noch den alten Stand. Er wartet auf das Urteil zum Aussehen.
- Weiter ungeprüft: echtes Gamepad, Steam Deck, schwache Hardware, Ton nur gemessen.
