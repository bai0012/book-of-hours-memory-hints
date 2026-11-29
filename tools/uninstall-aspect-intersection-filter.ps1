[CmdletBinding()]
param(
    [string]$GameDir = 'B:\SteamLibrary\steamapps\common\Book of Hours',
    [string]$ModsDir = (Join-Path (Split-Path $env:LOCALAPPDATA -Parent) 'LocalLow\Weather Factory\Book of Hours\mods')
)
. (Join-Path $PSScriptRoot 'Common.ps1')
Assert-Game $GameDir
Assert-GameStopped $GameDir
$destination = Join-Path $ModsDir 'AspectIntersectionFilterNative'
if (Test-Path -LiteralPath $destination) {
    $root = (Resolve-Path -LiteralPath $ModsDir).Path.TrimEnd('\')
    $resolved = (Resolve-Path -LiteralPath $destination).Path
    $item = Get-Item -LiteralPath $resolved -Force
    if ((Split-Path $resolved -Parent) -ne $root -or $item.Name -ne 'AspectIntersectionFilterNative' -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw 'Unexpected native mod uninstall destination.'
    }
    Remove-Item -LiteralPath $resolved -Recurse
}
Write-Host 'Aspect filter removed. Restart the game. No save data needs removal.'
