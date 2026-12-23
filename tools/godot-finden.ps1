# Findet die Godot-Fassung, die dieses Projekt laut .godot-version braucht (normal oder .NET), für Test- und
# Build-Skripte. Gleiche Datei in beiden Vorlagen (projekte\_vorlage und _vorlage-dotnet). Gegenstück für
# Linux/Cloud: tools/godot-finden.sh.
#
#   . (Join-Path $PSScriptRoot 'godot-finden.ps1')
#   $godot = Find-Godot -Konsole      # Konsolenfassung (für Tests), sonst die Fensterfassung
#
# Reihenfolge: Umgebungsvariablen (.NET: GODOT_MONO_BIN, GODOT_BIN, GODOT; normal: GODOT_BIN, GODOT), dann die
# Fassung laut .godot-version in der Spiele-Basis ($env:SPIELE_BASIS, Standard E:\Claude\Spiele-Basis, unter
# werkzeuge\godot\<Kennung>\), unter Linux zuletzt "godot" im PATH.
# Eine Variable, die auf die falsche Fassung zeigt (mit/ohne "mono" im Namen), wird übergangen. Grund: Eine
# systemweite Variable gehört oft einem anderen Spiel (Bot-Test in Two, 05.12.2026: GODOT_BIN zeigte auf die
# normale Fassung, C# lud nicht). Besser keine systemweite Variable setzen; .godot-version reicht.
# Herkunft: Two behind the wheel (tools/godot-finden.ps1), 10.12.2026 für beide Fassungen verallgemeinert.

function Find-Godot([switch]$Konsole) {
    $root = Split-Path -Parent $PSScriptRoot
    $kennung = (Get-Content (Join-Path $root '.godot-version') -Raw).Trim()   # z. B. 4.7.2-stable oder 4.7.2-stable-mono
    $mono = $kennung -match 'mono'
    $namen = if ($mono) { @('GODOT_MONO_BIN', 'GODOT_BIN', 'GODOT') } else { @('GODOT_BIN', 'GODOT') }
    foreach ($name in $namen) {
        $kandidat = [Environment]::GetEnvironmentVariable($name)
        if (-not $kandidat) { continue }
        if (((Split-Path -Leaf $kandidat) -match 'mono') -ne $mono) {
            Write-Verbose "$name passt nicht zu $kennung ($kandidat), übergangen."
            continue
        }
        if (Test-Path $kandidat) { return (Resolve-Path $kandidat).Path }
        Write-Warning "$name zeigt auf eine fehlende Datei ($kandidat)."
    }

    $basis = if ($env:SPIELE_BASIS) { $env:SPIELE_BASIS } else { 'E:\Claude\Spiele-Basis' }
    $version = $kennung.Split('-')[0]
    $ordner = Join-Path $basis "werkzeuge\godot\$kennung"
    $art = if ($mono) { 'stable_mono_win64' } else { 'stable_win64' }
    # Nicht $konsole nennen: PowerShell unterscheidet keine Groß-/Kleinschreibung, das überschriebe den Schalter -Konsole.
    $konsolenExe = Join-Path $ordner "Godot_v$version-${art}_console.exe"
    $fenster = Join-Path $ordner "Godot_v$version-$art.exe"
    $reihe = if ($Konsole) { @($konsolenExe, $fenster) } else { @($fenster, $konsolenExe) }
    $treffer = $reihe | Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($treffer) { return $treffer }

    if ($IsLinux) {
        $cmd = Get-Command godot -ErrorAction SilentlyContinue
        if ($cmd) {
            $ziel = (Get-Item $cmd.Source).ResolvedTarget
            if (-not $ziel) { $ziel = $cmd.Source }
            if (((Split-Path -Leaf $ziel) -match 'mono') -eq $mono) { return $ziel }
        }
    }
    Write-Error "Godot $kennung nicht gefunden. GODOT_BIN (bzw. GODOT_MONO_BIN) auf die passende Datei setzen oder SPIELE_BASIS prüfen."
    exit 1
}
