[CmdletBinding()]
param(
    [string]$GameDir = 'B:\SteamLibrary\steamapps\common\Book of Hours',
    [string]$ModsDir = (Join-Path (Split-Path $env:LOCALAPPDATA -Parent) 'LocalLow\Weather Factory\Book of Hours\mods')
)
. (Join-Path $PSScriptRoot 'Common.ps1')
Assert-Game $GameDir
Assert-GameStopped $GameDir
$compiled = Join-Path $RepoDir 'src\MemorySourceHighlights\bin\Release\net472'
foreach ($name in @('MemorySourceHighlightsNative.dll','0Harmony.dll','Harmony.LICENSE')) {
    if (-not (Test-Path -LiteralPath (Join-Path $compiled $name))) { throw 'Build first with tools/build-memory-source-highlights.ps1.' }
}
$destination = Join-Path $ModsDir 'MemorySourceHighlightsNative'
New-Item -ItemType Directory -Force -Path (Join-Path $destination 'dll') | Out-Null
foreach ($name in @('MemorySourceHighlightsNative.dll','0Harmony.dll','Harmony.LICENSE')) {
    Copy-Item -LiteralPath (Join-Path $compiled $name) -Destination (Join-Path $destination 'dll') -Force
}
Copy-Item -LiteralPath (Join-Path $RepoDir 'packaging\memory-source-highlights\synopsis.json') -Destination $destination -Force
Copy-Item -LiteralPath (Join-Path $RepoDir 'packaging\native\cover.png') -Destination $destination -Force
Copy-Item -LiteralPath (Join-Path $RepoDir 'ASSET_CREDITS.md') -Destination $destination -Force
Write-Host "Installed: $destination"
Write-Host 'Enable official GHIRBI and Memory Source Highlights Native, then restart the game.'
