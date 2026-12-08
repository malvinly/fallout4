# Looks through built files for text that must not be in them: the folders and the user name of the machine
# that built them. A built file can hold what the source does not.
#
#   pwsh tools\scan-built-files.ps1 -Path quest_savant\dist -Allow 'Author Name'
#
# Every file under -Path is searched for each text, as plain text and as UTF-16, letter case aside, and with
# backslashes and with forward slashes. Without -Text it looks for this machine's own: the repository's folder,
# the user's profile and temp folders, the user's name and the computer's name (a compiled script records that
# one too). The release workflow passes the runner's folders instead.
#
# -Allow names texts that are meant to be in the files and may hold one of the others: the author's name, which
# the build writes into the DLL's version record and which usually holds the user's name. They are blanked
# out before the search.
#
# The search first has to find a text planted in a made-up file, beside an allowed text that holds part of it,
# or its silence would mean nothing.
# Exit code 0: nothing found. 1: something found, or the search could not be trusted.

#Requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Path,
    [string[]] $Text,
    [string[]] $Allow,
    # the least number of different texts there must be to look for, counted before each is also tried with
    # forward slashes; fewer means the list is not to be trusted
    [int] $AtLeast = 3
)

$ErrorActionPreference = 'Stop'

# Every way a text occurs in the bytes: the offset of its first occurrence, per encoding.
function Find-Text([string] $haystack, [string] $text) {
    $hits = @()
    foreach ($encoding in [Text.Encoding]::Latin1, [Text.Encoding]::Unicode) {
        # Latin-1 maps every byte to one character, so positions in the text are positions in the file.
        $needle = [Text.Encoding]::Latin1.GetString($encoding.GetBytes($text))
        $at = $haystack.IndexOf($needle, [StringComparison]::OrdinalIgnoreCase)
        if ($at -ge 0) { $hits += "'$text' ($($encoding.WebName)) at offset $at" }
    }
    return $hits
}

# What one file holds of the texts, with the allowed texts blanked out first.
function Search-File([string] $file, [string[]] $texts, [string[]] $allowed) {
    $haystack = [Text.Encoding]::Latin1.GetString([IO.File]::ReadAllBytes($file))
    foreach ($allow in @($allowed | Where-Object { $_ })) {
        foreach ($encoding in [Text.Encoding]::Latin1, [Text.Encoding]::Unicode) {
            $needle = [Text.Encoding]::Latin1.GetString($encoding.GetBytes($allow))
            $haystack = $haystack.Replace($needle, ('#' * $needle.Length), [StringComparison]::OrdinalIgnoreCase)
        }
    }
    $hits = @()
    foreach ($text in $texts) { $hits += Find-Text $haystack $text }
    return $hits
}

# The search has to find what is planted: a file with a name inside an allowed text, and the same name alone,
# once as plain text and once as UTF-16.
$plantedFile = Join-Path ([IO.Path]::GetTempPath()) "scan-built-files-$PID.bin"
try {
    [IO.File]::WriteAllBytes($plantedFile,
        [Text.Encoding]::ASCII.GetBytes('xx' + 'Planted Person' + 'yy' + 'D:\a\Planted\one') + [Text.Encoding]::Unicode.GetBytes('d:\A\planted\two'))
    $alone = @(Search-File $plantedFile @('D:\a\planted', 'D:\a\absent') @('Planted Person'))
    $name = @(Search-File $plantedFile @('planted') @('Planted Person', 'D:\a\Planted\one', 'd:\A\planted\two'))
    $unallowed = @(Search-File $plantedFile @('Planted') @())
} finally {
    Remove-Item -LiteralPath $plantedFile -ErrorAction SilentlyContinue
}
if ($alone.Count -ne 2 -or $name.Count -ne 0 -or $unallowed.Count -ne 2) {
    Write-Host 'The search does not find a planted text, or finds one that is allowed or not there.'
    exit 1
}

if (-not $Text) {
    $repo = Split-Path -Parent $PSScriptRoot
    $Text = @($repo, $env:USERPROFILE, $env:TEMP, $env:TMP, $env:USERNAME, $env:COMPUTERNAME)
}
# Nothing shorter than three characters; then each text with backslashes and with forward slashes.
$given = @($Text | Where-Object { $_ } | ForEach-Object { $_.TrimEnd('\', '/') } | Where-Object { $_.Length -ge 3 } | Sort-Object -Unique)
if ($given.Count -lt $AtLeast) {
    Write-Host "Only $($given.Count) different texts to look for, fewer than ${AtLeast}: the list is not to be trusted."
    exit 1
}
$texts = @($given | ForEach-Object { $_; $_.Replace('\', '/') } | Sort-Object -Unique)

if (-not (Test-Path -LiteralPath $Path)) { Write-Host "There is no '$Path'."; exit 1 }
$files = @(Get-ChildItem -LiteralPath $Path -Recurse -File -Force)
if (-not $files) { Write-Host "There is no file under '$Path'."; exit 1 }

$found = @()
foreach ($file in $files) {
    $found += Search-File $file.FullName $texts $Allow | ForEach-Object { "$($file.Name): $_" }
    Write-Host "$($file.Name): $($file.Length) bytes searched for $($texts.Count) texts"
}
if ($found) {
    $found | ForEach-Object { Write-Host "  $_" }
    Write-Host 'A built file holds a text of the machine that built it.'
    exit 1
}
Write-Host 'Nothing found.'
exit 0
