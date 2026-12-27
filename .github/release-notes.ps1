# Writes the text of a release: its changelog section, the install guide, checksums and a link to all commits.
param(
    [Parameter(Mandatory)] [string]$Version,
    [Parameter(Mandatory)] [string]$Artifacts,
    [Parameter(Mandatory)] [string]$OutFile
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$repository = 'https://github.com/darajoukar/PingStrip'

$sections = [regex]::Matches([IO.File]::ReadAllText("$root/CHANGELOG.md"), '(?ms)^## (\S+)[^\n]*\n(.*?)(?=^## |\z)')
$index = 0..($sections.Count - 1) | Where-Object { $sections[$_].Groups[1].Value -eq $Version } | Select-Object -First 1
if ($null -eq $index -or !$sections[$index].Groups[2].Value.Trim()) { throw "CHANGELOG.md has no changes for version $Version" }

$checksums = foreach ($file in 'PingStrip.exe', 'PingStrip.zip') {
    $hash = (Get-FileHash "$Artifacts/$file" -Algorithm SHA256).Hash.ToLower()
    "| ``$file`` | ``$hash`` |"
}
$link = if ($index + 1 -lt $sections.Count) {
    $previous = $sections[$index + 1].Groups[1].Value
    "**All commits:** [v$previous...v$Version]($repository/compare/v$previous...v$Version)"
} else {
    "**All commits:** [v$Version]($repository/commits/v$Version)"
}

$text = @(
    "## What's changed", '', $sections[$index].Groups[2].Value.Trim(), ''
    [IO.File]::ReadAllText("$root/docs/release-notes.md").Trim(), ''
    '## Checksums (SHA-256)', '', '| File | SHA-256 |', '|---|---|'
    $checksums
    '', $link, ''
) -join "`n"
[IO.File]::WriteAllText($OutFile, $text)
