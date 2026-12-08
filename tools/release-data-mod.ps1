# Releases a mod that has no DLL: a plugin, scripts and textures built with the game's own tools, which a GitHub
# runner does not have. It does on a machine with the game what .github\workflows\release.yml does for a DLL mod.
#
#   pwsh tools\release-data-mod.ps1 -Tag collectors_glow-v1.0.0 -GamePath '<game>' -Allow '<author name>'
#   pwsh tools\release-data-mod.ps1 -Tag collectors_glow-v1.0.0 -GamePath '<game>' -DryRun
#
# The tag must exist and be pushed. The mod is built from the tag, in a folder of its own that git checks the tag
# out into, never from the working folder: what is released is what the tag holds.
#
# 1. Reads <modid> and <version> from the tag and checks them as the workflow does. <modid>\src must hold a
#    build.ps1 and a builder\builder.csproj whose one <Version> equals the tag's version, and
#    <modid>\src\mcm\config.json names the mod ("displayName"), which becomes the release's title.
# 2. Checks the tag out into a new folder under the temp folder (git worktree) and runs its build.ps1, which
#    also runs the mod's tests.
# 3. Searches what was built for this machine's folder, user and computer names (tools\scan-built-files.ps1, the tag's
#    own copy). -Allow takes the plugin's author name, which holds the user's name.
# 4. Copies LICENSE into dist as <Name>-LICENSE.txt, where <Name> is the plugin's file name without ".esp".
# 5. Zips dist as <modid>-<version>.zip and the tag's files as <modid>-<version>-source.zip (git archive).
# 6. Makes a draft release with both zips and their SHA-256 in its notes. Nobody sees a draft until it is
#    published by hand: install its zip and run the mod's in-game checks first.
#
# -DryRun stops after step 5, leaves both zips in the folder it names, and makes no release. With -DryRun and
# -WorkingTree the mod is built from the working folder instead of a tag (the tag then only gives the names,
# and need not exist), to try the script before anything is committed; no source zip is made then.

#Requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Tag,
    [string] $GamePath = $env:FALLOUT4_PATH,
    [string[]] $Allow = @(),
    [switch] $DryRun,
    [switch] $WorkingTree
)
$ErrorActionPreference = 'Stop'

if ($WorkingTree -and -not $DryRun) { throw '-WorkingTree is only for -DryRun: a release is built from its tag.' }
$repo = Split-Path $PSScriptRoot

# 1. The tag
$cut = $Tag.LastIndexOf('-v')
if ($cut -lt 1 -or $cut + 2 -ge $Tag.Length) { throw "Tag '$Tag' is not <modid>-v<version>, such as collectors_glow-v1.0.0." }
$modId = $Tag.Substring(0, $cut)
$version = $Tag.Substring($cut + 2)
if ($modId -cnotmatch '^[A-Za-z0-9_]+$') { throw "Tag '$Tag': '$modId' is not a mod folder name (letters, digits and underscores only)." }
if ($version -cnotmatch '^[0-9]+\.[0-9]+\.[0-9]+$') { throw "Tag '$Tag': '$version' is not a version of three numbers, such as 1.0.0." }

function Invoke-Git([string[]] $Arguments) {
    $lines = @(& git -C $repo @Arguments 2>&1 | ForEach-Object { "$_" })
    if ($LASTEXITCODE -ne 0) { throw "git $($Arguments -join ' ') failed: $($lines -join ' ')" }
    return $lines
}

$out = Join-Path ([IO.Path]::GetTempPath()) "release-$modId-$version-$PID"
New-Item -ItemType Directory -Path $out | Out-Null
$tree = $null
try {
    # 2. The source to build from
    if ($WorkingTree) {
        $source = $repo
    } else {
        Invoke-Git @('rev-parse', '--verify', '--quiet', "refs/tags/$Tag^{commit}") | Out-Null
        $tree = Join-Path $out 'tree'
        Invoke-Git @('worktree', 'add', '--detach', $tree, "refs/tags/$Tag") | Out-Null
        $source = $tree
    }
    $src = Join-Path $source "$modId\src"
    $build = Join-Path $src 'build.ps1'
    $project = Join-Path $src 'builder\builder.csproj'
    $page = Join-Path $src 'mcm\config.json'
    foreach ($file in $build, $project, $page) {
        if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { throw "'$Tag': there is no $file. This script releases mods built by a build.ps1; a DLL mod is released by the workflow." }
    }
    $versions = [regex]::Matches((Get-Content -LiteralPath $project -Raw), '<Version>([^<]+)</Version>')
    if ($versions.Count -ne 1) { throw "$project must have exactly one <Version>; it has $($versions.Count)." }
    if ($versions[0].Groups[1].Value -cne $version) { throw "$project has version '$($versions[0].Groups[1].Value)', but tag '$Tag' says '$version'." }
    $name = (Get-Content -LiteralPath $page -Raw | ConvertFrom-Json).displayName
    if ($name -cnotmatch '^[A-Za-z0-9][A-Za-z0-9 ._-]*$') { throw "$($page): displayName may hold only letters, digits, spaces, dots, underscores and hyphens." }
    Write-Host "Tag $Tag -> folder '$modId', version '$version', name '$name'"

    & $build -GamePath $GamePath
    $dist = Join-Path $source "$modId\dist"
    $plugins = @(Get-ChildItem -LiteralPath $dist -Filter '*.esp' -File)
    if ($plugins.Count -ne 1) { throw "The build left $($plugins.Count) .esp files in '$dist', not one." }

    # 3. The scan, on the folders in play here: the repository, the folder built from, the profile, temp, the user
    $texts = @($repo, $source, $env:USERPROFILE, $env:TEMP, $env:USERNAME, $env:COMPUTERNAME | Where-Object { $_ } | Select-Object -Unique)
    & (Join-Path $source 'tools\scan-built-files.ps1') -Path $dist -Text $texts -Allow $Allow -AtLeast 3
    if ($LASTEXITCODE) { throw 'A built file holds a folder or user name of this machine, or the check could not be trusted.' }

    # 4. The licence
    Copy-Item -LiteralPath (Join-Path $source 'LICENSE') -Destination (Join-Path $dist "$($plugins[0].BaseName)-LICENSE.txt")

    # 5. The two zips
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $zipName = "$modId-$version.zip"
    $zipPath = Join-Path $out $zipName
    $root = (Resolve-Path -LiteralPath $dist).Path
    $zip = [IO.Compression.ZipFile]::Open($zipPath, 'Create')
    try {
        foreach ($file in Get-ChildItem -LiteralPath $root -Recurse -File -Force | Sort-Object FullName) {
            $rel = [IO.Path]::GetRelativePath($root, $file.FullName).Replace('\', '/')
            Write-Host "  $rel  ($($file.Length) bytes)"
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file.FullName, $rel, 'Optimal')
        }
    } finally { $zip.Dispose() }
    $hash = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
    Write-Host "Zip: $zipPath, SHA-256 $hash"
    # Each installed file's own hash too: a zip's hash changes with its file times, a file's does not
    $fileHashes = (Get-ChildItem -LiteralPath $root -Recurse -File -Force | Sort-Object FullName | ForEach-Object {
            "``$((Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant())``  $([IO.Path]::GetRelativePath($root, $_.FullName).Replace('\', '/'))" }) -join "`n"
    Write-Host $fileHashes

    $sourceName = "$modId-$version-source.zip"
    $sourcePath = Join-Path $out $sourceName
    if (-not $WorkingTree) {
        Invoke-Git @('archive', '--format=zip', "--output=$sourcePath", "refs/tags/$Tag") | Out-Null
        $sourceHash = (Get-FileHash -LiteralPath $sourcePath -Algorithm SHA256).Hash.ToLowerInvariant()
        Write-Host "Source zip: $sourcePath, SHA-256 $sourceHash"
    }

    if ($DryRun) {
        Write-Host "Dry run: no release made. The files are in $out"
        return
    }

    # 6. The draft
    $notes = "Built from the source at this tag, on a machine with the game installed (a GitHub runner has none).`n`nSHA-256 of ${zipName}: ``$hash```nSHA-256 of ${sourceName}: ``$sourceHash```n`nSHA-256 of each installed file (the script archive differs from build to build by the compile time the compiler writes into the script):`n$fileHashes"
    & gh release create $Tag $zipPath $sourcePath --draft --verify-tag --title "$name $version" --notes $notes
    if ($LASTEXITCODE) { throw "gh release create failed with code $LASTEXITCODE." }
    Write-Host 'Draft release made. Install its zip and run the in-game checks before publishing it.'
}
finally {
    # Cleaning up must not hide what happened above: a failure here is a warning that names what is left behind.
    if ($tree -and (Test-Path -LiteralPath $tree)) {
        & git -C $repo worktree remove --force $tree 2>&1 | Out-Null
        if ($LASTEXITCODE) { Write-Warning "git could not remove the worktree $tree (a build process may still hold it). Remove it with: git worktree remove --force '$tree'" }
    }
    if (-not $DryRun -and (Test-Path -LiteralPath $out)) {
        try { Remove-Item -LiteralPath $out -Recurse -Force } catch { Write-Warning "Left behind: $out ($_)" }
    }
}
