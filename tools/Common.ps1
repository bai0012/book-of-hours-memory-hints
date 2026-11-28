$ErrorActionPreference = 'Stop'
$RepoDir = Split-Path $PSScriptRoot -Parent

function Get-DotNet {
    $localDotNet = Join-Path $RepoDir '.tools\dotnet\dotnet.exe'
    if (Test-Path -LiteralPath $localDotNet) { return $localDotNet }
    $command = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($command -and (& $command.Source --list-sdks)) { return $command.Source }
    throw 'No .NET SDK. Run tools/bootstrap.ps1 or install .NET SDK 8.'
}

function Assert-GameStopped([string]$GameDir) {
    $expected = [IO.Path]::GetFullPath((Join-Path $GameDir 'bh.exe'))
    foreach ($process in Get-Process bh -ErrorAction SilentlyContinue) {
        if (-not $process.Path -or $process.Path -eq $expected) {
            throw 'Close this Book of Hours instance before installing/uninstalling.'
        }
    }
}

function Assert-Game([string]$GameDir) {
    if (-not (Test-Path -LiteralPath (Join-Path $GameDir 'bh_Data\Managed\SecretHistories.Main.dll'))) {
        throw "Invalid Book of Hours installation: $GameDir"
    }
}
