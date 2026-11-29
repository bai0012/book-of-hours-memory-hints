# Run only against an isolated game copy and isolated Unity profile.
[CmdletBinding()]
param([string]$GameDir = 'B:\SteamLibrary\steamapps\common\Book of Hours', [string]$GhirbiDir, [switch]$WithBookMemoryHints)
. (Join-Path $PSScriptRoot 'Common.ps1')
Assert-Game $GameDir
$dotnet = Get-DotNet
$probeDir = [IO.Path]::GetFullPath((Join-Path $RepoDir '.tools\runtime-game'))
$workspacePrefix = [IO.Path]::GetFullPath($RepoDir).TrimEnd('\') + '\'
if (-not $probeDir.StartsWith($workspacePrefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Test destination escaped workspace.' }
if ([IO.Path]::GetFullPath($GameDir).TrimEnd('\') -eq $probeDir) { throw 'Source must be the original game, not the test copy.' }
Assert-GameStopped $probeDir
if (-not (Test-Path -LiteralPath $probeDir)) { Copy-Item -LiteralPath $GameDir -Destination $probeDir -Recurse }
$settings = Join-Path $probeDir 'bh_Data\globalgamemanagers'
$byteEncoding = [Text.Encoding]::GetEncoding(28591)
$settingsText = $byteEncoding.GetString([IO.File]::ReadAllBytes($settings))
if (-not $settingsText.Contains('BMH Test Studio')) {
    if (-not $settingsText.Contains('Weather Factory') -or -not $settingsText.Contains('Book of Hours')) { throw 'Unknown Unity PlayerSettings layout.' }
    [IO.File]::WriteAllBytes($settings, $byteEncoding.GetBytes($settingsText.Replace('Weather Factory','BMH Test Studio').Replace('Book of Hours','BMH Test Copy')))
}
& $dotnet build (Join-Path $RepoDir 'tests\MemorySourceHighlights.RuntimeProbe') -c Release --nologo "-p:GameDir=$GameDir"
if ($LASTEXITCODE -ne 0) { throw 'Source probe build failed.' }
foreach ($name in @('winhttp.dll','doorstop_config.ini','.doorstop_version')) {
    $testLoader = Join-Path $probeDir $name
    if (Test-Path -LiteralPath $testLoader) { Remove-Item -LiteralPath $testLoader }
}
$testData = Join-Path (Split-Path $env:LOCALAPPDATA -Parent) 'LocalLow\BMH Test Studio\BMH Test Copy'
$testMods = Join-Path $testData 'mods'
if (-not $GhirbiDir) {
    $steamApps = Split-Path (Split-Path $GameDir -Parent) -Parent
    $workshop = Join-Path $steamApps 'workshop\content\1028310'
    $manifest = Get-ChildItem -LiteralPath $workshop -Recurse -Filter synopsis.json -File | Where-Object {
        (Get-Content -LiteralPath $_.FullName -Raw | ConvertFrom-Json).name -eq 'GHIRBI'
    } | Select-Object -First 1
    if ($manifest) { $GhirbiDir = $manifest.DirectoryName }
}
if (-not $GhirbiDir -or (Get-Content -LiteralPath (Join-Path $GhirbiDir 'synopsis.json') -Raw | ConvertFrom-Json).name -ne 'GHIRBI') { throw 'Official GHIRBI required.' }
$gatekeeper = Join-Path $testMods 'BMHProbeGatekeeper'
New-Item -ItemType Directory -Force -Path $gatekeeper | Out-Null
Copy-Item -LiteralPath (Join-Path $GhirbiDir 'synopsis.json') -Destination $gatekeeper -Force
& (Join-Path $PSScriptRoot 'install-memory-source-highlights.ps1') -GameDir $probeDir -ModsDir $testMods
$probeMod = Join-Path $testMods 'MemorySourceHighlightsProbe'
New-Item -ItemType Directory -Force -Path (Join-Path $probeMod 'dll') | Out-Null
$probeVersion = (Get-Content -LiteralPath (Join-Path $RepoDir 'packaging\memory-source-highlights\synopsis.json') -Raw | ConvertFrom-Json).version
@{name='Memory Source Highlights Probe';author='Development';version=$probeVersion;description='Private native source-highlight integration probe.'} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $probeMod 'synopsis.json') -Encoding utf8
Copy-Item -LiteralPath (Join-Path $RepoDir 'tests\MemorySourceHighlights.RuntimeProbe\bin\Release\net472\MemorySourceHighlightsProbe.dll') -Destination (Join-Path $probeMod 'dll') -Force
Copy-Item -LiteralPath (Join-Path $RepoDir 'src\MemorySourceHighlights\bin\Release\net472\0Harmony.dll') -Destination (Join-Path $probeMod 'dll') -Force
$enabledMods = @('BMHProbeGatekeeper','MemorySourceHighlightsNative','MemorySourceHighlightsProbe')
if ($WithBookMemoryHints) {
    if (-not (Test-Path -LiteralPath (Join-Path $testMods 'BookMemoryHintsNative\dll\BookMemoryHintsNative.dll'))) { throw 'Install the book-details mod into the isolated test profile first.' }
    $enabledMods = @('BMHProbeGatekeeper','BookMemoryHintsNative','MemorySourceHighlightsNative','MemorySourceHighlightsProbe')
}
foreach ($listFile in @('mods.txt','mods_order.txt')) {
    $enabledMods | Set-Content -LiteralPath (Join-Path $testData $listFile) -Encoding utf8
}
$resultFile = Join-Path $probeDir 'sources-probe-result.txt'
if (Test-Path -LiteralPath $resultFile) { Remove-Item -LiteralPath $resultFile }
$probe = Start-Process -FilePath (Join-Path $probeDir 'bh.exe') -WorkingDirectory $probeDir -WindowStyle Hidden -PassThru -ArgumentList @('-screen-fullscreen','0','-logFile',('"' + (Join-Path $probeDir 'unity-sources-probe.log') + '"'))
$timer = [Diagnostics.Stopwatch]::StartNew()
while (-not $probe.WaitForExit(1000)) {
    if ($timer.Elapsed.TotalSeconds -gt 180) { Stop-Process -Id $probe.Id; throw "Probe timed out: $resultFile" }
}
if (-not (Test-Path -LiteralPath $resultFile)) { throw 'Probe did not initialize. Check unity-sources-probe.log.' }
$result = Get-Content -LiteralPath $resultFile -Raw
Write-Output $result
if ($result -notmatch 'COMPLETE \d+ runtime checks' -or $result -match 'FAIL') { throw 'Source-highlight integration failed.' }
