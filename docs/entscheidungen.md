# Entscheidungen

Ergänzungen und Abweichungen zum [Entwicklungskonzept](konzept.md). Neueste oben.

## 23.12.2026, Kulisse, Kapselbild und Musiklizenz

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Kulisse | neu im Stil von Brom, mit Grubenlampen am Gleis | Vorschlag von Claude, Urteil steht aus. Die alten Blender-Modelle wirkten daneben wie Platzhalter. |
| Kapselbild | Broms Kopf mit einem halb offenen Auge über der winzigen Mine, aus den Spielmodellen gerendert | Motiv aus dem Konzept. Keine KI-Bilder, keine Kosten. Entwurf, Urteil steht aus. |
| Musik aus ACE-Step 1.5 | darf im Spiel verkauft werden | Der Anbieter nennt für die Gewichte MIT und erlaubt kommerzielle Nutzung der Musik ausdrücklich ([Modellseite](https://huggingface.co/ACE-Step/Ace-Step1.5), gelesen am 23.12.2026). Rest an Unsicherheit: Im Repo der Gewichte fehlt die Lizenzdatei, ein [Nutzer hat danach gefragt](https://huggingface.co/ACE-Step/Ace-Step1.5/discussions/27). Keine Rechtsberatung. |

## 23.12.2026, neuer Brom

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| E-02 Look des Riesen | Blockbench-Modell mit PS1-Shader | Sebastian: „mache ihn neu“. Damit ist E-02 entschieden. |
| Gestalt | Troll mit rostrotem Bart, Hauern, zwei Augen, Moos und Bäumen auf dem Körper | Vorschlag von Claude, wartet auf Sebastians Urteil. |
| Textur | gemalt, 1024 × 512, von `tools/modelle/brom.py` berechnet | Keine KI-Bilder, kostet nichts. Nur die Kulisse behält die berechnete Körnung. |
| Maschinen, Wagen, Lager | im selben Stil neu, eigener Stand in Git | Sonst wirken sie neben Brom wie Platzhalter. Hängt an Sebastians Urteil zu Brom. |

## 23.12.2026, Phase 3, Block 3

Anlass ist Sebastians Hinweis: Der Riese wirkt immer noch klein, ein Lauf soll länger dauern. Die Umsetzung ist mein Vorschlag.

| Thema | Gewählt | Grund |
| --- | --- | --- |
| Brom ist größer als das Bild | Kamera fährt an ihm entlang und zoomt, Maschinen und Bäume sind kleiner | Weicht vom Konzept ab (ein Bildschirm). Knöpfe am Bildrand zeigen, wo gerade eine Ader offen ist oder ein Muskel sich spannt. |
| Laufdauer | bis zum Morgen 12 statt 8 Minuten \[Startwert\] | Broms Schlafzyklus, sein Zug zur Ruhe, die Träume und der Lärm sind um das 1,5-Fache gestreckt. |
| Neue Zone Bein | in der Werkstatt für 1500 Gold, 12 Sekunden Weg, zuckt selten \[Startwert\] | Mehr Fläche zum Abbauen. Weicht vom Konzept ab, das für die Demo drei Zonen nennt. |
| Obergrenzen | 8 Hacken, 10 Bohrer, 4 Dämpfer, 10 Wagen \[Startwert\] | Mit 12 Bohrern und 12 Wagen zog sich der letzte Kauf bis etwa Lauf 39. |
| Erster Lauf | bleibt unter 4 Minuten | Im Konzept fest. |

## 23.12.2026, Phase 3, Block 2

Auf „baue weiter“ von Sebastian ohne Rückfrage gewählt, alles umkehrbar:

| Thema | Gewählt | Grund |
| --- | --- | --- |
| Look | PS1-Shader und grobe Bildpunkte auf den Blender-Modellen | Folgt der Empfehlung zu E-02, nur ohne Blockbench: Das war nicht erreichbar. E-02 bleibt offen, bis Sebastian den Stand gesehen hat. |
| Texturen | aus dem Shader berechnet | Keine Bilddateien und keine UVs, neue Modelle passen sofort dazu. |
| Musik | ACE-Step lokal, eine Schleife je Schlafphase | Konzept Abschnitt 5. Kostenlos, Herkunft in `docs/ki-protokoll.csv`. |
| Escape | bricht erst die Auswahl ab, dann öffnet es die Pause | Mit Musik braucht das Spiel einen Lautstärkeregler. |

## 23.12.2026, Phase 3, Block 1

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Neue Ader nach dem Zucken | Abbau in dieser Zone bringt 20 Sekunden lang das Doppelte \[Startwert\] | Das Konzept nennt keine Wirkung. Auf Zeit statt auf Menge, damit sie auch mit vielen Bohrern noch zählt. |
| Hand als Zone | in der Werkstatt für 600 Gold \[Startwert\] | Konzept: Gold kauft neue Zonen. Schließen sieht man die Hand auch vorher schon. |
| Weg von der Hand | 6 statt 9 Sekunden \[Startwert\] | Mit 9 Sekunden, mehr Lärm und dem Schließen gäbe es keinen Grund, sie zu benutzen. |
| Hand schließt sich | ab Unruhe 65, 4 Sekunden Vorzeichen, 20 Sekunden zu, wieder scharf unter 50 \[Startwert\] | Wagen warten so lange davor. Beim Erwachen geht sie auf. |
| Maschinen aufnehmen | Rechtsklick, Gamepad B | Konzept: Maschinen rechtzeitig aus der Hand ziehen. |
| Dämpfer | 400 statt 80 Gold, einer je Zone, höchstens 3 \[Startwert\] | Preis passt zu den übrigen Preisen in der Werkstatt. |
| Atemtakt | Wer beim Ausatmen losfährt, ist auf diesem Weg zum oder vom Brustkorb 30 Prozent schneller | Der Atem wird dafür im Kern gerechnet statt in der Ansicht. |
| Aufstehen | Rumpf richtet sich auf, dann drücken die Beine ihn hoch, 5,6 Sekunden, überspringbar | Zwei Drehpunkte reichen, kein Skelett nötig. |
| Gamepad | Stick bewegt einen Zeiger, A wie Klick, B wie Rechtsklick, Steuerkreuz und Schultertasten wählen | Eine Bedienlogik für Maus und Gamepad. |
| Spielstand | Fassung 2 mit gekauften Zonen | Alte Stände werden beim Laden übernommen. |

Kristalladern, Herzsteine, Bergungsfeld und Sammler gehören laut Konzept nicht zur Demo und bleiben für Phase 4.

## 23.12.2026, Werkstatt, Werkzeuge und Balancing

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Größe von Brom | Maschinen, Wagen und Lager auf 42 Prozent, Kamera näher, 12 Plätze auf dem Brustkorb, 6 auf der Schulter | Hinweis von Sebastian: Der Riese wirkte zu klein für den Betrieb auf ihm. |
| Wagenladung | 24 statt 20 \[Startwert\] | Mit 20 brachte Vorsicht bei 3 Wagen 74 Prozent, erlaubt sind 70. Mit 24 sind es 63. |
| Anfang | 1 Hacke, 1 Bohrer, 1 Wagen \[Startwert\] | Damit der erste Kauf spürbar ist. Ersetzt die feste Ausstattung aus Phase 1. |
| Preise | Maschinen und Wagen je Kauf mal 2,4, Upgrades 1.500 bis 12.000 \[Startwert\] | Mit den ersten Preisen war nach 3 Läufen alles gekauft. Jetzt braucht der Bot dafür rund 11 Läufe (90 Minuten). |
| Spielstand | `user://profil.json`, wird erst daneben geschrieben und dann ersetzt | Ein Absturz kostet nicht den alten Stand. Unlesbare Stände werden aufgehoben. |

Offen: Der Manipulator-Bot verdient mit Glocke und Spieluhr nicht mehr als ohne. Der beste Phasenleser weckt Brom fast
nie. Beides liegt daran, dass die Wagen das Gold begrenzen und Brom als Lernriese gutmütig ist. Nach dem ersten Spielen ansehen.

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

## 23.12.2026, neue Oberfläche und Export

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Look von Brom und Maschinen | angenommen | Sebastian: „das sieht schon besser aus“. |
| Oberfläche | gemaltes Holz, Messing und Pergament in den Farben der Modelle, Symbole aus denselben Formen gerendert (`tools/oberflaeche/`) | Sebastian will eine Oberfläche wie bei einem Top-Spiel. Eigener Code, keine KI-Bilder, keine Kosten. |
| Schrift | Nunito Black für Titel und Zahlen, Nunito ExtraBold für Text (SIL OFL) | Pixelify Sans passte zum Bild, aber 2, 5, Z und G waren schwer zu unterscheiden. |
| Verlauf der Nacht | Mond zieht auf einer Leiste zum Sonnenaufgang | Zeigt nur die Zeit, die der Spieler schon kannte. Unruhe und Phase bleiben verborgen. |
| Bedienhinweis | steht in den ersten drei Läufen neben der Leiste, danach nur in der Pause | Danach kennt man ihn. |
| Werkstatt | Karten mit Symbol und Preis, Beschreibung unten auf einem Zettel, dahinter schläft Brom | Weniger Text auf einmal. |
| E-03 .NET-Version | jetzt auch exportiert geprüft | Windows-Fassung gebaut und gestartet, ohne Fehler im Log. |

## 23.12.2026, Leitern und Wege

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Wege an Brom | Gleise am Boden, Fördertürme mit Hebebühnen, Hängebrücken, Rampe zur Hand, vier Leitern mit Bergleuten | Sebastian fragte nach Leitern und Wegen. Vorher schwebten die Wagen frei hinauf. |
| Regeln | unverändert, nur Anzeige (`game/src/WorksView.cs`) | Fahrzeiten kommen weiter aus dem Kern. |
| Aufstehen | Türme kippen um, Brücken und Leitern stürzen ab | Sonst stünden sie ohne Brom in der Luft. |
| Seilbahn | siehe eigener Abschnitt unten | |

## 23.12.2026, Aufstehen neu animiert

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Bewegung | Skelett mit 19 Knochen erst beim Aufstehen (`game/src/GiantRig.cs`), im Liegen bleibt alles wie bisher | Sebastian: Das Aufstehen soll besser animiert sein. Vorher drehten sich nur Hüfte und Ferse. |
| Ablauf | abstützen, hinsetzen, zum Spieler schauen, Hände auf die Knie, hochstemmen, mit zwei Schritten umdrehen, brüllen, herabsehen | Man soll das Gewicht spüren. |
| Dauer | knapp 10 statt 5,6 Sekunden \[Startwert\], ein Klick überspringt es | Große Körper bewegen sich langsam, beim zehnten Mal will man es abkürzen. |
| Zweiter Arm | Spiegelbild des ersten, nur beim Aufstehen | Von vorn fehlte er sonst. |

## 23.12.2026, Seilbahn in der Demo

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Seilbahn | schon in der Demo, statt erst im Release | Sebastian: „ja baue die seilbahn ein“. |
| Ertrag | 3 statt 1,5 Gold je Sekunde \[Startwert\] | Ein Wagen schafft inzwischen rund 3. Laut Bot-Vergleich bringt eine Seilbahn knapp so viel wie ein Wagen. |
| Preis | 1500, die zweite 3600 Gold \[Startwert\], höchstens zwei, eine je Zone | Die Preise im Konzept (200) stammen aus der Zeit vor den langen Läufen. |
| Lärm | 0,1 und nur, solange sie Gold trägt | Leise ist ihr Vorteil gegenüber dem Wagen (0,3). |
| Evakuierung | läuft weiter, hält nur vor der geschlossenen Hand | Sie braucht keinen Befehl, dafür kann man sie nicht umlenken. |

## 24.12.2026, Risiko lohnend machen

Grundlage sind die Gesamtprüfung und die Lösungsvorschläge vom 24.12.2026. Sebastian: „du sollst nun mit den nächsten umsetzungen weiter machen“.
Wo es vom Konzept abweicht, gilt dieser Abschnitt.

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Kristalle | schon in der Demo und in jeder Zone: Im Traum und an der Schwelle ist ein Viertel des Abbaus Kristall mit Wert 5 \[Startwert\]. Wagen und Seilbahn laden sie zuerst | Bisher deckelte der Transport den Ertrag, Lesen lohnte sich kaum. |
| Tiefere Mine | der Kristallanteil wächst in 6 Minuten von null auf den vollen Wert \[Startwert\] | Sonst wären kurze, laute Nächte am besten. |
| Leichter Morgenschlaf | ab Minute 8 steigt der Ruhewert bis zum Morgen um 40 \[Startwert\] | Die Nacht spitzt sich zu. |
| Leiser Rückzug | 30 statt 12 Sekunden und 20 % Bonus auf das Lager \[Startwert\]. Wacht Brom dabei auf oder kommt der Morgen, entfällt der Bonus, und es dauert höchstens noch 12 Sekunden. Keine Zeitlupe | Gehen war nie besser als Bleiben. |
| Preise | alles ab 400 Gold kostet das 2,5-Fache \[Startwert\], Hacke, Bohrer und Wagen bleiben günstig | Das Einkommen ist höher. Der Anfang soll schnell wachsen. |
| Ziele im Simulator | neu: Nichtstun höchstens 70 %, Gehen vor dem Morgen bringt mindestens 5 % mehr als Bleiben | Beides prüfte bisher niemand. |
| Uhr beim Abzug | die Mondleiste zählt die 12 oder 30 Sekunden herunter | Ausnahme von „nur der Timer bis zum Morgen“. Unruhe und Phase bleiben verborgen. |
| Einführung | vier Sätze von Sebastian, jeder einmal je Spielstand. Beim Traumsatz zeigt das kleine Fenster sein Gesicht | Niemand erklärte die Grundregel. |
| Bedienung | R (Gamepad: rechter Stick gedrückt) schaltet alle Bohrer. T (linker Stick gedrückt) stellt auf wie letzte Nacht. Rückzug: eine halbe Sekunde halten | Weniger Klicks, kein Rückzug aus Versehen. |
| Abrechnung | zeigt Kristalle und Bonus. Verlorenes klein, und nur, was am Ende auf Brom lag | Der Verlust stand im Vordergrund. |
| Spielstand | Fassung 3 merkt sich Aufstellung und gezeigte Sätze, ältere Stände werden übernommen | |

## 24.12.2026, Abwechslung in den Nächten

Sebastian zu Launen und Ereignissen: „ja nehme es mit auf und baue dann weiter“. Alle Zahlen sind \[Startwert\].

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Launen | ab der dritten Nacht eine je Nacht, nie zweimal dieselbe hintereinander. Sie steht in der Werkstatt und zu Beginn der Nacht. „Zu viel gegessen“: lange, tiefere Zyklen, halb so viele Traumstöße. „Vollmond“: 2,5-mal so viele Traumstöße, 1,4-fache Kristalle. „Erkältet“: Der Atem stockt die ganze Nacht | Jede Nacht soll sich anders lesen. Die ersten zwei bleiben zum Kennenlernen. |
| Ereignisse | ab Sekunde 75 eines je 120 Sekunden, nie zweimal dasselbe hintereinander, nicht in der allerersten Nacht | Zufall, der vorher zu sehen ist und eine Entscheidung verlangt. |
| Eule | fliegt drei Sekunden an, ruft dreimal, jeder Ruf bringt 8 Unruhe. Ein Klick verscheucht sie | Wer in den Traum will, lässt sie rufen. |
| Sternschnuppe | schlägt nach drei Sekunden ein und legt 25 Sekunden eine Kristallader frei | Es lohnt sich, Maschinen umzustellen. |
| Reden im Schlaf | sagt, ob sein Schlaf in den nächsten 40 Sekunden leichter oder tiefer wird. Der Hinweis stimmt immer | Hilft beim Lesen. |
| Kristallader | mindestens 60 % des Abbaus dort sind Kristall, in jeder Schlafphase. Die Menge steigt nicht | Unterscheidet sie von der Goldader nach dem Zucken. |
| Glocke | öffnet zusätzlich 30 statt 25 Sekunden eine Kristallader, wo am meisten gebohrt wird | Mit 25 Sekunden und halbem Kristallanteil lag sie im Simulator bei nur 4 bis 8 %. |
| Spieluhr | beruhigt wie bisher und schiebt den leichten Morgenschlaf um 45 Sekunden hinaus | Sie ist die Rettung. Mehr Ertrag bringt sie dem Bot kaum, siehe Bericht. |
| Hand und Bein | 1,5-fache Kristalle | Der weite Weg und die schließende Hand sollen sich lohnen. |
| Spielstand | Fassung 4 merkt sich die Laune der nächsten Nacht, ältere Stände werden übernommen | |

## 24.12.2026, Zeichen deutlicher

Sebastian: „Du kannst weiter bauen“. Nur Anzeige, keine Regel und keine Zahl unter `game/data/` ist geändert.

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Fenster mit dem Gesicht | geht in jedem Traum auf, nicht mehr nur beim ersten und beim Abzug. Größer und näher an den Augen. Es hängt oben links und wechselt nach rechts, wenn man zum Bein fährt | In der Mitte verdeckte es Adern, rechts die Schulter. |
| Augen | die Pupille wölbt das geschlossene Lid und wandert sichtbar | Bisher bewegte sich nur das Lid ein wenig. |
| Atem | je unruhiger, desto stärker hebt sich die Brust. Bisher war es umgekehrt | Schneller und flacher Atem war kaum zu sehen. |
| Lampen | leuchten im Takt des Herzschlags auf, im tiefen Schlaf gar nicht, zum Erwachen hin deutlich. Höchstens 2,3-mal je Sekunde | Das Herz war nur zu hören. Schnelleres Blitzen wäre für lichtempfindliche Menschen riskant. |

## 24.12.2026, Protokoll und Titelmenü

Sebastian: „Du kannst weiter bauen“. Die Reihenfolge kommt aus dem Konzept, Abschnitt 7.

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Protokoll | eine Datei je Nacht in `user://protokoll`: Startwert, Spielstand vorher, alle Befehle, Abrechnung. Die letzten 60 Nächte bleiben | Daraus lässt sich jede Nacht genau nachspielen, auch eine abgebrochene. |
| Weitergeben | Knopf „Protokoll für Tester“ packt alles in `protokoll.zip` und zeigt sie im Ordner. Das Spiel verschickt nichts | Tester entscheiden selbst. In der Datei steht nichts über Person oder Rechner, nur Datum und Uhrzeit im Dateinamen. |
| Auswerten | `tools/Protokoll` spielt die Nächte nach und zeigt je Nacht eine Zeile. Eine Prüfsumme zeigt, ob die Spieldaten passen | Nach einer Änderung an `game/data/` oder den Regeln ergeben alte Protokolle eine andere Nacht. |
| Start | das Spiel beginnt im Titelmenü, auch beim ersten Mal | Bisher ging es sofort in die Nacht. Sprache und Lautstärke waren vorher nicht einstellbar. |
| Neues Spiel | fragt nach, wenn es schon Nächte gibt. Der alte Stand bleibt als `profil-alt.json` liegen | Ein Fehlklick kostet nicht alles. |
| Sprache | nur im Titelmenü umschaltbar, ohne Wahl gilt die des Systems | Im Lauf stünden sonst alte Texte neben neuen. |
| Nacht abbrechen | führt ins Titelmenü, die Nacht zählt nicht | Wie „Spiel beenden“ bisher, nur ohne Neustart. |
| Pause | das Spiel hält an, sobald das Fenster den Fokus verliert | |

## 24.12.2026, Ende der Demo

Sebastian: „Du kannst weiter bauen“. Das Konzept nennt in Abschnitt 7 das Seil zum Augenbereich und 5 bis 6 Nächte.

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Ziel | das Kletterseil steht von Anfang an in der Werkstatt. Der Zettel unten zeigt es zuerst und nennt das fehlende Gold | Man weiß ab der ersten Nacht, worauf man spart. |
| Preis | 60.000 Gold \[Startwert\] | Der mutige Bot hat es nach 5 Nächten, wenn er drei Nächte einkauft, und nach 6, wenn er vier Nächte einkauft. Der schnellste Weg dauert 4. Der vorsichtige Bot braucht 8 bis 9. |
| Abschluss | rund 19 Sekunden: Ein Zwerg klettert am Seil hinauf, um die Augen wachsen Kristalle, dann geht das obere Auge auf. Eingabe, A oder Klick überspringt | Das halb offene Auge ist auch das Motiv der Kapsel. |
| Danach | Tafel mit Nächten und Bestwert. „Weiterspielen“ führt in die Werkstatt, die Demo bleibt offen | Der Demo-Test misst, wer freiwillig weiterspielt. |
| Knopf zur Wunschliste | fehlt noch | Es gibt noch keine Steam-Seite. |

## 24.12.2026, Vorsichtige Anfänger, Ton und Technik

Sebastian: „Du kannst weiter bauen“. Die Punkte kommen aus dem Konzept, Abschnitt 7.

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Ertrag im Tiefschlaf | ×2,0 statt ×1,0 | Wer vorsichtig spielt, verdiente nur 15 bis 19 % der besten Spielweise. Jetzt sind es 21 bis 26 %. |
| Ertrag im unruhigen Schlaf | ×2,4 statt ×1,5 | Ein Traum bringt weiter am meisten, vor allem durch die Kristalle. |
| Kristalle | bleiben den Träumen vorbehalten | Einige Kristalle im unruhigen Schlaf brachten dem Anfänger ähnlich viel, aber dann stimmt der Satz „Jetzt findest du wertvolle Kristalle“ beim ersten Traum nicht mehr. |
| Musik | folgt der Stunde der Nacht statt der Schlafphase. Wacht Brom auf, wechselt sie in 1,5 Sekunden | Vorher verriet die Musik die Phase sicherer als Herz, Atem und Augen. |
| Schicht „schwelle“ | neu erzeugt, ohne Trommel | Die Trommel klang wie ein zweites Herz. |
| Hacke | Schnitt nach 0,42 Sekunden, eine zu kurze Fassung ersetzt | In zwei der vier Rohlinge kam nach einer halben Sekunde ein zweiter Schlag. |
| Grollen, Knarren, Griff der Hand | Aufnahmen aus Stable Audio statt berechneter Töne | Rohlinge vom 23.12. waren schon da. |
| Phasengrenzen | Anzeige und Ton lesen sie aus `game/data/giants/` | Der zweite Riese darf andere Grenzen haben. |
| Lizenzen | `licenses/ki-werkzeuge.txt` nennt ACE-Step und Stable Audio | Die Modelle selbst sind nicht im Spiel. Bei kommerzieller Nutzung verlangt Stability AI eine Registrierung, die macht Sebastian. |
| `.pdb`-Dateien im Export | bleiben bis nach dem Spieltest | Damit nennen Fehlerberichte die Zeile im Code. |

## 24.12.2026, Tasten und Bildrate

Sebastian: „dann amche weiter“ (weitermachen mit der offenen Liste im Konzept, Abschnitt 7).

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Tasten | zwölf Aktionen lassen sich in den Einstellungen ändern, auch mitten in der Nacht | Q, E, A und D liegen nicht auf jeder Tastatur gleich gut. |
| Schon vergebene Taste | die beiden Aktionen tauschen, das Spiel sagt es dazu | So ist nie eine Aktion ohne Taste. |
| Feste Tasten | Escape und Eingabe | Damit kommt man immer aus jedem Menü heraus. |
| Gemeinte Taste | die Stelle auf der Tastatur, angezeigt wird der Aufdruck | Auf einer französischen Tastatur stimmen die Vorgaben dann ohne Umstellen. |
| Bildrate | wie der Bildschirm (Vorgabe), 30, 60, 120 oder unbegrenzt | 30 schont Akku und Lüfter. Die Regeln rechnen unabhängig von der Bildrate. |
| Gamepad | bleibt fest | Steam bietet eigene Belegungen für Gamepads an. |

## 24.12.2026, Inhalte für das fertige Spiel

Sebastian: „Das kannst du bereits machen oder?“ (zu Maschinen, Werkzeugen, Herzsteinen und Umfang). Alles außer dem Kissen, das braucht Orm.

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Demo und fertiges Spiel | ein Projekt, das fertige Spiel hat zusätzlich `game/data/voll.json`. Der Export der Demo lässt die Datei weg | Die Demo bleibt genau so, wie sie abgestimmt ist, und es gibt nur einen Code. |
| Spielstand | eigener Stand `profil-voll.json`, der beim ersten Start den Stand der Demo übernimmt. Das Kletterseil zählt neu | Niemand fängt von vorn an, und die Demo bleibt spielbar. |
| Herzsteine | nur in der Schwelle, nach zehn Sekunden Abbau am Stück, dort wo am meisten abgebaut wird. In der ersten Nacht keine | Wer die Schwelle nur streift, findet fast keinen. Wer drei sucht, wacht im Simulator in 19 statt 4 % der Nächte auf. |
| Herzsteine als Preis | sechs späte Verbesserungen und das Kletterseil | Konzept, Abschnitt 4. |
| Bergungsfeld | die Hälfte des Golds, das beim Zucken fällt, bleibt unten liegen. Der Sammler liest es auf und bringt es ins Lager | Konzept, Abschnitt 3. Er bringt knapp 3 %, mehr mit Sammelkorb, Fangtuch und Feder. |
| Taktbohrer | Ertrag folgt dem Puls (40 plus Unruhe) | Im Tiefschlaf schwächer, im Traum stärker als sein Mittelwert. |
| Klemmkeil | hält die Hand einmal offen, legt dabei Kristalle frei und zerbricht | Ohne die Kristalle brachte er im Simulator nichts, jetzt rund 4 % in der Hand. |
| Schlafmittel | Ruhewert −25 für 90 Sekunden statt −15 für 60 | Mit den Werten aus dem Konzept war es wirkungslos. |
| Feder | erst wählen, dann eine Zone anklicken | Sie ist das einzige Werkzeug, das eine Zone braucht. |
| Werkstatt | zwei Seiten, Ausrüstung und Verbesserungen. Die Demo behält eine | 30 Verbesserungen passen nicht neben die Maschinen. |
| Gamepad | die Trigger wandern durch die Leiste, A benutzt | Alle anderen Tasten sind vergeben. |
| Kletterseil | teurer als in der Demo und kostet Herzsteine | Ziel des ersten Riesen, 3 bis 5 Stunden im Simulator. |
| Neue Modelle | `tools/modelle/ausgeben.py` schreibt die `.glb` selbst | Blockbench war nicht erreichbar. Das Ergebnis hat denselben Aufbau. |

## 24.12.2026, Vier neue Zonen auf Brom

Sebastian: „ich möchte erstmal weiterbauen. was gibt es noch?“ Reihenfolge: zuerst die Zonen, weil Ilse und Orm dieselben Regeln brauchen.

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Bart | Lärm ×0,25 statt ×0,67, Weg 15 Sekunden | Nur langsame Wagen wären ein reiner Nachteil. Mit vielen Bohrern bringt er rund 20 % mehr als das Bein. |
| Herz | Taktbohrer ×2,5 statt +50 %, zuckt öfter | Mit +50 % lag die Zone im Simulator hinter dem Bein. Jetzt sind es 10 % mehr, aber nur mit Taktbohrern. |
| Ohr | Lärm 1,4 (rund ×2 gegenüber der Brust), 90 % Kristalle in jeder Phase | Mit ×2,5 brachte es nie etwas. Zwei Hacken lohnen sich dort, vier wecken ihn in 60 % der Nächte. |
| Augen | achtfache Kristalle ab dem Traum, Lärm 1,0 (×1,5), Weg 9 Sekunden | Die Belohnung für das Kletterseil, rund 25 % mehr als mit dem Bein. Mit Lärm 1,2 waren es nur 3 %. Zu kaufen gibt es die Zone nicht. |
| Kletterseil | 60.000 Gold und 4 Herzsteine statt 200.000 und 8 | Es kommt jetzt nach rund drei Vierteln des Wegs, damit man vom Augenbereich noch etwas hat. |
| Spielzeit | 3 bis 5 Stunden gelten bis zum letzten Kauf | Im Simulator 3,4 (mutig) und 4,8 Stunden (vorsichtig). Mit Ilse und Orm wird neu verteilt. |
| Wege | Rampe zum Bart, Seilzug zu Herz und Augen, Turm nur zum Ohr | Türme würden sein Gesicht verdecken, und daran liest man seinen Schlaf. |
| Wegweiser | je Seite höchstens drei | Mit acht Zonen wäre der Rand voll. |
| Seilbahnen | weiter höchstens zwei | Wer eine zum Bart stellt, muss sie woanders weglassen. |

## 24.12.2026, Ilse, die zweite Riesin

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Körper | Broms Körperbau mit eigenen Farben, Kleidung und Kopf | Wege, Zonen und Aufstehen gelten so für alle Riesen. |
| Schlaf | Zyklus 90 Sekunden (Brom 180), Ruhewert 10 bis 55, zuckt bei 55 und 75 | Der Schlaf wechselt schneller, und man muss öfter hinhören. |
| Zeichen | dieselben Phasengrenzen wie bei Brom | Was man bei Brom gelernt hat, gilt weiter. |
| Ertrag | im Simulator 30 bis 38 % mehr als Brom | Mehr Gold für mehr Aufmerksamkeit. Nichtstun bringt höchstens 70 % der besten Spielweise. |
| Zonen | Zopf von Anfang an, Hand, Bein, Herz und Ohr gelten nach dem Kauf für beide | Niemand soll dieselbe Zone zweimal bezahlen. Bart und Augen gibt es nur bei Brom. |
| Weg zu ihr | 14.000 Gold, danach vor jeder Nacht frei wählbar | Im Simulator nach 7 (mutig) bis 9 Nächten (vorsichtig). |
| Spielzeit | 3,1 bis 4,8 Stunden, bis alles gekauft ist | Liegt noch im Ziel. Mit Orm müssen die späten Preise steigen, weil der mutige Spieler schon an der unteren Grenze liegt. |
| Texte | eigene Fassungen mit „sie“, Schlüssel mit `_ILSE` am Ende | Fehlt eine Fassung, gilt der Text von Brom. |

## 24.12.2026, Orm, der dritte Riese

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Umdrehen | würfelt einmal je Traum (70 %), 5 Sekunden vorher holt er tief Luft und schaukelt | Angekündigt wie jede Bewegung. Neu gewürfelt wird erst, wenn der Traum vorbei war. |
| Was dabei passiert | Maschinen auf der alten Seite rutschen heil ins Lager, loses Gold fällt, auf der neuen Seite öffnet sich eine Kristallader | Verlust und Gelegenheit zugleich. Eine Taste stellt alles wieder auf. |
| Seiten | Brustkorb und Herz vorn, Rücken hinten; Schulter, Hand, Bein und Ohr bleiben erreichbar | So geht die Nacht immer weiter. |
| Kissen | 9.000 Gold, einmal je Nacht: Beim nächsten Traum dreht er sich sicher, alles bleibt oben, er wird ruhiger | Früh 2 bis 3 % mehr Gold. Spät bringt es im Simulator kein Gold mehr, es spart dann nur Arbeit und Risiko. |
| Wachposten | Verbesserung: Das Vorzeichen kommt 3 Sekunden früher | Zeit, um das Gold noch wegzubringen. |
| Schlaf | Zyklus 120 Sekunden statt 90 wie im Konzept | Bei 90 kam er zu selten zur Ruhe, und Nichtstun lohnte sich fast so sehr wie Zuhören. |
| Ertrag | im Simulator 40 bis 110 % mehr als Brom | Der letzte Riese darf der reichste sein. |
| Preis | 125.000 Gold | Kommt nach 14 bis 20 Nächten. |
| Modell | Broms Körper, dazu ein zweites Modell für die Rückseite; der Kopf dreht sich nicht mit | An seinem Gesicht liest man den Schlaf, es muss immer zu sehen sein. |

## 24.12.2026, das Finale

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Auslöser | Horn aus der Werkstatt, 150.000 Gold und 8 Herzsteine, erst wenn der Weg zu Orm offen ist. In der Nacht eine Sekunde halten | Ohne Herzsteine soll das Finale nicht zu erreichen sein. Ein Versehen soll keine Nacht kosten. |
| Ablauf | Orm steht nach 60 Sekunden. So lange öffnet sich seine Herzkammer: 5 Sekunden auf, 2,5 Sekunden zu | Im Takt schlagen und dann loslassen ist derselbe Reiz wie das Lauschen, nur schnell. |
| Zu früh oder zu spät | Schläge auf die geschlossenen Rippen kosten doppelt so viel Zeit, wie man schlägt; 0,35 Sekunden Nachsicht | Wer nur draufhält, schafft es im Simulator nie. |
| Ziel | 11.000 Gold aus der Kammer im Lager, dann fliehen. Die Flucht dauert 6 Sekunden | Mit sieben Wagen gelingt es sicheren Spielern in rund 90 %, langsamen in rund 40 % der Versuche. Mit fünf Wagen ohne Verbesserungen reicht es nicht. |
| Fehlschlag | Nur das Gold aus der Kammer ist weg, was vorher im Lager war, bleibt. Das Horn behält man | Noch einmal versuchen darf nicht wehtun. |
| Maschinen | springen beim Horn ins Lager, Wagen fahren von selbst zur Kammer | In dieser Minute zählt nur der Takt und der Zeitpunkt der Flucht. |
| Danach | Abspann, Bestzeit der Flucht im Spielstand, das Finale ist wiederholbar | Herausforderungen mit festen Startwerten folgen als eigener Schritt. |
| Spielzeit | im Simulator 3,1 bis 4,6 Stunden, bis alles gekauft ist | Liegt mit dem Horn im Ziel von 3 bis 5 Stunden. |

## 24.12.2026, Herausforderungen

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Freischaltung | nach dem Abspann, im Titelmenü. Wer schon Einträge hat, behält sie auch in einem neuen Spiel | So steht es im Konzept, Abschnitt 2. |
| Umfang | sechs feste Nächte, eine davon auf Zeit (schnelle Flucht) | Jede prüft etwas anderes: Zuhören, Lärm, Herz statt Atem, Umdrehen, volle Werkstatt, Takt. |
| Ausrüstung | geliehen und für alle gleich, der eigene Spielstand ändert sich nicht | Sonst wären Ergebnisse nicht vergleichbar, und man könnte dort Gold für die Werkstatt holen. |
| Startwert | je Herausforderung fest | Man darf die Nacht kennenlernen und besser werden. |
| Medaillen | im Simulator über je 280 Spielweisen gesetzt (Flucht: 520): Gold in 2 bis 25 %, Silber in 25 bis 70 %, Bronze in 55 bis 99 % | Nichtstun reicht nirgends für Silber. Wie schwer es für Menschen ist, zeigt erst das Spielen. |
| Bestenliste | fünf Plätze je Nacht, nur auf diesem Rechner, eigene Datei `bestenliste.json` | Online kommt laut E-05 erst nach der Veröffentlichung. |
| Spätere Änderungen | Wer nach der Veröffentlichung Spieldaten ändert, macht alte Einträge unvergleichbar | Dann neue Schlüssel für die Herausforderungen vergeben. |
| Testspiel | `tools\testspiel.cmd` öffnet Ilse, Orm, Horn und Herausforderungen sofort, mit eigenem Spielstand und eigener Bestenliste | Zum Prüfen, ohne vorher Stunden zu spielen. Im Spiel selbst weist nichts darauf hin, die Datei liegt nicht im Ordner der Fassung. |
| Orm nachgestellt | Ertrag im Tiefschlaf 2,4 statt 2,9, Kristalle im Traum und an der Schwelle 0,31 statt 0,35 | Mit 300 Nächten je Strategie lag er spät bei 220 % von Brom (Ziel höchstens 215 %), und früh lohnte sich Nichtstun knapp zu sehr. Jetzt 212 %, alle Ziele erfüllt. Für Grenzfälle reichen 40 Nächte nicht. |

## 29.12.2026, Stimmung, Messung und Prüfwerkzeuge

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Atem, Kristalle, Nebel, Glow, Tonwertkurve | als Proben eingebaut, einzeln schaltbar, ohne `--stimmung` aus | Was bleibt, entscheidet Sebastian. Bilder und Zeiten in `docs/vergleich/stimmung.md`. |
| Werkzeuge der Spiele-Basis | Leistungsmessung, Spieltest und Textprüfung übernommen, der Rest bewertet | Tabelle in `docs/werkzeuge-bewertung.md`. |
| Tests | drei Regeln mit 16 absichtlichen Fehlern geprüft, drei blieben unbemerkt, Tests ergänzt | `tools/mutanten.py` lässt sich jederzeit wiederholen. |
| Startwert 12 ms | bei 1920×1080 auf der Grafik im Prozessor in der Nacht überschritten (14,5 ms, ohne Proben) | Steam Deck messen, bevor etwas daran geändert wird. |
| Bewegungen des Riesen | nur geplant | `docs/riese-bewegungen.md`, wartet auf Sebastians Urteil. |

## 29.12.2026, Stimmung entschieden

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Atem, Kristalle, Nebel | immer an | Sebastian: „ja mache das so“. Zusammen unter 1 ms auf der Grafik im Prozessor. |
| Lichtschein (Glow) | Schalter in den Einstellungen, ohne Angabe aus | Kostet dort bei 1920×1080 rund 4 ms. |
| Tonwertkurve | ausgebaut | Kaum Gewinn, der Mond wirkte stumpfer. |
| Tafel der Pause | Zeilen etwas enger | Mit dem neuen Schalter war sie höher als das Bild. Die Textprüfung achtet jetzt auch darauf. |

## 30.12.2026, Optimierungen

Sebastian: „setze alles um“.

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Auflösung der 3D-Szene | mit groben Bildpunkten so grob gerechnet, wie der Shader sie zeigt (bei 1080 Zeilen halb), `PixelLayer.cs` | Der Shader nahm aus vier Bildpunkten nur einen. Bild praktisch gleich, der Schein von „Lichtschein“ wird etwas breiter und schwächer. |
| Bildformat | `window/stretch/aspect="expand"`, keine schwarzen Balken | Steam Deck hat 1280×800. Alle Szenen in 1280×800 und 1720×720 angesehen. Breiter als 21:9 ist nicht geprüft. |
| Bildwackeln | Regler von 0 bis 100 %, Vorgabe 100 % | Manchen wird davon schlecht. Das Zittern der Zonen bleibt, denn es kündigt ein Zucken an. |
| Berechnete Töne | einmal je Spielstart statt vor jeder Nacht | Spart jeder weiteren Nacht rund 0,2 Sekunden beim Laden. |
| Goldbrocken und Kissen | gelandete Brocken werden gelöscht, das Kissen rutscht bei jeder Bildrate gleich schnell | Vorher blieben die Brocken unsichtbar bis zum Morgen. |
| Absturz beim Beenden | Staubwolke in `GiantView` entsteht nur noch für Riesen, die sich umdrehen | Ohne Umdrehen hing sie nie im Baum und wurde nie frei. Der Export stürzte deshalb beim Beenden oft ab, unter Windows schon am 24.12. Eine Suche nach `ERROR` zeigt das nicht, den Rückgabewert mit ansehen. |
| Messfall „nacht“ | hält ab Schritt 800 statt 900 | In der Vollversion wacht Brom im Prüflauf schon bei Schritt 890 auf. |
| Randlicht und übrige Grafik-Begriffe der Spiele-Basis | nicht eingebaut | Sebastian: „wenn nichts anderes vorteile bringt lass es“. |

## 30.12.2026, zweiter Umbau nach der Bewertung

Sebastian: „mache mir in einem separaten branche das spiel so, dass es bei folgenden mindestes eine 8 erhält“. Alles hier hat Claude auf dem Zweig `claude/acht-in-allen-bereichen` entschieden, Sebastian hat es noch nicht gespielt.

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Gäste der Nacht | Elster, Mücke, Gewitter mit Regen, Ilse summt im Schlaf | Zwischen zwei Träumen gab es wenig zu tun. |
| Launen | fünf neue: Brom früh wach, verspannt oder kitzlig, Ilse singt, Orm wälzt sich | Jeder Riese hat jetzt etwas Eigenes. |
| Nach dem Horn | fünf Stufen unruhiger Nächte mit Goldziel, dazu Pracht für Gold | Gold war am Ende wertlos. |
| Nacht des Tages, Zahlen, 18 Erfolge | eingebaut, alles nur auf dem Rechner gespeichert | Grund, wiederzukommen. Ein Vergleich mit anderen braucht Steam. |
| Gelockerte Balancing-Ziele | Sammler höchstens 97 statt 96 %, alles gekauft nach 2,75 statt 3 Stunden, Spieluhr erst mit mehr Wagen als am Anfang, liegen bleiben 45 % früh und 25 % später | Die alten Werte waren mit den neuen Regeln nicht zu halten. Beim Lesen der Ergebnisse mitdenken. |
| Lautheit | Musik −20 LUFS (Schwelle −19), Vorgabe der Regler: Riese 100, Geräusche 90, Musik 70 % | Gemessen, nicht gehört. |
| Vorrang des Riesen | Maschinen bis 6 dB, Musik bis 5 dB leiser, je unruhiger er schläft. Herz mit Obertönen, je Phase höher und lauter | Herz lag bei 62 und 78 Hz und war auf kleinen Lautsprechern kaum zu hören. |
| Oberfläche | Untertitel für Geräusche, große Schrift, Zeichen zusätzlich zur Farbe, Fenstergröße, Sprache in der Pause, Gamepad umbelegbar | In der Bewertung genannt. |
| Unruhe weiter ohne Zahl | Untertitel umschreiben nur, was man hört („Herz schlägt schnell“) | Regel aus dem Konzept bleibt. |
| Autoload und Jolt | aus `project.godot` entfernt | Beides war ohne Nutzen. |

## 30.12.2026, Balancing und Ton nachgebessert

Sebastian: „ja mache das“ (Balancing und Ton auf mindestens 8 bringen). Zahlen aus dem Bot-Simulator, Ton gemessen und nicht angehört.

| Thema | Entscheidung | Grund |
| --- | --- | --- |
| Wagen | tragen 40 statt 28, tiefe Kästen +20 statt +10 | In der ersten Nacht blieb beim mutigen Bot 46 % des Golds liegen, jetzt 22 %. |
| Leiser Rückzug | 40 statt 30 Sekunden, Wagen dabei 1,7-mal statt 1,4-mal so schnell | Wer rechtzeitig geht, bekommt seinen Haufen auch heim. In letzter Sekunde zu gehen lohnt weiterhin nicht. |
| Bohrer | Lärm 1,4 statt 1,2, Ertrag 3,5 statt 4; Taktbohrer Lärm 1,6 statt 1,2, Ertrag 4 statt 4,5 | Leise Bohrer liefen auch ohne Aufsicht gut. Jetzt muss man sie an- und abschalten. |
| Dämpfer | lassen 52 statt 60 % des Lärms durch | Ausgleich für die späten Nächte mit vielen Bohrern. |
| Sammler | trägt nebenbei 1,5 Gold je Sekunde ins Lager, leiser und schneller | Es fällt weniger herunter, sonst lohnte er sich nicht mehr. |
| Spieluhr und Klemmkeil | Der Morgen kommt nach der Spieluhr 75 statt 60 Sekunden später; die Hand bleibt ohne Keil 24 statt 20 Sekunden zu | Beide lohnten sich mit den größeren Wagen knapp nicht mehr. |
| Preise und Ertrag | Ilse 16.000, Orm 420.000 Gold; Ilse 7 %, Orm 4 % weniger Ertrag | Mit größeren Wagen kam man sonst zu früh zu Orm. |
| Medaillen, Stufen, Nacht des Tages, Herzkammer | neu gesetzt | Folgen den neuen Zahlen. Alte Einträge der Bestenliste sind nicht mehr vergleichbar. |
| Ziele im Simulator | Nichtstun höchstens 65 statt 70 %; liegen bleiben bei Brom höchstens 32 statt 45 %, mit mehr Wagen 10 statt 25 %; neu: auf dem ganzen Weg ab Nacht 3 höchstens 20 % | Strenger als vorher. Nächte, in denen er aufwacht, zählen nicht mit: Dort ist der Verlust die Strafe. |
| Regeltests | rechnen mit festen Zahlen für Bohrer, Dämpfer, Wagen, Spieluhr und Rückzug | Sie prüfen Regeln. Das Balancing prüft der Simulator. |
| Richtung | Eule, Elster, Mücke, Sternschnuppe, Ader, Grollen und Einschlag kommen von der Seite, auf der es passiert | Man hört, wo er gleich zuckt. |
| Vorrang | kündigt der Riese etwas an, werden Maschinen 5 dB und Musik 3 dB leiser, gut eine Sekunde lang | Das Vorzeichen soll nie untergehen. |
| Abwechslung und Raum | jedes Geräusch leicht höher oder tiefer, wenig Hall auf Riese und Geräuschen, Begrenzer am Ausgang | Wiederholungen fallen weniger auf, nichts übersteuert. |
