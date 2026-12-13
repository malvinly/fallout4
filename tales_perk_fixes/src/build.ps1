<#
.SYNOPSIS
Builds Tales from the Commonwealth Perk Fixes into tales_perk_fixes\dist, laid out as in the game's Data folder:
Tales from the Commonwealth Perk Fixes.esp and a notice. Writes only to dist\ and to this folder's obj\ (neither is
committed). Installs nothing and never starts the game.

.DESCRIPTION
The build needs an installed Fallout 4 with Tales from the Commonwealth (3DNPC_FO4.esp in its Data folder). Pass
the game's folder with -GamePath or set FALLOUT4_PATH.

1. Checks that the game folder and the mod's plugin are there. The game's build is not checked: nothing here
   depends on the exe. What the mod depends on is the two perk records, and the builder holds the value it
   changes to what was read from them.
2. Runs the tests of what needs no game (..\test).
3. Writes the plugin, which the builder then reads back, through the library and as the file's own bytes.
4. Only when everything is built, replaces dist\ with the new files and a note on whose the records are, so a
   build that stops before this step leaves dist\ as it was. The replacing itself can stop halfway when a file in
   dist\ is open elsewhere.

Then run from the repository's folder: pwsh tools\scan-built-files.ps1 -Path tales_perk_fixes\dist -Allow '<author name>'

.EXAMPLE
pwsh tales_perk_fixes\src\build.ps1 -GamePath 'C:\Program Files (x86)\Steam\steamapps\common\Fallout 4'
#>
#Requires -Version 7.0
[CmdletBinding()]
param(
    [string] $GamePath = $env:FALLOUT4_PATH
)
$ErrorActionPreference = 'Stop'

$Name = 'Tales from the Commonwealth Perk Fixes'
$Tales = '3DNPC_FO4.esp'
$here = $PSScriptRoot
$mod = Split-Path $here
$obj = Join-Path $here 'obj'
$dist = Join-Path $mod 'dist'
$builder = Join-Path $here 'builder'

function Invoke-Tool([string] $Exe, [string[]] $Arguments) {
    # Runs a program, prints its output, returns the output lines; stops on a non-zero exit code.
    $old = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { $lines = @(& $Exe @Arguments 2>&1 | ForEach-Object { "$_" }) }
    finally { $ErrorActionPreference = $old }
    $lines | ForEach-Object { Write-Host "  $_" }
    if ($LASTEXITCODE -ne 0) { throw "$(Split-Path $Exe -Leaf) exited with code $LASTEXITCODE." }
    return $lines
}

# 1. The game and the mod
if (-not $GamePath) { throw 'Pass the game folder with -GamePath or set FALLOUT4_PATH.' }
if (-not (Test-Path -LiteralPath $GamePath -PathType Container)) { throw "There is no folder '$GamePath'." }
# The builder runs from its own folder: a path given relative to the caller's folder is made whole first
$GamePath = (Resolve-Path -LiteralPath $GamePath).Path
$exe = Join-Path $GamePath 'Fallout4.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw "There is no Fallout4.exe in '$GamePath'." }
Write-Host "Fallout4.exe $((Get-Item -LiteralPath $exe).VersionInfo.FileVersion)"
$data = Join-Path $GamePath 'Data'
$talesPlugin = Join-Path $data $Tales
if (-not (Test-Path -LiteralPath $talesPlugin -PathType Leaf)) { throw "There is no $talesPlugin. The build needs Tales from the Commonwealth installed." }

# 2. The tests
Write-Host 'Running the tests'
$out = Invoke-Tool 'dotnet' @('run', '--project', (Join-Path $mod 'test'))
if (-not ($out | Where-Object { $_ -match '^\d+ checks, 0 failed$' })) { throw 'The tests did not report "0 failed". Stopped.' }

# 3. The plugin
Push-Location $builder
try {
    Write-Host 'Building the builder'
    Invoke-Tool 'dotnet' @('build', '-c', 'Release', '--nologo', '-v', 'q') | Out-Null

    $built = Join-Path $obj 'out'
    if (Test-Path -LiteralPath $built) { Remove-Item -LiteralPath $built -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $built | Out-Null

    Write-Host 'Writing the plugin'
    Invoke-Tool 'dotnet' @('run', '-c', 'Release', '--no-build', '--', 'plugin', $data, $built) | Out-Null
    if (-not (Test-Path -LiteralPath (Join-Path $built "$Name.esp"))) { throw 'The builder wrote no plugin.' }
}
finally { Pop-Location }

# 4. Everything built: into dist\, with the note on whose the records are
Copy-Item -LiteralPath (Join-Path $here 'notice.txt') -Destination (Join-Path $built "$Name-NOTICE.txt")
if (Test-Path -LiteralPath $dist) { Remove-Item -LiteralPath $dist -Recurse -Force }
New-Item -ItemType Directory -Force -Path $dist | Out-Null
Copy-Item -Path (Join-Path $built '*') -Destination $dist -Recurse
Write-Host "Built into ${dist}:"
Get-ChildItem -LiteralPath $dist -Recurse -File | ForEach-Object { Write-Host "  $([IO.Path]::GetRelativePath($dist, $_.FullName))  ($($_.Length) bytes)" }
