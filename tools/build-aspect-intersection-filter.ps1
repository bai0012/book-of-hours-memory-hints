[CmdletBinding()]
param([string]$GameDir = 'B:\SteamLibrary\steamapps\common\Book of Hours', [switch]$SkipTests)
. (Join-Path $PSScriptRoot 'Common.ps1')
Assert-Game $GameDir
$dotnet = Get-DotNet
& $dotnet build (Join-Path $RepoDir 'src\AspectIntersectionFilter') -c Release --nologo "-p:GameDir=$GameDir"
if ($LASTEXITCODE -ne 0) { throw 'Aspect filter build failed.' }
if (-not $SkipTests) {
    & $dotnet run --project (Join-Path $RepoDir 'tests\AspectIntersectionFilter.Tests') -c Release "-p:GameDir=$GameDir"
    if ($LASTEXITCODE -ne 0) { throw 'Aspect selection tests failed.' }
}
$version = (Get-Content -LiteralPath (Join-Path $RepoDir 'packaging\aspect-intersection-filter\synopsis.json') -Raw | ConvertFrom-Json).version
$stage = Join-Path $RepoDir ('.tools\aspect-filter-package-' + [guid]::NewGuid().ToString('N'))
$package = Join-Path $stage 'AspectIntersectionFilterNative'
New-Item -ItemType Directory -Force -Path (Join-Path $package 'dll') | Out-Null
foreach ($name in @('AspectIntersectionFilterNative.dll','0Harmony.dll','Harmony.LICENSE')) {
    Copy-Item -LiteralPath (Join-Path $RepoDir "src\AspectIntersectionFilter\bin\Release\net472\$name") -Destination (Join-Path $package 'dll')
}
Copy-Item -LiteralPath (Join-Path $RepoDir 'packaging\aspect-intersection-filter\synopsis.json') -Destination $package
# Existing, credited game memory artwork; no new game assets are embedded in code.
Copy-Item -LiteralPath (Join-Path $RepoDir 'packaging\native\cover.png') -Destination $package
Copy-Item -LiteralPath (Join-Path $RepoDir 'README.md'),(Join-Path $RepoDir 'README_EN.md'),(Join-Path $RepoDir 'LICENSE'),(Join-Path $RepoDir 'ASSET_CREDITS.md') -Destination $package
New-Item -ItemType Directory -Force -Path (Join-Path $package 'docs') | Out-Null
Copy-Item -LiteralPath (Join-Path $RepoDir 'docs\aspect-intersection-filter.md'),(Join-Path $RepoDir 'docs\BRANCHES.md') -Destination (Join-Path $package 'docs')
New-Item -ItemType Directory -Force -Path (Join-Path $RepoDir 'artifacts') | Out-Null
$zip = Join-Path $RepoDir "artifacts\AspectIntersectionFilter-Native-$version.zip"
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force
$resolved = (Resolve-Path -LiteralPath $stage).Path
$allowed = [IO.Path]::GetFullPath((Join-Path $RepoDir '.tools')).TrimEnd('\') + '\'
if (-not $resolved.StartsWith($allowed, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unsafe package cleanup path.' }
Remove-Item -LiteralPath $resolved -Recurse
Write-Host "Built package: $zip"
