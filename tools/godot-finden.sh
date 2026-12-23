#!/usr/bin/env bash
# Findet die Godot-Fassung, die dieses Projekt laut .godot-version braucht (normal oder .NET), für Test- und
# Build-Skripte. Gleiche Datei in beiden Vorlagen. Gegenstück für Windows: tools/godot-finden.ps1.
#
#   source "$(dirname "${BASH_SOURCE[0]}")/godot-finden.sh"; godot="$(godot_finden)" || exit 1
#
# Reihenfolge: Umgebungsvariablen (.NET: GODOT_MONO_BIN, GODOT_BIN, GODOT; normal: GODOT_BIN, GODOT), dann "godot"
# im PATH (tools/setup-cloud.sh legt den Link an). Eine Variable, die auf die falsche Fassung zeigt (mit/ohne
# "mono" im Namen), wird still übergangen; sie gehört oft einem anderen Spiel (Bot-Test in Two, 05.12.2026).
# Herkunft: Two behind the wheel (tools/godot-finden.sh), 10.12.2026 für beide Fassungen verallgemeinert.
godot_finden() {
  local wurzel kennung mono=0 namen name kandidat ist
  wurzel="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
  kennung="$(tr -d '[:space:]' < "$wurzel/.godot-version")"
  case "$kennung" in *mono*) mono=1 ;; esac
  if [ "$mono" = 1 ]; then namen="GODOT_MONO_BIN GODOT_BIN GODOT"; else namen="GODOT_BIN GODOT"; fi
  for name in $namen; do
    kandidat="${!name:-}"
    [ -n "$kandidat" ] || continue
    case "$(basename "$kandidat")" in *mono*) ist=1 ;; *) ist=0 ;; esac
    [ "$ist" = "$mono" ] || continue
    if [ -x "$kandidat" ]; then echo "$kandidat"; return 0; fi
    echo "Warnung: $name zeigt auf eine fehlende Datei ($kandidat)" >&2
  done
  if command -v godot >/dev/null; then
    kandidat="$(readlink -f "$(command -v godot)")"
    case "$(basename "$kandidat")" in *mono*) ist=1 ;; *) ist=0 ;; esac
    if [ "$ist" = "$mono" ]; then echo "$kandidat"; return 0; fi
    echo "Warnung: godot im PATH passt nicht zu $kennung ($kandidat)" >&2
  fi
  echo "Godot $kennung nicht gefunden: GODOT_BIN (bzw. GODOT_MONO_BIN) setzen oder tools/setup-cloud.sh ausführen" >&2
  return 1
}
