[CmdletBinding()]
param(
    [string]$GameDir = 'B:\SteamLibrary\steamapps\common\Book of Hours',
    [string]$ModsDir = (Join-Path (Split-Path $env:LOCALAPPDATA -Parent) 'LocalLow\Weather Factory\Book of Hours\mods')
)
. (Join-Path $PSScriptRoot 'Common.ps1')
Assert-GameStopped $GameDir
$modsRoot = [IO.Path]::GetFullPath($ModsDir).TrimEnd('\')
$destination = [IO.Path]::GetFullPath((Join-Path $modsRoot 'MemorySourceHighlightsNative'))
if ($destination -ne ($modsRoot + '\MemorySourceHighlightsNative')) { throw 'Unsafe uninstall path.' }
if (Test-Path -LiteralPath $destination) { Remove-Item -LiteralPath $destination -Recurse }
Write-Host 'Removed Memory Source Highlights. Investigation knowledge, other mods and official GHIRBI are preserved. Restart the game.'
