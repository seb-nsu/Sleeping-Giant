# Phase 3, Block 3: Größerer Brom, längere Läufe (23.12.2026)

## Neu

- **Größe:** Brom ist breiter als das Bild. A und D, die Pfeiltasten, gezogene mittlere Maustaste oder der rechte Stick
  fahren an ihm entlang, Mausrad oder Stick zoomen. Maschinen, Wagen und Bäume sind kleiner.
- **Randknöpfe:** Was außerhalb des Bilds liegt, steht als Knopf am Rand. Ein Ausrufezeichen meldet eine offene Ader oder
  einen Muskel, der sich spannt. Ein Klick fährt hin.
- **Laufdauer:** Der Morgen kommt nach 12 statt 8 Minuten. Der erste Lauf endet weiter vor Minute 4.
- **Zone Bein:** weit weg vom Lager, zuckt selten.

- **Geräusche:** Seufzer, Münzen, Hacke, Einschlag, Gebrüll und Bohrer kommen aus Stable Audio. Herz, Atem und die übrigen Vorzeichen bleiben berechnet.
- **Pausenmenü:** Lizenzen und KI-Hinweis.
- **Steam:** Textentwurf und Titelvorschläge in `docs/steam-seite.md`, dazu ein Rohschnitt.

## Geprüft

Leistung: rund 1700 Bilder pro Sekunde in 1080p auf dem Spiele-PC, Steam Deck und schwache Hardware sind nicht gemessen.
`tools/Balancing` mit 300 Läufen je Strategie: alle Ziele erfüllt. Im Rechenmodell ist nach 13 Läufen (2 Stunden 43 Minuten)
alles gekauft, das Bein kommt nach Lauf 3. Der Klick-Test prüft Fahren, Zoomen und Randknopf.

## Offen

- Der Windows-Export ist nicht geprüft, die Export-Vorlagen für Godot 4.7.2 .NET fehlen auf dem PC.
- Die neuen Geräusche hat noch niemand angehört. Andere Fassungen lassen sich in `WAHL` in `tools/ton/geraeusche.py` eintragen.
- Ob sich 12 Minuten gut anfühlen, zeigt erst das Spielen. Der Wert ist `runSeconds` in `game/data/balance.json`.
- Mittlere Maustaste und rechter Stick sind nicht automatisch geprüft, ein echtes Gamepad auch nicht.
- Ab Lauf 8 kauft man im Rechenmodell höchstens ein bis zwei Teile je Lauf, in Lauf 10 und 12 gar nichts. Das Ende zieht sich.
