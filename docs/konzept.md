# Sleeping Giant – Entwicklungskonzept

Gepflegte Fassung als Claude-Doc: https://claude.ai/artifact/6GiHsDBveLFuzfThVmYkMY

Dec 18, 2026 · @Sebastian

## 1. Pitch und Leitplanken

**Baue eine Mine auf einem schlafenden Riesen. Lerne seinen Atem, manipuliere seine Träume und bring dein Gold in Sicherheit, bevor er die Augen öffnet.** Sleeping Giant ist ein aktives Incremental mit Risiko und Extraktion für einen Spieler. Gold zählt erst, wenn es vom Riesen herunter ist, und je unruhiger er schläft, desto reicher wird der Abbau.

| Eckdaten | Festlegung |
| --- | --- |
| Titel | Arbeitstitel „Sleeping Giant“, endgültiger Name offen \[Offen E-01\] |
| Genre | aktives Incremental, Risiko und Extraktion |
| Spieler | 1 |
| Plattform | PC über Steam, Steam Deck |
| Lauf | 6 bis 10 Minuten |
| Spielzeit | 3 bis 5 Stunden bis zum Abspann, 25 bis 35 Läufe |
| Technik | Godot 4.7.2 .NET, C#, Kern ohne Engine |
| Sprachen | Deutsch und Englisch |
| Preis | 6,99 € |
| Laufende Kosten | keine: keine Server, kein Sprachmodell im Spiel |

**Leitplanken für jede Entscheidung**

1. **Gier vor Geduld.** Mutiges Spiel muss pro Minute mehr bringen als vorsichtiges. Jede Regel wird daran gemessen.
2. **Der Riese ist das System.** Er hat Zonen, Phasen und Gewohnheiten, die man lernen und ausnutzen kann. Er ist keine Gefahrenleiste mit Kulisse.
3. **Keine Leiste, nur Zeichen.** Der Schlaf ist nur an Atem, Herzschlag, Lid und Ton ablesbar.
4. **Verlust tut weh, beendet aber nichts.** Beim Aufwachen geht nur ungesichertes Gold verloren, nie Maschinen oder Fortschritt.
5. **Automatisiert wird Arbeit, nie Entscheidung.** Risiko und Evakuierung bleiben immer beim Spieler.
6. **Erst testen, dann malen.** Graubox mit Ton vor jeder Grafik.

**Kennzeichnung:** **\[Fest\]** gilt verbindlich. **\[Startwert\]** ist eine Zahl zum Ausbalancieren und liegt in Daten, nicht im Code. **\[Offen E-xx\]** entscheidet Sebastian, bis dahin gilt die Empfehlung aus Abschnitt 9. Grundlage sind das Konzept „Drei Spielkonzepte zur externen Prüfung“, das Gutachten von Fable 5.2 mit Rechenmodell und die externe Prüfung 1 vom 18.12.2026.

## 2. Spielablauf

Eine Partie besteht aus Läufen auf einem Riesen und der Werkstatt dazwischen. Drei Riesen schlafen unterschiedlich. Das Finale ist ein absichtlich geweckter Riese.

### Ablauf eines Laufs \[Fest\]

1. **Aufbauen, 0 bis 30 Sekunden:** Die Zeit läuft schon. Der Spieler setzt Maschinen in freigeschaltete Zonen und legt Transportwege zum Lager am Boden.
2. **Abbauen:** Hacken und Maschinen holen Gold aus Adern. Es liegt zunächst ungesichert in der Zone.
3. **Abtransport:** Wagen und Seilbahnen bringen Gold ins Lager. Erst dort ist es gesichert.
4. **Lesen und reizen:** Der Schlaf wandert durch vier Phasen. Je unruhiger, desto mehr bringt jeder Schlag. Der Spieler entscheidet laufend, ob er Lärm macht, dämpft oder Werkzeuge einsetzt.
5. **Bewegungen:** Zucken und Umdrehen werfen ungesichertes Gold ab und legen neue Adern frei.
6. **Ende:** Der Spieler evakuiert selbst, der Riese wacht auf, oder der Morgen kommt nach 8 Minuten \[Startwert\]. In allen drei Fällen folgt die Evakuierung (Abschnitt 3).
7. **Abrechnung:** Gesichertes Gold, verlorenes Gold, Bestwert, neue Funde.

### Die Werkstatt zwischen den Läufen

- Gold kauft Maschinen, Upgrades, Werkzeuge für die Manipulation und neue Zonen.
- Ein Upgrade-Baum mit etwa 30 Knoten \[Startwert\] in drei Ästen: Abbau, Transport, Schlafkunde.
- Schlafkunde schaltet Wissen frei, zum Beispiel ein feineres Atemgeräusch oder das Vorzeichen für das Umdrehen. Sie ersetzt nie das Lesen selbst durch eine Anzeige.

### Die drei Riesen und das Finale

| Riese | Schlaf | Besonderheit | Freigeschaltet nach |
| --- | --- | --- | --- |
| Brom | ruhig, lange Zyklen (120 s) | Lernriese, wenige Bewegungen | Start |
| Ilse (eingebaut) | unruhig, halb so lange Zyklen wie Brom | zuckt oft, rund ein Drittel mehr Gold, eigene Zone Zopf | etwa 8 Läufen (14.000 Gold) |
| Orm (eingebaut) | Träumer, Zyklen 120 s | dreht sich im Traum um, dann liegt der Rücken oben und Brust und Herz unten | etwa 14 bis 20 Läufen |

Alle Zykluswerte sind \[Startwert\]. **Finale \[Fest\]:** Orm wird absichtlich geweckt. Während er aufsteht (etwa 60 Sekunden), öffnet sich der Weg zur Herzkammer. Wer dort Gold sichert und rechtzeitig herauskommt, sieht den Abspann. Danach gibt es Herausforderungen (feste Startwerte, Bestenliste) und Bestzeiten.

### Spielzeit

Ein Lauf dauert 6 bis 10 Minuten, eine Partie bis zum Abspann 3 bis 5 Stunden. Der erste Lauf endet nach höchstens 4 Minuten mit dem ersten Erwachen, damit jeder Spieler den Kernmoment früh erlebt \[Fest\].

## 3. Regelwerk

Der Riese hat einen verborgenen Wert „Unruhe“ von 0 bis 100. Lärm treibt sie hoch, der Schlafzyklus zieht sie zurück. Je höher die Unruhe, desto mehr bringt der Abbau. Bei 100 wacht er auf. Die Simulation läuft in festen Schritten von 0,1 Sekunden \[Fest\], die Startwerte unten sind pro Sekunde angegeben.

### Schlafmodell

- **Zyklus:** Der Ruhewert schwingt zwischen 10 und 50 \[Startwert\], bei Brom in 120 Sekunden, bei Ilse in 60 Sekunden mit Obergrenze 60.
- **Zug zur Ruhe:** Pro Sekunde nähert sich die Unruhe um 10 % des Abstands dem Ruhewert \[Startwert\].
- **Träume:** Mit 2 % pro Sekunde \[Startwert\] kommt ein Traumstoß von +5 bis +15. Er macht den Schlaf weniger vorhersehbar, ist aber an einem kurzen Seufzer hörbar.
- **Keine Anzeige \[Fest\]:** Die Unruhe ist nie als Zahl oder Leiste sichtbar.

### Phasen

| Phase | Unruhe | Ertrag | Erkennbar an | Besonderheit |
| --- | --- | --- | --- | --- |
| Tiefschlaf | 0–39 | ×2,0 | langsamer Atem, ruhiges Herz | sicherer Standardabbau |
| Unruhig | 40–64 | ×2,4 | Atem schneller, Finger zucken | zusätzliche Adern sichtbar |
| Traum | 65–84 | ×2,5 | Augen rollen unter dem Lid, Murmeln | Kristalladern (Wert 5) |
| Schwelle | 85–99 | ×4,0 | Lid flattert, Herz rast | nur hier Herzsteine, nötig für späte Upgrades |

Grenzen und Faktoren sind \[Startwert\]. Die Schwelle lohnt sich laut Rechnung nicht über den Ertrag, deshalb gibt es dort Herzsteine \[Fest\]. So geht man bewusst und kurz an die Grenze, statt dort zu bleiben.

### Lärm

| Quelle | Lärm pro Sekunde | Ertrag pro Sekunde |
| --- | --- | --- |
| Hacke (Klick oder automatisch) | 0,3 | 1 |
| Bohrer | 1,2 | 4 |
| Wagen in Fahrt | 0,3 | – |
| Seilbahn | 0,1 | – |
| Maschine fällt herunter | +8 einmalig | – |

Alle Werte \[Startwert\]. **Zonen verstärken Lärm:** Ohr ×2,5, Augenbereich ×2,0, Hand ×1,2, übrige ×1,0. Ein Dämpfer senkt den Lärm seiner Zone um 40 %.

### Gold und Transport

- **Ungesichert:** Abgebautes Gold liegt in seiner Zone. Die Menge ist als Haufen sichtbar, aber nicht als Zahl.
- **Gesichert:** Gold im Lager am Boden. Nur gesichertes Gold zählt \[Fest\].
- **Wagen:** Fassen 20 Gold, Rundfahrt 8 Sekunden ab Brustkorb \[Startwert\], längere Wege je Zone (Schulter 10 s, Augenbereich 14 s).
- **Seilbahn:** Fährt dauernd, 1,5 Gold pro Sekunde, leise, teuer.
- **Der Transport begrenzt das Risiko:** In der Rechnung verschiebt jeder zusätzliche Wagen die beste Strategie tiefer in die Traumphase. Mehr Transport heißt also, man kann mutiger sein. Dieser Zusammenhang ist gewollt \[Fest\].

### Bewegungen

- **Zucken:** Wenn die Unruhe 60 oder 80 überschreitet. 3 Sekunden Vorzeichen (Muskel spannt sich, Haut kräuselt sich in der Zone). Die Hälfte des ungesicherten Golds der Zone fällt herunter \[Startwert\]. Davon landet die Hälfte im Bergungsfeld und kann vom Sammler geholt werden, der Rest ist verloren. Jedes Zucken legt eine neue Ader frei.
- **Umdrehen:** Nur Orm, einmal pro Traumphase mit 40 % Wahrscheinlichkeit \[Startwert\], Vorzeichen 5 Sekunden. Zonen wechseln die Seite, Maschinen auf der falschen Seite rutschen ins Bergungsfeld und müssen neu gesetzt werden.
- **Hand schließt sich:** In jeder Traumphase einmal. Maschinen in der Hand werden eingeklemmt und sind 20 Sekunden blockiert.

### Aufwachen und Evakuierung

1. **Auslöser:** Unruhe 100, der Morgen nach 8 Minuten oder der Knopf „Rückzug“.
2. **Das Auge öffnet sich**, 12 Sekunden \[Startwert\]. Alle Wagen fahren mit dem, was sie tragen, und holen in dieser Zeit noch so viel, wie sie schaffen.
3. **Entscheidung:** In diesen 12 Sekunden schickt der Spieler Wagen gezielt in Zonen mit Kristallen oder Herzsteinen oder holt sie auf kurzen Wegen. Jeder Rückruf braucht 3 Sekunden, bis der Wagen reagiert.
4. **Er steht auf:** Was dann noch auf ihm liegt, ist verloren. Maschinen kehren unbeschädigt in die Werkstatt zurück \[Fest\].

Beim Knopf „Rückzug“ gilt dasselbe ohne Aufstehen. Der Spieler wählt also selbst den Zeitpunkt, verliert aber nichts außer der Restzeit.

### Manipulation

| Werkzeug | Wirkung | Pro Lauf |
| --- | --- | --- |
| Spieluhr | Unruhe −25 über 10 Sekunden | 1 |
| Schlafmittel | Ruhewert −25 für 90 Sekunden \[mit −15 und 60 Sekunden brachte es im Simulator nichts\] | 1 |
| Glocke | Unruhe +20 sofort, schiebt in den Traum | 2 |
| Feder | löst nach 3 Sekunden ein Zucken in einer gewählten Zone aus (legt Adern frei) | 2 |
| Kissen | erzwingt beim nächsten Traum ein Umdrehen (nur Orm) | 1 |

Wirkungen und Anzahl sind \[Startwert\]. Werkzeuge kosten Gold und werden in der Werkstatt freigeschaltet.

### Automatisierung

Automatisieren lassen sich Hacken, Wagen (fahren, wenn voll), Reparatur und Sammler. Nicht automatisierbar sind Bohrer an und aus, Werkzeuge und Rückzug \[Fest\].

### Rechenmodell und Balancing-Ziele

Ein vereinfachtes Modell (300 Läufe je Einstellung, Werte oben, 60 Sekunden Rüstzeit pro Lauf, Wahrnehmung mit ±6 Unruhe-Fehler) liefert:

| Einstellung | Beste Bohrgrenze | Vorsichtig (bis 40) | Blinde Gier | Gier: Erwachen |
| --- | --- | --- | --- | --- |
| Brom, 3 Wagen | 65 | 67 % des Besten | 76 % | 95 % |
| Brom, 4 Wagen | 70 | 49 % | 73 % | 99 % |
| Brom, 5 Wagen | 75 | 38 % | 66 % | 100 % |
| Ilse, 3 Wagen | 70 | 64 % | 60 % | 100 % |

Das Modell ist eine Abschätzung, nicht der Spielcode. Der echte Bot-Simulator (Abschnitt 6) muss diese Ziele erreichen \[Fest\]:

- Die beste Strategie liegt in der Traumphase, nie im Tiefschlaf.
- Vorsichtiges Spiel bringt höchstens 70 % der besten Strategie.
- Blinde Gier bringt höchstens 80 % und weckt den Riesen in mindestens 80 % der Läufe.
- Ohne Herzsteine ist das Finale nicht erreichbar, und Herzsteine gibt es nur in der Schwelle.

## 4. Inhalt

Die Demo zeigt einen Riesen mit drei Zonen, das Release drei Riesen mit je fünf bis sieben Zonen. Alle Zahlen sind \[Startwert\].

### Körperzonen

| Zone | Eigenheit | Entscheidung | Demo |
| --- | --- | --- | --- |
| Brustkorb | hebt und senkt sich mit dem Atem, Wagen sind auf dem Ausatmen 30 % schneller | Transport mit dem Atem takten | ja |
| Schulter | zuckt häufiger als andere Zonen | riskante Abkürzung zum Augenbereich | ja |
| Hand | schließt sich einmal pro Traum | Maschinen rechtzeitig herausziehen | ja |
| Ohr | Lärm rund ×2, dafür in jeder Phase Kristalle | nur wenige, leise Werkzeuge | nein |
| Bart | schluckt den Lärm, aber Wagen 50 % langsamer | eigene Seilbahn bauen | nein |
| Augenbereich | ab Traum die meisten Kristalle, Lärm ×1,5, erreichbar mit dem Kletterseil | hohes Risiko bewusst eingehen | nein |
| Herzregion | rhythmische Erschütterungen, Taktbohrer ×2,5 Ertrag | Maschinen im Takt betreiben | nein |

Ohr, Bart, Augenbereich und Herzregion sind seit dem 24.12.2026 auf Brom eingebaut. Die geltenden Zahlen stehen in `game/data/voll.json`.

### Maschinen

| Maschine | Aufgabe | Kosten | Demo |
| --- | --- | --- | --- |
| Hacke | leiser Abbau, per Klick oder automatisch | 0 | ja |
| Bohrer | schneller, lauter Abbau | 50 | ja |
| Wagen | Transport, 20 Gold je Fahrt | 40 | ja |
| Dämpfer | −40 % Lärm in der Zone | 80 | ja |
| Seilbahn | leiser Dauertransport | 200 | ja |
| Sammler | holt Gold aus dem Bergungsfeld | 3000 | nein |
| Taktbohrer | Bohrer, der dem Herzschlag folgt | 6000 | nein |
| Klemmkeil | hält die Hand einmal offen und legt dabei Kristalle frei, danach zerbrochen | 2500 | nein |

Sammler, Taktbohrer und Klemmkeil sind seit dem 24.12.2026 eingebaut. Die geltenden Preise stehen in `game/data/`.

Die Demo hat vier Maschinen und zwei Transportwege (Wagen, später Seilbahn), das Release 8 bis 10 Maschinen und 6 Module wie stärkere Bohrköpfe, größere Wagen oder leisere Räder.

### Werkzeuge zur Manipulation

Spieluhr und Glocke sind in der Demo enthalten. Schlafmittel, Feder und Kissen kommen im Release dazu (Wirkungen in Abschnitt 3). Schlafmittel und Feder sind seit dem 24.12.2026 eingebaut, das Kissen kommt mit Orm.

### Upgrade-Baum

| Ast | Beispiele | Knoten |
| --- | --- | --- |
| Abbau | Bohrköpfe, zweite Hacke, Kristallmeißel | 10 |
| Transport | Wagen +10 Gold, Atemtakt-Räder, zweite Seilbahn | 10 |
| Schlafkunde | Seufzer früher hörbar, Umdreh-Vorzeichen +2 Sekunden, Herzsteinsuche | 10 |

Späte Knoten (ab etwa Lauf 13) kosten Herzsteine, damit der Spieler die Schwelle aufsuchen muss. Alle 30 Knoten sind seit dem 24.12.2026 eingebaut.

### Umfang auf einen Blick

| Bestandteil | Demo | Release |
| --- | --- | --- |
| Riesen | 1 (Brom) | 3 |
| Zonen | 3 | 5–7 pro Riese |
| Maschinen | 4 | 8–10 |
| Werkzeuge | 2 | 5 |
| Upgrade-Knoten | 10 | etwa 30 |
| Spielzeit | 20–30 Minuten | 3–5 Stunden |

### Texte

Kaum Text: Namen, kurze Beschreibungen der Maschinen und Werkzeuge, ein Satz pro Upgrade, ein kurzer Prolog und Abspann. Geschätzt 2.500 Wörter je Sprache.

## 5. Oberfläche, Grafik und Ton

Ein einziger Bildschirm in seitlicher Ansicht: Der Riese liegt quer über das Bild, das Lager steht unten am Boden. Der Ton ist mindestens so wichtig wie das Bild, weil er die Unruhe trägt.

### Ansichten

| Ansicht | Inhalt |
| --- | --- |
| Lauf | Riese, Zonen, Maschinen, Goldhaufen, Wagenwege, Lager. Unten eine Leiste mit Maschinen und Werkzeugen, rechts der Knopf „Rückzug“. |
| Evakuierung | Zeitlupe auf 70 % \[Startwert\], das Auge im Vordergrund, Wagen als Ziehpfeile steuerbar |
| Abrechnung | gesichert, verloren, Herzsteine, neue Adern, Bestwert |
| Werkstatt | Upgrade-Baum, Maschinen, Werkzeuge, Auswahl des Riesen |

**Was nicht angezeigt wird \[Fest\]:** Unruhe, Phase und Zeit bis zum nächsten Zucken. Erlaubt sind nur der Lauf-Timer bis zum Morgen und die Menge im Lager.

### Grafik

- **Empfehlung für den Riesen \[Offen E-02\]:** ein Blockbench-Modell mit wenigen Knochen (Brustkorb, Arm, Hand, Kopf, Lid, Augapfel) vor einer orthografischen Kamera mit dem PS1-Shader aus Two-behind-the-wheel. Das Atmen geschieht über die Skalierung des Brustkorb-Knochens, das Zucken über kurze, vorbereitete Posen. Die Alternative sind 2D-Ebenen in Aseprite mit Verformung im Shader.
- **Umdrehen:** keine volle Animation. Bildschirm wackelt, Kamera kippt, Wechsel auf das gespiegelte Modell, Staub.
- **Maschinen und Wagen:** kleine Blockbench-Modelle, gut lesbar aus der Ferne.
- **Stil:** ein einheitlicher, von Hand nachbearbeiteter Look. KI-Bilder nur als Vorlage, nicht als fertige Grafik, damit das Spiel nicht wie die Flut der Idle-Spiele aussieht.
- **Kapsel:** das halb geöffnete Auge über einer winzigen Mine.

### Ton

| Signal | Bedeutung |
| --- | --- |
| Herzschlag | Tempo folgt der Unruhe (40 bis 140 Schläge pro Minute) |
| Atem | lang im Tiefschlaf, flach im Traum, stockend an der Schwelle |
| Seufzer | kündigt einen Traumstoß an |
| Knarzen des Lids | Schwelle, kurz vor dem Erwachen |
| Grollen | Vorzeichen eines Zuckens oder Umdrehens |

Die Musik von ACE-Step ist in Schichten aufgebaut, die der Stunde der Nacht folgen und weich überblenden. Wie unruhig er schläft, verrät sie nicht. Erst wenn er aufwacht, wechselt sie schnell. Ton kommt im Prototyp schon an Tag 2 \[Fest\]. Schlafkunde-Upgrades können Signale deutlicher machen, ersetzen sie aber nie durch eine Anzeige.

### Bedienung

Maus und Tastatur, Steam Deck mit Gamepad. Alle Tasten außer Escape und Eingabe lassen sich ändern. Vorgabe: Zahlentasten wählen Maschinen, Leertaste löst den Rückzug aus, Q und E wählen Werkzeuge. Die Evakuierung lässt sich auch mit dem Gamepad zielgenau steuern.

## 6. Technik

Aufbau und Regeln folgen `projekte/_vorlage-dotnet` der Spiele-Basis: Godot 4.7.2 .NET, Kern ohne Godot, xUnit, CI mit `-warnaserror` und mindestens 85 % Abdeckung des Kerns. Neu ist, dass das Verhalten des Riesen eine eigene Bibliothek wird, die Steal from the Giant später übernimmt.

**.NET-Version \[Offen E-03\]:** Die Vorlage nutzt .NET 8, dessen Unterstützung im November 2026 endete. Empfehlung: das neue Projekt direkt auf die aktuelle LTS-Version heben, wenn Godot 4.7.2 sie unterstützt. Das ist vor Phase 0 zu prüfen.

### Projektstruktur

```
sleeping-giant/
├─ giant-core/            GiantCore, enginefrei, wiederverwendbar
│  ├─ Sleep/              SleepState, Cycle, Phase, DreamPulse
│  ├─ Noise/              NoiseSource, ZoneAmplifier
│  ├─ Motion/             Twitch, TurnOver, HandClose, Omen
│  ├─ Wake/               WakeSequence
│  └─ Random/             StableHash
├─ core/                  SleepingGiant.Core, enginefrei
│  ├─ Mining/             Vein, Machine, Yield
│  ├─ Transport/          Cart, Cableway, Route, Storage
│  ├─ Tools/              Tool, ToolEffect
│  ├─ Run/                RunState, RunEngine, Command, RunEvent, Evacuation
│  └─ Meta/               Workshop, UpgradeTree, Profile, SaveGame
├─ game/
│  ├─ data/               giants/*.json, machines.json, tools.json, upgrades.json, balance.json
│  ├─ locale/texts.csv
│  ├─ scenes/             Run.tscn, Workshop.tscn
│  └─ src/                Boot, GiantView, ZoneView, MachineView, CartView, Hud, Audio, Workshop
├─ tests/                 GiantCore.Tests, SleepingGiant.Core.Tests
└─ tools/Simulation/      Bot-Simulator, Bericht als CSV
```

### Schnittstellen des Kerns

```csharp
// GiantCore
public sealed record GiantInput(double Noise, IReadOnlyList<ToolUse> Tools);
public sealed record GiantStep(SleepState State, IReadOnlyList<GiantEvent> Events);
GiantStep Advance(SleepState state, GiantDefinition def, GiantInput input, ulong seed, long tick);

// SleepingGiant.Core
public abstract record Command(long Tick);
public sealed record PlaceMachine(long Tick, string MachineKey, string ZoneKey) : Command(Tick);
public sealed record SetDrill(long Tick, int MachineId, bool On) : Command(Tick);
public sealed record SendCart(long Tick, int CartId, string ZoneKey) : Command(Tick);
public sealed record UseTool(long Tick, string ToolKey, string? ZoneKey) : Command(Tick);
public sealed record Retreat(long Tick) : Command(Tick);

RunStep Step(RunState state, IReadOnlyList<Command> commands); // ein Schritt von 0,1 s
RunResult Finish(RunState state);                             // Abrechnung
```

**Ereignisse** (`GiantEvent`, `RunEvent`): `PhaseChanged`, `DreamPulse`, `OmenStarted`, `Twitch`, `TurnOver`, `HandClosed`, `WakeStarted`, `GoldMined`, `GoldSecured`, `GoldDropped`, `VeinRevealed`, `MachineDislodged`, `RunEnded`. Die Ansicht liest nur Zustand und Ereignisse und rechnet nichts selbst.

### Datenformate

Alle Dateien sind JSON mit fester numerischer `id` und einem `key` für Verweise und Texte.

**giants/brom.json**

```json
{ "id": 1, "key": "brom",
  "cycle": { "seconds": 120, "low": 10, "high": 50 },
  "pull": 0.10, "dream": { "chancePerSecond": 0.02, "min": 5, "max": 15 },
  "phases": [ { "key": "tief", "from": 0, "yield": 1.0 },
              { "key": "unruhig", "from": 40, "yield": 1.5 },
              { "key": "traum", "from": 65, "yield": 2.5 },
              { "key": "schwelle", "from": 85, "yield": 4.0 } ],
  "twitchAt": [60, 80], "turnOver": null,
  "zones": [ { "key": "brustkorb", "noise": 1.0, "cartSeconds": 8, "traits": ["atemtakt"] },
             { "key": "schulter", "noise": 1.0, "cartSeconds": 10, "traits": ["zuckt_oft"] },
             { "key": "hand", "noise": 1.2, "cartSeconds": 9, "traits": ["schliesst_sich"] } ] }
```

**machines.json**

```json
{ "machines": [
  { "id": 1, "key": "hacke", "noise": 0.3, "yield": 1, "cost": 0, "automatable": true },
  { "id": 2, "key": "bohrer", "noise": 1.2, "yield": 4, "cost": 50, "automatable": false },
  { "id": 3, "key": "wagen", "noise": 0.3, "capacity": 20, "cost": 40, "automatable": true },
  { "id": 4, "key": "daempfer", "zoneNoiseFactor": 0.6, "cost": 80 } ] }
```

**balance.json** enthält alle übrigen \[Startwert\]-Zahlen: Laufdauer 480 s, Evakuierung 12 s, Rückrufzeit 3 s, Verlust beim Zucken 0,5, Anteil im Bergungsfeld 0,5, Zeitlupe 0,7.

### Verbindliche Regeln für den Code \[Fest\]

1. **Zufall nur über `StableHash`** (Startwert, Tick, Zweck), nie über `System.Random` oder `GetHashCode()`.
2. **Reine Funktionen:** `Advance` und `Step` verändern keine Eingaben.
3. **Feste Schrittweite** von 0,1 Sekunden, unabhängig von der Bildrate.
4. **Alle Zahlen aus den Daten**, keine Balancing-Werte im Code.
5. **Speichern** heißt Profil und Werkstatt. Ein Lauf wird nicht mitten im Lauf gespeichert, kann aber aus Startwert und Befehlen exakt wiederholt werden.
6. **GiantCore kennt keine Maschinen und kein Gold.** Es nimmt nur Lärm und Werkzeuge entgegen und gibt Zustand und Ereignisse zurück.

### Bot-Simulator

`tools/Simulation` spielt tausende Läufe mit festen Strategien und schreibt eine CSV-Datei.

| Strategie | Verhalten |
| --- | --- |
| Vorsichtig | bohrt nur im Tiefschlaf |
| Phasenleser | bohrt bis zu einer Grenze, durchsucht 30 bis 100 |
| Blinde Gier | bohrt immer |
| Manipulator | nutzt Glocke zum Hineinschieben in den Traum und Spieluhr zum Abfangen |
| Herzsteinjäger | geht pro Lauf einmal kurz in die Schwelle |

Die Strategien sehen die Unruhe nur mit einem Fehler von ±6 \[Startwert\], wie ein Spieler, der Ton und Atem liest. Der Bericht prüft die Balancing-Ziele aus Abschnitt 3 und schlägt in der CI fehl, wenn eines verletzt ist.

### Pflichttests

- Gleicher Startwert und gleiche Befehle ergeben dasselbe Ereignisprotokoll.
- Ohne Lärm erreicht die Unruhe nie 100.
- Jede Phase wird von unten und von oben korrekt erkannt.
- Zucken entfernt genau den festgelegten Anteil ungesicherten Golds, gesichertes Gold bleibt unberührt.
- Beim Aufwachen verliert der Spieler keine Maschine.
- Herzsteine entstehen nur in der Schwelle.
- Die Balancing-Ziele aus Abschnitt 3 halten für alle Riesen in `giants/*.json`.

## 7. Umsetzung

Vier Phasen mit einem Test am Ende jeder Phase. Bis zum Release rechnet die externe Prüfung mit 4 bis 6 Monaten. Vor Phase 1 steht ein Test eines bestehenden Spiels mit Fremden, um Einstiegshürden kennenzulernen.

| Phase | Inhalt | Dauer | Ende, wenn |
| --- | --- | --- | --- |
| 0 Gerüst | Repository nach Vorlage, CI, GiantCore mit Schlafmodell und Tests | 1 Tag | CI grün, Unruhe-Verlauf als CSV |
| 1 Graubox | 2 Zonen, Hacke, Bohrer, Wagen, Herzschlag und Atem, Zucken mit Vorzeichen, Evakuierung, Aufwachen. Grafik aus Kisten. | 3 Tage | Graubox-Test bestanden |
| 2 Simulator | Bot-Simulator, Balancing-Ziele in der CI, Werkstatt mit 10 Knoten, Glocke und Spieluhr | 1 Woche | Ziele aus Abschnitt 3 erfüllt |
| 3 Demo | Brom fertig, 3 Zonen, 4 Maschinen, Grafik und Ton, Steam-Seite, Kapsel, Trailer-Clip | 6–8 Wochen | Demo-Test bestanden, Steam-Seite live |
| 4 Release | Ilse und Orm, Finale, 8–10 Maschinen, 5 Werkzeuge, Übersetzung, Steam Deck | 2–3 Monate | Release |

### Offene Punkte aus der Gesamtprüfung vom 24.12.2026

Noch nicht umgesetzt. Bei jedem Block zuerst hier nachsehen, was dran ist, und Erledigtes nach `docs/entscheidungen.md` übertragen.
Lösungen im Einzelnen: https://claude.ai/artifact/JazFtEaXFChT4gL7MHURFL, Befunde: https://claude.ai/artifact/Fs8PcHHSmZELcnG5oMQEMv.
Die Zahlen sind Vorschläge \[Startwert\].

| Wann | Punkt |
| --- | --- |
| Zuerst | Sebastian spielt drei Nächte mit Ton und urteilt, ob sich die Gier richtig anfühlt |
| Vor dem Spieltest (eingebaut am 24.12.2026) | Zeichen deutlicher: größeres Fenster mit dem Gesicht, sobald die Augen rollen; Atem hebt die Brust bei Unruhe stärker; Lampen flackern im Takt des Herzens |
| Vor dem Spieltest (eingebaut am 24.12.2026) | Protokoll, das Tester zurückschicken können |
| Spieltest | erst 3 bis 5 Bekannte, dann 8 Fremde. Fällt das Spiel durch, sind wieder die Regeln dran |
| Demo, Regeln (eingebaut am 24.12.2026) | eine Laune je Nacht ab der dritten Nacht; Hand und Bein mit 1,5-fachen Kristallen; Glocke öffnet eine Kristallader und bringt mindestens 5 % (Ziel im Simulator); Aufgabe für die Spieluhr |
| Demo, Ereignisse (eingebaut am 24.12.2026) | Zufallsereignisse mitten in der Nacht, alle angekündigt und mit einer Entscheidung: Eine Eule landet auf ihm und ruft, man kann sie verscheuchen. Eine Sternschnuppe legt kurz eine Kristallader frei. Er redet im Schlaf und verrät, wie es weitergeht |
| Demo, Regeln (eingebaut am 24.12.2026) | Vorsicht für Anfänger weniger arm |
| Demo, Rahmen (eingebaut am 24.12.2026) | Titelmenü, neues Spiel statt „Spielstand löschen“, Sprache, Regler für Geräusche, Pause bei Fokusverlust |
| Demo, Rahmen (eingebaut am 24.12.2026) | Ende der Demo mit dem Seil zum Augenbereich; Länge 5 bis 6 Nächte (Ziel im Simulator) |
| Demo, Rahmen (eingebaut am 24.12.2026) | Tastenbelegung und Bildrate |
| Demo, Ton (eingebaut am 24.12.2026, noch nicht angehört) | Hackenschlag neu geschnitten, Bohrer als Schleife an der Stelle, wo Anfang und Ende am besten zusammenpassen, Schwelle ohne Trommel, echte Geräusche für Grollen, Knarren und Griff; Musik folgt der Nacht statt der Phase |
| Demo, Technik (eingebaut am 24.12.2026) | Phasengrenzen in `GiantView.cs` und `SynthAudio.cs` aus den Daten; Symbol und Version |
| Demo, Technik | Reste aus dem Export (`.pdb`-Dateien bleiben bis zum Spieltest für lesbare Fehlerberichte); im KI-Protokoll fehlen Freigabe und Ähnlichkeitsprüfung, beides macht Sebastian |
| Fertiges Spiel (eingebaut am 24.12.2026) | Herzsteine, Sammler, Taktbohrer, Klemmkeil, Schlafmittel, Feder und 20 weitere Verbesserungen, getrennt von der Demo |
| Fertiges Spiel (eingebaut am 24.12.2026) | Zonen Ohr, Bart, Augen und Herz auf Brom |
| Fertiges Spiel (eingebaut am 24.12.2026) | Ilse mit der Zone Zopf |
| Fertiges Spiel (eingebaut am 24.12.2026) | Orm mit der Zone Rücken, Umdrehen, Kissen und Wachposten |
| Fertiges Spiel (eingebaut am 24.12.2026) | Finale mit Horn, Herzkammer und Flucht, Abspann, Bestzeit |
| Fertiges Spiel (eingebaut am 24.12.2026) | Herausforderungen mit festen Startwerten und Bestenliste auf diesem Rechner, online erst nach der Veröffentlichung |
| Demo, Lizenzen (eingebaut am 24.12.2026) | Ton-Modelle in der Lizenzliste |
| Vor dem Verkauf | Sebastian registriert sich bei Stability AI. Das verlangt die Community License (Abschnitt III) bei kommerzieller Nutzung |
| Steam | Titel, Konto und App-ID, dann Cloud-Spielstand und Erfolge; Deck und Linux an echten Geräten. Next Fest Juni 2027: Anmeldung mit öffentlicher Seite bis 26.04.2027, Demo zur Prüfung bis 24.05.2027 |

### Tests und Abbruchkriterien

**Graubox-Test (Ende Phase 1):** 8 Fremde aus Incremental-Foren, je 20 Minuten, danach die Ansage „Der Test ist vorbei, du darfst aufhören“.

- **Bestanden, wenn:** die Hälfte nach dem ersten Aufwachen freiwillig neu startet, Tester eine geplante Evakuierung verschieben, um noch eine Ladung zu holen, und erklären können, wodurch der Riese aufwachte. Der wichtigste Satz: „Eigentlich sollte ich jetzt aufhören, aber eine Wagenladung geht noch.“
- **Gemessen wird:** wie oft freiwillig zusätzliches Risiko genommen wird, wie oft eine geplante Evakuierung verschoben wird, wie lange nach der Ansage weitergespielt wird.
- **Abbruch, wenn:** Tester den Riesen ignorieren und nur Zahlen optimieren, hauptsächlich warten, oder wenn der Bot-Simulator zeigt, dass sichere Kurzläufe dominieren und keine Regeländerung das in einer Woche behebt.

**Demo-Test (Ende Phase 3):** 15 bis 20 Fremde über die Steam-Demo oder ein Playtest-Programm.

- **Bestanden, wenn:** die mittlere Spielzeit 25 Minuten übersteigt, mindestens ein Drittel die Demo mehr als einmal startet und die Wunschliste in den ersten zwei Wochen nach Veröffentlichung der Seite wächst \[Startwert: 1.000\].
- **Abbruch oder Umbau, wenn:** die Mehrheit vor dem ersten Erwachen aufhört.

### Erster Auftrag an Claude Code

```
Lege im Repository sleeping-giant die Struktur aus Abschnitt 6 des Entwicklungskonzepts an
(docs/konzept.md), nach dem Vorbild von projekte/_vorlage-dotnet der Spiele-Basis.

1. giant-core/ als enginefreie Bibliothek GiantCore: SleepState, Cycle, Phase, DreamPulse,
   NoiseSource, Twitch mit Omen, WakeSequence, StableHash. Alle Zahlen aus game/data/giants/brom.json.
2. tests/GiantCore.Tests mit den Pflichttests aus Abschnitt 6, soweit sie GiantCore betreffen.
3. tools/Simulation: ein Kommandozeilenprogramm, das 300 Läufe von 480 s mit konstantem Lärm
   (0 / 1 / 3 / 5 pro Sekunde) simuliert und Unruhe, Phase und Ereignisse als CSV ausgibt.
4. CI mit -warnaserror und Abdeckung >= 85 % für GiantCore.

Noch keine Godot-Szene, keine Maschinen, kein Gold. Zufall nur über StableHash.
Zum Schluss: kurzer Bericht, welche Werte aus dem Konzept sich in der Simulation anders verhalten als erwartet.
```

## 8. Markt und Vermarktung

Incrementals sind gefragt, aber überflutet, und der nächste Konkurrent besetzt den mechanischen Kern. Sleeping Giant muss sich über den lebenden Riesen, die Schlafphasen und die Manipulation abgrenzen. Stand der Zahlen: 18.12.2026.

| Titel | Was er zeigt | Zahlen |
| --- | --- | --- |
| [Dwarf Eats Mountain](https://store.steampowered.com/app/4078200) | Abbau, Katastrophen durch Abbau, Gold heimtragen: größte mechanische Überschneidung | Mai 2026, 9,99 $, 1.444 Rezensionen, 82 % positiv |
| [The Wandering Village](https://store.steampowered.com/app/1121640/The_Wandering_Village/) | Siedlung auf einem lebenden Riesenwesen | Genre-fremd, aber gleiches Bild |
| [Incredig](https://store.steampowered.com/app/5504040) | Graben mit Rhythmus, Gold zum Rig bringen | geplant für das 2. Quartal 2027 |
| [SCRAP THE GIANT](https://store.steampowered.com/app/5231510) | leblosen Roboter zerlegen, bis 20 Spieler | Februar 2027, belegt das Wort „Giant“ |
| [No Asteroids](https://www.steampageanalyzer.com/games/5527800), [Keep on Mining!](https://store.steampowered.com/app/3769130/Keep_on_Mining/) | erfolgreiche Incrementals im Umfeld | 7,99 $ mit 4.266 bzw. 4,99 $ mit 3.147 Rezensionen |

- **Quote:** 2025 erreichten 2,79 % der Incrementals 1.000 Rezensionen, gegenüber 2,99 % im Gesamtmarkt ([How To Market A Game](https://howtomarketagame.com/2026/01/27/what-the-hell-happened-in-2025/)). Das Genre ist also nicht überdurchschnittlich, aber deutlich besser als Puzzle.
- **Flut:** 2026 erschienen bis Anfang September 1.811 Idle-Spiele, viele mit KI-Kennzeichnung ([PC Gamer](https://pcgamer.com/gaming-industry/steam-week-in-review-54-idle-games-released-on-steam-last-week-and-many-look-eerily-similar)).
- **Next Fest:** Das Fest im Februar 2027 fällt aus, das nächste ist im Juni 2027 ([Steamworks](https://partner.steamgames.com/doc/marketing/upcoming_events/nextfest/june_2027)). Die Demo sollte bis dahin stehen.

### Positionierung

- **Aktives Incremental mit Risiko und Extraktion**, nicht Idle. Tags: Incremental, Extraction, Strategy, Atmospheric. Nicht: Idler, Clicker.
- **Pitch:** „Baue eine Mine auf einem schlafenden Riesen. Lerne seinen Atem, manipuliere seine Träume und bring dein Gold in Sicherheit, bevor er die Augen öffnet.“
- **Preis:** 6,99 €, Startrabatt 10 %.

### Plan

1. Steam-Seite mit Kapsel (halb offenes Auge) ab Phase 3, so früh wie möglich.
2. 15-Sekunden-Clip: Das Lid zuckt, die Wagen sind voll, der Rückzug beginnt.
3. Öffentliche Demo vor dem Next Fest im Juni 2027.
4. Ansprache von Incremental-Kanälen auf YouTube und Reddit mit der Demo, nicht mit Bildern.
5. Release frühestens sechs Wochen nach der Demo, wenn die Wunschliste wächst.

## 9. Risiken und offene Entscheidungen

Die größten Risiken sind die Nähe zu Dwarf Eats Mountain und die Bewegung des Riesen. Beide werden vor jeder Grafik geprüft.

| Risiko | Gegenmaßnahme | Prüfung |
| --- | --- | --- |
| Wird als Klon von Dwarf Eats Mountain gelesen | Riese, Schlafphasen und Manipulation in Kapsel und Clip zeigen. Dwarf Eats Mountain vor Phase 1 selbst spielen. | Demo-Test: Fragen nach Vergleichsspielen |
| Vorsicht gewinnt doch | Bot-Simulator mit Balancing-Zielen in der CI | Phase 2 |
| Spieler warten statt zu entscheiden | Zucken, Hand und Herzsteine erzwingen Handeln, Automatisierung nur für Arbeit | Graubox-Test |
| Ohne Anzeige verstehen Spieler den Schlaf nicht | deutliche Töne, Lernriese Brom, erster Lauf endet mit Erwachen | Graubox-Test: Tester erklären das Aufwachen |
| Bewegung des Riesen wirkt billig | Graubox mit Ton zuerst, wenige Knochen, kurze Posen | Phase 3 |
| Umfang wächst wie im ursprünglichen Chat | Release-Umfang aus Abschnitt 4 ist die Obergrenze | jede Phase |

### Offene Entscheidungen

| Nr. | Frage | Empfehlung |
| --- | --- | --- |
| E-01 | Endgültiger Titel | vor der Steam-Seite prüfen, kein „Giant“ im Titel wegen SCRAP THE GIANT. „Don’t Wake the Giant“ ist laut ChatGPT-Chat schon von einem Browserspiel belegt (nicht geprüft). |
| E-02 | Riese als Blockbench-Modell oder 2D-Ebenen | Blockbench mit PS1-Shader, weil das Werkzeug und der Shader schon da sind |
| E-03 | .NET 8 oder aktuelle LTS-Version | aktuelle LTS-Version, wenn Godot 4.7.2 sie unterstützt |
| E-04 | Lauf mitten drin speichern? | nein, Läufe sind kurz |
| E-05 | Herausforderungen mit Online-Bestenliste? | erst nach dem Release |

### Verhältnis zu Steal from the Giant

Steal from the Giant ist ein eigenes Spiel, kein Modus. Es übernimmt GiantCore, das Riesenmodell, Ton und Musik, aber keine Steuerung, Ansicht oder Wirtschaft. Ob es kommt, entscheidet der Erfolg dieses Spiels. Bis dahin gilt für GiantCore: keine Annahme, die nur für einen Spieler stimmt, etwa eine einzelne Lärmquelle oder ein einziger Beobachter.
