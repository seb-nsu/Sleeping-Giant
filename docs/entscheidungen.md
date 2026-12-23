# Entscheidungen

Ergänzungen und Abweichungen zum [Entwicklungskonzept](konzept.md). Neueste oben.

## 23.12.2026, Phase 1

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Grafik der Graubox | einfache Modelle aus Blender statt Kisten | Hinweis von Sebastian: Blender, Meshy, Blockbench und PixelLab stehen bereit. Blender kostet nichts und die Modelle lassen sich per Skript neu bauen. E-02 (endgültiger Look) bleibt offen. |
| Erster Lauf | Ruhewert steigt von Minute 2 bis 4 um 120 \[Startwert\] | Damit wacht Brom immer vor Minute 4 auf, auch ohne Lärm (Test über 100 Startwerte). |
| Ausstattung | jeder Lauf: 2 Hacken, 3 Bohrer, 3 Wagen \[Startwert\] | Werte aus dem Rechenmodell. Kaufen kommt mit der Werkstatt in Phase 2. |
| Wagen von selbst | fahren bei voller Ladung, in der Evakuierung bei jeder | Konzept: „fahren, wenn voll“. |
| Hacken von Hand | Maustaste halten wirkt wie eine zusätzliche Hacke | Konzept: „per Klick oder automatisch“. |
| Ton | im Spiel berechnet, keine Dateien | Kostenlos und sofort an die Unruhe gekoppelt. |

Noch nicht drin: neue Adern nach einem Zucken, Bergungsfeld, Kristalle, Herzsteine, Atemtakt der Wagen, Hand als Zone,
Aufstehen von Brom als Bewegung, Gamepad.

## 23.12.2026, Phase 0

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| E-03 .NET-Version | .NET 10 | Auf dem Spiele-PC mit Godot 4.7.2 geprüft: Build, Laden und Ausführen laufen unter .NET 10.0.16. .NET 8 ist seit November 2026 ohne Support. Noch nicht geprüft ist ein exportierter Build, weil die Export-Vorlagen auf dem PC fehlen. |
| Pause zwischen Traumstößen | neu: Seufzer 1,5 s vorher, danach mindestens 5 s kein neuer \[Startwert\] | Ohne Pause können sich Stöße so häufen, dass der Riese ganz ohne Lärm aufwacht. Das verbietet der Pflichttest. Ein Test prüft den schlimmsten Fall für jeden Riesen. |
| Zug zur Ruhe | linear: Unruhe pendelt sich bei Ruhewert + Lärm ÷ 0,10 ein | Lässt sich im Kopf rechnen und passt zum Rechenmodell der Konzeptphase. |
| Zucken wird wieder scharf | sobald die Unruhe 15 unter die Schwelle fällt \[Startwert\] | Wert aus dem Rechenmodell, im Konzept nicht genannt. |
| Unruhe zu Beginn | 15 \[Startwert\] | Wert aus dem Rechenmodell, im Konzept nicht genannt. |
| Schulter zuckt häufiger | doppeltes Gewicht bei der Wahl der Zone \[Startwert\] | Das Konzept sagt „häufiger“ ohne Zahl. |
| 12 Sekunden bis zum Aufstehen | stehen beim Riesen (`wake.standUpSeconds`), nicht in `balance.json` | GiantCore braucht den Wert, und so steht er nur an einer Stelle. |
| Werkzeuge in `GiantInput` | kommen mit Glocke und Spieluhr | Eine Eingabe, die nichts bewirkt, wäre irreführend. |
