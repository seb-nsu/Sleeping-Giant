# Baut das Spiel und startet es. Aufruf: powershell -ExecutionPolicy Bypass -File tools\spielen.ps1
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'godot-finden.ps1')
$spiel = Join-Path (Split-Path -Parent $PSScriptRoot) 'game'
dotnet build (Join-Path $spiel 'SleepingGiant.csproj') -v q --nologo
if ($LASTEXITCODE -ne 0) { exit 1 }
$godot = Find-Godot -Konsole
if (-not (Test-Path (Join-Path $spiel '.godot\imported'))) { & $godot --headless --path $spiel --import | Out-Null }
& $godot --path $spiel @args
