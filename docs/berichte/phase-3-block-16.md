# Phase 3, Block 16: Orm (24.12.2026)

Regeln und Gründe stehen in `docs/entscheidungen.md`.

## Neu

- **Orm:** Schlafdaten in `game/data/giants/orm.json`, Modelle `orm` und `orm_ruecken` aus `tools/modelle/orm.py`. Die Demo enthält davon nichts.
- **Umdrehen:** Regel in `giant-core/Motion/TurnOver.cs`, Folgen für Maschinen, Wagen und Gold in `RunEngine.Roll`. Zu sehen in `GiantView`: Schaukeln, Rolle, Staub. Vom Bauch dreht er sich zurück, bevor er aufsteht.
- **Kissen** (Taste H) und **Wachposten**. Das Kissen ist auf Brom und Ilse ausgeblendet.
- **Wieder aufstellen:** Nach dem Umdrehen setzt T alles auf die neue Seite.
- **Simulator:** prüft bei Orm zusätzlich, wie oft er sich umdreht und was das Kissen bringt.

## Geprüft

- 115 Tests im Kern, 56 beim Riesen, Klick-Test für beide Fassungen, ganzer Bot-Lauf auf Orm.
- Die Umdrehregeln prüfen Tests und der Bot-Lauf. Der Klick-Test bedient das Kissen nicht.

## Offen

- Von Hand gespielt hat das noch niemand.
- Orm schnarcht und brüllt mit Broms Stimme.
