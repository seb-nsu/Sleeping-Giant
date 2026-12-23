#!/usr/bin/env bash
# Setup-Skript für Claude in der Cloud (Ubuntu 24.04): Godot headless, bei .NET-Projekten dazu .NET 10 SDK,
# optional die Export-Vorlagen für Windows, Linux und Web. Übernommen aus Two behind the wheel (04.12.2026).
# Version und Fassung kommen aus .godot-version (z. B. "4.7.2-stable" oder "4.7.2-stable-mono"), damit sie
# nur an einer Stelle steht. Ändern lässt sich beides mit GODOT_VERSION=4.7.2 und GODOT_MONO=0|1.
#
#   bash tools/setup-cloud.sh                      # Engine (+ SDK bei mono)
#   WITH_TEMPLATES=1 bash tools/setup-cloud.sh     # zusätzlich Export-Vorlagen (rund 1 GB Download)
#
# Benötigte Netzwerkfreigaben: Ubuntu-Paketquellen, github.com, objects.githubusercontent.com, bei .NET api.nuget.org.
set -euo pipefail

cd "$(dirname "$0")/.."
KENNUNG="$(tr -d '[:space:]' < .godot-version 2>/dev/null || echo "4.7.2-stable")"
GODOT_VERSION="${GODOT_VERSION:-${KENNUNG%%-*}}"
if [ -z "${GODOT_MONO:-}" ]; then
  case "$KENNUNG" in *mono*) GODOT_MONO=1 ;; *) GODOT_MONO=0 ;; esac
fi

if [ "$GODOT_MONO" = "1" ]; then
  NAME="Godot_v${GODOT_VERSION}-stable_mono_linux_x86_64"
  GODOT_DIR="/opt/${NAME}"
  GODOT_BIN="${GODOT_DIR}/Godot_v${GODOT_VERSION}-stable_mono_linux.x86_64"
  ZIP="${NAME}.zip"
  TPL="Godot_v${GODOT_VERSION}-stable_mono_export_templates.tpz"
  TPL_DIR="$HOME/.local/share/godot/export_templates/${GODOT_VERSION}.stable.mono"
else
  NAME="Godot_v${GODOT_VERSION}-stable_linux.x86_64"
  GODOT_DIR="/opt/godot-${GODOT_VERSION}"
  GODOT_BIN="${GODOT_DIR}/${NAME}"
  ZIP="${NAME}.zip"
  TPL="Godot_v${GODOT_VERSION}-stable_export_templates.tpz"
  TPL_DIR="$HOME/.local/share/godot/export_templates/${GODOT_VERSION}.stable"
fi

SUDO=""
if [ "$(id -u)" -ne 0 ]; then SUDO="sudo"; fi

if [ "$GODOT_MONO" = "1" ] && ! command -v dotnet >/dev/null 2>&1; then
  echo ">> .NET 10 SDK installieren (Ubuntu-Paket)"
  $SUDO apt-get update -qq
  $SUDO apt-get install -y -qq dotnet-sdk-10.0 unzip
fi
command -v unzip >/dev/null 2>&1 || { $SUDO apt-get update -qq; $SUDO apt-get install -y -qq unzip; }

if [ ! -x "$GODOT_BIN" ]; then
  echo ">> Godot ${GODOT_VERSION} ($([ "$GODOT_MONO" = "1" ] && echo .NET || echo normal)) herunterladen"
  tmp="$(mktemp -d)"
  curl -sSL -o "$tmp/godot.zip" "https://github.com/godotengine/godot/releases/download/${GODOT_VERSION}-stable/${ZIP}"
  $SUDO mkdir -p "$GODOT_DIR"
  if [ "$GODOT_MONO" = "1" ]; then $SUDO unzip -q -o "$tmp/godot.zip" -d /opt; else $SUDO unzip -q -o "$tmp/godot.zip" -d "$GODOT_DIR"; fi
  rm -rf "$tmp"
fi
$SUDO ln -sf "$GODOT_BIN" /usr/local/bin/godot

if [ "${WITH_TEMPLATES:-0}" = "1" ] && [ ! -f "$TPL_DIR/version.txt" ]; then
  echo ">> Export-Vorlagen herunterladen (Windows, Linux, Web)"
  tmp="$(mktemp -d)"
  curl -sSL -o "$tmp/tpl.tpz" "https://github.com/godotengine/godot/releases/download/${GODOT_VERSION}-stable/${TPL}"
  unzip -q "$tmp/tpl.tpz" -d "$tmp"
  mkdir -p "$TPL_DIR"
  mv "$tmp"/templates/version.txt "$tmp"/templates/linux_*x86_64 "$tmp"/templates/windows_*x86_64*.exe "$TPL_DIR/"
  mv "$tmp"/templates/web_* "$TPL_DIR/" 2>/dev/null || true
  rm -rf "$tmp"
fi

echo ">> Fertig: $(godot --version 2>/dev/null | tail -1)$([ "$GODOT_MONO" = "1" ] && echo " / .NET $(dotnet --version)")"
