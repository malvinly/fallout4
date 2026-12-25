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
#    build.ps1 and a builder\builder.csproj whose one <Version> equals the tag's version. The mod's name, which
#    becomes the release's title, is "displayName" in <modid>\src\mcm\config.json, or for a mod without a Mod
#    Configuration Menu page the project's one <Product>.
# 2. Checks the tag out into a new folder under the temp folder (git worktree) and runs its build.ps1, which
#    also runs the mod's tests.
# 3. Searches what was built for this machine's folder, user and computer names (tools\scan-built-files.ps1, the tag's
#    own copy). -Allow takes the plugin's author name, which holds the user's name.
# 4. Copies LICENSE into dist as <Name>-LICENSE.txt, where <Name> is the plugin's file name without ".esp". A mod
#    without a plugin (loose scripts only) says <NoPlugin>true</NoPlugin> in its project: then the build must leave
#    no .esp, and <Name> is the mod's name.
# 5. Zips dist as <modid>-<version>.zip and the tag's files as <modid>-<version>-source.zip (git archive).
# 6. Makes a draft release with both zips and their SHA-256 in its notes. Nobody sees a draft until it is
#    published by hand: install its zip and run the mod's in-game checks first.
#    A mod whose project says <GitHubZip>false</GitHubZip> holds files that must not be uploaded to GitHub (meshes
#    made from a Creation's own, changed records of another author's mod, or the layouts of its building plans): its draft carries the source zip alone, and the built zip stays in the folder
#    this script names (build\release, which is not committed), to be uploaded to Nexus Mods by hand. Apart from
#    that line, a built zip that holds a mesh is refused for GitHub, and so is a built zip with a plugin that
#    names a master other than the game's own (Fallout4.esm and the DLC): such a plugin patches someone else's
#    content. A source zip that holds a plugin, an archive or a mesh is refused too.
#
# A mod whose build.ps1 has a -Detailed switch has a second, optional download: it is built, searched and zipped in the same way as
# <modid>-<version>-detailed.zip, and goes where the built zip goes, build\release. It is never uploaded to GitHub: the
# script refuses such a mod unless its project says <GitHubZip>false</GitHubZip>.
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
    foreach ($file in $build, $project) {
        if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { throw "'$Tag': there is no $file. This script releases mods built by a build.ps1; a DLL mod is released by the workflow." }
    }
    $versions = [regex]::Matches((Get-Content -LiteralPath $project -Raw), '<Version>([^<]+)</Version>')
    if ($versions.Count -ne 1) { throw "$project must have exactly one <Version>; it has $($versions.Count)." }
    if ($versions[0].Groups[1].Value -cne $version) { throw "$project has version '$($versions[0].Groups[1].Value)', but tag '$Tag' says '$version'." }
    $projectText = Get-Content -LiteralPath $project -Raw
    if (Test-Path -LiteralPath $page -PathType Leaf) {
        $name = (Get-Content -LiteralPath $page -Raw | ConvertFrom-Json).displayName
        $nameFrom = "$($page): displayName"
    } else {
        $products = [regex]::Matches($projectText, '<Product>([^<]+)</Product>')
        if ($products.Count -ne 1) { throw "'$Tag': there is no $page, so $project must have exactly one <Product> with the mod's name; it has $($products.Count)." }
        $name = $products[0].Groups[1].Value
        $nameFrom = "$($project): <Product>"
    }
    if ($name -cnotmatch '^[A-Za-z0-9][A-Za-z0-9 ._-]*$') { throw "$nameFrom may hold only letters, digits, spaces, dots, underscores and hyphens." }
    # The built zip goes to GitHub unless the project says it must not
    $zipFlags = [regex]::Matches($projectText, '<GitHubZip>([^<]*)</GitHubZip>')
    if ($zipFlags.Count -gt 1 -or ($zipFlags.Count -eq 1 -and $zipFlags[0].Groups[1].Value -cne 'false')) { throw "$project may say <GitHubZip>false</GitHubZip> once, or nothing." }
    $zipToGitHub = $zipFlags.Count -eq 0
    $noPlugin = $projectText -cmatch '<NoPlugin>true</NoPlugin>'
    $hasDetailed = (Get-Command $build).Parameters.ContainsKey('Detailed')
    if ($hasDetailed -and $zipToGitHub) { throw "$build has a -Detailed switch, but $project does not say <GitHubZip>false</GitHubZip>: a detailed download is never uploaded to GitHub." }
    $keep = Join-Path $repo 'build\release'
    $old = @(Get-ChildItem -LiteralPath $keep -Filter "$modId-$version*.zip" -File -ErrorAction Ignore | ForEach-Object Name)
    if ($old -and -not $DryRun -and -not $zipToGitHub) { throw "$keep still holds $($old -join ' and ') from an earlier run. Move or delete it first, so that it is not taken for what this run builds." }
    Write-Host "Tag $Tag -> folder '$modId', version '$version', name '$name'"

    & $build -GamePath $GamePath
    $dist = Join-Path $source "$modId\dist"
    $plugins = @(Get-ChildItem -LiteralPath $dist -Filter '*.esp' -File)
    $expected = $noPlugin ? 0 : 1
    if ($plugins.Count -ne $expected) { throw "The build left $($plugins.Count) .esp files in '$dist', not $expected." }
    $licenseName = $noPlugin ? $name : $plugins[0].BaseName

    # Steps 3 to 5 for one built folder: the scan, the licence and the zip
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    function Compress-Built([string] $Folder, [string] $ZipPath) {
        # 3. The scan, on the folders in play here: the repository, the folder built from, the profile, temp, the user
        $texts = @($repo, $source, $env:USERPROFILE, $env:TEMP, $env:USERNAME, $env:COMPUTERNAME | Where-Object { $_ } | Select-Object -Unique)
        & (Join-Path $source 'tools\scan-built-files.ps1') -Path $Folder -Text $texts -Allow $Allow -AtLeast 3 | Out-Host
        if ($LASTEXITCODE) { throw 'A built file holds a folder or user name of this machine, or the check could not be trusted.' }

        # 4. The licence
        Copy-Item -LiteralPath (Join-Path $source 'LICENSE') -Destination (Join-Path $Folder "$licenseName-LICENSE.txt")

        # 5. The zip
        $root = (Resolve-Path -LiteralPath $Folder).Path
        $zip = [IO.Compression.ZipFile]::Open($ZipPath, 'Create')
        try {
            foreach ($file in Get-ChildItem -LiteralPath $root -Recurse -File -Force | Sort-Object FullName) {
                $rel = [IO.Path]::GetRelativePath($root, $file.FullName).Replace('\', '/')
                Write-Host "  $rel  ($($file.Length) bytes)"
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file.FullName, $rel, 'Optimal')
            }
        } finally { $zip.Dispose() }
        $hash = (Get-FileHash -LiteralPath $ZipPath -Algorithm SHA256).Hash.ToLowerInvariant()
        Write-Host "Zip: $ZipPath, SHA-256 $hash"
        # Each installed file's own hash too: a zip's hash changes with its file times, a file's does not
        $fileHashes = (Get-ChildItem -LiteralPath $root -Recurse -File -Force | Sort-Object FullName | ForEach-Object {
                "``$((Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant())``  $([IO.Path]::GetRelativePath($root, $_.FullName).Replace('\', '/'))" }) -join "`n"
        Write-Host $fileHashes
        return $hash, $fileHashes
    }
    $root = (Resolve-Path -LiteralPath $dist).Path
    $zipName = "$modId-$version.zip"
    $zipPath = Join-Path $out $zipName
    $hash, $fileHashes = Compress-Built $dist $zipPath
    if ($hasDetailed) {
        & $build -GamePath $GamePath -Detailed
        $detailedName = "$modId-$version-detailed.zip"
        $detailedPath = Join-Path $out $detailedName
        $detailedHash, $detailedFileHashes = Compress-Built (Join-Path $source "$modId\dist-detailed") $detailedPath
    }

    $sourceName = "$modId-$version-source.zip"
    $sourcePath = Join-Path $out $sourceName
    if (-not $WorkingTree) {
        Invoke-Git @('archive', '--format=zip', "--output=$sourcePath", "refs/tags/$Tag") | Out-Null
        # The source zip is uploaded for every mod: it must hold no plugin, archive or mesh, whoever's it is
        $sourceZip = [IO.Compression.ZipFile]::OpenRead($sourcePath)
        try { $builtInSource = @($sourceZip.Entries | Where-Object { $_.FullName -match '(?i)\.(nif|ba2|bsa|esp|esl|esm)$' } | ForEach-Object FullName) }
        finally { $sourceZip.Dispose() }
        if ($builtInSource) { throw "The source at '$Tag' holds built or game files, which are never committed: $($builtInSource -join ', ')" }
        $sourceHash = (Get-FileHash -LiteralPath $sourcePath -Algorithm SHA256).Hash.ToLowerInvariant()
        Write-Host "Source zip: $sourcePath, SHA-256 $sourceHash"
    }

    # A second look at what would be uploaded, which does not depend on the project's <GitHubZip> line being
    # there: a mesh, loose or named in an archive (an archive's list of names is not compressed), is a file of
    # the game, made from one, or laid out after another author's work, and a zip that holds one is never uploaded to GitHub.
    $gameFiles = @(Get-ChildItem -LiteralPath $root -Recurse -File -Force | Where-Object {
            $_.Extension -eq '.nif' -or ($_.Extension -eq '.ba2' -and [Text.Encoding]::Latin1.GetString([IO.File]::ReadAllBytes($_.FullName)) -match '(?i)\.nif') } | ForEach-Object Name)
    if ($gameFiles -and $zipToGitHub) {
        throw "$zipName holds meshes ($($gameFiles -join ', ')) and $project does not say <GitHubZip>false</GitHubZip>. Nothing was uploaded."
    }
    # The same for a plugin that patches someone else's content: one that names a master other than the game's
    # own. Its records are copies of that master's, and a zip that holds them is never uploaded to GitHub either.
    # (A Creation counts as someone else's here: its records are no more ours to upload than a mod author's.)
    $gameMasters = 'Fallout4.esm', 'DLCRobot.esm', 'DLCworkshop01.esm', 'DLCCoast.esm', 'DLCworkshop02.esm', 'DLCworkshop03.esm', 'DLCNukaWorld.esm', 'DLCUltraHighResolution.esm'
    $foreignMasters = @(Get-ChildItem -LiteralPath $root -Recurse -File -Force | Where-Object { $_.Extension -in '.esp', '.esl', '.esm' } | ForEach-Object {
            $bytes = [IO.File]::ReadAllBytes($_.FullName)
            if ($bytes.Length -lt 24 -or [Text.Encoding]::ASCII.GetString($bytes, 0, 4) -cne 'TES4') { throw "$($_.Name) does not start with a plugin header, so its masters cannot be read." }
            $at = 24
            $end = 24 + [BitConverter]::ToUInt32($bytes, 4)
            if ($end -gt $bytes.Length) { throw "$($_.Name): its header runs past the end of the file." }
            while ($at + 6 -le $end) {
                $size = [BitConverter]::ToUInt16($bytes, $at + 4)
                if ([Text.Encoding]::ASCII.GetString($bytes, $at, 4) -ceq 'MAST') {
                    $master = [Text.Encoding]::ASCII.GetString($bytes, $at + 6, $size).TrimEnd([char]0)
                    if ($master -notin $gameMasters) { "$($_.Name) -> $master" }
                }
                $at += 6 + $size
            }
        })
    if ($foreignMasters -and $zipToGitHub) {
        throw "$zipName holds a plugin that patches content that is not the game's own ($($foreignMasters -join ', ')) and $project does not say <GitHubZip>false</GitHubZip>. Nothing was uploaded."
    }

    if ($DryRun) {
        Write-Host "Dry run: no release made. The files are in $out"
        if (-not $zipToGitHub) { Write-Host "A release of this mod puts only the source zip on GitHub; $($hasDetailed ? "$zipName and $detailedName are" : "$zipName is") for Nexus Mods." }
        return
    }

    # 6. The draft
    if ($zipToGitHub) {
        $notes = "Built from the source at this tag, on a machine with the game installed (a GitHub runner has none).`n`nSHA-256 of ${zipName}: ``$hash```nSHA-256 of ${sourceName}: ``$sourceHash```n`nSHA-256 of each installed file (a compiled script, or the archive that holds it, differs from build to build by the compile time the compiler writes into it):`n$fileHashes"
        & gh release create $Tag $zipPath $sourcePath --draft --verify-tag --title "$name $version" --notes $notes
        if ($LASTEXITCODE) { throw "gh release create failed with code $LASTEXITCODE." }
        Write-Host 'Draft release made. Install its zip and run the in-game checks before publishing it.'
    } else {
        # The built zip is kept before anything is published about it: a zip cannot be made again with the
        # same hash, since it holds its files' times.
        New-Item -ItemType Directory -Force -Path $keep | Out-Null
        $keptZip = Join-Path $keep $zipName
        Copy-Item -LiteralPath $zipPath -Destination $keptZip -Force
        if ((Get-FileHash -LiteralPath $keptZip -Algorithm SHA256).Hash.ToLowerInvariant() -cne $hash) { throw "The copy of $zipName in $keep is not the zip that was built." }
        if ($hasDetailed) {
            $keptDetailed = Join-Path $keep $detailedName
            Copy-Item -LiteralPath $detailedPath -Destination $keptDetailed -Force
            if ((Get-FileHash -LiteralPath $keptDetailed -Algorithm SHA256).Hash.ToLowerInvariant() -cne $detailedHash) { throw "The copy of $detailedName in $keep is not the zip that was built." }
        }
        $notes = "The source at this tag. The files to install are not on GitHub: ${zipName} holds other authors' work and is published on Nexus Mods only. It was built from this source on a machine with the game installed.`n`nSHA-256 of ${zipName}: ``$hash```nSHA-256 of ${sourceName}: ``$sourceHash```n`nSHA-256 of each installed file:`n$fileHashes"
        if ($hasDetailed) { $notes += "`n`nThe optional detailed download, also on Nexus Mods only. SHA-256 of ${detailedName}: ``$detailedHash```n`nSHA-256 of each file it installs:`n$detailedFileHashes" }
        & gh release create $Tag $sourcePath --draft --verify-tag --title "$name $version" --notes $notes
        if ($LASTEXITCODE) { throw "gh release create failed with code $LASTEXITCODE. What was built is in $keep." }
        Write-Host "Draft release made with the source zip alone. The built zip is not uploaded: $keptZip"
        if ($hasDetailed) { Write-Host "Nor is the detailed one: $keptDetailed" }
        Write-Host 'Install what is there and run the in-game checks before publishing the draft or uploading anything to Nexus Mods.'
    }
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
