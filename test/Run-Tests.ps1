<#
.SYNOPSIS
Baut und startet die Offline-Tests der Great Forge (ohne Unity/Valheim).

.DESCRIPTION
Jede Datei test\*Test.cs nennt im Kopf die Quellen, die sie braucht ("// Quellen: src\A.cs, src\B.cs").
Kompiliert mit csc (.NET Framework 4, C# 5) nach $env:TEMP\greatforge-tests\ und startet die Tests.
Exit 1, wenn ein Test nicht baut oder einen Fehler meldet.

.EXAMPLE
.\Tools\GreatForge\test\Run-Tests.ps1
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$root = Split-Path -Parent $here
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'csc.exe (.NET Framework 4) nicht gefunden.' }
$out = Join-Path $env:TEMP 'greatforge-tests'
New-Item -ItemType Directory -Force $out | Out-Null

$failed = @()
foreach ($t in Get-ChildItem $here -Filter '*Test.cs' | Sort-Object Name) {
    $head = Get-Content $t.FullName -TotalCount 5 | Where-Object { $_ -match '^//\s*Quellen:\s*(.+)$' } | Select-Object -First 1
    if (-not $head) { $failed += "$($t.Name): Kopfzeile '// Quellen:' fehlt"; continue }
    $srcs = @(($head -replace '^//\s*Quellen:\s*', '').Split(',') | ForEach-Object { Join-Path $root $_.Trim() })
    $exe = Join-Path $out ($t.BaseName + '.exe')
    # "// Referenzen: BepInEx" -> BepInEx.dll wie beim Bau (BepInExPack aus downloads\, Version laut Tools\mods.json),
    # neben die Test-Exe kopiert.
    $refs = @()
    $rhead = Get-Content $t.FullName -TotalCount 6 | Where-Object { $_ -match '^//\s*Referenzen:\s*(.+)$' } | Select-Object -First 1
    if ($rhead -and $rhead -match 'BepInEx') {
        $vroot = Split-Path -Parent (Split-Path -Parent $root)
        $mods = Get-Content (Join-Path $vroot 'Tools\mods.json') -Raw | ConvertFrom-Json
        $bep = $mods.packages | Where-Object { $_.kind -eq 'bepinex' } | Select-Object -First 1
        $dll = Join-Path $vroot ("downloads\{0}-{1}-{2}\extracted\BepInExPack_Valheim\BepInEx\core\BepInEx.dll" -f $bep.namespace, $bep.name, $bep.version)
        if (-not (Test-Path $dll)) { $failed += "$($t.Name): BepInEx.dll fehlt ($dll)"; continue }
        Copy-Item $dll $out -Force
        $refs += "/r:$dll"
    }
    & $csc /nologo /target:exe /codepage:65001 /warnaserror+ ("/out:" + $exe) @refs $t.FullName @srcs
    if ($LASTEXITCODE -ne 0) { $failed += "$($t.Name): baut nicht"; continue }
    & $exe
    if ($LASTEXITCODE -ne 0) { $failed += "$($t.Name): Fehler (Exit $LASTEXITCODE)" }
}
if ($failed.Count -gt 0) { $failed | ForEach-Object { Write-Host "NICHT BESTANDEN: $_" }; exit 1 }
Write-Host 'Alle Offline-Tests bestanden.'
