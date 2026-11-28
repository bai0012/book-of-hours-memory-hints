[CmdletBinding()]
param(
    [string]$GameDir = 'B:\SteamLibrary\steamapps\common\Book of Hours',
    [string]$ModsDir = (Join-Path (Split-Path $env:LOCALAPPDATA -Parent) 'LocalLow\Weather Factory\Book of Hours\mods')
)
. (Join-Path $PSScriptRoot 'Common.ps1')
Assert-Game $GameDir
Assert-GameStopped $GameDir
$compiled = Join-Path $RepoDir 'src\BookMemoryHints\bin\Release\net472'
foreach ($name in @('BookMemoryHintsNative.dll', '0Harmony.dll', 'Harmony.LICENSE')) {
    if (-not (Test-Path -LiteralPath (Join-Path $compiled $name))) { throw 'Build first with tools/build.ps1.' }
}
$destination = Join-Path $ModsDir 'BookMemoryHintsNative'
New-Item -ItemType Directory -Force -Path (Join-Path $destination 'dll') | Out-Null
foreach ($name in @('BookMemoryHintsNative.dll', '0Harmony.dll', 'Harmony.LICENSE')) {
    Copy-Item -LiteralPath (Join-Path $compiled $name) -Destination (Join-Path $destination 'dll') -Force
}
Copy-Item -LiteralPath (Join-Path $RepoDir 'packaging\native\synopsis.json') -Destination $destination -Force
Copy-Item -LiteralPath (Join-Path $RepoDir 'packaging\native\cover.png') -Destination $destination -Force
Copy-Item -LiteralPath (Join-Path $RepoDir 'ASSET_CREDITS.md') -Destination $destination -Force
# Migrate only our old plugin; leave the shared BepInEx loader and all other mods intact.
$legacy = Join-Path $GameDir 'BepInEx\plugins\BookMemoryHints\BookMemoryHints.dll'
if (Test-Path -LiteralPath $legacy) { Remove-Item -LiteralPath $legacy }
Write-Host "Installed native mod: $destination"
Write-Host 'Enable official GHIRBI and Book Memory Hints Native in the game mod menu, then restart.'
