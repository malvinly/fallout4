<#
.SYNOPSIS
Builds Manwell Rifle Fixes into manwell_rifle_fixes\dist, laid out as in the game's Data folder:
Manwell Rifle Fixes.esp, Manwell Rifle Fixes - Main.ba2 (three fixed meshes) and a notice. Writes only to dist\ and to
this folder's obj\ (neither is committed). Installs nothing and never starts the game.

.DESCRIPTION
The build needs an installed Fallout 4 with the Creation Club's Manwell Rifle Set and the Creation Kit's
Archive2. Pass the game's folder with -GamePath or set FALLOUT4_PATH.

1. Checks that the game folder, the Creation's plugin and archive, and Archive2 are there. The game's build is
   not checked: nothing here depends on the exe. What the mod depends on is the Creation's records and meshes,
   and the builder holds each value and file it changes to what was read from the Creation.
2. Runs the tests of what needs no game (..\test).
3. Makes the three fixed meshes from the Creation's own archive. No mesh is in this repository.
4. Packs them into a general archive and reads the archive back: the three files, at the paths the Creation's
   records name, byte for byte. The plugin loads after the Creation, so its archive does too.
5. Writes the plugin, which the builder then reads back.
6. Only when everything is built, replaces dist\ with the new files and a note on whose the records and
   meshes are, so a build that stops before this step
   leaves dist\ as it was. The replacing itself can stop halfway when a file in dist\ is open elsewhere.

Then run from the repository's folder: pwsh tools\scan-built-files.ps1 -Path manwell_rifle_fixes\dist -Allow '<author name>'
The archive is compressed, so that search cannot see into it: what it holds is the Creation's three files with
the changes of step 3, which add no text.

.EXAMPLE
pwsh manwell_rifle_fixes\src\build.ps1 -GamePath 'C:\Program Files (x86)\Steam\steamapps\common\Fallout 4'
#>
#Requires -Version 7.0
[CmdletBinding()]
param(
    [string] $GamePath = $env:FALLOUT4_PATH
)
$ErrorActionPreference = 'Stop'

$Name = 'Manwell Rifle Fixes'
$Creation = 'ccSBJFO4002_ManwellRifle'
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

# 1. The game and the Creation
if (-not $GamePath) { throw 'Pass the game folder with -GamePath or set FALLOUT4_PATH.' }
$exe = Join-Path $GamePath 'Fallout4.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw "There is no Fallout4.exe in '$GamePath'." }
Write-Host "Fallout4.exe $((Get-Item -LiteralPath $exe).VersionInfo.FileVersion)"
$data = Join-Path $GamePath 'Data'
$creationArchive = Join-Path $data "$Creation - Main.ba2"
$archive2 = Join-Path $GamePath 'Tools\Archive2\Archive2.exe'
foreach ($file in (Join-Path $data "$Creation.esl"), $creationArchive, $archive2) {
    if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { throw "There is no $file. The build needs the Manwell Rifle Set and the Creation Kit's tools." }
}

# 2. The tests
Write-Host 'Running the tests'
$out = Invoke-Tool 'dotnet' @('run', '--project', (Join-Path $mod 'test'))
if (-not ($out | Where-Object { $_ -match '^\d+ checks, 0 failed$' })) { throw 'The tests did not report "0 failed". Stopped.' }

# 3. to 5. The builder's two commands, and the archive
Push-Location $builder
try {
    Write-Host 'Building the builder'
    Invoke-Tool 'dotnet' @('build', '-c', 'Release', '--nologo', '-v', 'q') | Out-Null
    $run = @('run', '-c', 'Release', '--no-build', '--')

    $stage = Join-Path $obj 'stage'
    $built = Join-Path $obj 'out'
    foreach ($folder in $stage, $built) {
        if (Test-Path -LiteralPath $folder) { Remove-Item -LiteralPath $folder -Recurse -Force }
        New-Item -ItemType Directory -Force -Path $folder | Out-Null
    }

    Write-Host 'Making the three meshes'
    Invoke-Tool 'dotnet' ($run + @('meshes', $creationArchive, $stage)) | Out-Null
    $meshes = @(Get-ChildItem -LiteralPath $stage -Recurse -File)
    if ($meshes.Count -ne 3) { throw "The builder wrote $($meshes.Count) meshes, not three." }

    Write-Host 'Packing the meshes'
    $main = Join-Path $built "$Name - Main.ba2"
    Invoke-Tool $archive2 @((Join-Path $stage 'Meshes'), "-c=$main", "-r=$stage", '-f=General') | Out-Null
    if (-not (Test-Path -LiteralPath $main)) { throw "Archive2 wrote no archive: $main" }
    # The game finds a mesh by its path in the archive, so the archive is read back: exactly the three, each at
    # the path the Creation's record names and byte for byte what was staged.
    Invoke-Tool 'dotnet' ($run + @('archive', $main, $stage)) | Out-Null

    Write-Host 'Writing the plugin'
    Invoke-Tool 'dotnet' ($run + @('plugin', $data, $built)) | Out-Null
    if (-not (Test-Path -LiteralPath (Join-Path $built "$Name.esp"))) { throw 'The builder wrote no plugin.' }
}
finally { Pop-Location }

# 6. Everything built: into dist\, with the note on whose the records and meshes are
Copy-Item -LiteralPath (Join-Path $here 'notice.txt') -Destination (Join-Path $built "$Name-NOTICE.txt")
if (Test-Path -LiteralPath $dist) { Remove-Item -LiteralPath $dist -Recurse -Force }
New-Item -ItemType Directory -Force -Path $dist | Out-Null
Copy-Item -Path (Join-Path $built '*') -Destination $dist -Recurse
Write-Host "Built into ${dist}:"
Get-ChildItem -LiteralPath $dist -Recurse -File | ForEach-Object { Write-Host "  $([IO.Path]::GetRelativePath($dist, $_.FullName))  ($($_.Length) bytes)" }
