[CmdletBinding()]
param(
    [string]$GameDir = 'B:\SteamLibrary\steamapps\common\Book of Hours',
    [string]$ModsDir = (Join-Path (Split-Path $env:LOCALAPPDATA -Parent) 'LocalLow\Weather Factory\Book of Hours\mods')
)
. (Join-Path $PSScriptRoot 'Common.ps1')
Assert-Game $GameDir
Assert-GameStopped $GameDir
$destination = Join-Path $ModsDir 'BookMemoryHintsNative'
if (Test-Path -LiteralPath $destination) {
    $modsRoot = (Resolve-Path -LiteralPath $ModsDir).Path.TrimEnd('\')
    $resolved = (Resolve-Path -LiteralPath $destination).Path
    $item = Get-Item -LiteralPath $resolved -Force
    if ((Split-Path $resolved -Parent) -ne $modsRoot -or $item.Name -ne 'BookMemoryHintsNative' -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw 'Uninstall destination is not the expected native mod directory.'
    }
    Remove-Item -LiteralPath $resolved -Recurse
}
Write-Host 'Native mod removed. Restart the game; original saves and shared loaders are unchanged.'
