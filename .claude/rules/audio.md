---
paths:
  - "audio/**"
  - "assets/audio/**"
  - "**/*.ogg"
  - "**/*.wav"
---

# Ton und Geräusche

Werkzeuge stehen zentral in `E:\Claude\Spiele-Basis\werkzeuge\ton.md`; hier nur, was beim Erzeugen gilt.

- **Geräusche/Soundeffekte:** empfohlen ist **Stable Audio 3 Small SFX** (Stability AI), lokal über ComfyUI mit
  `werkzeuge\skripte\stable_audio_sfx.py`. In Couch Quest/Max erprobt und für gut befunden (08.12.2026).
  Prompt auf Englisch und konkret (Quelle, Material, Raum, „single“/„once“), je Geräusch 4 Fassungen erzeugen
  und anhören lassen, die beste übernehmen.
- **Musik:** ACE-Step 1.5 (`werkzeuge\skripte\ace_step.py`), Stimmen über Gemini-TTS.
- **Herkunft festhalten:** Die `.json` neben jeder erzeugten Datei (Prompt, Seed, Modell, Lizenz) gehört ins
  KI-Protokoll und in die Credits; KI-Ton bei Steam offenlegen.
- **Lizenz:** Stable Audio 3 steht unter der Stability AI Community License (frei unter 1 Mio. $ Jahresumsatz).
  Vor einer Veröffentlichung den Stand in `ton.md` prüfen.
- **Godot:** Kurzgeräusche als `.ogg` oder `.wav`, Schleifen (Ambiente) mit Loop im Import, nicht am Player;
  Varianten über `AudioStreamRandomizer`. Mehr im Skill `godot-audio`.

Spiele-Basis 08.12.2026.
