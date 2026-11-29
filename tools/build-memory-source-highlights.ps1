[CmdletBinding()]
param([string]$GameDir = 'B:\SteamLibrary\steamapps\common\Book of Hours', [switch]$SkipTests)
. (Join-Path $PSScriptRoot 'Common.ps1')
Assert-Game $GameDir
$dotnet = Get-DotNet
$version = (Get-Content -LiteralPath (Join-Path $RepoDir 'packaging\memory-source-highlights\synopsis.json') -Raw | ConvertFrom-Json).version
& $dotnet build (Join-Path $RepoDir 'src\MemorySourceHighlights') -c Release --nologo "-p:GameDir=$GameDir"
if ($LASTEXITCODE -ne 0) { throw 'Memory source mod build failed.' }
if (-not $SkipTests) {
    & $dotnet run --project (Join-Path $RepoDir 'tests\MemorySourceHighlights.Tests') -c Release "-p:GameDir=$GameDir" -- $GameDir
    if ($LASTEXITCODE -ne 0) { throw 'Memory source tests failed.' }
}
$stage = Join-Path $RepoDir ('.tools\native-highlights-package-' + [guid]::NewGuid().ToString('N'))
$mod = Join-Path $stage 'MemorySourceHighlightsNative'
New-Item -ItemType Directory -Force -Path (Join-Path $mod 'dll'),(Join-Path $mod 'docs') | Out-Null
foreach ($name in @('MemorySourceHighlightsNative.dll','0Harmony.dll','Harmony.LICENSE')) {
    Copy-Item -LiteralPath (Join-Path $RepoDir "src\MemorySourceHighlights\bin\Release\net472\$name") -Destination (Join-Path $mod 'dll') -Force
}
Copy-Item -LiteralPath (Join-Path $RepoDir 'packaging\memory-source-highlights\synopsis.json') -Destination $mod -Force
Copy-Item -LiteralPath (Join-Path $RepoDir 'packaging\native\cover.png') -Destination $mod -Force
Copy-Item -LiteralPath (Join-Path $RepoDir 'README.md'),(Join-Path $RepoDir 'README_EN.md'),(Join-Path $RepoDir 'CHANGELOG.md') -Destination $mod -Force
Get-ChildItem -LiteralPath (Join-Path $RepoDir 'docs') -Filter '*.md' | Copy-Item -Destination (Join-Path $mod 'docs') -Force
if (Test-Path -LiteralPath (Join-Path $RepoDir 'docs\images')) { Copy-Item -LiteralPath (Join-Path $RepoDir 'docs\images') -Destination (Join-Path $mod 'docs') -Recurse -Force }
Copy-Item -LiteralPath (Join-Path $RepoDir 'LICENSE'),(Join-Path $RepoDir 'ASSET_CREDITS.md') -Destination $mod -Force
$archive = Join-Path $RepoDir "artifacts\MemorySourceHighlights-Native-$version.zip"
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $archive -Force
Write-Host "Built package: $archive"

$sourceStage = Join-Path $RepoDir ('.tools\sources-highlights-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $sourceStage | Out-Null
foreach ($name in @('README.md','README_EN.md','CHANGELOG.md','LICENSE','ASSET_CREDITS.md','.gitignore','.gitattributes','Directory.Build.props','Directory.Build.targets','BookMemoryHints.sln')) {
    Copy-Item -LiteralPath (Join-Path $RepoDir $name) -Destination $sourceStage
}
foreach ($folder in @('src','tests','tools','docs','packaging')) {
    $files = Get-ChildItem -LiteralPath (Join-Path $RepoDir $folder) -Recurse -File | Where-Object {
        $_.FullName -notmatch '\\(bin|obj)\\' -and $_.Extension -in @('.cs','.csproj','.ps1','.py','.md','.png','.json')
    }
    foreach ($file in $files) {
        $relative = $file.FullName.Substring($RepoDir.TrimEnd('\').Length + 1)
        $target = Join-Path $sourceStage $relative
        New-Item -ItemType Directory -Force -Path (Split-Path $target -Parent) | Out-Null
        Copy-Item -LiteralPath $file.FullName -Destination $target
    }
}
$sourceZip = Join-Path $RepoDir "artifacts\MemorySourceHighlights-source-$version.zip"
Compress-Archive -Path (Join-Path $sourceStage '*') -DestinationPath $sourceZip -Force
$resolved = (Resolve-Path -LiteralPath $sourceStage).Path
$prefix = [IO.Path]::GetFullPath((Join-Path $RepoDir '.tools')).TrimEnd('\') + '\'
if (-not $resolved.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unsafe source stage cleanup path.' }
Remove-Item -LiteralPath $resolved -Recurse
Write-Host "Built source archive: $sourceZip"

$resolvedNativeStage = (Resolve-Path -LiteralPath $stage).Path
if (-not $resolvedNativeStage.StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unsafe native stage cleanup path.' }
Remove-Item -LiteralPath $resolvedNativeStage -Recurse
