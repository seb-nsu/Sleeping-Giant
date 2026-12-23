# Phase 0: Schlafmodell von Brom

Stand 23.12.2026. 300 Läufe zu 480 Sekunden je Lärmwert, gleichbleibender Lärm.

| Lärm/s | Unruhe im Mittel | tief | unruhig | Traum | Schwelle | Zucken je Lauf | wacht auf | wacht vor Minute 4 auf |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0 | 31,8 | 65 % | 35 % | 0 % | 0 % | 0,4 | 0 % | 0 % |
| 1 | 41,6 | 47 % | 52 % | 1 % | 0 % | 2,2 | 0 % | 0 % |
| 3 | 61,2 | 4 % | 52 % | 43 % | 1 % | 6,0 | 0 % | 0 % |
| 3,5 | 66,0 | 3 % | 44 % | 48 % | 5 % | 5,0 | 2 % | 1 % |
| 4 | 70,5 | 3 % | 36 % | 40 % | 22 % | 4,4 | 34 % | 20 % |
| 4,5 | 74,0 | 4 % | 26 % | 38 % | 32 % | 3,4 | 81 % | 55 % |
| 5 | 76,8 | 5 % | 18 % | 38 % | 40 % | 2,7 | 97 % | 79 % |
| 5,5 | 69,9 | 12 % | 25 % | 32 % | 31 % | 2,0 | 100 % | 100 % |

Die Anteile der Phasen zählen nur die Zeit im Schlaf. Nachrechnen:
`dotnet run -c Release --project tools/Simulation -- --laerm=0,1,3,3.5,4,4.5,5,5.5`

## Was sich anders verhält als erwartet

1. **Der erste Lauf weckt Brom nicht von selbst.** Das Konzept legt fest, dass der erste Lauf spätestens nach 4 Minuten
   mit dem Erwachen endet. Das klappt sicher erst ab etwa 5,5 Lärm, also mit vier Bohrern und Wagen. Mit einer Hacke
   (0,3) wacht er nie auf. Der erste Lauf braucht eine eigene Regel.
2. **Die Grenze ist steil.** Bei 3,5 Lärm wacht Brom in 2 % der Läufe auf, bei 4,5 in 81 %. Ein einziger Bohrer (1,2)
   entscheidet also über fast alles. Das kann spannend sein oder unfair wirken; der Graubox-Test zeigt es.
3. **Er zuckt schon außerhalb der Traumphase.** Die erste Zuckschwelle (60) liegt unter dem Beginn des Traums (65). Schon
   bei 1 Lärm zuckt er rund zweimal je Lauf, ganz ohne Lärm noch in etwa jedem zweiten bis dritten.
4. **Traumstöße konnten ihn ohne Lärm wecken.** Selten, aber möglich. Deshalb gibt es jetzt eine Pause von 5 Sekunden
   (siehe [Entscheidungen](../entscheidungen.md)).

## Vorschlag für Punkt 1

Im ersten Lauf steigt Broms Ruhewert ab Minute 2 langsam an, bis er spätestens in Minute 4 aufwacht. Der Spieler hört dabei
alle Zeichen in der richtigen Reihenfolge. Das braucht eine kleine Regel im Schlafmodell mit Werten in den Daten; spätere Läufe bleiben unverändert.
