# Werkzeuge der Spiele-Basis für Sleeping Giant (29.12.2026)

Jedes Werkzeug mit Urteil, Grund und Aufwand. Geprüft ist gegen den Code dieses Spiels. „Ausprobiert“ heißt: hier wirklich gelaufen, sonst beruht das
Urteil auf Lesen. Übernommenes liegt als Kopie im Repo, damit die CI ohne die Spiele-Basis auskommt.

## Messen und prüfen

| Werkzeug | Urteil | Grund | Aufwand | Ausprobiert |
| --- | --- | --- | --- | --- |
| `Leistungsmessung.cs`, `leistung.py` | **übernommen** | Bisher gab es keine Zeit der Grafikkarte. Liegt in `game/src/Testing` und `tools/pruefen`. | erledigt | ja |
| `Spieltest.cs`, `spieltests.py` | **übernommen** | Nötig für die Messung. Die fünf alten Prüfläufe in `TestRun.cs` bleiben, wie sie sind, ein Umbau brächte nichts. | erledigt | ja |
| `TextFit.cs` | **übernommen** | Prüft 460 Texte auf 7 Seiten in zwei Sprachen: `-- --spieltest=texte`, auch ohne Fenster. Musste geändert werden, siehe unten. | erledigt | ja |
| `bildschirm_vergleich.gd`, `referenzen.yml` | später | Partikel, Atem und Lampen bewegen sich. Zwei gleiche Läufe unterscheiden sich in bis zu 0,9 % der Bildpunkte, beim Aufstehen in 14 %. Vorher braucht es eine angehaltene Nacht, die gibt es jetzt mit `--spieltest`. Die CI müsste unter Linux ohne Grafikkarte zeichnen. | 1 Tag | nein |
| `telemetrie_auswertung.py` | passt nicht | `tools/Protokoll` spielt ganze Nächte nach und weiß mehr. | keiner | nein |
| `pruefpaket.py` und Vorlage | später | Sinnvoll nach Sebastians drei Nächten, wenn fremde KI-Modelle das Spiel blind bewerten sollen. | 2 Stunden | nein |
| Bildbewertung (Art-Bible, Abschnitt 10) | **übernommen** | [Drei Szenen bewertet](bildbewertung.md). | erledigt | ja |
| absichtliche Fehler (`tools/mutanten.py`) | **neu gebaut** | Gab es in der Basis nicht. Fand drei Lücken in den Tests. | erledigt | ja |

## Licht und Effekte

| Werkzeug | Urteil | Grund | Aufwand | Ausprobiert |
| --- | --- | --- | --- | --- |
| Nebel, Glow, Tonwertkurve | Nebel an, Glow als Einstellung, Tonwertkurve verworfen | [Bilder und Zeiten](vergleich/stimmung.md). Das wirkt auch mit den eigenen Shadern des Spiels, weil es die Umgebung betrifft und keine Materialien. | erledigt | ja |
| Drei Schritte für Effekte | als Plan | [Bewegungen des Riesen](riese-bewegungen.md) | 2 bis 3 Tage | nein |
| `Ps1Look.cs`, `Ps1Model.cs`, PS1-Shader | passt nicht | Das Spiel hat eigene Fassungen, die auf Broms Modelle abgestimmt sind. | keiner | nein |
| Normal Maps, SSAO, weiche Schatten | passt nicht | Verwischen das grobe Raster. Die Shader des Spiels werten Normal Maps nicht aus. SSAO und weiche Schatten träfen genau den Rechner, der bei 1920×1080 schon über 12 ms liegt. | keiner | nein |
| Kaustik, Regenringe, beschlagene Scheibe | passt nicht | Es gibt weder Wasser noch Regen noch Fenster. | keiner | nein |
| `Greybox.cs` | passt nicht | Die Graubox ist lange vorbei. | keiner | nein |

## Bausteine für C#

| Werkzeug | Urteil | Grund | Aufwand | Ausprobiert |
| --- | --- | --- | --- | --- |
| `Net`, `Voice`, `Safety`, `ConnectionLog` | passt nicht | Ein Spieler, kein Netz. | keiner | nein |
| `SteamService`, `SteamNative` | später | Erfolge und Cloud-Spielstand stehen im Konzept, brauchen aber zuerst Konto und App-ID. | 1 Tag | nein |
| `Clips`, `PhotoMode`, `ReplayRecorder` | später | Das Aufstehen ist ein guter Clip für die Steam-Seite. Vor der Demo ist anderes wichtiger. Kosten der Aufnahme sind nicht gemessen. | 1 bis 2 Tage | nein |
| `Streaming` (Twitch-Chat) | passt nicht | Im Konzept nicht vorgesehen, bräuchte eigene Regeln. | keiner | nein |

## Bausteine für GDScript

| Werkzeug | Urteil | Grund | Aufwand | Ausprobiert |
| --- | --- | --- | --- | --- |
| `einstellungen.gd`, `spielstand.gd`, `klang.gd`, `gamepad_zeiger.gd`, `telemetrie.gd` | passt nicht | Alles schon in C# da: `Options.cs`, `Session.cs`, `SynthAudio.cs`, `Pad.cs`, `NightRecorder.cs`. | keiner | nein |
| `barrierefrei.gd` | später, nur der Gedanke | Ein Regler für das Wackeln fehlt wirklich. In C# neu schreiben. | 2 Stunden | nein |
| `errungenschaften.gd` | später | Mit Steam zusammen, dann in C#. | siehe Steam | nein |

## Texte, Bilder, Ton, Steam

| Werkzeug | Urteil | Grund | Aufwand | Ausprobiert |
| --- | --- | --- | --- | --- |
| `sprachpruefung.py` | später | 336 deutsche Texte, kein Fund. Rechtschreibung und Floskeln liefen dabei nicht mit, weil Hunspell und humanizer-de auf diesem Rechner fehlen. In der CI wäre beides da. | 2 Stunden | ja, teilweise |
| `uebersetzungen.py`, `schriften.py` | später | Erst wenn eine dritte Sprache kommt. | 2 Stunden | nein |
| `ki_protokoll.py` | schon in Gebrauch | `docs/ki-protokoll.csv` hat dasselbe Format, der Selbsttest läuft durch. Freigabe und Ähnlichkeitsprüfung trägt Sebastian ein. | keiner | ja |
| `steam_bilder.py` | später | Prüft Maße der Kapselbilder. Sinnvoll, sobald alle Bilder da sind. | 1 Stunde | nein |
| `quadermodell.py` | passt nicht | `tools/modelle/` baut die Modelle schon. | keiner | nein |
| Grafikwerkzeuge für Sprites (`grafik/`) | passt nicht | Für 2D-Figuren. | keiner | nein |
| `ace_step.py`, `stable_audio_sfx.py` | schon in Gebrauch | Rohlinge für Musik und Geräusche stammen daraus. | keiner | nein |
| `fish_tts.py`, `mund_kurve.py`, `funkfilter.sh` | passt nicht | Niemand spricht Sätze. | keiner | nein |

## Addons und Vorlagen

| Werkzeug | Urteil | Grund | Aufwand | Ausprobiert |
| --- | --- | --- | --- | --- |
| godot-ai | bleibt, nicht aktualisiert | Das macht Sebastian für alle Spiele zusammen. | keiner | nein |
| GdUnit4 | passt nicht | Die Regeln testet xUnit ohne Godot, die Bedienung die Prüfläufe im echten Spiel. | keiner | nein |
| Dialogue Manager, LimboAI, Phantom Camera, Terrain3D, Zephyr, Aseprite Wizard | passt nicht | Keine Dialoge, kein Gelände, keine Sprites. LimboAI geht laut Basis nicht mit C#. | keiner | nein |
| `gltfpack` | passt nicht | Die Modelle haben wenige Dreiecke, die Messung liegt weit unter dem Startwert. | keiner | nein |
| Vorlagen für Dokumente | später: Playtest-Bericht | Für den Spieltest mit Bekannten. Die übrigen deckt das Konzept ab. | 1 Stunde | nein |

## Vorbewertung aus dem Auftrag, am Code geprüft

| Angabe | Ergebnis |
| --- | --- |
| Nebel, Glow und Tonwertkurve sind aus | stimmt |
| Material-Schalter von Godot wirken nicht | stimmt für Riese, Boden und Kulisse. Partikel, Sternschnuppe und Gold im Flug nutzen `StandardMaterial3D` oder `Look`, Nebel und Glow wirken auf beides |
| sichtbarer Atem und leuchtende Kristalle fehlen | teilweise: Beides gab es schwach. Die Proben sind stärkere Fassungen |
| Schwache Hardware ist nicht gemessen | stimmte. Jetzt auf der Grafik im Prozessor gemessen, das Steam Deck fehlt weiter |

## Rückmeldung an die Spiele-Basis

Dort ist nichts geändert. Aufgefallen beim Einbau:

1. **`TextFit.cs` prüft den Schlüssel statt des Textes.** In Spielen, die Übersetzungsschlüssel in `Text` schreiben und Godot übersetzen lassen, misst es
   `OPTION_PIXELS` statt „Grobe Bildpunkte“. Es meldet dann falsche Funde und übersieht echte. Behoben in der Kopie mit `text = c.Atr(text)`.
2. **`Leistungsmessung.cs` misst sofort nach dem Laden.** Es fehlt ein Haken, bis die Szene bereit ist (hier: Nacht bis zu einer festen Stelle vorspulen). Kopie: `Bereit`.
3. **`leistung.py` kennt weder Auflösung noch Grafikkarte noch eigene Schalter** und schreibt nicht dazu, worauf gemessen wurde. Kopie: `--aufloesung`,
   `--gpu-index`, `--zusatz`.
4. **`--disable-vsync` hilft nicht,** wenn das Spiel seine eigene Einstellung für VSync anwendet. Das gehört in die `LIESMICH.md`.
5. **Kleine Effekte auf dem schwachen Chip messen.** Auf der RX 7900 XT schwankt die Uhr um bis zu 0,1 ms, auf der Grafik im Prozessor um 0,04 ms bei
   zwanzigmal höheren Zeiten.
6. **Vorschlag:** `tools/mutanten.py` ist bis auf Projektnamen und Ordner allgemein und könnte in die Basis.
