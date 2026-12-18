# Drei Spielkonzepte zur externen Prüfung

Dec 18, 2026 · @Sebastian

## Zweck und Bewertungsmaßstab

Drei Kandidaten für Sebastians viertes Spiel, so beschrieben, dass Externe sie unabhängig bewerten können. Alle Noten sind Schätzungen vor jedem Prototyp. Spaß lässt sich nur im Playtest beweisen, nicht auf dem Papier.

| Kriterium | Gewicht | Was gemessen wird |
| --- | --- | --- |
| Spaß | 40 % | Tragen die ersten 30 Minuten? Wie oft tritt der Kernmoment ein? Starten Spieler freiwillig neu? |
| Potenzial | 30 % | Decke bei gutem Handwerk: Tiefe, Wiederspielwert, Clips, Mundpropaganda |
| Markt | 20 % | Nachfrage im Genre, Dichte der Konkurrenz, Auffindbarkeit auf Steam, Preis |
| Machbarkeit | 10 % | Aufwand bis Demo und Release für einen Solo-Entwickler mit KI-Werkzeugen |

Skala jeweils 1 bis 10. Der Gesamtwert ist das gewichtete Mittel.

### Annahmen über den Entwickler

- Solo, Godot 4.7.2 .NET (C#), Claude Code und Codex. Bilder mit Gemini, Musik mit ACE-Step, 3D mit Blockbench und Blender, 2D mit Aseprite.
- Drei Spiele in je etwa fünf Wochen gebaut: ein Point-and-Click, ein Koop-Survivors-like und ein Online-Partyspiel. Keines ist bisher mit Fremden getestet.
- Günstig: Code, Systeme, Simulationen, Lobbys, PS1-Shader, Blockbench-Modelle.
- Teuer: Figurenanimation, viel geschriebener Text, Balancing, Playtests mit Fremden.
- Ziel ist ein Bezahlspiel auf Steam.

### Was geprüft ist und was nicht

- Geprüft: Marktrecherche vom 18.12.2026 über Seitenabrufe, ohne Steam-Schnittstelle. Ein Rechenmodell für Don’t Wake the Giant. Eine Kombinatorik-Rechnung für Sonntag.
- Nicht geprüft: kein Prototyp, kein Playtest, keine Wunschlistenzahlen der Konkurrenz.
- Gesamtmarkt: 2025 erschienen auf Steam rund 20.300 Spiele, 2,99 % davon erreichten 1.000 Rezensionen. Für 2026 werden fast 30.000 Neuerscheinungen gemeldet. Das Steam Next Fest im Februar 2027 fällt aus, Valve hat das auf seiner Partnerseite bestätigt. Das nächste Next Fest findet im Juni 2027 statt.

## Externe Prüfung 1 (18.12.2026)

Ein OpenAI-Modell hat beide Dokumente am 18.12.2026 geprüft und einige Marktangaben an den Originalquellen nachgeschlagen. Sein Urteil: Der Riese als Einzelspieler ist die beste Wahl für ein kommerzielles viertes Spiel, Sonntag das kreativ stärkste Konzept, Kettenwerk braucht eine mechanische Überarbeitung. Die übernommenen Änderungen stehen in jedem Konzept unter „Überarbeitung nach Prüfung 1“.

| Konzept | Spaß | Potenzial | Markt | Machbarkeit | Gesamt Prüfer | Gesamt eigen |
| --- | --- | --- | --- | --- | --- | --- |
| Riese als Einzelspieler | 8 | 8,5 | 7,5 | 8 | 8,05 | 7,95 |
| Sonntag als Zeitschleife | 8 | 9,5 | 7 | 5,5 | 8,0 | 8,0 |
| Riese als Koop-Bergung | 8,5 | 9,5 | 7 | 3 | 7,95 | 7,95–8,2 |
| Kettenwerk | 7 | 9 | 6,5 | 5 | 7,3 | 8,0–8,25 |
| Zehn Zentimeter online | 7 | 8 | 6 | 7 | 7,1 | 7,7 |

Die Noten des Prüfers gelten für die Konzepte vor der Überarbeitung. Für Kettenwerk hält er nach den Änderungen 8,5 bis 9 für möglich, für den Riesen ein Potenzial von 9.

### Erkenntnisse für alle Konzepte

- **Die übrigen 90 % der Spielzeit:** Alle Konzepte haben starke Trailer-Momente. Jeder Test muss zusätzlich prüfen, ob die normale Tätigkeit dazwischen trägt: Rampen ausrichten, auf Wagen warten, Bekanntes erneut lesen, Bilder absuchen, Strecken zurücklaufen.
- **Validierung ist der Engpass:** Keines der drei bisherigen Spiele ist mit Fremden getestet. Ein Test eines bestehenden Spiels mit Fremden kommt deshalb vor jedem neuen Prototyp.
- **Meisterschaft:** Jedes Konzept muss beantworten, was ein Spieler nach fünf Stunden besser kann als nach fünf Minuten. Mehr Teile, Maschinen oder Orte allein schaffen keine Tiefe.
- **Mindestzahl der Spieler statt voller Lobbys:** Je mehr Menschen gleichzeitig nötig sind, desto höher ist die Hürde. Ein Koop für Freunde braucht keine öffentliche Spielersuche. Ein Spiel für 2 hat es also deutlich leichter als eines für 4 bis 6.
- **Freiwilliges Weiterspielen messen:** Nach dem ersten Durchlauf wird der Tester verabschiedet, darf aber weiterspielen. Was er dann tut, zählt mehr als ein höfliches Lob.
- **Kleine Testzahlen:** Quoten wie „Saboteur gewinnt 35–65 %“ sind bei fünf Partien Zufall. Bei echter 50-%-Chance fällt das Ergebnis in 37,5 % der Fälle aus dem Korridor. Frühe Tests prüfen das Spielgefühl, Quoten kommen später.
- **Gewichtung:** Der Prüfer schlägt Spaß 30 %, Potenzial 20 %, Markt 20 %, Machbarkeit 20 % und Testbarkeit 10 % vor, dazu technische Ausschlusskriterien. Dieses Dokument bleibt bei der vom Entwickler gewählten Gewichtung und nennt die Ausschlusskriterien je Konzept beim Abbruch.

### Korrigierte Annahmen

| Annahme | Ergebnis der Prüfung |
| --- | --- |
| 2025 rund 20.300 Steam-Spiele, 2,99 % mit 1.000 Rezensionen | bestätigt (20.282) |
| Incrementals erreichen 2,8 % | bestätigt (2,79 %), aber das ist nicht mehr als im Gesamtmarkt. Die Genrezahlen sind gefiltert und nur eingeschränkt vergleichbar. |
| Puzzlespiele erreichen 0,35 % | bestätigt (0,34 %), für narrative Deduktion aber nur begrenzt aussagekräftig |
| The Roottrees are Dead hat rund 10.000 Rezensionen | bestätigt, SteamDB zeigte 10.858 |
| Next Fest Februar 2027 entfällt | von Valve bestätigt |
| Pakete für vier Freunde | falsch: Steam erstellt keine neuen Pakete mit mehreren Kopien desselben Spiels |
| Kostenloser Browser-Prolog | falsch für C#: Godot 4.7 kann C#-Projekte nicht direkt für das Web exportieren |
| Freundes-Spiele verblassen nach 3 bis 9 Monaten | nur für den Spieleranteil einer Vergleichsgruppe belegt, keine allgemeine Lebensdauer |

### Zeitschätzungen bis zum Release

| Konzept | Eigene Schätzung | Prüfer |
| --- | --- | --- |
| Riese als Einzelspieler | 3–4 Monate | 4–6 Monate |
| Sonntag als Zeitschleife | 2–3 Monate | 5–8 Monate |
| Kettenwerk | 5–6 Monate | 6–10 Monate |
| Zehn Zentimeter online | 3–4 Monate | 3–5 Monate |
| Riese als Koop-Bergung | 4–6 Monate | 8–14 Monate |

Die Schätzungen des Prüfers enthalten Reserven für Tests, Überarbeitung und Veröffentlichung und gelten für die Planung.

## 1. Kettenwerk (Arbeitstitel)

Kettenwerk ist ein Online-Partyspiel für 4 bis 6 Spieler: Gemeinsam bauen sie Kettenreaktions-Maschinen, einer sabotiert heimlich, und die Zeitlupen-Wiederholung ist das Beweismittel. Geschätzter Gesamtwert 8,1 von 10.

### Pitch und Hook

- **Ein Satz:** „Baut zusammen eine Rube-Goldberg-Maschine. Einer von euch will, dass sie scheitert. Spult zurück und findet ihn.“
- **Kernmoment:** Die Maschine läuft, kippt an einer Stelle, alle schreien, und sofort beginnt der Streit, wessen Abschnitt das war.
- **Warum es neu ist:** Ungeschick und Sabotage sehen gleich aus. Wer ehrlich schlecht baut, wird verdächtig, und der Beweis liegt in einem Video, das jeder selbst ansehen kann.
- **Zielgruppe:** Freundesgruppen mit Sprachchat und Streamer-Runden, die Among-Us-artige Spiele und physikalische Bauspiele mögen.

### Ablauf einer Partie

Eine Partie dauert 15 bis 20 Minuten und besteht aus bis zu fünf Maschinen. Ein Saboteur wird zu Beginn geheim bestimmt und bleibt es die ganze Partie. Das Team gewinnt mit drei funktionierenden Maschinen oder einer richtigen Anklage. Der Saboteur gewinnt mit drei gescheiterten Maschinen. Eine falsche Anklage zählt als gescheiterte Maschine. Wie viele Fehlerpunkte eine Maschine verträgt, ist ein Startwert: Ohne Sabotage sollen mindestens 9 von 10 Maschinen gelingen.

Eine Runde, etwa drei Minuten:

1. **Auftrag, 10 Sekunden:** Die Kugel muss von Start nach Ziel, dazu kommt eine Nebenaufgabe wie „läute die Glocke“ oder „füll den Eimer“. Die Bahn ist in einen Abschnitt pro Spieler geteilt.
2. **Teile ziehen, 15 Sekunden:** Jeder bekommt fünf Bauteile aus einer gemeinsamen Auslage. Was einer nimmt, fehlt den anderen.
3. **Bauen, 90 Sekunden:** Jeder baut seinen Abschnitt. Die Übergabepunkte zu den Nachbarn sind scharf, die übrigen Abschnitte unscharf. Der Saboteur baut ganz normal mit und hat zusätzlich eine Pfusch-Aktion.
4. **Ablauf, 20 bis 40 Sekunden:** Die Maschine läuft für alle sichtbar. Fällt die Kugel, zählt ein Fehlerpunkt, und eine Ersatzkugel startet am nächsten Übergang. So läuft jede Maschine bis zum Ende, und jeder Abschnitt wird sichtbar.
5. **Zurückspulen, 60 Sekunden:** Alle sehen dieselbe Wiederholung. Jeder kann Stellen markieren und vorführen, die Markierungen bleiben als Beweise stehen. Dazu gibt es einen Zeitraffer der Bauphase.
6. **Anklage, optional:** Jeder Spieler hat pro Partie eine Anklage-Marke. Bei Mehrheit wird der Angeklagte enttarnt. Liegt das Team falsch, gilt die nächste Maschine als gescheitert.

### Die Mechanik der Sabotage

- **Pfusch-Aktionen** (eine pro Runde, aus drei bis acht wählbar): eine Schraube lockern (Teil kippt um 5 Grad), ein Gewicht tauschen, eine Rampe kürzen, Klebstoff auf eine Wippe, einen Ventilator um eine Stufe drosseln.
- **Jeder darf überall helfen:** Alle dürfen in fremden Abschnitten arbeiten: Teile leihen, Übergänge justieren, Schrauben nachziehen. Der Saboteur nutzt genau diese Freiheit. Wer an einer Rampe war, hatte vielleicht einen guten Grund, und daraus entsteht der Streit.
- **Spuren mit Namen:** Der Zeitraffer der Bauphase zeigt, wer wann wo gearbeitet hat. Anwesenheit allein beweist nichts, weil jeder Gründe hatte. Entscheidend ist, was sich danach am Teil verändert hat.
- **Keine Zufallsdefekte:** Teile versagen nie von selbst. Fehler entstehen nur durch Ungeschick oder Sabotage, damit keine Untersuchung an einem Zufall endet.

### Bauteile

Prototyp mit 6 Teilen: Rampe, Domino, Wippe, Ventilator, Eimer, Feder. Danach kommen Trichter, Schalter, Rolle mit Seil, Glocke und Murmel-Weiche. Das Release hat 30 bis 40 Teile in vier Themen (Werkstatt, Küche, Baustelle, Kinderzimmer).

### Modi und Fortschritt

- **Klassisch:** 4 bis 6 Spieler, ein Saboteur. Ab 6 Spielern sind wahlweise zwei Saboteure möglich.
- **Werkstatt:** Koop ohne Saboteur, zum Aufwärmen und Lernen.
- **Solo-Rätsel** (nach dem Release): Eine fertige Maschine ist kaputt, man findet und repariert den Fehler. Das gibt Inhalt für Einzelspieler.
- **Fortschritt:** Neue Teile, Themen und kosmetische Hände. Kein Grind und keine Vorteile im Spiel.

### Technik

- **Der Host ist maßgeblich:** Er rechnet die Physik (Jolt in Godot) und zeichnet pro Tick die Position jedes Teils auf. Die anderen Spieler spielen nur die Aufnahme ab. Dadurch muss die Physik nicht auf allen Rechnern gleich ablaufen, und die Wiederholung entsteht gleich mit.
- **Datenmenge (Schätzung):** etwa 100 Teile × 60 Ticks × 40 Sekunden ergeben 240.000 Stellungen. Quantisiert sind das wenige Megabyte, die über das Steam-Netzwerk gut tragbar sind.
- **Bauphase:** Synchronisiert werden nur Platzierungen und die Bewegungen der Hände, also wenig Verkehr.
- **Lobbys** können aus You-are-not-allowed übernommen werden, wenn dessen Netzcode passt (Annahme). Sprachchat läuft im Prototyp über Discord oder Steam.
- **Kern ohne Engine:** Rundenlogik, Punkte, Rollen und Abstimmung als reines C# mit Tests. Bot-Simulationen sollen dafür sorgen, dass die Saboteur-Quote fair ist.

### Grafik und Ton

- PS1-Look mit Blockbench-Teilen aus Holz und Blech. Die Spieler sind schwebende Hände, also keine Figurenanimation.
- Der Ton trägt viel: Klacken, das Rasseln der Dominos, die Glocke, ein Zeitlupen-Brummen beim Zurückspulen. Die Musik kommt von ACE-Step.

### Umfang und Zeitplan (Schätzung)

| Phase | Inhalt | Dauer |
| --- | --- | --- |
| Prototyp | 4 Spieler, 6 Teile, 1 Maschine, 2 Pfusch-Aktionen, Ersatzkugel, gemeinsame Wiederholung, kein Fortschritt | 1 Woche |
| Spielbarer Ausschnitt | 20 Teile, 2 Themen, Zeitraffer, Lobbys, Steam-Seite | 4 bis 5 Wochen |
| Demo | öffentliche Demo, Trailer aus echten Clips | Woche 8 bis 10 |
| Release | 30 bis 40 Teile, 4 Themen, Solo-Rätsel optional | Monat 6 bis 10 (Prüfer) |

### Markt

- **Nachbarn:** Saboteur-Partyspiele gibt es. In einem Fabrikspiel sabotiert ein versteckter Saboteur von innen, bei bis zu 8 Spielern und ohne Abstimmung. In SaboTour stellt ein Saboteur von einem Turm aus Fallen gegen Rennfahrer.
- **Lücke:** Ein Bauspiel mit Kettenreaktionen, bei dem die Wiederholung als Beweis dient, wurde in einer Suche nicht gefunden. Das ist noch kein Beweis, dass es keins gibt.
- **Bekannte Referenz** für Bauen plus Sabotage im Partyspiel ist Ultimate Chicken Horse (Zahlen hier nicht geprüft).
- **Preis:** 7,99 bis 9,99 €, dazu ein Friends Pass oder eine kostenlose Mitspieler-Fassung (Umsetzung in Steamworks zu prüfen; Pakete mit mehreren Kopien erstellt Steam nicht mehr).
- **Vermarktung:** Der Ablauf jeder Maschine ist schon ein Clip. Dazu Streamer-Gruppen, eine Demo und kurze Videos, in denen eine Maschine scheitert und danach gestritten wird.

### Bewertung

| Kriterium | Note | Begründung |
| --- | --- | --- |
| Spaß | 8,5–9 | Bauen, Ablauf und Streit in jeder Runde. Der Kernmoment kommt alle drei Minuten. |
| Potenzial | 9 | Viele Teile und Themen, Solo-Rätsel, ein Clip-Motor |
| Markt | 7 | Partyspiele sind gefragt, Saboteur-Spiele häufen sich |
| Machbarkeit | 5–5,5 | Physik und Aufnahme sind machbar, Lesbarkeit und Balancing sind schwer |
| **Gesamt** | **8,0–8,25** |  |

### Risiken und Gegenmaßnahmen

| Risiko | Gegenmaßnahme |
| --- | --- |
| Sabotage ist in der Wiederholung nicht erkennbar, und der Streit kippt in Frust | Jede Pfusch-Aktion hinterlässt eine sichtbare Folge und eine Spur. Test: Zuschauer sollen sie in 60 Sekunden finden. |
| Physik zittert und sieht aus wie Sabotage | Teile rasten ein, die Physik ist stabil eingestellt, es gibt keine Zufallsdefekte |
| 90 Sekunden Bauzeit überfordern Neulinge | Raster beim Platzieren, Vorschau-Linie für die Kugel, Werkstatt-Modus |
| Lobbys werden nicht voll | Friends Pass prüfen, Einladungslink, Werkstatt-Modus schon zu zweit |
| Die Quote des Saboteurs kippt | Bot-Simulation, Quoten erst über viele Partien messen |

### Erster Test und Abbruchkriterien

- **Test:** Prototyp in einer Woche, danach 5 Partien mit je 4 Leuten, davon mindestens 2 Fremde.
- **Bestanden, wenn:** nach dem Ablauf gelacht wird, ehrliche Bauer sich ungefragt verteidigen, die Gruppe mit konkreten Stellen aus der Wiederholung argumentiert und nach dem offiziellen Ende freiwillig weiterspielt.
- **Abbruch, wenn:** die Gruppe willkürlich beschuldigt statt mit Beweisen, wenn ohne Sabotage weniger als 9 von 10 Maschinen gelingen, wenn niemand die Wiederholung freiwillig ansieht oder wenn die Bauphase als Arbeit beschrieben wird.

### Überarbeitung nach Prüfung 1

Der Prüfer fand das größte Problem in der Zuverlässigkeit: Gelingen jedem Spieler 90 % seiner Abschnitte, scheitern bei 6 Spielern fast die Hälfte der Maschinen ohne jede Sabotage. Der Saboteur könnte dann einfach normal mitspielen.

| Zuverlässigkeit je Abschnitt | 4 Spieler | 5 Spieler | 6 Spieler |
| --- | --- | --- | --- |
| 90 % | 66 % | 59 % | 53 % |
| 95 % | 81 % | 77 % | 74 % |
| 98 % | 92 % | 90 % | 89 % |

Die Tabelle zeigt, wie viele Maschinen ohne Sabotage gelingen. Übernommen und oben eingearbeitet:

- **Ersatzkugel** an jedem Übergang: Ein früher Fehler verdeckt keine spätere Sabotage mehr, und jeder Abschnitt wird gezeigt.
- **Keine Zufallsdefekte:** Ungeschick und Sabotage erzeugen genug Unsicherheit.
- **Jeder darf überall helfen:** Eine fremde Hand verrät den Saboteur nicht mehr sofort, die Verteidigung „Du hast mich doch gebeten“ wird möglich.
- **Gemeinsame Wiederholung** mit Markierungen statt sechs getrennter Kameras.
- **Eindeutige Siegbedingung:** Eine falsche Anklage zählt als gescheiterte Maschine.
- **Kleinerer Prototyp:** 4 Spieler, 6 Teile, 2 Pfusch-Aktionen, kein Fortschrittssystem.

**Noten:** Der Prüfer gab vor der Überarbeitung 7,3 und hält danach 8,5 bis 9 für möglich. Die eigene Note von 8,0 bis 8,25 gilt nur, wenn der Prototyp zeigt, dass ohne Sabotage mindestens 9 von 10 Maschinen gelingen. **Meisterschaft:** Konstruktionen verstehen, subtil täuschen, physikalische Ursachen erkennen.

### Offene Fragen

- Bleibt ein Saboteur die ganze Partie, oder wird pro Runde neu gelost?
- Brauchen Rollen und Abstimmung den Sprachchat, oder reicht ein schneller Text-Chat mit Hinweisen?
- Taugt der Netzcode von You-are-not-allowed für 6 Spieler mit dem Übertragen der Aufnahmen?

## 2. Don’t Wake the Giant (Arbeitstitel, Name muss neu)

Don’t Wake the Giant ist ein Abbau-Incremental für einen Spieler: Du gräbst Gold aus einem schlafenden Riesen, und das Gold zählt erst, wenn es von ihm herunter ist. Geschätzter Gesamtwert 7,95 von 10. Das Konzept enthält bereits den Umbau, den ein Rechenmodell nötig gemacht hat.

### Pitch und Hook

- **Ein Satz:** „Baue eine Mine auf einem schlafenden Riesen. Lerne seinen Atem, manipuliere seine Träume und bring dein Gold in Sicherheit, bevor er die Augen öffnet.“
- **Motiv:** Ein halb geöffnetes Auge über einer winzigen Mine. Das Bild funktioniert als Kapsel, als GIF und im Trailer.
- **Kernmoment:** Das Lid zuckt, die Wagen sind noch voll, und du musst entscheiden, was du rettest.
- **Zielgruppe:** Spieler aktiver Incrementals mit Risiko und Extraktion. Klassische Idle-Spieler, die nebenbei Fortschritt beobachten wollen, sind nicht die Zielgruppe.

### Kernschleife eines Laufs (6 bis 10 Minuten)

1. **Graben:** Bohrer sind schnell und laut, Hacken langsam und leise. Gold landet zuerst ungesichert auf dem Körper.
2. **Abtransport:** Wagen und Seilbahn bringen das Gold ins Lager. Erst dort ist es sicher.
3. **Schlafphasen lesen:** Es gibt keine Gefahrenleiste. Der Riese zeigt seinen Schlaf durch Atem, Herzschlag und Lid. Je näher er am Aufwachen ist, desto mehr bringt der Abbau: Im Tiefschlaf gibt es sicheres Standardgold, im unruhigen Schlaf werden zusätzliche Adern frei, in der Traumphase entstehen wertvolle Ressourcen, und kurz vor dem Erwachen sind seltene Materialien erreichbar.
4. **Zucken und Umdrehen:** Bewegungen schütteln Maschinen ab, legen aber reiche Adern frei. Was abfällt, ist Beute. Gefahr wird so zur Ressource.
5. **Evakuieren:** Der Rückzug braucht Zeit, weil Wagen erst fahren müssen. Du entscheidest unter Druck, welche Ladung du rettest.
6. **Aufwachen:** Das kostet nur das ungesicherte Gold und die Zeit des Laufs. Maschinen bleiben erhalten. Die Strafe tut weh, beendet aber keinen Fortschritt.
7. **Zwischen den Läufen:** Werkstatt-Upgrades, neue Zonen am Körper, neue Werkzeuge.

### Warum der Umbau nötig war (Rechenmodell)

In einer Bot-Simulation mit dem ursprünglichen Entwurf wurde Vorsicht belohnt. Mit sichtbarer Gefahrenleiste wachte der Riese bei bestem Spiel nie auf. Kosteten Maschinen beim Aufwachen etwas, endeten nur 3 bis 13 % der Läufe mit dem Aufwachen. Waren Maschinen billig oder brachte das Aufwachen Beute, waren es 18 bis 77 %. Daraus folgen die Regeln oben: keine Leiste, keine Maschinenverluste, und Bewegungen bringen Beute. Ob das trägt, zeigt kein Zielwert für Aufwach-Läufe. Ein guter Spieler darf den Riesen selten wecken. Gemessen wird, ob Spieler freiwillig zusätzliches Risiko eingehen (siehe Test).

### Struktur und Umfang

- **Drei Riesen**, jeder schläft anders: einer ruhig mit langen Phasen, einer unruhig mit vielen Zuckungen, einer träumt und dreht sich oft.
- **Spielzeit** 3 bis 5 Stunden bis zum Abspann, danach Herausforderungen und Bestzeiten.
- **Finale:** Den letzten Riesen weckt man absichtlich, um an das Herz zu kommen.
- **Maschinen** im Release: 8 bis 10 statt der 16 aus dem ursprünglichen Chat. Dazu 6 Module. Abbau, Transport und Reparatur lassen sich nach und nach automatisieren. Die Wahl des Risikos und die Evakuierung bleiben immer beim Spieler.

### Technik

- Deterministische Simulation ohne Engine: Befehle gehen hinein, Ereignisse kommen heraus. Dazu xUnit-Tests und ein Bot-Simulator, der jede Balancing-Änderung gegen sichere Kurzläufe prüft.
- **Ein Bildschirm**, seitliche Ansicht. Der Riese ist ein einziges großes Objekt mit wenigen Zuständen: Atmen, Herzschlag, Lid, Zucken, Umdrehen, Aufwachen.
- **Offene Entscheidung zum Riesen:** 2D in Ebenen, das Atmen als Verformung im Shader, oder ein Blockbench-Modell mit wenigen Knochen. Beides vermeidet echte Figurenanimation, die Bewegung des Riesen bleibt aber der teuerste Posten.

### Grafik und Ton

- Ein einheitlicher, von Hand nachbearbeiteter Stil soll gegen das KI-Etikett vieler Idle-Spiele abgrenzen.
- Der Ton ist zentral und kommt schon an Tag 2 des Prototyps: Herzschlag, Atem, das Knarzen des Lids.

### Umfang und Zeitplan (Schätzung)

| Phase | Inhalt | Dauer |
| --- | --- | --- |
| Graubox | 2 Zonen, 1 Bohrer, Wagen, Herzschlag, Zucken mit Vorzeichen, Evakuierung, Aufwachen | 3 Tage |
| Demo | 1 Riese, 3 Körperzonen, 4 Maschinen, 2 Transportwege, 3 Schlafzustände, 2 Manipulationen, 20 bis 30 Minuten Spielzeit, Steam-Seite | 6 bis 8 Wochen |
| Release | 3 Riesen, 8 bis 10 Maschinen, Finale | 4 bis 6 Monate (Prüfer) |

### Markt

- **Nachfrage:** 2025 erreichten 2,79 % der Incrementals 1.000 Rezensionen, gegenüber 2,99 % im Gesamtmarkt und 0,34 % bei Puzzlespielen. Das Genre liegt also nicht über dem Schnitt, aber weit vor Puzzle.
- **Flut:** Laut PC Gamer erschienen 2026 bis Anfang September 1.811 Idle-Spiele, in einer Woche allein 54, viele mit KI-Kennzeichnung.
- **Nächster Konkurrent:** [Dwarf Eats Mountain](https://store.steampowered.com/app/4078200) (Mai 2026, 9,99 $, 1.444 Rezensionen, 82 % positiv). Dort ruft Schaden am Berg Katastrophen hervor, und Läufer tragen das Gold heim. Dieser Kern ist besetzt. Frei sind der sichtbar lebende Riese, die Schlafphasen und die Evakuierung.
- **Weitere Nachbarn:** Incredig (geplant für das 2. Quartal 2027). SCRAP THE GIANT (Februar 2027) belegt das Wort „Giant“, dort zerlegt man aber einen gefallenen, leblosen Roboter. In The Wandering Village lebt eine Siedlung auf einem wandernden Riesenwesen.
- **Erfolgreiche Spiele im Umfeld:** No Asteroids, Keep on Mining! und Bills Must Be Paid, letzteres laut How To Market A Game mit 330.000 verkauften Exemplaren in 20 Tagen.
- **Preis:** 6,99 €. **Vermarktung:** Demo vor allem anderen, Clip des sich öffnenden Auges, Kapsel mit dem Auge.

### Bewertung

| Kriterium | Note | Begründung |
| --- | --- | --- |
| Spaß | 8–8,5 | Spannung von Sekunde zu Sekunde, echte Entscheidungen bei der Evakuierung. Darauf liegt die ehrliche Decke. |
| Potenzial | 8,5 | Drei Riesen und ein Finale. Mehr gibt es nur als Koop-Fassung, siehe das zweite Dokument. |
| Markt | 7,5 | Größte Nachfrage, aber Flut und ein naher Konkurrent |
| Machbarkeit | 6 | Code und Simulation sind günstig, der Riese ist teuer |
| **Gesamt** | **7,95** |  |

### Risiken und Gegenmaßnahmen

| Risiko | Gegenmaßnahme |
| --- | --- |
| Wird als Klon von Dwarf Eats Mountain gelesen | Riese und Evakuierung in den Mittelpunkt von Kapsel und Trailer. Vor dem Start Dwarf Eats Mountain selbst spielen. |
| Vorsicht gewinnt, und das Aufwachen kommt nie | Bot-Simulator als Abbruchtest: Frühes Evakuieren darf pro Minute nicht mehr bringen als mutiges Spielen. |
| Passives Zuschauen wie bei vielen Incrementals | Automatisiert wird nur Arbeit. Risiko und Evakuierung bleiben Entscheidungen des Spielers. |
| Die Bewegung des Riesen wirkt billig | Graubox mit Ton testen, bevor Grafik entsteht |

### Erster Test und Abbruchkriterien

- **Test:** Graubox in drei Tagen, 8 Fremde aus Incremental-Foren.
- **Bestanden, wenn:** die Hälfte nach dem ersten Aufwachen freiwillig neu startet, Tester geplante Evakuierungen verschieben, um noch eine Ladung zu holen, und erklären können, wodurch der Riese aufwachte. Der wichtigste Satz eines Testers: „Eigentlich sollte ich jetzt aufhören, aber eine Wagenladung geht noch.“
- **Abbruch, wenn:** die Tester den Riesen ignorieren und nur Zahlen optimieren, hauptsächlich auf Fortschrittsbalken warten oder wenn sichere Kurzläufe dominieren.

### Überarbeitung nach Prüfung 1

Der Prüfer empfiehlt den Riesen als Einzelspieler für das vierte Spiel, mit drei Säulen: Gier, Beobachtung und Manipulation. Die Änderungen unten sind übernommen, Pitch, Schlafphasen, Automatisierung, Markt und Test sind oben angepasst.

**Der Körper als lernbares System.** Jede Zone hat eine Eigenheit, die der Spieler für seine Wirtschaft nutzt:

| Körperzone | Eigenheit | Entscheidung |
| --- | --- | --- |
| Brustkorb | hebt und senkt sich beim Atmen | Transport mit dem Atem takten |
| Schulter | zuckt regelmäßig | riskante Abkürzungen nutzen |
| Hand | schließt sich im Schlaf | Maschinen rechtzeitig zurückziehen |
| Ohr | sehr geräuschempfindlich | leise Werkzeuge einsetzen |
| Bart | bremst Transporte | eigene Seilbahnen bauen |
| Augenbereich | sehr wertvolle Adern | hohes Risiko bewusst eingehen |
| Herzregion | rhythmische Erschütterungen | Maschinen im Takt betreiben |

**Den Riesen manipulieren.** Erfahrene Spieler beeinflussen den Schlaf: Eine Spieluhr vertieft ihn, eine Feder löst eine gezielte Bewegung aus, ein Schlafmittel verändert den Atem, eine Glocke provoziert ein Zucken, ein Kissen ändert die Haltung und damit die Routen.

**Abgrenzung:** Die mechanische Überschneidung mit [Dwarf Eats Mountain](https://store.steampowered.com/app/4078200/) ist groß: Abbau, gefährlicher Rücktransport, wachsende Katastrophen, Maschinen, dauerhafte Verbesserungen. Dazu kommt [The Wandering Village](https://store.steampowered.com/app/1121640/The_Wandering_Village/) mit einem lebenden Riesenwesen als Spielwelt. Eigenständig wird das Spiel erst durch Körperzonen, Schlafphasen mit steigendem Ertrag und Manipulation.

**Noten:** Der Prüfer gab 8,05 (Spaß 8, Potenzial 8,5, Markt 7,5, Machbarkeit 8) und nach den Änderungen ein Potenzial von 9. Seine Machbarkeit 8 wird nicht übernommen: Die Bewegung des Riesen bleibt der teuerste Posten, die eigene Note bleibt bei 6. **Meisterschaft:** Schlafverhalten lesen, Transportrouten optimieren, Risiken gezielt eingehen.

### Verhältnis zur Koop-Bergung

Der Riese für einen Spieler und die Koop-Bergung werden zwei Spiele, nicht ein Spiel mit zwei Modi. Sie unterscheiden sich in Ansicht, Steuerung, Technik und Steam-Publikum, und eine gemeinsame Shopseite würde keine der beiden Zielgruppen klar ansprechen.

- **Gemeinsamer Kern:** Das Schlafverhalten des Riesen (Phasen, Lärm, Zucken, Umdrehen, Träume) und die Regeln für Beute und Risiko entstehen hier als eigenständige C#-Bibliothek ohne Engine. Die Koop-Bergung kann sie später übernehmen, ebenso das Modell des Riesen, Ton und Musik.
- **Reihenfolge:** zuerst dieses Spiel. Die Koop-Bergung kommt nur als Nachfolger und erst, wenn dieses Spiel im Test und am Markt trägt.
- **Verworfen:** ein Koop-Modus, in dem zwei Spieler eine Mine teilen. Er wäre günstig, hätte aber nicht die körperliche Komik, die den Koop ausmacht.

Die Abwägung im Detail steht im Dokument „Zwei Kurzkonzepte“ beim Riesen als Koop-Bergung.

### Offene Fragen

- Wie groß ist die Überschneidung mit Dwarf Eats Mountain beim Spielen, nicht nur auf der Shopseite?
- 2D-Shader oder Blockbench-Modell für den Riesen?
- Welcher Titel? Der jetzige ist laut Chat schon von einem Browserspiel belegt (nicht geprüft).

## 3. Sonntag als Zeitschleife (Arbeitstitel, Name muss neu)

Sonntag ist ein Deduktionsspiel für einen Spieler: Ein Fundbeamter erlebt denselben Sonntag immer wieder und liest aus Fundstücken, wie die Katastrophe des Tages entsteht. Geschätzter Gesamtwert 8,0 von 10, die höchste Decke der drei Konzepte, aber das meiste Schreiben.

### Pitch und Hook

- **Ein Satz:** „Auf deinem Tisch liegt, was die Stadt heute verliert. Um 16 Uhr bricht die Brücke. Morgen ist wieder heute.“
- **Kernmoment:** Ein Fundstück verschwindet nach deinem Anruf, und an seiner Stelle liegt ein neues, das du nicht erwartet hast.
- **Abgrenzung:** Vergleichbare Spiele lassen den Spieler selbst durch den Tag laufen. Hier sitzt du fest im Fundbüro, und die Stadt ist nur in Dingen sichtbar. Das spart Animation und macht die Deduktion zum ganzen Spiel.
- **Zielgruppe:** Spieler von Golden Idol, The Roottrees are Dead, Outer Wilds und The Forgotten City.

### Ablauf einer Schleife (15 bis 20 Minuten)

1. **Morgen, 7 Uhr:** Der Tisch ist leer. Was die Stadt heute verliert, taucht im Laufe des Tages auf, jeweils zur Uhrzeit des Verlusts.
2. **Lesen:** Jedes Fundstück trägt Spuren wie Uhrzeit, Haare, Algen, Gravur oder Fahrschein. Die Kartei der Bewohner ordnet sie zu.
3. **Anrufen:** Du erreichst nur Menschen, die heute etwas verloren haben, und kannst nur über das sprechen, was ihr Gegenstand verrät. Fünf Anrufe pro Schleife. Jeder Anruf braucht ein Indiz als Grund, etwa „Ihre Leine ist geflickt“, und hat Nebenfolgen.
4. **Sehen:** Der Tag wird ab dem Anruf neu berechnet. Fundstücke verschwinden, neue erscheinen.
5. **16 Uhr:** Die Brücke bricht oder hält, und der Tag endet mit einem von mehreren Enden. Danach setzt die Schleife zurück. Eine Zeitleiste erlaubt, bekannte Abschnitte zu überspringen und gespeicherte Anrufketten zu wiederholen.
6. **Notizbuch:** Das Wissen bleibt, die Anrufe nicht. Wer eine Kette verstanden hat, trägt sie im Notizbuch ein, in Lückensätzen wie bei Golden Idol. Ist der Eintrag richtig, wird er bestätigt.

### Warum die Zeitschleife das alte Problem löst

- Im alten Wochenkonzept war „Besitzer erinnern“ ein Generalschlüssel: Mit genug Anrufen löste man Fälle ohne Verstehen. Jetzt braucht jeder Anruf ein Indiz, und das Ziel verlangt eine Kombination.
- **Durchprobieren lohnt sich nicht (Rechnung):** Bei 180 möglichen Einzelanrufen gibt es 16.110 Paare und 955.860 Dreierkombinationen. Das zeigt nur, dass blindes Durchprobieren nicht trägt. Echte Spieler engen den Suchraum stark ein, ob die Rätsel verständlich sind, zeigt deshalb erst der Test mit Menschen.
- Das Notizbuch belohnt Verstehen statt Glück. Fortschritt ist, was man erklären kann.

### Inhalt

- **Schauplätze:** Bahnhof mit Fundbüro, Stadtpark mit Teich, Bäckerei, Café, Schule, Rathaus, Werkstatt, Wohnviertel. Im Release kommen ein Festplatz und die Brücke dazu.
- **Bewohner:** 8 bis 10 in der ersten Fassung, jeweils mit festen Gewohnheiten, etwa Heinrich Brandt (Uhrmacher, 8 Uhr durch den Park), Aylin Yilmaz mit Setter Bello, Greta Wolf (hilft immer, kommt deshalb zu spät) und Lena Hofer (Statikerin, gleiche Tasche wie der Musiker Jakob Stern).
- **Ketten:** 12 bis 18 handgebaute Kausalketten in der ersten Fassung, 30 bis 40 erst bei einem Ausbau. Einen Generator gibt es nicht. Die Simulation prüft sie nur, sie erzeugt sie nicht.
- **Die Katastrophe:** Die Fußgängerbrücke bricht beim Stadtfest. Sie hängt an drei Bedingungen: Das Gutachten kommt nicht an, weil die Taschen vertauscht werden. Der Festumzug führt über die Brücke, weil die Hauptstraße nach einer Panne gesperrt ist. Die Ersatzbolzen fehlen, weil Greta bei der Panne hilft. Statt einer einzigen Lösung gibt es mehrere gültige Ergebnisse (siehe Überarbeitung).
- **Einstieg:** Der Referenzfall „Die nasse Uhr“ (Bello springt in den Teich, Herr Brandt rettet ihn und verliert seine Uhr) dient als erste Lektion.
- **Struktur:** Drei Akte mit wachsender Stadt. Das Finale ist ein Tag, an dem alle Ketten zusammenlaufen.
- **Spielzeit:** 3 bis 4 Stunden in der ersten Fassung.

### Technik

- Deterministische Tagessimulation in Minutenschritten (7 bis 23 Uhr, 960 Schritte) als reines C#. Ein Ereignisprotokoll zeigt jede Ursache.
- Die Prüfregeln aus dem bisherigen Entwicklungskonzept bleiben: jede Kette fair, erschließbar, ohne versteckten Zufall.
- Ein automatischer Fairness-Test: Ein Bot ohne Vorwissen darf die Brücke nicht vor Schleife 4 retten.
- Kein Sprachmodell im Spiel und keine Server.

### Grafik und Ton

- Ein einziger Raum, das Fundbüro, und Gegenstände in Nahaufnahme. Das ist günstig und passt zu Blockbench und dem PS1-Look.
- Die Stadt bleibt hörbar statt sichtbar: Glocken, der Bus, die Blaskapelle des Umzugs, um 16 Uhr das Krachen.

### Umfang und Zeitplan (Schätzung)

| Phase | Inhalt | Dauer |
| --- | --- | --- |
| Textprototyp | 6 Bewohner, 3 Ketten, Anrufe, Notizbuch, ohne Grafik | 1 Woche |
| Prolog als Steam-Demo | Akt 1, kostenlos, Englisch | 6 bis 8 Wochen |
| Release | 3 Akte, 12 bis 18 Ketten, 3 bis 5 Enden, Deutsch und Englisch | 5 bis 8 Monate (Prüfer) |

### Markt

- **Hohe Decke:** Golden Idol liegt bei rund 10.000 Rezensionen, The Roottrees are Dead laut SteamDB bei 10.858. The Incident at Galley House erreichte über 600 Rezensionen in zwei Tagen bei 97 % positiv. Strange Antiquities verkaufte über 100.000 Stück.
- **Zeitschleifen:** The Forgotten City hat 13.737 Rezensionen bei 96 % positiv. Twelve Minutes hat 8.116 bei nur 73 % und zeigt, wie Zeitschleifen frustrieren können.
- **Niedrige Quote:** Puzzlespiele erreichten 2025 nur in 0,34 % der Fälle 1.000 Rezensionen. Für narrative Deduktion ist diese breite Kategorie aber nur begrenzt aussagekräftig.
- **Nächster Nachbar:** [Lost & Found](https://store.steampowered.com/app/4466940) ist angekündigt, ein Fundbüro-Spiel, in dem man Besitzer ermittelt. Titel und Kapsel müssen sich klar unterscheiden.
- **Preis:** 12 bis 15 €. **Vermarktung:** kostenloser Prolog als Steam-Demo. Ein Prolog im Browser wie bei Roottrees und Galley House geht mit Godot 4.7 und C# nicht direkt, nur über eine eigene Weboberfläche oder GDScript. Dazu englische Texte in erstklassiger Qualität.

### Bewertung

| Kriterium | Note | Begründung |
| --- | --- | --- |
| Spaß | 8,5 | Erkenntnis-Momente und sichtbare Folgen. 9 nur bei Rätselhandwerk auf Golden-Idol-Niveau. |
| Potenzial | 9 | Stärkste Prämisse, ein Genre mit Kritikerlob und Mundpropaganda |
| Markt | 7 | Treues Publikum, aber niedrige Quote und ein angekündigter Nachbar |
| Machbarkeit | 5 | Wenig Grafik, aber viel Text und viele Fairness-Tests |
| **Gesamt** | **8,0** |  |

### Risiken und Gegenmaßnahmen

| Risiko | Gegenmaßnahme |
| --- | --- |
| Frust wie bei Twelve Minutes: man weiß nicht, was man tun soll | Notizbuch mit Lückensätzen, Indizien als Pflicht für jeden Anruf, kleine Erfolge pro Schleife, Zeitleiste zum Überspringen |
| Textmenge in zwei Sprachen | Englisch zuerst, kurze Kartei-Texte statt Dialoge |
| Unfaire Ketten | Fairness-Bot, Prüfregeln, Testspieler pro Kette |
| Kein Publikum vor dem Release | Steam-Demo früh veröffentlichen und Wunschlisten sammeln |

### Erster Test und Abbruchkriterien

- **Test:** Textprototyp mit 6 Bewohnern und 3 Ketten, 5 Fremde.
- **Bestanden, wenn:** 3 von 5 freiwillig Schleife 4 starten, die Tester eigene Hypothesen aufstellen und begründen und niemand die Aufgabe vor Schleife 4 durch Raten löst.
- **Abbruch, wenn:** die Tester nach zwei Schleifen nicht wissen, was sie als Nächstes versuchen sollen, oder durch Durchprobieren gewinnen.

### Überarbeitung nach Prüfung 1

Der Prüfer nennt Sonntag das kreativ stärkste Konzept und den Satz „Um 16 Uhr bricht die Brücke. Morgen ist wieder heute.“ den stärksten Pitch beider Dokumente. Seine Einwände sind übernommen:

- **Warum nicht die Polizei rufen?** Das Fundbüro hat eine übernatürliche Eigenschaft: Die Verbindung läuft nur über verlorene Gegenstände. Diese Grenze wird selbst Teil des Rätsels. Eine direkte Warnung kann zusätzlich unerwartete Nebenfolgen haben.
- **Mehrere Enden statt eines konstruierten Rätsels:**

| Ergebnis | Bedeutung |
| --- | --- |
| Brücke stürzt ein, Menschen sterben | Katastrophe |
| Brücke stürzt ein, niemand ist darauf | Menschen gerettet |
| Brücke hält, das Fest fällt aus | technischer Erfolg |
| Brücke hält, das Fest findet statt | sehr gutes Ende |
| Dazu sind alle persönlichen Schicksale gelöst | vollständiges Ende |

- **Zeitleiste gegen Ermüdung:** Bekanntes überspringen, erfolgreiche Anrufketten speichern, zu bekannten Uhrzeiten springen, Veränderungen hervorheben, Tagesverläufe vergleichen. Das Notizbuch merkt sich widerlegte Hypothesen.
- **Gegenstände tragen Gefühl:** Beispiel: In Schleife 1 kommt eine rote Kindermütze. Nach einem Anruf kommt stattdessen ein gemaltes Bild. Später wird klar, dass das Kind mit der Mutter über die Brücke geht. In der letzten Schleife bleibt die Mütze aus, und aus der Ferne ist Kinderlachen zu hören.
- **Zweite Erzählebene:** Irgendwann taucht ein Gegenstand des Fundbeamten selbst auf, etwa sein Schlüssel, ein Foto von ihm auf der Brücke oder ein Fundzettel in seiner Handschrift. Das führt zur Ursache der Schleife.
- **Kleinere erste Fassung:** 8 bis 10 Bewohner, 12 bis 18 Ketten, 3 bis 4 Stunden, 3 bis 5 Enden.
- **Kein Browser-Prolog mit C#:** stattdessen eine Steam-Demo.

**Noten:** Der Prüfer gab 8,0 (Spaß 8, Potenzial 9,5, Markt 7, Machbarkeit 5,5) und rechnet mit 5 bis 8 Monaten bis zum Release. Bei einem überzeugenden Test würde er den Riesen zugunsten von Sonntag zurückstellen. **Meisterschaft:** Zusammenhänge erkennen, widersprüchliche Informationen auflösen.

### Offene Fragen

- Reichen fünf Anrufe pro Schleife, oder braucht es eine Leiter (drei am Anfang, mehr später)?
- Schaltet das Notizbuch neue Anrufe frei, oder nur Gewissheit?
- Welcher Titel? „Sonntag“ funktioniert auf Englisch nicht, und „Lost & Found“ ist belegt.

## Vergleich und Empfehlung

Alle drei liegen innerhalb von 0,3 Punkten, in der eigenen Wertung wie beim Prüfer. Die Wahl hängt deshalb weniger an der Note als daran, welcher Test am schnellsten Gewissheit bringt und welches Spiel bis zum Release realistisch bleibt.

| Konzept | Gesamt eigen | Gesamt Prüfer | Release (Prüfer) | Erster Test | Teuerster Posten |
| --- | --- | --- | --- | --- | --- |
| Don’t Wake the Giant | 7,95 | 8,05 | 4–6 Monate | 3 Tage Graubox, 8 Fremde | Bewegung des Riesen |
| Sonntag als Zeitschleife | 8,0 | 8,0 | 5–8 Monate | 1 Woche Textprototyp, 5 Fremde | Text und Fairness |
| Kettenwerk | 8,0–8,25 | 7,3 (nach Überarbeitung 8,5–9 möglich) | 6–10 Monate | 1 Woche, 5 Partien zu viert | Zuverlässigkeit der Abschnitte, Lesbarkeit der Sabotage |

**Empfehlung:** Der Prüfer würde den Riesen als Einzelspieler bauen. Er hat die beste Mischung aus verständlicher Fantasie, Vermarktbarkeit, Tiefe und realistischem Umfang. Sonntag bleibt das besondere Projekt: Besteht sein Test überzeugend, darf es den Riesen verdrängen. Vorher kommen rund drei Wochen Validierung mit sehr kleinen Prototypen:

| Tage | Aufgabe | Frage |
| --- | --- | --- |
| 1 | Ein bestehendes Spiel mit Fremden testen | Wo scheitern Fremde beim Einstieg? |
| 2–4 | Riese als Graubox | Funktioniert die Gier? |
| 5 | Zehn Zentimeter mit Bildern über Discord | Funktioniert die Politik? |
| 6–9 | Sonntag als Text- und Gegenstandsprototyp | Entsteht echte Deduktion? |
| 10–13 | Kettenwerk vereinfacht | Funktionieren Sabotage und Beweisführung? |
| 14–16 | Koop-Riese zu zweit mit einer Kiste, über echtes Internet | Ist der technische Kern beherrschbar? |
| 17–21 | Fremdtests und Überarbeitung | Welches Spiel löst freiwilliges Weiterspielen aus? |

Gebaut wird das Konzept, dessen Spieler nach dem offiziellen Ende am längsten freiwillig weiterspielen.

### Fragen an die Prüfer

1. Sind die Spaß-Noten vor einem Prototyp überhaupt haltbar? Welche würden Sie senken?
2. Kettenwerk: Ist Sabotage in einer Physik-Wiederholung für Laien erkennbar genug, damit Streit statt Frust entsteht?
3. Kettenwerk: Gibt es ein Spiel, das Bauen von Kettenreaktionen mit einem versteckten Saboteur schon verbindet?
4. Don’t Wake the Giant: Reichen Riese und Evakuierung als Abgrenzung zu Dwarf Eats Mountain?
5. Sonntag: Ist ein Deduktionsspiel ohne Bewegung durch die Stadt in diesem Genre ein Vorteil oder ein Nachteil?
6. Alle: Sind die Zeitschätzungen für einen Solo-Entwickler mit KI-Werkzeugen realistisch?
7. Alle: Welche Zahl im Abschnitt Markt halten Sie für falsch oder irreführend?
8. Welche der Überarbeitungen nach Prüfung 1 halten Sie für falsch oder übertrieben?

## Quellen

Recherche am 18.12.2026 durch Seitenabrufe, ohne Steam-Schnittstelle. Zahlen aus Rezensionen sind Momentaufnahmen.

- [How To Market A Game: Was 2025 passiert ist](https://howtomarketagame.com/2026/01/27/what-the-hell-happened-in-2025/): Anzahl der Spiele 2025, Quote für 1.000 Rezensionen, Genre-Quoten
- [GamesRadar: Steam 2026](https://gamesradar.com/games/steam-in-2026-the-top-new-games-on-valves-store-are-a-shotgun-blast-of-dominant-trends-and-tropes-from-incrementals-to-roguelikes): Neuerscheinungen 2026
- [Shacknews: Next Fest Februar 2027 abgesagt](https://shacknews.com/article/151510/steam-next-fest-feb-2027-canceled)
- [PC Gamer: 54 Idle-Spiele in einer Woche](https://pcgamer.com/gaming-industry/steam-week-in-review-54-idle-games-released-on-steam-last-week-and-many-look-eerily-similar)
- [How To Market A Game: Bills Must Be Paid](https://howtomarketagame.com/2026/08/20/part-2-the-week-of-the-golden-age/)
- [Dwarf Eats Mountain auf Steam](https://store.steampowered.com/app/4078200) und [Vaporlens-Auswertung der Rezensionen](https://vaporlens.app/app/4078200/dwarf_eats_mountain.md)
- [Incredig auf Steam](https://store.steampowered.com/app/5504040)
- [SCRAP THE GIANT auf Steam](https://store.steampowered.com/app/5231510)
- [No Asteroids (Steam Page Analyzer)](https://www.steampageanalyzer.com/games/5527800) und [Keep on Mining! auf Steam](https://store.steampowered.com/app/3769130/Keep_on_Mining/)
- [Saboteur-Fabrikspiel auf Steam](https://store.steampowered.com/app/4553030) und [SaboTour auf Steam](https://store.steampowered.com/app/5071180/)
- [PC Gamer: The Incident at Galley House](https://www.pcgamer.com/games/puzzle/the-follow-up-to-one-of-last-years-best-detective-games-is-off-to-an-overwhelmingly-positive-start-on-steam-after-just-2-days/)
- [GameDiscoverCo: Strange Antiquities](https://newsletter.gamediscover.co/p/when-sequels-work-how-strange-antiquities)
- [Gamegeeker: Detektivspiele 2026](https://gamegeeker.com/editors-picks/best-detective-mystery-games-on-steam-2026?market=US) und [Wasdland: The Roottrees are Dead](https://www.wasdland.com/game/the-roottrees-are-dead-2754380/)
- [Nodal: The Forgotten City](https://nodal.gg/game/the-forgotten-city-874260) und [Nodal: Twelve Minutes](https://nodal.gg/game/twelve-minutes-1097200)
- [Lost & Found auf Steam](https://store.steampowered.com/app/4466940)
- [Steamworks: Pakete und Mehrfachkopien](https://partner.steamgames.com/doc/store/application/packages)
- [Steamworks: Next Fest Februar 2027](https://partner.steamgames.com/doc/marketing/upcoming_events/nextfest/feb_2027) und [Juni 2027](https://partner.steamgames.com/doc/marketing/upcoming_events/nextfest/june_2027)
- [Godot 4.7: Webexport](https://docs.godotengine.org/en/4.7/tutorials/export/exporting_for_web.html)
- [SteamDB: The Roottrees are Dead](https://steamdb.info/app/2754380/charts/)
- [The Wandering Village auf Steam](https://store.steampowered.com/app/1121640/The_Wandering_Village/)
