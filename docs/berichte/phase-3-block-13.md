# Phase 3, Block 13: Inhalte für das fertige Spiel (24.12.2026)

Regeln und Gründe stehen in `docs/entscheidungen.md`.

## Neu

- **Trennung:** `game/data/voll.json` macht aus der Demo das fertige Spiel. Voreinstellung „Windows Vollversion“ im Export.
- **Regeln:** Herzsteine, Sammler, Taktbohrer, Klemmkeil, Schlafmittel, Feder, 20 weitere Verbesserungen.
- **Anzeige:** vier Modelle, 26 Symbole, Werkstatt mit zwei Seiten, zwölf Fächer in der Leiste, 17 belegbare Tasten, berechnete Töne für Schlafmittel, Feder, Herzstein und Taktbohrer.
- **Simulator:** `--nur=voll` oder `--nur=demo`. Misst jede neue Maschine und jedes neue Werkzeug und den ganzen Weg bis zum Kletterseil.
- **Protokoll-Werkzeug:** erkennt an der Prüfsumme, ob eine Nacht aus der Demo oder aus dem fertigen Spiel stammt.
- **Tests:** `FullGameTests.cs`. Der Klick-Test kitzelt im fertigen Spiel eine Zone mit der Feder.

## Offen

- Gespielt und angehört hat das noch niemand. Alle Zeiten kommen vom Bot.
- Die 3 bis 5 Stunden entstehen bisher mit einem einzigen Riesen. Mit Ilse und Orm müssen die Preise neu verteilt werden, sonst wird es zu lang.
- Sammler (3 %), Feder (3 %) und Schlafmittel (2 %) bringen für sich allein wenig Gold. Ob sie sich trotzdem lohnend anfühlen, zeigt erst das Spielen.
- Das Ende nach dem Kletterseil ist ein Platzhalter („Fortsetzung folgt“).
- Kissen, Umdrehen, neue Zonen und das gemeinsame Finale kommen mit Ilse und Orm.
- Wer eine ganze Nacht blind bohrt und Brom weckt, bringt trotzdem viele Herzsteine mit (im Prüflauf neun), aber nur rund halb so viel Gold. Beim Spielen beobachten, ob das zu bequem ist.
