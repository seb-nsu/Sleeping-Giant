# Sleeping-Giant

Abbau-Incremental für einen Spieler: Du gräbst Gold aus einem schlafenden Riesen, und es zählt erst, wenn es von ihm herunter ist.

Phase 0 (Gerüst und Schlafmodell) ist gebaut, noch nichts Spielbares. Stand 23.12.2026.

```
dotnet test tests/GiantCore.Tests                      # Tests, ohne Godot
dotnet run -c Release --project tools/Simulation       # Schlaf-Simulation, CSV nach sim-out/
```

Godot 4.7.2 .NET und das .NET 10 SDK werden gebraucht. Das Godot-Projekt liegt unter `game/`.

- [Entwicklungskonzept](docs/konzept.md): übergabefertig, mit Regeln, Startwerten, Technik und erstem Auftrag an Claude Code
- [Konzept zur externen Prüfung](docs/vergleich/konzept-pruefung.md)
- Vergleich mit den anderen Kandidaten: [Drei Spielkonzepte](docs/vergleich/drei-spielkonzepte.md), [Zwei Kurzkonzepte](docs/vergleich/zwei-kurzkonzepte.md)
- [Entscheidungen](docs/entscheidungen.md) und [Bericht zu Phase 0](docs/berichte/phase-0.md)
