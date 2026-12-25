<#
.SYNOPSIS
Builds Codsworth Stuck Fix into codsworth_stuck_fix\dist, laid out as in the game's Data folder: one compiled script,
Scripts\CreationClub\StartAfterCharGenScript.pex. Writes only to dist\ and to this folder's obj\ (neither is
committed). Installs nothing and never starts the game.

.DESCRIPTION
The build needs an installed Fallout 4 1.11.240 with the Creation Kit's tools: the script compiler and the base game's
script sources. Pass the game's folder with -GamePath or set FALLOUT4_PATH.

1. Checks that the game folder is there.
2. Runs the tests of what needs no game (..\test).
3. Copies the game's script compiler folder to obj\papyrus-compiler\ and writes a config into the copy that runs
   it on .NET Framework 4. The compiler targets .NET 2.0: started where it is, on a machine without .NET
   Framework 3.5, it only brings up Windows' prompt to install that. The compiler in the game folder is never
   started and nothing in the game folder is changed.
4. Extracts the base game's script sources (Data\Scripts\Source\Base\Base.zip) to obj\papyrus-base-src\, once,
   without the game's source of the script this mod replaces, so that it cannot be what gets compiled.
5. Compiles scripts\ in release and final mode with optimisation, and stops on any warning.
6. Takes this machine's folder, user and computer names out of the compiled script's header (a compiled script
   records all three).
7. Holds the compiled script against the game's own in Data\Fallout4 - Misc.ba2, instruction by instruction, and
   stops at any difference in what the two do. The game's script is read and nothing of it is kept.
8. Only when all of that has passed, replaces dist\ with the new file.

Then run from the repository's folder: pwsh tools\scan-built-files.ps1 -Path codsworth_stuck_fix\dist

.EXAMPLE
pwsh codsworth_stuck_fix\src\build.ps1 -GamePath 'C:\Program Files (x86)\Steam\steamapps\common\Fallout 4'
#>
#Requires -Version 7.0
[CmdletBinding()]
param(
    [string] $GamePath = $env:FALLOUT4_PATH
)
$ErrorActionPreference = 'Stop'

$Script = 'CreationClub\StartAfterCharGenScript'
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

# 1. The game
if (-not $GamePath) { throw 'Pass the game folder with -GamePath or set FALLOUT4_PATH.' }
$exe = Join-Path $GamePath 'Fallout4.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw "There is no Fallout4.exe in '$GamePath'." }
Write-Host "Fallout4.exe $((Get-Item -LiteralPath $exe).VersionInfo.FileVersion)"

# 2. The tests
Write-Host 'Running the tests'
$out = Invoke-Tool 'dotnet' @('run', '--project', (Join-Path $mod 'test'))
if (-not ($out | Where-Object { $_ -match '^\d+ checks, 0 failed$' })) { throw 'The tests did not report "0 failed". Stopped.' }

# 3. The compiler copy that runs on .NET 4
$compilerSource = Join-Path $GamePath 'Papyrus Compiler'
$compiler = Join-Path $obj 'papyrus-compiler'
New-Item -ItemType Directory -Force -Path $compiler | Out-Null
foreach ($file in Get-ChildItem -LiteralPath $compilerSource -File) {
    if ($file.Name -eq 'PapyrusCompiler.exe.config') { continue }
    Copy-Item -LiteralPath $file.FullName -Destination (Join-Path $compiler $file.Name) -Force
}
$config = '<?xml version="1.0"?><configuration><startup><supportedRuntime version="v4.0"/></startup></configuration>'
[IO.File]::WriteAllText((Join-Path $compiler 'PapyrusCompiler.exe.config'), $config, [Text.UTF8Encoding]::new($false))

# 4. The base game's script sources
$baseSource = Join-Path $obj 'papyrus-base-src'
if (-not (Test-Path -LiteralPath (Join-Path $baseSource 'Institute_Papyrus_Flags.flg'))) {
    Write-Host 'Extracting Base.zip'
    Expand-Archive -LiteralPath (Join-Path $GamePath 'Data\Scripts\Source\Base\Base.zip') -DestinationPath $baseSource -Force
}
Remove-Item -LiteralPath (Join-Path $baseSource "$Script.psc") -Force -ErrorAction Ignore

# 5. Compile
$scripts = Join-Path $here 'scripts'
$stage = Join-Path $obj 'stage'
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
$pex = Join-Path $stage 'Scripts'
New-Item -ItemType Directory -Force -Path $pex | Out-Null
Write-Host 'Compiling the script'
$out = Invoke-Tool (Join-Path $compiler 'PapyrusCompiler.exe') @(
    $scripts, '-all', '-f=Institute_Papyrus_Flags.flg', "-i=$scripts;$baseSource", "-o=$pex", '-op', '-r', '-final')
if ($out | Where-Object { $_ -match '(?i)warning|error' }) { throw 'The compiler printed a warning or an error. Stopped.' }
if (-not ($out | Where-Object { $_ -match '\d+ succeeded, 0 failed' })) { throw 'The compiler did not report success. Stopped.' }

# 6. and 7. The builder's two commands
$ours = Join-Path $pex "$Script.pex"
if (-not (Test-Path -LiteralPath $ours)) { throw "The compiler wrote no $ours." }
Push-Location $builder
try {
    Write-Host 'Building the builder'
    Invoke-Tool 'dotnet' @('build', '-c', 'Release', '--nologo', '-v', 'q') | Out-Null
    $run = @('run', '-c', 'Release', '--no-build', '--')
    Invoke-Tool 'dotnet' ($run + @('scrub-pex', $pex)) | Out-Null
    Write-Host "Comparing with the game's own script"
    Invoke-Tool 'dotnet' ($run + @('compare', $ours, (Join-Path $GamePath 'Data\Fallout4 - Misc.ba2'))) | Out-Null
}
finally { Pop-Location }

# 8. Everything passed: into dist\
if (Test-Path -LiteralPath $dist) { Remove-Item -LiteralPath $dist -Recurse -Force }
New-Item -ItemType Directory -Force -Path $dist | Out-Null
Copy-Item -LiteralPath $pex -Destination $dist -Recurse
Write-Host "Built into ${dist}:"
Get-ChildItem -LiteralPath $dist -Recurse -File | ForEach-Object { Write-Host "  $([IO.Path]::GetRelativePath($dist, $_.FullName))  ($($_.Length) bytes)" }
