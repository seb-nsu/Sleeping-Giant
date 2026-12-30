# Phase 3, Block 20: Mehr Abwechslung, Ton und Bedienung (30.12.2026)

Zweig `claude/acht-in-allen-bereichen`. Entscheidungen stehen in [entscheidungen.md](../entscheidungen.md) unter dem 30.12.2026.

## Neu

- **Nacht:** Elster stiehlt Gold, Mücke sticht, Gewitter weckt und der Regen danach dämpft, Ilse summt. Elster und Mücke verscheucht ein Klick.
- **Danach:** unruhige Nächte in fünf Stufen, Pracht, Nacht des Tages, Zahlen und 18 Erfolge.
- **Bild:** Licht je Schlafphase, Bewegungen nach [Plan](../riese-bewegungen.md), blassere Wege, Hinweistext auf dunkler Fläche.
- **Ton:** eigene Busse für Riese, Maschinen und Musik, Herz mit Obertönen, drei Bohrertöne, eigene Stimmen für Ilse und Orm, zwei Musikschichten neu.
- **Bedienung:** Untertitel, große Schrift, Zeichen, Fenstergröße, Gamepad umbelegen.
- **Für Steam vorbereitet:** Knöpfe für Wunschliste und Rückmeldung (erscheinen erst mit Adresse), Schlüssel der Erfolge, Shop-Texte.

## Gemessen

Tonmitschnitt von 75 Sekunden auf Brom: gesamt −22 LUFS, höchste Spitze −6 dBFS. Bei 200 bis 1500 Hz liegen die Schläge und Atemzüge 12 bis 17 dB über Musik und Maschinen, der Abstand wächst mit der Unruhe.

Grafikzeit auf der Grafik im Prozessor bei 1920×1080: Nacht 6,3 ms, Traum 5,5 ms, Aufstehen 4,0 ms (Grenze 12 ms). Nur mit der .NET-Fassung messen: `leistung.py` nimmt ohne `--godot` auf dem Spiele-PC die normale Fassung und bleibt hängen.

Balancing mit 300 Nächten je Strategie: alle Ziele erfüllt, vier Ziele sind gelockert.

## Offen

- Kein Mensch hat diese Fassung gespielt oder gehört. Balancing und Tests kommen von Bots.
- Schwäche im Balancing: In „Kleine Truppe“ und „Nur Bohrer“ holt Nichtstun fast so viel wie die mittlere Strategie der Bots, in „Ohne Atem“ und „Unruhiger Orm“ etwas mehr. Für Silber reicht es in keiner davon sicher.
- Mit der ersten Ausrüstung bleibt rund 40 % des Golds liegen.
- Steam Deck, Linux im Spiel, Name im Abspann, Titel, Steam-Konto.
