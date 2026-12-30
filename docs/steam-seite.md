# Steam-Seite: Entwurf (23.12.2026, Texte vom 30.12.2026)

Entwurf von Claude. Titel und Endfassung entscheidet Sebastian. Beschrieben ist nur, was im Spiel schon geht: zuerst die Vollversion, die Demo hat davon Brom mit vier Zonen.

## Titel (E-01)

Gesucht wurde am 23.12.2026 nur über die Titelsuche im Steam-Shop. Marken, itch.io und andere Shops sind nicht geprüft.

| Vorschlag | Treffer bei Steam | Dafür | Dagegen |
| --- | --- | --- | --- |
| **One More Cart** (Empfehlung) | keiner | Sagt genau, worum es geht: eine Ladung geht noch. | Der Riese kommt nicht vor, die Kapsel muss ihn zeigen. |
| Before He Wakes | keiner | Spannung und Riese in drei Wörtern | klingt nach Horror |
| Dig While He Dreams | keiner | Abbau und Schlaf | länger, etwas sperrig |
| Don't Wake Brom | keiner | einprägsam | später kommen Riesen mit anderen Namen |

Belegt: „Heavy Sleeper“. „Giant“ im Titel fällt wegen SCRAP THE GIANT weg (Konzept E-01).

## Kurzbeschreibung

> **EN:** Build a mine on a sleeping giant. The worse he sleeps, the more gold you dig: read his breath, his heartbeat and his eyelid, send out one more cart, and get your gold to safety before he opens his eyes. An active incremental about greed and good timing.

> **DE:** Baue eine Mine auf einem schlafenden Riesen. Je unruhiger er schläft, desto mehr Gold bringt er. Lies Atem, Herzschlag und Augenlid, schick noch einen Wagen los und bring dein Gold in Sicherheit, bevor er die Augen öffnet. Ein aktives Incremental über Gier und gutes Timing.

## Lange Beschreibung

### Englisch

**There is no danger meter. There is only him.**
Brom is bigger than your screen. You learn how he sleeps by watching and listening: his breath quickens, his heart pounds, his fingers curl.

**Greed pays, until it doesn't**
Restless sleep makes every machine dig faster. Ring the bell to stir him on purpose, or wind up the music box to calm him down.

**Only gold in storage counts**
Carts need time for every trip. When he wakes, you have only seconds to decide which cart goes out once more.

**Every run builds the next**
Buy pickaxes, drills, dampers, carts and ropeways, open new parts of his body, and learn to sense his twitches earlier.

**Three giants, three kinds of sleep**
Brom twitches. Ilse hums in her sleep and hears you less while she does. Orm turns over and takes your mine with him.

**The night has guests**
Chase off the magpie before it steals your gold and the midge before it bites. Use the rain after the thunder: it drowns out your drills.

**After the horn**
Five levels of restless nights, six challenges with medals and a new night of the day, every day.

### Deutsch

**Es gibt keine Gefahrenleiste. Es gibt nur ihn.**
Brom ist größer als dein Bildschirm. Wie er schläft, siehst und hörst du: Der Atem wird schneller, das Herz pocht, die Finger krümmen sich.

**Gier lohnt sich, bis sie es nicht mehr tut**
Unruhiger Schlaf lässt jede Maschine schneller graben. Weck ihn mit der Glocke ein Stück weit auf oder beruhige ihn mit der Spieluhr.

**Nur Gold im Lager zählt**
Wagen brauchen Zeit für jeden Weg. Wacht er auf, bleiben dir nur Sekunden für die Entscheidung, welcher Wagen noch einmal losfährt.

**Jeder Lauf baut den nächsten**
Kaufe Hacken, Bohrer, Dämpfer, Wagen und Seilbahnen, öffne neue Stellen auf seinem Körper und lerne, sein Zucken früher zu spüren.

**Drei Riesen, dreimal anderer Schlaf**
Brom zuckt. Ilse summt im Schlaf und hört dich solange schlechter. Orm dreht sich um und nimmt deine Mine mit.

**Die Nacht hat Gäste**
Verscheuch die Elster, bevor sie dein Gold stiehlt, und die Mücke, bevor sie sticht. Nutz den Regen nach dem Donner, er übertönt deine Bohrer.

**Nach dem Horn**
Fünf Stufen unruhiger Nächte, sechs Herausforderungen mit Medaillen und jeden Tag eine neue Nacht des Tages.

## Angaben

- **Tags:** Incremental, Extraction, Strategy, Atmospheric. Nicht: Idler, Clicker.
- **Preis:** 6,99 €, Startrabatt 10 % (Konzept).
- **Sprachen:** Deutsch und Englisch, keine Sprachausgabe.
- **KI-Angabe EN:** The music (ACE-Step) and some sound effects (Stable Audio) were generated with AI before release. Nothing is generated while you play.
- **KI-Angabe DE:** Die Musik (ACE-Step) und einige Geräusche (Stable Audio) wurden vorab mit KI erzeugt. Während des Spielens wird nichts erzeugt.

## Clip

Rohschnitt, 16 Sekunden, liegt unter `assets/sleeping-giant/referenzen/trailer-2026-12-23/rohschnitt-1.mp4` (außerhalb des Repos):
Betrieb auf Brom, die Hand geht hoch, das Auge öffnet sich, er steht auf. Aufgenommen mit `--write-movie` und `--ohne-leiste`
in 720p und hochgerechnet. Für die Endfassung in voller Auflösung neu aufnehmen.

## Vorbereitet, aber leer

- Wunschliste und Rückmeldung: Trägt man in `game/project.godot` unter `[spiel]` die Adressen `adressen/wunschliste` und `adressen/rueckmeldung` ein, erscheinen dafür Knöpfe im Titelmenü. Ohne Adresse gibt es keinen Knopf.
- Erfolge: 18 Schlüssel in `core/SleepingGiant.Core/Meta/Stats.cs` (`Achievement.All`), sie passen als API-Namen für Steam. Gemeldet wird noch nichts, dafür braucht es die App-ID.

## Offen

- Titel entscheiden, danach Marken und andere Shops prüfen.
- Kapselbild und Screenshots liegen als Entwurf in `assets/sleeping-giant/referenzen/steam-entwurf-2026-12-23` (außerhalb des Repos), Urteil steht aus.
- Steam-Konto und App-ID.
