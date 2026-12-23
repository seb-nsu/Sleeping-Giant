---
paths:
  - "**/*.gdshader"
  - "**/*.gdshaderinc"
---

# Shader (Godot)

- **Dateiname:** `<typ>_<bereich>_<name>.gdshader`, Typ wie `shader_type`: `spatial_`, `canvas_`,
  `particles_`, `sky_`, `fog_`; zum Beispiel `canvas_fx_hitflash.gdshader`.
- **Kopfkommentar:** Zweck, Ziel-Renderer (Forward+, Mobile, Compatibility; für den Web-Export Compatibility)
  und Aufwand.
- **Uniforms:** sprechende Namen, passende Hints (`source_color`, `hint_range`), zusammengehörige mit
  `group_uniforms` bündeln. Keine magischen Zahlen, sondern benannte Konstanten oder Uniforms.
- **Leistung:** wenige Texturzugriffe im Fragment-Shader, keine Texturzugriffe in Schleifen, Verzweigungen im
  Fragment-Shader durch `step()`, `smoothstep()` und `mix()` ersetzen. Unschärfe in zwei Durchgängen.
- **Pixel-Art:** Texturen mit `filter_nearest`, keine Farben außerhalb der Palette erzeugen. Weiche Übergänge
  nur, wo sie gewollt sind.
- Rechnungen, die nicht offensichtlich sind, kommentieren. Vor dem Einbau auf dem schwächsten Ziel prüfen.

Quelle: `.claude/rules/shader-code.md` aus claude-code-game-studios (MIT, Commit `abc0de7`), auf Godot gekürzt
und ergänzt, Spiele-Basis 04.12.2026.
