<#
.SYNOPSIS
Builds Settler Built Settlements Preview into settler_built_settlements_preview\dist, laid out as in the game's Data folder: Settler Built Settlements Preview.esp,
Meshes\SettlerBuiltSettlementsPreview\ (a model for each building plan), Scripts\SettlerBuiltSettlementsPreview\ (the compiled script),
MCM\Config\SettlerBuiltSettlementsPreview\ (the Mod Configuration Menu page) and a note on whose the plans are. Writes only to dist\ and to this folder's obj\
(neither is committed). Installs nothing and never starts the game.

.DESCRIPTION
The build needs an installed Fallout 4 with all six DLC and the Creation Kit's tools (the script compiler and the base
game's script sources), and Settler Built Settlements with all its plans. Pass the game's folder with -GamePath or set
FALLOUT4_PATH. The plans are looked for in the game's Data folder; where a mod manager keeps them elsewhere, pass their
folder with -PlansPath or set SBS_PATH (several folders: one text with ";" between them).

-Detailed builds the optional detailed file, into dist-detailed\ in place of dist\: the 23 models and nothing else but a
notice, drawn with the models themselves in place of the simple shapes. They have the names of the simple ones and are
installed over them; the plugin, the script and the menu page come from the main file. They are copies of models of the
game and of Settler Built Settlements: never commit them and never upload them to GitHub.

1. Checks that the game folder and the folders of the plans are there. The game's build is not checked: nothing here depends on the exe.
2. Runs the tests of what needs no game (..\test).
3. Copies the game's script compiler folder to obj\papyrus-compiler\ and writes a config into the copy that runs
   it on .NET Framework 4. The compiler targets .NET 2.0: started where it is, on a machine without .NET
   Framework 3.5, it only brings up Windows' prompt to install that. The compiler in the game folder is never
   started and nothing in the game folder is changed.
4. Extracts the base game's script sources (Data\Scripts\Source\Base\Base.zip) to obj\papyrus-base-src\, once.
5. Compiles scripts\ in final mode with optimisation, and stops on any warning. Not in release mode (-r): that takes
   every message to the player out of the script, since the game's Debug script is marked as debug code. The build
   stops when a message is missing from the compiled script.
6. Takes this machine's folder, user and computer names out of the compiled script's header (a compiled script
   records all three).
7. Reads the plans, writes the models and the plugin, and checks every piece of what was written.
8. Only when everything is built, replaces dist\ with the new files, so a build that stops before this step
   leaves dist\ as it was. The replacing itself can stop halfway when a file in dist\ is open elsewhere.

Then run from the repository's folder: pwsh tools\scan-built-files.ps1 -Path settler_built_settlements_preview\dist -Allow '<author name>'

.EXAMPLE
pwsh settler_built_settlements_preview\src\build.ps1 -GamePath 'C:\Program Files (x86)\Steam\steamapps\common\Fallout 4'
#>
#Requires -Version 7.0
[CmdletBinding()]
param(
    [string] $GamePath = $env:FALLOUT4_PATH,
    [string] $PlansPath = $env:SBS_PATH,
    [switch] $Detailed
)
$ErrorActionPreference = 'Stop'

$Name = 'SettlerBuiltSettlementsPreview'
$here = $PSScriptRoot
$mod = Split-Path $here
$obj = Join-Path $here 'obj'
$dist = Join-Path $mod ($Detailed ? 'dist-detailed' : 'dist')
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
$GamePath = (Resolve-Path -LiteralPath $GamePath).Path
$plans = @($PlansPath -split ';' | Where-Object { $_ } | ForEach-Object {
        if (-not (Test-Path -LiteralPath $_ -PathType Container)) { throw "There is no folder '$_' (-PlansPath or SBS_PATH)." }
        (Resolve-Path -LiteralPath $_).Path })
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
if (-not (Test-Path -LiteralPath $baseSource)) {
    Write-Host 'Extracting Base.zip'
    Expand-Archive -LiteralPath (Join-Path $GamePath 'Data\Scripts\Source\Base\Base.zip') -DestinationPath "$baseSource.part" -Force
    Rename-Item -LiteralPath "$baseSource.part" -NewName (Split-Path $baseSource -Leaf)    # so a half extracted folder is not taken for a whole one
}

# 5. Compile
$scripts = Join-Path $here 'scripts'
$built = Join-Path $obj ($Detailed ? 'out-detailed' : 'out')
if (Test-Path -LiteralPath $built) { Remove-Item -LiteralPath $built -Recurse -Force }
$pex = Join-Path $built 'Scripts'
New-Item -ItemType Directory -Force -Path $pex | Out-Null
Write-Host 'Compiling the script'
$out = Invoke-Tool (Join-Path $compiler 'PapyrusCompiler.exe') @(
    $scripts, '-all', '-f=Institute_Papyrus_Flags.flg', "-i=$scripts;$baseSource", "-o=$pex", '-op', '-final')
if ($out | Where-Object { $_ -match '(?i)warning|error' }) { throw 'The compiler printed a warning or an error. Stopped.' }
if (-not ($out | Where-Object { $_ -match '\d+ succeeded, 0 failed' })) { throw 'The compiler did not report success. Stopped.' }
$source = Get-Content -LiteralPath (Join-Path $scripts "$Name\MainScript.psc") -Raw
$compiled = [Text.Encoding]::Latin1.GetString([IO.File]::ReadAllBytes((Join-Path $pex "$Name\MainScript.pex")))
foreach ($message in [regex]::Matches($source, 'Debug\.Notification\("([^"]+)"\)')) {
    if (-not $compiled.Contains($message.Groups[1].Value)) { throw "The compiled script lacks the message '$($message.Groups[1].Value)'. Stopped." }
}

# 6. and 7. The builder's two commands
Push-Location $builder
try {
    Write-Host 'Building the builder'
    Invoke-Tool 'dotnet' @('build', '-c', 'Release', '--nologo', '-v', 'q') | Out-Null
    $run = @('run', '-c', 'Release', '--no-build', '--')
    Invoke-Tool 'dotnet' ($run + @('scrub-pex', $pex)) | Out-Null

    Write-Host 'Writing the models and the plugin'
    $drawn = $Detailed ? 'detailed' : 'simple'
    $out = Invoke-Tool 'dotnet' ($run + @('mod', (Join-Path $GamePath 'Data'), $built, $drawn) + $plans)
    $said = $Detailed ? 'Every piece is the model itself' : 'Every shape is a simple one'
    if (-not ($out | Where-Object { $_ -match "^$said" })) { throw "The builder did not report '$said'. Stopped: dist\ must never hold a model of the game." }
}
finally { Pop-Location }

# 8. Everything built: into dist\
if ($Detailed) {
    # Only the models and their notice: the rest is the main file's
    Get-ChildItem -LiteralPath $built | Where-Object Name -ne 'Meshes' | Remove-Item -Recurse -Force
    Copy-Item -LiteralPath (Join-Path $here 'notice-detailed.txt') -Destination (Join-Path $built 'Settler Built Settlements Preview Detailed-NOTICE.txt')
    $others = @(Get-ChildItem -LiteralPath $built -Recurse -File | Where-Object Extension -ne '.nif')
    if ($others.Count -ne 1) { throw "The detailed file may hold models and one notice, but holds: $($others.Name -join ', '). Stopped." }
} else {
    $page = Join-Path $built "MCM\Config\$Name"
    New-Item -ItemType Directory -Force -Path $page | Out-Null
    Copy-Item -Path (Join-Path $here 'mcm\*.json') -Destination $page
    Copy-Item -LiteralPath (Join-Path $here 'notice.txt') -Destination (Join-Path $built 'Settler Built Settlements Preview-NOTICE.txt')
}
if (Test-Path -LiteralPath $dist) { Remove-Item -LiteralPath $dist -Recurse -Force }
New-Item -ItemType Directory -Force -Path $dist | Out-Null
Copy-Item -Path (Join-Path $built '*') -Destination $dist -Recurse
Write-Host "Built into ${dist}:"
Get-ChildItem -LiteralPath $dist -Recurse -File | ForEach-Object { Write-Host "  $([IO.Path]::GetRelativePath($dist, $_.FullName))  ($($_.Length) bytes)" }
