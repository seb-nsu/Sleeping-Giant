# Bildbewertung von drei Szenen (29.12.2026)

Nach Abschnitt 10 der Art-Bible-Vorlage der Spiele-Basis. Bilder aus dem laufenden Spiel (automatischer Lauf mit festem Startwert, 1280×720, ohne
Proben). 0 = Platzhalter, 1 = einfach, 2 = gut und eigenständig, 3 = Vorzeigestück. Bewertet hat Claude, das Urteil von Sebastian steht aus. Alles unter
2 steht unten als Vorschlag, geändert ist nichts.

## Zahlen

| Kategorie | Ruhige Nacht | Traum | Aufstehen |
| --- | --- | --- | --- |
| Stil | 3 | 3 | 3 |
| Riese | 2 | 2 | 3 |
| Vorzeichen und Gefahr | 2 | **1** | 2 |
| Belohnung und Bedienbares | 2 | 2 | 2 |
| Umgebung | 2 | 2 | 2 |
| Material und Textur | 2 | 2 | 2 |
| Licht und Bild | **1** | **1** | 2 |
| Effekte und Bewegung | 2 | **1** | 2 |
| Oberfläche | 2 | **1** | 2 |
| Leistung | **1** | 2 | 2 |

Durchgefallen im Sinn der Vorlage ist keine Szene: keine Platzhalter, kein abgeschnittener Text (460 Texte auf Deutsch und Englisch
geprüft), die Bedienung läuft mit echten Eingaben. Bestanden (nichts unter 2) hat nur das Aufstehen.

## Ruhige Nacht

![Ruhige Nacht](vergleich/bewertung-tief.jpg)

- **Stil 3:** Moos, Haut, Flicken und Holz tragen das Thema auch ohne Farbe, das Punktraster hält alles zusammen.
- **Riese 2:** Bauch, Hand und Tattoo sind sofort zu erkennen. Der Kopf steht am Rand, dass er ein Gesicht hat, sagt erst das Schild.
- **Vorzeichen 2:** In dieser Phase droht nichts, und so sieht es auch aus.
- **Belohnung 2:** Goldhaufen und Wagen sind klar, Zwerge und Bohrer auf dem Rücken winzig.
- **Umgebung 2:** Gleis vorn, Riese in der Mitte, Berge hinten. Die Wiese unten ist etwas leer, dort liegen aber die Knöpfe.
- **Material 2:** Ein Raster, eine Palette, Stein und Moos mit Struktur.
- **Licht 1:** Mondlicht von links oben ist da, aber Riese und Berge liegen im selben Blaugrau und gleich hell. Laternen haben keinen Schein.
- **Effekte 2:** Atem, Glühwürmchen und Lampen hängen an etwas im Spiel.
- **Oberfläche 2:** Holztafeln passen zum Spiel, nichts ist verdeckt.
- **Leistung 1:** 14,5 ms auf der Grafik im Prozessor bei 1920×1080, der Startwert ist 12.

## Traum

![Traum](vergleich/bewertung-traum.jpg)

- **Stil 3**, **Umgebung 2** und **Material 2:** wie in der ruhigen Nacht.
- **Riese 2:** Das Fenster zeigt das Gesicht, gekrümmte Finger zeigen die Unruhe.
- **Vorzeichen 1:** Den Traum erkennt man im Bild durch das Fenster mit den rollenden Augen und schneller schlagende Lampen. Der einzelne Traumstoß ist nur zu hören, im Bild kündigt ihn nichts an.
- **Belohnung 2:** Die Goldhaufen wachsen sichtbar. Kristalle, der Grund zu bleiben, sind nur ein paar blaue Punkte.
- **Licht 1:** wie in der ruhigen Nacht. Nur die Lampen am Gleis zeigen die Gefahr, die Szene selbst bleibt gleich hell.
- **Effekte 1:** Atemwolken sind da, aber klein. Ein Traumstoß hat keine sichtbare Form.
- **Oberfläche 1:** Das Fenster mit dem Gesicht verdeckt Beine und Gürtel, also einen Teil der Zone Bein. Wer die Kamera nicht verschiebt, sieht dort nichts.
- **Leistung 2:** höchstens 11,6 ms, knapp unter dem Startwert.

## Aufstehen

![Aufstehen](vergleich/bewertung-aufstehen.jpg)

- **Stil 3:** Der Bezug zur winzigen Mine ist das stärkste Bild des Spiels.
- **Riese 3:** Umriss, Gesicht und Zustand sind auf einen Blick klar.
- **Vorzeichen 2:** Sieben Stöße und das Gebrüll bauen sich auf.
- **Belohnung 2:** Hier gibt es nichts zu bedienen, ein Klick überspringt.
- **Umgebung 2:** Größenbezug durch Hütte, Wald und Berge.
- **Material 2:** Die Moosflecken wirken auf der Hose etwas zufällig.
- **Licht 2:** Mond und Hof geben eine klare Richtung, die Vorderseite dürfte dunkler sein.
- **Effekte 2:** Staub an den Füßen bei jedem Stoß, aber als runde, durchsichtige Kugeln etwas weicher als der Rest.
- **Oberfläche 2:** Während der Szene ist sie weg, danach kommt die Tafel.
- **Leistung 2:** 7,7 ms.

## Vorschläge für alles unter 2

| Wert | Vorschlag | Womit |
| --- | --- | --- |
| Licht in Nacht und Traum | Nebel in der Tiefe trennt Riese und Berge, die Kristalle setzen einen Farbakzent | Proben `nebel` und `kristalle`, fertig zum Ansehen |
| Vorzeichen im Traum | sichtbare Ankündigung des Traumstoßes im Gesicht | [Plan](riese-bewegungen.md), Schritt 3 |
| Effekte im Traum | größere Atemwolke | Probe `atem`, fertig zum Ansehen |
| Oberfläche im Traum | Fenster mit dem Gesicht etwas kleiner, oder es weicht aus, wenn die Maus dorthin fährt | neu, etwa ein halber Tag |
| Leistung der Nacht | zuerst auf einem Steam Deck messen, dann eine Einstellung „Schatten aus“ (0,9 ms bei 1280×720) oder die 3D-Szene kleiner rechnen. Die groben Bildpunkte verdecken das | neu, etwa ein halber Tag |
