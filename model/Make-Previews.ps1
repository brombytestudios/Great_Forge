<#
.SYNOPSIS
Prueft und rendert die Great-Forge-Modelle nach Tools\GreatForge\model\preview\.

.DESCRIPTION
Kompiliert den Mesh-Baukasten (model\kit: Geometry, PreviewKit, Surfaces, MeshBuild, Checks, DesignKit) zusammen mit
model\src\ForgeDesign.cs und ForgePreview.cs (csc, .NET Framework 4, C# 5).
Ergebnis: Huellenpruefung, Unity-Meshdaten, Shader-Regel, Masse und Roentgen (_huellenpruefung.txt), Uebersicht der
Entwuerfe (_entwuerfe.png) und grosse Ansichten. Exit 3 = Pruefung nicht bestanden. Keine fremden Grafiken, keine neue Software.

.PARAMETER Drafts
Welche Entwuerfe, z. B. "ABC" (Standard) oder "A".

.EXAMPLE
.\Tools\GreatForge\model\Make-Previews.ps1 -Drafts A
#>
[CmdletBinding()]
param([string]$Drafts = 'ABC')
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$kit = Join-Path $here 'kit'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { throw 'csc.exe (.NET Framework 4) nicht gefunden.' }
$obj = Join-Path $here 'obj'
$out = Join-Path $here 'preview'
New-Item -ItemType Directory -Force $obj, $out | Out-Null
$exe = Join-Path $obj 'Make-ForgePreviews.exe'
$files = @('Geometry.cs', 'PreviewKit.cs', 'Surfaces.cs', 'MeshBuild.cs', 'Checks.cs', 'DesignKit.cs' | ForEach-Object { Join-Path $kit $_ })
$files += (Join-Path $here 'src\ForgeDesign.cs'), (Join-Path $here 'src\ForgePreview.cs')
foreach ($f in $files) { if (-not (Test-Path $f)) { throw "$f fehlt." } }
$cscOut = & $csc /nologo /target:exe /platform:x64 /optimize+ /codepage:65001 /warnaserror+ ("/out:" + $exe) /r:System.Drawing.dll /main:GreatForgeModel.ForgePreview @files
if ($LASTEXITCODE -ne 0) { $cscOut | ForEach-Object { Write-Host $_ }; throw 'Kompilieren fehlgeschlagen.' }
& $exe $out $Drafts
if ($LASTEXITCODE -eq 3) { Write-Warning 'Pruefung NICHT bestanden (siehe _huellenpruefung.txt).' } elseif ($LASTEXITCODE -ne 0) { throw 'Rendern fehlgeschlagen.' }
Get-ChildItem $out -Filter '*.png' | ForEach-Object { '{0}  {1:N0} Byte' -f $_.Name, $_.Length }
