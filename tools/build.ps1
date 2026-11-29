[CmdletBinding()]
param([string]$GameDir = 'B:\SteamLibrary\steamapps\common\Book of Hours', [switch]$SkipTests)
. (Join-Path $PSScriptRoot 'Common.ps1')
Assert-Game $GameDir
$releaseVersion = (Get-Content -LiteralPath (Join-Path $RepoDir 'packaging\native\synopsis.json') -Raw | ConvertFrom-Json).version
$dotnet = Get-DotNet
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
& $dotnet build (Join-Path $RepoDir 'src\BookMemoryHints\BookMemoryHints.csproj') -c Release --nologo "-p:GameDir=$GameDir"
if ($LASTEXITCODE -ne 0) { throw 'Plugin build failed.' }
if (-not $SkipTests) {
    & $dotnet run --project (Join-Path $RepoDir 'tests\BookMemoryHints.Tests') -c Release "-p:GameDir=$GameDir" -- $GameDir
    if ($LASTEXITCODE -ne 0) { throw 'Memory resolver tests failed.' }
}
$package = Join-Path $RepoDir ('.tools\native-book-package-' + [guid]::NewGuid().ToString('N'))
$modPackage = Join-Path $package 'BookMemoryHintsNative'
New-Item -ItemType Directory -Force -Path (Join-Path $modPackage 'dll'),(Join-Path $modPackage 'docs') | Out-Null
foreach ($name in @('BookMemoryHintsNative.dll', '0Harmony.dll', 'Harmony.LICENSE')) {
    Copy-Item -LiteralPath (Join-Path $RepoDir "src\BookMemoryHints\bin\Release\net472\$name") -Destination (Join-Path $modPackage 'dll') -Force
}
Copy-Item -LiteralPath (Join-Path $RepoDir 'packaging\native\synopsis.json') -Destination $modPackage -Force
Copy-Item -LiteralPath (Join-Path $RepoDir 'packaging\native\cover.png') -Destination $modPackage -Force
Copy-Item -LiteralPath (Join-Path $RepoDir 'README.md'),(Join-Path $RepoDir 'README_EN.md'),(Join-Path $RepoDir 'CHANGELOG.md'),(Join-Path $RepoDir 'LICENSE'),(Join-Path $RepoDir 'ASSET_CREDITS.md') -Destination $modPackage -Force
Get-ChildItem -LiteralPath (Join-Path $RepoDir 'docs') -Filter '*.md' | Copy-Item -Destination (Join-Path $modPackage 'docs') -Force
if (Test-Path -LiteralPath (Join-Path $RepoDir 'docs\images')) {
    Copy-Item -LiteralPath (Join-Path $RepoDir 'docs\images') -Destination (Join-Path $modPackage 'docs') -Recurse -Force
}
$zip = Join-Path $RepoDir "artifacts\BookMemoryHints-Native-$releaseVersion.zip"
Compress-Archive -Path (Join-Path $package '*') -DestinationPath $zip -Force
Write-Host "Built package: $zip"
$sourceStage = Join-Path $RepoDir ('.tools\source-package-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $sourceStage | Out-Null
foreach ($name in @('README.md', 'README_EN.md', 'CHANGELOG.md', 'LICENSE', 'ASSET_CREDITS.md', '.gitignore', '.gitattributes', 'Directory.Build.props', 'Directory.Build.targets', 'BookMemoryHints.sln')) {
    Copy-Item -LiteralPath (Join-Path $RepoDir $name) -Destination $sourceStage
}
foreach ($folder in @('src', 'tests', 'tools', 'docs', 'packaging')) {
    $files = Get-ChildItem -LiteralPath (Join-Path $RepoDir $folder) -Recurse -File | Where-Object {
        $_.FullName -notmatch '\\(bin|obj)\\' -and $_.Extension -in @('.cs', '.csproj', '.ps1', '.py', '.md', '.png', '.json')
    }
    foreach ($file in $files) {
        $relative = $file.FullName.Substring($RepoDir.TrimEnd('\').Length + 1)
        $target = Join-Path $sourceStage $relative
        New-Item -ItemType Directory -Force -Path (Split-Path $target -Parent) | Out-Null
        Copy-Item -LiteralPath $file.FullName -Destination $target
    }
}
$sourceZip = Join-Path $RepoDir "artifacts\BookMemoryHints-source-$releaseVersion.zip"
Compress-Archive -Path (Join-Path $sourceStage '*') -DestinationPath $sourceZip -Force
# The staging path was created above and must still resolve beneath this repo's .tools.
$resolvedStage = (Resolve-Path -LiteralPath $sourceStage).Path
$allowedPrefix = [IO.Path]::GetFullPath((Join-Path $RepoDir '.tools')).TrimEnd('\') + '\'
if (-not $resolvedStage.StartsWith($allowedPrefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unsafe staging cleanup path.' }
Remove-Item -LiteralPath $resolvedStage -Recurse
Write-Host "Built source archive: $sourceZip"

$resolvedNativeStage = (Resolve-Path -LiteralPath $package).Path
if (-not $resolvedNativeStage.StartsWith($allowedPrefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unsafe native stage cleanup path.' }
Remove-Item -LiteralPath $resolvedNativeStage -Recurse
