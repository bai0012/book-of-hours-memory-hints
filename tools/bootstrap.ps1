# Dependencies stay in .tools; this script never installs into the game directory.
[CmdletBinding()]
param()
. (Join-Path $PSScriptRoot 'Common.ps1')
$toolsDir = Join-Path $RepoDir '.tools'
New-Item -ItemType Directory -Force -Path $toolsDir | Out-Null
$dotnetDir = Join-Path $toolsDir 'dotnet'
if (-not (Test-Path -LiteralPath (Join-Path $dotnetDir 'dotnet.exe'))) {
    $installer = Join-Path $toolsDir 'dotnet-install.ps1'
    Invoke-WebRequest 'https://dot.net/v1/dotnet-install.ps1' -OutFile $installer
    & $installer -Version '8.0.428' -InstallDir $dotnetDir -NoPath
    if ($LASTEXITCODE -ne 0) { throw '.NET SDK installation failed.' }
}
Write-Host 'Build dependencies ready in .tools. Game installation unchanged.'
