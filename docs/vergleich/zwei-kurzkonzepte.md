# Zwei Kurzkonzepte: Zehn Zentimeter online und Riese als Koop-Bergung

Dec 18, 2026 · @Sebastian

## Zweck und Maßstab

Zwei Mehrspieler-Konzepte für Sebastians viertes Spiel, kürzer gefasst als die drei Hauptkandidaten, aber mit denselben Kriterien bewertbar. Beide tragen nur mit Freundesgruppen und Streamern, deshalb stehen sie im zweiten Glied.

- **Gewichtung:** Spaß 40 %, Potenzial 30 %, Markt 20 %, Machbarkeit 10 %, jeweils von 1 bis 10. Alle Noten sind Schätzungen ohne Prototyp.
- **Entwickler:** Solo, Godot 4.7.2 .NET (C#), KI-Werkzeuge. Hat ein Online-Partyspiel und ein Koop-Spiel in je etwa fünf Wochen gebaut, keines ist mit Fremden getestet. Teuer für ihn sind Animation, Text, Balancing und Playtests.
- **Marktrecherche** vom 18.12.2026 über Seitenabrufe. Das Hauptdokument „Drei Spielkonzepte zur externen Prüfung“ enthält den allgemeinen Markt und die Quellen.

## 1. Zehn Zentimeter online

Zehn Zentimeter online ist ein Partyspiel für 4 bis 6 Spieler: Nachbarn in einer Kleingartenkolonie verschieben nachts heimlich Zäune, finden morgens im Bildvergleich die Veränderungen und klagen sich in der Versammlung an. Geschätzter Gesamtwert 7,7 von 10, mit Freunden. Allein gegen Bots bleibt es bei etwa 6,6.

### Pitch

- **Ein Satz:** „Erobere die Welt. Zehn Zentimeter pro Nacht. Deine Nachbarn sitzen mit im Sprachchat.“
- **Kernmoment:** Morgens zwei Fotos der Kolonie nebeneinander. Jemand entdeckt, dass der eigene Zaun gewandert ist, und die Versammlung explodiert.
- **Abgrenzung zur Solo-Fassung:** Gegen Bots gewann in der Simulation die Untätigkeit. Mit Menschen entsteht der Streit von selbst, und der Beweis ist ein sichtbares Bild statt einer bloßen Behauptung.

### Ablauf einer Partie (etwa 20 Minuten, fünf Tage)

1. **Nacht, 30 Sekunden:** Jeder macht geheim einen Zug: einen Zaun um 10 cm versetzen, auch zwischen zwei fremden Gärten, eine Hecke pflanzen (verdeckt den Zaun), einen Stuhl aufstellen, ein Beweisfoto machen oder nichts tun. Wer fremde Grenzen verschiebt, kann Nachbarn belasten oder gegeneinander aufbringen.
2. **Morgen, 45 Sekunden:** Alle sehen das Foto von gestern und von heute und markieren gefundene Unterschiede. Die Darstellung ist überzeichnet, mit Lupe, umschaltbarem Vorher-Nachher und gut sichtbaren Bezugspunkten wie Zwergen und Pfosten. Wer eine Veränderung findet, hält ein Indiz in der Hand.
3. **Versammlung, 2 Minuten:** Anklagen, verteidigen, abstimmen. Eine Mehrheit setzt einen Zaun zurück oder beschließt eine Satzungsänderung, etwa „Hecken höchstens 1 Meter“.
4. **Wertung am Ende:** Nur Fläche und Stuhl zählen. Ansehen ist keine Punktquelle, damit Nettsein allein nicht gewinnt. Dazu kommen geheime persönliche Bauziele wie ein Teich oder ein Gewächshaus, die Fläche verlangen. Wer nichts tut, erreicht sie nicht.

### Technik und Umfang

- Der rundenbasierte Kern ohne Engine stammt aus dem bestehenden Konzept, mit Tests und Bot-Simulation. Netzcode und Lobbys kommen aus You-are-not-allowed (Annahme).
- Der Bildvergleich wird aus dem Spielzustand gerendert. Das Spiel kennt also jeden Unterschied und kann prüfen, was gefunden wurde.
- Bots füllen leere Plätze auf, sind aber keine Hauptattraktion.
- **Zeitschätzung:** Test ohne Code über Discord mit zwei Bildern pro Runde, 1 Woche. Spielbare Fassung 6 bis 8 Wochen, Release 3 bis 4 Monate.

### Markt

- **Das Thema zieht, der Preis steht unter Druck:** [Neighbors: Suburban Warfare](https://store.steampowered.com/app/2222400/) und [HOA Simulator](https://gg.deals/gb/game/hoa-simulator/) sind kostenlos. Neighbors hat 68 % positive von 1.196 Rezensionen. Es ist allerdings ein actionlastiges Kampfspiel, als Preisbeleg für eine politische Satire taugt es nur begrenzt.
- **Freundes-Spiele:** Laut [How To Market A Game](https://howtomarketagame.com/?p=6596) gilt das Segment als hungrig. Spitzentitel verlieren dort in 3 bis 9 Monaten viel Anteil an den gleichzeitigen Spielern ihrer Vergleichsgruppe. Eine allgemeine Lebensdauer folgt daraus nicht.
- **Preis:** 4,99 € oder ein Friends Pass (Umsetzung in Steamworks zu prüfen; Pakete mit mehreren Kopien erstellt Steam nicht mehr). **Vermarktung:** Clips von Anklagen und Streamer-Gruppen.

### Bewertung

| Kriterium | Note | Begründung |
| --- | --- | --- |
| Spaß | 8,5 mit Freunden, 7 allein | Streit mit sichtbarem Beweis, Satzung als Spielzug |
| Potenzial | 8,5 | Satzungen und Kolonien bieten viel Abwechslung. Rundenweise Politik liefert aber weniger Clips als körperliche Komik. |
| Markt | 6,5 | Starkes Thema, aber kostenlose Nachbarn und Abhängigkeit von Lobbys |
| Machbarkeit | 4,5 | Netzcode, Lobbys, Tests nur mit vier Menschen gleichzeitig |
| **Gesamt** | **7,7** |  |

### Risiken, Test und Abbruch

- **Größtes Risiko:** Ohne Spielerbasis stirbt es. Erst bauen, wenn You-are-not-allowed gezeigt hat, dass Lobbys mit Fremden voll werden.
- **Test:** ohne Code über Discord, zwei Bilder pro Runde, 4 Freunde und 4 Fremde.
- **Bestanden, wenn:** gestritten wird, die Bildsuche trägt und der Untätige nicht gewinnt.
- **Abbruch, wenn:** die Versammlung in Schweigen oder Absprachen endet oder der Bildvergleich lästig wirkt.

### Überarbeitung nach Prüfung 1

Ein OpenAI-Modell hat das Konzept am 18.12.2026 geprüft und mit 7,1 bewertet (Spaß 7, Potenzial 8, Markt 6, Machbarkeit 7). Release in 3 bis 5 Monaten. Übernommen und oben eingearbeitet:

- **Täterschaft war zu offensichtlich:** Wer seinen eigenen Zaun verschiebt, ist der einzige Profiteur. Jetzt darf jeder auch fremde Grenzen verändern, was plausible Verteidigungen schafft.
- **Untätigkeit bleibt ein Warnsignal:** Menschen spielen erst aggressiv und später defensiv. Geheime Bauziele zwingen zum Handeln, weitere Anreize sind wechselnde Vereinsauflagen und umkämpfte Gemeinschaftsflächen.
- **Die Versammlung ist das Hauptspiel:** Bei fünf Tagen mit je zwei Minuten ist die Hälfte der Partie Politik. Das Spiel wird deshalb zur politischen Kleingarten-Satire mit Beweisführung. Beispiele für Satzungsänderungen: Gartenzwerge gelten als Grenzmarkierung, rote Gartenstühle dürfen nicht bewegt werden, wer zweimal falsch beschuldigt wurde, erhält eine Entschädigung.
- **Zehn Zentimeter sind kaum sichtbar:** Bei 10 Metern Breite ist das 1 %, also wenige Pixel. Deshalb überzeichnete Darstellung und Lupe.

**Neuer Pitch:** „Sechs Kleingärtner. Eine lächerliche Satzung. Und jeder versucht, sich heimlich das Grundstück seiner Nachbarn anzueignen.“ **Meisterschaft:** Mehrheiten organisieren, Beweise manipulieren.

## 2. Riese als Koop-Bergung

Die Koop-Bergung ist ein Online-Koop für 2 bis 4 Spieler, ausgelegt auf zwei: Die Gruppe klettert über einen schlafenden Riesen, bricht Schätze heraus und trägt sie selbst über seinen Körper zum Seil. Jedes Geräusch kann ihn wecken, auch das Mikrofon. Geschätzter Gesamtwert 8,1 von 10, mit dem größten Risiko bei der Technik.

### Pitch

- **Ein Satz:** „Vier Diebe, ein schlafender Riese, eine schwere Kiste. Wer schreit, weckt ihn.“
- **Kernmoment:** Der Riese dreht sich im Schlaf um, der Boden kippt, zwei Spieler rutschen mit der Kiste ab, und alle müssen leise lachen.
- **Abgrenzung zur Einzelspieler-Fassung:** Allein gewinnt die Vorsicht. In der Gruppe ist niemand vorsichtig, und genau daraus entsteht das Chaos.

### Ablauf einer Expedition (15 bis 25 Minuten)

1. **Aufstieg:** Seil am Knöchel, Klettern über Rippen, Bart und Schulter. Der Riese ist das Level, und das Level atmet: Der Boden hebt und senkt sich.
2. **Abbau:** Schätze sitzen unter Schuppen, in Narben, unter dem Rüstungsrest. Werkzeug macht Geräusche.
3. **Tragen mit Physik:** Große Schätze brauchen zwei Träger. Erst am Seil abgelassen zählen sie.
4. **Lärm:** Werkzeug und Stürze machen Lärm, der Riese zeigt seinen Schlaf durch Atem und Lid. Das Mikrofon ist nur in bestimmten Momenten gefährlich: Öffnet sich sein Ohr, hören alle zehn Sekunden lang seinen Atem und müssen still sein. Die Mikrofon-Mechanik ist abschaltbar und kalibrierbar.
5. **Bewegungen:** Zucken schleudert lose Dinge weg und legt neue Adern frei. Umdrehen macht oben zu unten.
6. **Aufwachen:** Fluchtphase. Wer es zum Seil schafft, behält seine Beute, ungesichertes Gold geht verloren.
7. **Zwischen den Expeditionen:** gemeinsame Werkstatt, neue Riesen, Ausrüstung wie Dämpfer, Haken und leise Schuhe.

### Technik und Umfang

- **Schwerster Teil:** gemeinsam getragene Physik-Objekte im Netzwerk auf einem Boden, der sich bewegt. Ansatz: Der Riese ist technisch ein weitgehend statisches Level. Beim Umdrehen ändern sich Schwerkraftrichtung, Horizont, Kamera, Wind und Standfestigkeit, nicht die ganze Geometrie. Gemeinsames Tragen läuft über eine geführte Kiste mit festen Griffpunkten, deren Lage sich aus den Trägern berechnet.
- **Grafik:** Der Riese ist ein einziges großes Blockbench-Modell mit wenigen Zuständen (atmen, zucken, umdrehen, Auge auf). Die Spieler sind einfache Figuren im PS1-Look.
- **Mikrofon** als optionale, kalibrierbare Lärmquelle in kurzen Ohr-Momenten, nicht als Dauerstrafe. Das schützt Spieler ohne Mikrofon und mit lauter Umgebung.
- **Zeitschätzung:** Prototyp 1 Woche (Kapsel-Riese, eine Kiste für zwei, Seil, Mikrofonpegel). Demo 8 bis 10 Wochen, Release 8 bis 14 Monate (Prüfer).

### Markt

- **Freundes-Koop** gilt als hungrig. Spitzentitel verlieren in 3 bis 9 Monaten viel Anteil ihrer Vergleichsgruppe, eine allgemeine Lebensdauer folgt daraus nicht.
- **Nächster Namensnachbar:** In [SCRAP THE GIANT](https://store.steampowered.com/app/5231510) (Februar 2027) zerlegen bis zu 20 Spieler einen gefallenen, leblosen Roboter und bauen eine Fabrik. Aufwachen und Lärm kommen dort nicht vor. Das Thema ist nah, der Kern anders. Ein anderes Titelwort als „Giant“ ist nötig.
- **Extraktions-Koops:** Die nächsten Vergleichsspiele laut Prüfer sind R.E.P.O. (Beute mit Physik tragen, Extraktion), PEAK (gemeinsames Klettern, Abstürze), Lethal Company (Gier und Flucht) und The Wandering Village (ein lebendes Wesen als Welt). Eine exakte Marktlücke ist damit nicht belegt.
- **Preis:** 7,99 bis 9,99 €, Friends Pass prüfen. **Vermarktung:** fast nur über Clips und Streamer.

### Bewertung

| Kriterium | Note | Begründung |
| --- | --- | --- |
| Spaß | 8,5–9 | Das Level bewegt sich und sorgt für Komik, dazu Tragen zu zweit und das Mikrofon |
| Potenzial | 9 | Mehrere Riesen, Clip-Motor, Streamer-tauglich |
| Markt | 7 | Gefragtes Segment, aber dichte Konkurrenz (ungeprüft) |
| Machbarkeit | 4,5–5 | Netzwerk-Physik auf bewegtem Boden |
| **Gesamt** | **7,95–8,2** |  |

### Risiken, Test und Abbruch

- **Risiken:** Netzwerk-Physik, Tests nur mit 2 bis 4 Leuten gleichzeitig, Abhängigkeit von Streamern.
- **Test:** Prototyp in einer Woche, 3 Runden zu zweit und zu viert über echtes Internet mit unterschiedlichen Latenzen, davon mindestens zwei Fremde.
- **Bestanden, wenn:** nach dem Umdrehen ungefragt gelacht wird, jemand sofort „noch eine Runde“ sagt und beim Zuschauen ein Moment entsteht, der sich als Clip schneiden lässt.
- **Abbruch, wenn:** die gemeinsam getragene Kiste im Netzwerk nicht stabil läuft die Spieler vor allem gegen die Steuerung kämpfen oder die Runden ohne Lachen enden.

### Überarbeitung nach Prüfung 1

Der Prüfer sieht hier das größte virale Potenzial, aber auch das höchste Risiko: Netzwerk-Physik, bewegte Plattformen, gemeinsames Tragen, Klettern, Mikrofon und Latenz hängen alle voneinander ab. Bewertung 7,95 (Spaß 8,5, Potenzial 9,5, Markt 7, Machbarkeit 3), Release in 8 bis 14 Monaten. Übernommen und oben eingearbeitet:

- **Nur so viel Physik wie nötig:** ein statisches Level mit wechselnder Schwerkraft und Kamera und eine geführte Kiste mit Griffpunkten.
- **Mikrofon nur in Ohr-Momenten**, abschaltbar und kalibrierbar, damit Reden und Lachen nicht dauernd bestraft werden.
- **Ausgelegt auf zwei Spieler:** Drei und vier erhöhen das Chaos, das volle Erlebnis funktioniert zu zweit.
- **Sicherungsseil für Gestürzte:** Wer fällt, hängt am Körper. Andere ziehen ihn hoch, das macht Lärm, und eventuell muss Beute abgeworfen werden. Niemand sieht 17 Minuten lang zu.
- **Der Riese träumt:** Er führt die Hand zum Mund, bewegt die Beine, kratzt sich genau dort, wo gegraben wird, niest Dinge durch die Luft. Die Ereignisse sind angekündigt und erlernbar.

**Vergleichsspiele:** [R.E.P.O.](https://store.steampowered.com/app/3241660/REPO/), [PEAK](https://store.steampowered.com/app/3527290/PEAK/), Lethal Company, [The Wandering Village](https://store.steampowered.com/app/1121640/The_Wandering_Village/).

**Empfehlung des Prüfers:** aufbewahren und als Nachfolger des Riesen für einen Spieler sehen. Ein voller Produktionsstart erst nach einem bestandenen Technik-Test über echtes Internet. **Meisterschaft:** Bewegungsmuster vorhersehen, Transport koordinieren, improvisieren.

### Ein Spiel oder zwei: Verhältnis zum Riesen für einen Spieler

Riese allein und Koop-Bergung werden zwei Spiele mit gemeinsamem Kern, nicht ein Spiel mit zwei Modi. Sie teilen Thema und Riesen, unterscheiden sich aber in fast allem, was man tut.

|  | Riese allein | Riese als Koop-Bergung |
| --- | --- | --- |
| Was man tut | Maschinen planen, Transport steuern, Risiko abwägen | selbst klettern, tragen, rutschen, leise sein |
| Ansicht | ein Bildschirm, seitlich, Übersicht | eigene Figur in 3D auf dem Körper |
| Steuerung | Maus, Menüs, Upgrades | Laufen, Springen, Greifen |
| Technik | deterministische Simulation, kein Netzwerk | Netzwerk, Physik, Latenz |
| Spaßquelle | Gier und Planung | Chaos und Komik in der Gruppe |
| Steam-Publikum | Incremental-Spieler | Freundes-Koop und Streamer |

**Gemeinsam nutzbar:** das Schlafverhalten des Riesen (Phasen, Lärm, Zucken, Umdrehen, Träume), die Regeln für Beute und Risiko, Ton und Musik, das Modell des Riesen, Welt und Marke. Das ist wertvoll, aber der kleinere Teil der Arbeit. Steuerung, Ansicht, Leveldesign und Netzwerk lassen sich nicht teilen.

**Warum kein gemeinsames Spiel:**

- Eine Steam-Seite muss sich zwischen „aktives Incremental“ und „Koop-Chaos mit Freunden“ entscheiden. Mit beidem erreicht sie keine Zielgruppe richtig.
- Incremental-Spieler bewerten den Koop schlecht und umgekehrt.
- Der Umfang verdoppelt sich: zwei Spiele bauen, eines verkaufen.

**Geprüfte Wege:**

| Weg | Vorteil | Nachteil |
| --- | --- | --- |
| Zwei Spiele mit gemeinsamem Kern, erst das Spiel für einen Spieler | klarer Markt je Spiel, das zweite erbt Kern, Riesen, Ton und Publikum | Koop frühestens als Nachfolger |
| Ein Spiel für einen Spieler mit Koop-Modus (zwei Spieler teilen eine Mine) | günstig, nur Befehle im Netz, keine Physik | ohne körperliche Komik, kein eigener Kaufgrund |
| Koop-Bergung mit Solomodus und Werkstatt als Rahmen | ein Produkt | Solo ist das schwächere Erlebnis, volles Technikrisiko, 8 bis 14 Monate |

**Entscheidung:** der erste Weg. Das Verhalten des Riesen entsteht schon im Spiel für einen Spieler als eigenständiger C#-Kern ohne Engine, der Befehle annimmt und Ereignisse ausgibt. Er ist so gebaut, dass die Koop-Bergung ihn übernehmen kann. Ob der Koop kommt, entscheidet erst der Test des Spiels für einen Spieler.

## Vergleich und Fragen an die Prüfer

Die Koop-Bergung hat die höhere Decke, Zehn Zentimeter online den billigeren ersten Test. Zehn Zentimeter braucht 4 bis 6 Menschen gleichzeitig, die Koop-Bergung nur zwei Freunde und keine öffentliche Spielersuche. Dafür ist ihre Technik deutlich riskanter.

| Konzept | Gesamt eigen | Gesamt Prüfer | Release (Prüfer) | Mindestspieler | Erster Test |
| --- | --- | --- | --- | --- | --- |
| Riese als Koop-Bergung | 7,95–8,2 | 7,95 | 8–14 Monate | 2 | 1 Woche Prototyp zu zweit, über echtes Internet |
| Zehn Zentimeter online | 7,7 | 7,1 | 3–5 Monate | 4 | 1 Woche Discord-Test ohne Code |

1. Trägt Zehn Zentimeter online gegen kostenlose Nachbarschaftsspiele zu 4,99 €?
2. Ist rundenweise Politik clip-tauglich genug für Streamer?
3. Welche Extraktions-Koops kommen der Koop-Bergung am nächsten, und ist der Riese als bewegtes Level dort schon besetzt?
4. Ist gemeinsam getragene Physik auf bewegtem Boden für einen Solo-Entwickler realistisch, oder sollte das Tragen vereinfacht werden?
5. Reicht für die Koop-Bergung ein Test unter Freunden, oder braucht es vorher einen Test eines bestehenden Spiels mit Fremden?
