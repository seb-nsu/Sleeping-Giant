# Mehr Stimmung: Proben und Entscheidung (29.12.2026)

**Entschieden von Sebastian am 29.12.2026:** Atem, Kristalle und Nebel sind an. Der Lichtschein (Glow) ist ein Schalter in den Einstellungen und
standardmäßig aus. Eine Tonwertkurve gibt es nicht. Bilder und Tabellen unten stammen vom Vergleich davor, die Schalter dafür (`--stimmung`) sind wieder ausgebaut.

Der Code steht in `game/src/Atmosphere.cs` (Nebel, Schein), `Look.cs` (Kristalle, Lampen) und `GiantView.cs` (Atem).

Danach gemessen, Grafik im Prozessor, Mittelwert in Millisekunden:

| | Nacht | Traum |
| --- | --- | --- |
| 1280×720 | 7,8 | 6,4 |
| 1920×1080 | 15,2 | 11,9 |
| 1920×1080 mit Lichtschein | 19,1 | nicht gemessen |

**Seit 30.12.2026** rechnet die 3D-Szene mit groben Bildpunkten nur noch in deren Auflösung (`PixelLayer.cs`), die Zeiten oben sind also überholt.
Vollversion auf der Grafik im Prozessor des Spiele-PCs, 1920×1080, Grafikzeit in ms (Effekt `grobe-aufloesung` in `leistung.py`):

| Szene | volle Auflösung | grobe Auflösung |
| --- | --- | --- |
| Nacht | 16,3 | 6,8 |
| Nacht mit Lichtschein | 22,8 | 9,3 |
| Traum | 12,4 | 5,3 |
| Aufstehen | 8,6 | 4,1 |

Damit liegt die Nacht unter dem Startwert von 12 ms, auch mit Lichtschein. Ein Steam Deck ist nicht gemessen.

## Vorschlag vor der Entscheidung

| Probe | Was man sieht | Vorschlag |
| --- | --- | --- |
| Atem | Eine dichtere, kalte Wolke zieht beim Ausatmen über den Bart. Eine kleine Wolke gab es schon. | **an**: Der Atem ist eine Regel des Spiels, größer liest man ihn besser. Kaum Kosten. |
| Kristalle | Kristalle leuchten stärker und werfen türkises Licht auf den Körper. Bisher leuchteten sie schwach. | **an**: Man sieht, wo Kristalle liegen. Der Lichtfleck könnte etwas kleiner sein. |
| Nebel | Berge und Waldrand treten zurück, der Riese löst sich vom Hintergrund. Himmel und Vordergrund bleiben klar. | **an**, vielleicht schwächer: Beim Aufstehen verlieren die Berge fast ihre Schneekappen. |
| Glow | Laternen, Sternschnuppe und das rote Herz der Maschine bekommen einen Schein. | **später, als Schalter in den Einstellungen**: schön, aber mit Abstand am teuersten. |
| Tonwertkurve | Dunkles etwas blauer, der Mond nicht mehr reinweiß. | **aus lassen**: kaum Gewinn, der Mond wirkt stumpfer. |

Der PS1-Look hält bei allen fünf, weil Punktraster und Farbstufen erst danach kommen und auch auf Nebel und Schein wirken.

## Bilder

Aus dem laufenden Spiel bei 1280×720, die Nacht ist angehalten und das Lampenlicht festgestellt. Kleine Unterschiede bei Zwergen und
Glühwürmchen gehören nicht zu den Proben.

**Nacht**
![Nacht mit jeder Probe](stimmung-nacht.jpg)

**Traum, ganzer Riese**
![Traum mit jeder Probe](stimmung-traum.jpg)

**Sternschnuppe**
![Sternschnuppe ohne und mit Glow](stimmung-stern.jpg)

**Aufstehen**
![Aufstehen mit Nebel und Tonwertkurve](stimmung-aufstehen.jpg)

Den heutigen Stand ohne und mit Lichtschein aufnehmen: `godot --path game --resolution 1280x720 -- --spieltest=stimmung --fall=nacht --ohne-leiste --ordner=bilder`
(Fälle: `nacht`, `traum`, `stern`, `aufstehen`).

## Zeit der Grafikkarte

Gemessen mit `tools/pruefen/leistung.py`, 4 Sekunden je Durchgang, Mittelwert in Millisekunden. Startwert der Spiele-Basis: höchstens 12 ms auf dem
schwächsten Zielrechner.

### Vorher, ohne Proben

| Szene | Grafik im Prozessor, 1280×720 | Grafik im Prozessor, 1920×1080 | RX 7900 XT, 1920×1080 |
| --- | --- | --- | --- |
| Nacht | 7,5 | **14,5 bis 14,7** | 0,5 |
| Traum | 6,2 | 11,5 bis 11,6 | 0,4 |
| Aufstehen | 4,1 | 7,7 | 0,3 |

Schon ohne Proben liegt die Nacht bei 1920×1080 über dem Startwert. Die Schatten kosten in der Nacht bei 1280×720 0,9 ms, die groben Bildpunkte 0,4 ms.
Höchstens 273 Zeichenaufrufe und rund 226.000 Dreiecke, ein Licht mit Schatten: alles unter den Startwerten.

### Mit Proben, Grafik im Prozessor

| | Nacht | Traum |
| --- | --- | --- |
| 1280×720, alle fünf | 9,8 (+2,3) | 8,2 (+2,0) |
| 1920×1080, nur Glow | 18,6 (+4,1) | 15,4 (+3,8) |
| 1920×1080, die vier anderen | 15,4 (+0,9) | 12,1 (+0,5) |

Einzeln bei 1280×720, je durch Weglassen gemessen (die Uhr selbst schwankt um bis zu 0,04 ms):

| Probe | Nacht | Traum | Aufstehen |
| --- | --- | --- | --- |
| Atem | nicht messbar | 0,04 | nicht messbar |
| Kristalle | 0,08 | 0,08 | nicht messbar |
| Nebel | 0,2 | 0,17 | 0,07 |
| Glow | 1,8 | 1,7 | 1,7 |
| Tonwertkurve | 0,1 | 0,12 | 0,06 |

Auf der RX 7900 XT kostet alles zusammen 0,1 bis 0,2 ms. Dort schwanken die Werte so stark wie die einzelnen Proben, deshalb stehen sie hier nicht.

## Was offen ist

- **Annahme:** Die Grafik im Prozessor (AMD Radeon, Ryzen-Desktop) steht für einen schwachen Rechner. Auf einem Steam Deck ist nichts gemessen. Es hat
  1280×800 Bildpunkte und vermutlich mehr Leistung als dieser Chip.
- Mit angeschlossenem Bildschirm und zweiter Grafikkarte schwankte die Bildrate zeitweise stark, während die Zeit der Grafikkarte ruhig blieb.
  Bilder je Sekunde stehen deshalb nicht in den Tabellen. Eine Messung mit allen fünf Proben bei 1920×1080 ergab in dieser Lage 23 bis 24 ms. Das ist mehr als die
  Summe der Teile, ich halte es für einen Störwert.
- Gemessen ist nur mit Brom, nicht mit Ilse, Orm oder im Finale.
