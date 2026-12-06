#Requires -Version 7.0
# Writes THIRD-PARTY-NOTICES.md as plain text for a release zip, where it is read in a plain-text reader:
# headings underlined, code marks and the fences around the licence texts dropped, web addresses bare, and
# the link to LICENSE replaced by the name the licence has in the zip. The licence texts between the fences
# are copied unchanged. Stops when a Markdown mark it does not know is left outside them, so that a later
# change to the notices cannot slip through half converted.
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Source,
    [Parameter(Mandatory)] [string] $Destination,
    # the licence file's name in the zip, such as quest_savant-LICENSE.txt
    [Parameter(Mandatory)] [string] $LicenseName
)
$ErrorActionPreference = 'Stop'

$out = [Collections.Generic.List[string]]::new()
$fenced = $false
$number = 0
foreach ($line in [IO.File]::ReadAllLines((Resolve-Path -LiteralPath $Source).Path)) {
    $number++
    if ($line -ceq '```') { $fenced = -not $fenced; continue }
    if ($fenced) { $out.Add($line); continue }

    $heading = [regex]::Match($line, '^(#{1,2}) (.+)$')
    if ($heading.Success) { $line = $heading.Groups[2].Value }
    $line = $line.Replace('[LICENSE](LICENSE)', $LicenseName)
    $line = [regex]::Replace($line, '<(https://[^>\s]+)>', '$1')
    $line = $line.Replace('`', '')
    if ($line -match '^#|\]\(|\*\*|^\s*[-*+] |^>|^\|') {
        Write-Host "${Source}:${number}: a Markdown mark this script does not turn into plain text: $line"
        exit 1
    }
    $out.Add($line)
    if ($heading.Success) { $out.Add(($heading.Groups[1].Length -eq 1 ? '=' : '-') * $line.Length) }
}
if ($fenced) { Write-Host "${Source}: a fence is opened and never closed."; exit 1 }
if (-not ($out -join "`n").Contains($LicenseName)) { Write-Host "${Source}: no link to LICENSE was found to replace."; exit 1 }

[IO.File]::WriteAllText($Destination, ($out -join "`r`n") + "`r`n")
Write-Host "$Source -> $Destination ($($out.Count) lines)"
