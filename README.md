# Sleeping-Giant

Abbau-Incremental für einen Spieler: Du gräbst Gold aus einem schlafenden Riesen, und es zählt erst, wenn es von ihm herunter ist.

Spielbar bis zum Finale, Stand 30.12.2026. Die Demo enthält Brom mit vier Zonen, die Werkstatt mit zehn Upgrades, Glocke und Spieluhr, Launen und Ereignisse der Nacht. Das fertige Spiel hat acht Zonen auf Brom, dazu die Riesen Ilse und Orm, 21 weitere Upgrades, sechs Herausforderungen, eine Nacht des Tages, 18 Erfolge und das Finale mit Horn und Herzkammer. Danach geht es mit fünf Stufen unruhiger Nächte weiter.

Spielen unter Windows: `powershell -ExecutionPolicy Bypass -File tools/spielen.ps1`

```
dotnet test tests/GiantCore.Tests                      # Tests des Riesen, ohne Godot
dotnet test tests/SleepingGiant.Core.Tests             # Tests der Laufregeln, ohne Godot
dotnet run -c Release --project tools/Simulation       # Schlaf-Simulation, CSV nach build/sim-out/
dotnet run -c Release --project tools/Protokoll -- protokoll.zip   # Protokolle von Testern nachspielen und auswerten
dotnet run -c Release --project tools/Balancing        # Bot-Simulator: Balancing-Ziele und Weg durch die Werkstatt
```

Windows-Fassung bauen (Export-Vorlagen liegen in `werkzeuge\godot\export-vorlagen` der Spiele-Basis), danach Lizenzen beilegen:

```
<godot> --headless --path game --export-release Windows ../build/windows/SleepingGiant.exe
py -3 tools/lizenzen_beilegen.py build/windows
```

Das ist die Demo. Das fertige Spiel hat zusätzlich `game/data/voll.json`, die Voreinstellung dafür heißt „Windows Vollversion“ und baut nach `build/windows-voll/`.
Im Editor läuft das fertige Spiel, mit `-- --demo` die Demo.

Godot 4.7.2 .NET und das .NET 10 SDK werden gebraucht. Das Godot-Projekt liegt unter `game/`.

- [Entwicklungskonzept](docs/konzept.md): übergabefertig, mit Regeln, Startwerten, Technik und erstem Auftrag an Claude Code
- [Konzept zur externen Prüfung](docs/vergleich/konzept-pruefung.md)
- Vergleich mit den anderen Kandidaten: [Drei Spielkonzepte](docs/vergleich/drei-spielkonzepte.md), [Zwei Kurzkonzepte](docs/vergleich/zwei-kurzkonzepte.md)
- [Entscheidungen](docs/entscheidungen.md) und [Bericht zu Phase 0](docs/berichte/phase-0.md)
