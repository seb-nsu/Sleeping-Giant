# Sleeping Giant – Spielkonzept (Riese für einen Spieler)

Stand: 18.12.2026. Ausgearbeitet mit Claude, geprüft von Fable 5.2 und einem OpenAI-Modell (Prüfung 1). Die gepflegte Fassung liegt als Claude-Doc: https://claude.ai/artifact/ViKg8ZA3kZQB4woWWmnHh4. Alle Noten sind Schätzungen ohne Prototyp.

## Don’t Wake the Giant (Arbeitstitel, Name muss neu)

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

## Erkenntnisse aus Prüfung 1 für alle Konzepte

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
