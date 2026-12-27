# Writes the text of a release: its changelog section and the install guide in English and Persian, checksums and a link to all commits.
param(
    [Parameter(Mandatory)] [string]$Version,
    [Parameter(Mandatory)] [string]$Artifacts,
    [Parameter(Mandatory)] [string]$OutFile
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$repository = 'https://github.com/darajoukar/PingStrip'

function Get-Sections([string]$File) {
    [regex]::Matches([IO.File]::ReadAllText("$root/$File"), '(?ms)^## (\S+)[^\n]*\n(.*?)(?=^## |^</div>|\z)')
}

function Get-Changes([string]$File) {
    $section = Get-Sections $File | Where-Object { $_.Groups[1].Value -eq $Version } | Select-Object -First 1
    if (!$section -or !$section.Groups[2].Value.Trim()) { throw "$File has no changes for version $Version" }
    $section.Groups[2].Value.Trim()
}

$changes = Get-Changes 'CHANGELOG.md'
$persianChanges = Get-Changes 'CHANGELOG.fa.md'
$sections = @(Get-Sections 'CHANGELOG.md')
$index = 0..($sections.Count - 1) | Where-Object { $sections[$_].Groups[1].Value -eq $Version } | Select-Object -First 1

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
    "## What's changed", '', $changes, ''
    [IO.File]::ReadAllText("$root/docs/release-notes.md").Trim(), ''
    '---', '', '<div dir="rtl">', ''
    [IO.File]::ReadAllText("$root/docs/release-notes.fa.md").Trim().Replace('{changes}', $persianChanges), ''
    '</div>', '', '---', ''
    '## Checksums (SHA-256)', '', '| File | SHA-256 |', '|---|---|'
    $checksums
    '', $link, ''
) -join "`n"
[IO.File]::WriteAllText($OutFile, $text)
