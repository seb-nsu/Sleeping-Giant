# Hinweise für Claude

Sleeping Giant ist ein aktives Incremental mit Risiko und Extraktion (Godot 4.7.2 .NET, C#, .NET 10).
Antworten auf Deutsch, schlicht und praxisnah.

Allgemeine Regeln für alle Spiele (Kosten, Freigaben, Ablage auf dem Spiele-PC, Umgang mit `werkzeuge`) stehen in
`E:\Claude\Spiele-Basis\CLAUDE.md`. Liegt das Repo unter `Spiele-Basis\projekte`, lädt Claude Code sie automatisch;
sonst zu Beginn lesen. In Cloud-Sitzungen gibt es sie nicht, dort gilt mindestens: KI-Kosten vorher schätzen und
eine Grenze nennen; Push, Löschen und Bezahlen nur nach wörtlicher Freigabe.

## Vor jeder Arbeit lesen

- `docs/konzept.md`: Regeln, Startwerte, Phasen. Die Code-Regeln stehen in Abschnitt 6 („Verbindliche Regeln für den Code“).
- `docs/konzept.md`, Abschnitt 7, „Offene Punkte aus der Gesamtprüfung“: was wann dran ist. Vor jedem neuen Block prüfen.
- `docs/entscheidungen.md`: was seitdem entschieden oder ergänzt wurde. Weicht es vom Konzept ab, gilt es.
- `docs/berichte/`: Bericht je Phase, der neueste nennt die offenen Punkte.

## Aufbau

- `core/GiantCore/`: Verhalten des Riesen, ohne Godot, ohne Maschinen, ohne Gold. Steal from the Giant soll es übernehmen.
- `game/`: Godot-Projekt (`project.godot` liegt hier, nicht in der Wurzel). `game/data/` enthält alle Balancing-Zahlen.
- `tests/`: xUnit, laufen ohne Godot. `tools/Simulation`: Schlaf-Simulation mit CSV-Ausgabe nach `build/sim-out/` (nicht im Repo).
  `tools/Balancing`: Bots prüfen die Balancing-Ziele, nach jeder Änderung an `game/data/` laufen lassen
  (300 Nächte je Strategie dauern rund 12 Minuten, zum Ausprobieren reicht `--laeufe=40` in unter einer Minute).
- `tools/Protokoll`: spielt die Protokolle von Testern nach (`user://protokoll`, geschrieben von `NightRecorder.cs`).
- `core/SleepingGiant.Core/`: Regeln eines Laufs und der Werkstatt (`Meta/`: Kaufen, Upgrades, Spielstand), ohne Godot. `game/src/` zeigt nur an.
- `tools/ton/musik.py`: macht aus ACE-Step-Rohlingen die Schleifen in `game/assets/musik/`; Herkunft in `docs/ki-protokoll.csv`.
- `tools/ton/geraeusche.py`: wählt aus Stable-Audio-Rohlingen die Geräusche in `game/assets/geraeusche/`. Herz, Atem und die übrigen Vorzeichen berechnet `SynthAudio.cs`.
- `tools/steam/kapsel.py` rendert die Steam-Kapselbilder mit Blender aus den Spielmodellen, `titel.py` setzt den Titel darauf.
- Brom, Maschinen, Wagen, Lager, Haufen, Ader und die Kulisse sind Blockbench-Projekte in `E:\Claude\Spiele-Basis\assets\sleeping-giant\quelle\`.
  `tools/modelle/brom.py`, `ilse.py` und `orm.py` (Broms Körper mit eigenen Farben und eigenem Kopf, Orm dazu von hinten), `maschinen.py` und `kulisse.py` bauen sie neu (überschreibt Handarbeit in Blockbench). Danach in Blockbench als glTF ausgeben,
  binär, Texturen eingebettet, Maßstab 16, nach `game/assets/modelle/`. Ohne Blockbench geht es mit `tools/modelle/ausgeben.py`. Welche Teile leuchten, entscheidet ihr Name (`Look.Glow`).

## Arbeitsweise im Repo

- Vor jedem Commit:
  `python tools/alles_pruefen.py` (unter Windows `py -3`), `dotnet build game/SleepingGiant.sln -warnaserror`,
  `dotnet test` für beide Projekte unter `tests/`, dazu das Spiel headless: `godot --headless --path game -- --bot`
  (ganzer Lauf) und `-- --klick-test` (Bedienung mit echten Eingaben), `-- --finale-test` und `-- --horn-test --tempo=3 --spaeter-lauf` (Kletterseil und Finale), `-- --fest-test --tempo=60` (Herausforderungen), `-- --spieltest=texte` (passt jeder Text in sein Feld). Die Protokolle zusätzlich nach `ERROR` durchsuchen, ein Fehler je Bild beendet den Lauf nicht. Optionen für Bilder: `game/src/TestRun.cs`.
- Nach Änderungen an Regeln in `core/`: `py -3 tools/mutanten.py` (rund 90 Sekunden) baut absichtliche Fehler ein und sieht nach, ob ein Test sie bemerkt. Neue Regeln
  bekommen dort einen Eintrag in `tools/mutanten.json`.
- Nach Änderungen am Bild: Zeit der Grafikkarte mit `tools/pruefen/leistung.py --projekt game --faelle nacht,traum,aufstehen --effekte alle` messen (`--gpu-index 1` nimmt die Grafik im Prozessor).
  Der Lichtschein ist eine Einstellung und ohne Angabe aus, `--schein` schaltet ihn in Prüfläufen ein. Vergleich in `docs/vergleich/stimmung.md`.
- Zum Ausprobieren von Hand: `tools/testspiel.cmd` startet die Vollversion aus `build/windows-voll` mit `--testspiel` (alles offen, eigener Spielstand). Nicht mit ausliefern.
- Erzeugte Dateien (z. B. `game/data/lizenzen.json`) neu erzeugen statt von Hand zu bearbeiten.
- Test- und Build-Skripte finden Godot über `tools/godot-finden.ps1` bzw. `.sh` (Fassung aus `.godot-version`).
- `StableHash` und die Zweck-Texte (`dream.start` usw.) nicht ändern, sonst laufen gespeicherte Startwerte anders ab.
- Vor dem Push pullen. PRs mit großen Binärdateien (Ton, Bögen) per Squash mergen.
- Oberfläche: Bilder entstehen mit `tools/oberflaeche/symbole.py` und `rahmen.py`, nie von Hand ändern. Bausteine in `game/src/Style.cs`.
- Aufstehen: Ablauf steht als Kurven in `game/src/GiantRig.cs`. Bildfolge zum Prüfen: `--bot --tempo=40 --bild-bei=aufstehen --bild-nach=10 --serie=0.5 --bild=pfad`.
- Lizenzen: Jede Schrift und jedes Addon, das im Export steckt, mit Lizenztext nach `licenses/` und in
  `licenses/liste.csv`.
