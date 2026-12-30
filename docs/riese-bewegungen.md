# Plan: Bewegungen des Riesen in drei Schritten (29.12.2026)

Umgesetzt am 30.12.2026 in `game/src/GiantView.cs`, `Scenery.cs` und `RunScene.cs`. Ob es sich richtig anfühlt, muss Sebastian beim Spielen beurteilen.

Nur ein Plan, nichts davon ist eingebaut. Maßstab ist die Art-Bible-Vorlage der Spiele-Basis, Abschnitt 8: **Ankündigung** (was kommt, wo, wie groß,
mindestens 0,3 s), **Einschlag** (1 bis 3 Bilder, größte Form, Ton und kurzes Anhalten), **Nachwirkung** (leiser, langsamer, verdeckt nichts).

Die Vorzeichen selbst stehen in den Regeln (`core/GiantCore/`, `game/data/giants/`) und bleiben, wie sie sind. Es geht nur um die Anzeige.

## Stand am Code

| Bewegung | Ankündigung heute | Einschlag heute | Nachwirkung heute | Lücke |
| --- | --- | --- | --- | --- |
| Traumstoß | 1,5 s Seufzer, nur Ton. Dass er träumt, zeigen rollende Augen im Fenster mit dem Gesicht | keiner im Bild | Lampen und Herz schlagen schneller | Den einzelnen Stoß (5 bis 15 Unruhe) sieht man nicht, nur wer den Ton anhat, bemerkt ihn. |
| Zucken | 3 s Grollen, die Zone zittert um 0,025 Einheiten | Ruck der Zone, Krachen, Bild wackelt (0,5) | Gold fällt | Das Zittern ist auf dem ganzen Riesen kaum zu sehen. Kein Staub, kein Anhalten. |
| Hand schließt | 4 s Knacken, Finger halb gekrümmt | Finger schnappen zu, Ton | keine | Der Einschlag ist leiser als seine Folge: Wagen sitzen 20 s fest. |
| Umdrehen (Orm) | 5 s Seufzer, Grollen, er schaukelt und holt Luft | Staub, Krachen, Bild wackelt (1,1) | Maschinen rutschen ins Lager | Vollständig. Vorbild für die anderen. |
| Erwachen | Lid flattert, das Fenster mit dem Gesicht ist offen, wenn der Kopf nicht im Bild ist | Krachen, Bild wackelt (1), das Auge geht langsam auf | 12 s bis er steht | Das Auge braucht für seinen wichtigsten Moment zu lange, die Welt um ihn reagiert nicht. |
| Aufstehen | Auge offen | sieben Stöße mit Staub, Krachen und Wackeln, Gebrüll nach 7,95 s | Tafel mit der Abrechnung | Vollständig, aber Staub und Wackeln enden sofort mit der Tafel. |

## Vorschlag, in dieser Reihenfolge

| | Bewegung | Ankündigung | Einschlag | Nachwirkung | Aufwand |
| --- | --- | --- | --- | --- | --- |
| 1 | Zucken | Die Zone zieht sich zusammen (Maßstab bis 0,97), Steinchen rieseln, in den letzten 0,5 s ganz still | 0,06 s Anhalten der Anzeige, dann der Ruck; Staub an der Kante der Zone | Staub sinkt 1,5 s, die Zone schwingt zweimal nach | halber Tag |
| 2 | Hand | Finger krümmen sich ruckweise im Takt des Knackens | Staubring unter der Hand, Bild wackelt (0,4) | Finger pressen einmal nach, eingeschlossene Wagen klappern | halber Tag |
| 3 | Traumstoß | Brauen und Mund zucken, eine große Atemwolke mit dem Seufzer | Augen rollen einmal deutlich | Atem geht für zwei Züge schneller | halber Tag, nutzt die neue Atemwolke |
| 4 | Erwachen | wie heute | 0,1 s Anhalten, das Lid springt auf statt aufzugleiten, das Fenster mit dem Gesicht wird kurz größer | Vögel fliegen aus dem Wald auf, Lampen schwingen | ein Tag |

## Regeln dafür

- Angehalten wird nur die Anzeige. Der Kern rechnet in festen Schritten weiter, sonst liefen gespeicherte Nächte anders ab.
- Jede Bewegung muss ohne Glow an ihrer Form zu erkennen sein.
- Staub nutzt die vorhandenen Teilchen (`GiantView.Dust`), keine neuen Bilder.
- Vor dem ersten Einbau kommt ein Regler für das Wackeln in die Einstellungen. Heute gibt es keinen, und mehr Wackeln ohne Regler schadet Leuten, denen davon schlecht wird.
- Jeder Schritt einzeln schaltbar wie die Proben in `docs/vergleich/stimmung.md`, mit Bildfolge und Messung.
