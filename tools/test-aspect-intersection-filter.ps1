# Development-only: run the native UI against a private game copy and Unity profile.
[CmdletBinding()]
param([string]$GameDir = 'B:\SteamLibrary\steamapps\common\Book of Hours', [string]$GhirbiDir, [switch]$WithOtherMods)
. (Join-Path $PSScriptRoot 'Common.ps1')
Assert-Game $GameDir
$dotnet = Get-DotNet
$probeDir = [IO.Path]::GetFullPath((Join-Path $RepoDir '.tools\runtime-game'))
$workspacePrefix = [IO.Path]::GetFullPath($RepoDir).TrimEnd('\') + '\'
if (-not $probeDir.StartsWith($workspacePrefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Test destination escaped workspace.' }
if ([IO.Path]::GetFullPath($GameDir).TrimEnd('\') -eq $probeDir) { throw 'Source must be the original game, not the test copy.' }
Assert-GameStopped $probeDir
if (-not (Test-Path -LiteralPath $probeDir)) { Copy-Item -LiteralPath $GameDir -Destination $probeDir -Recurse }
# Same byte lengths preserve serialized-file offsets. Modify ONLY the private copy.
$settings = Join-Path $probeDir 'bh_Data\globalgamemanagers'
$byteEncoding = [Text.Encoding]::GetEncoding(28591)
$settingsText = $byteEncoding.GetString([IO.File]::ReadAllBytes($settings))
if (-not $settingsText.Contains('BMH Test Studio')) {
    if (-not $settingsText.Contains('Weather Factory') -or -not $settingsText.Contains('Book of Hours')) { throw 'Unknown Unity PlayerSettings layout.' }
    $settingsText = $settingsText.Replace('Weather Factory', 'BMH Test Studio').Replace('Book of Hours', 'BMH Test Copy')
    [IO.File]::WriteAllBytes($settings, $byteEncoding.GetBytes($settingsText))
}
& $dotnet build (Join-Path $RepoDir 'tests\AspectIntersectionFilter.RuntimeProbe') -c Release --nologo "-p:GameDir=$GameDir"
if ($LASTEXITCODE -ne 0) { throw 'Runtime probe build failed.' }
# No Doorstop/BepInEx is used by this test. Remove only known loader files from our copy.
foreach ($name in @('winhttp.dll', 'doorstop_config.ini', '.doorstop_version')) {
    $testLoaderFile = Join-Path $probeDir $name
    if (Test-Path -LiteralPath $testLoaderFile) { Remove-Item -LiteralPath $testLoaderFile }
}
$testDataDir = Join-Path (Split-Path $env:LOCALAPPDATA -Parent) 'LocalLow\BMH Test Studio\BMH Test Copy'
$testModsDir = Join-Path $testDataDir 'mods'
New-Item -ItemType Directory -Force -Path $testModsDir | Out-Null
if (-not $GhirbiDir) {
    $steamApps = Split-Path (Split-Path $GameDir -Parent) -Parent
    $appId = (Get-Content -LiteralPath (Join-Path $GameDir 'steam_appid.txt') -Raw).Trim()
    $workshop = Join-Path $steamApps "workshop\content\$appId"
    $manifest = Get-ChildItem -LiteralPath $workshop -Recurse -Filter synopsis.json -File | Where-Object {
        (Get-Content -LiteralPath $_.FullName -Raw | ConvertFrom-Json).name -eq 'GHIRBI'
    } | Select-Object -First 1
    if ($manifest) { $GhirbiDir = $manifest.DirectoryName }
}
if (-not $GhirbiDir) { throw 'Official GHIRBI is required. Install it first or pass -GhirbiDir.' }
$gatekeeperManifest = Join-Path $GhirbiDir 'synopsis.json'
if ((Get-Content -LiteralPath $gatekeeperManifest -Raw | ConvertFrom-Json).name -ne 'GHIRBI') { throw 'Not an official GHIRBI manifest.' }
# Use the actual installed gatekeeper; never synthesize one or patch the game's DLL gate.
$gatekeeperDir = Join-Path $testModsDir 'BMHProbeGatekeeper'
New-Item -ItemType Directory -Force -Path $gatekeeperDir | Out-Null
Copy-Item -LiteralPath $gatekeeperManifest -Destination $gatekeeperDir -Force
& (Join-Path $PSScriptRoot 'install-aspect-intersection-filter.ps1') -GameDir $probeDir -ModsDir $testModsDir
$probeModDir = Join-Path $testModsDir 'AspectIntersectionFilterProbe'
New-Item -ItemType Directory -Force -Path (Join-Path $probeModDir 'dll') | Out-Null
$probeVersion = (Get-Content -LiteralPath (Join-Path $RepoDir 'packaging\aspect-intersection-filter\synopsis.json') -Raw | ConvertFrom-Json).version
@{name='Aspect Intersection Filter Probe';author='Development';version=$probeVersion;description='Private native UI integration probe.'} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $probeModDir 'synopsis.json') -Encoding utf8
Copy-Item -LiteralPath (Join-Path $RepoDir 'tests\AspectIntersectionFilter.RuntimeProbe\bin\Release\net472\AspectIntersectionFilterProbe.dll') -Destination (Join-Path $probeModDir 'dll') -Force
Copy-Item -LiteralPath (Join-Path $RepoDir 'src\AspectIntersectionFilter\bin\Release\net472\0Harmony.dll') -Destination (Join-Path $probeModDir 'dll') -Force
$enabled = @('BMHProbeGatekeeper','AspectIntersectionFilterNative','AspectIntersectionFilterProbe')
if ($WithOtherMods) {
    foreach ($other in @('BookMemoryHintsNative','MemorySourceHighlightsNative')) {
        if (-not (Test-Path -LiteralPath (Join-Path $testModsDir ($other + '\dll\' + $other + '.dll')))) { throw "Install $other into the isolated profile before -WithOtherMods." }
        $enabled += $other
    }
}
$enabled | Set-Content -LiteralPath (Join-Path $testDataDir 'mods.txt') -Encoding utf8
$enabled | Set-Content -LiteralPath (Join-Path $testDataDir 'mods_order.txt') -Encoding utf8
$resultFile = Join-Path $probeDir 'aspect-filter-result.txt'
if (Test-Path -LiteralPath $resultFile) { Remove-Item -LiteralPath $resultFile }
$probe = Start-Process -FilePath (Join-Path $probeDir 'bh.exe') -WorkingDirectory $probeDir -WindowStyle Hidden -PassThru -ArgumentList @('-screen-fullscreen', '0', '-logFile', "`"$(Join-Path $probeDir 'unity-aspect-filter.log')`"")
$timer = [Diagnostics.Stopwatch]::StartNew()
while (-not $probe.WaitForExit(1000)) {
    if ($timer.Elapsed.TotalSeconds -gt 180) {
        # Kill only the process started above, never other Book of Hours instances.
        Stop-Process -Id $probe.Id
        throw "Runtime probe timed out. See $resultFile"
    }
}
$result = Get-Content -LiteralPath $resultFile -Raw
Write-Output $result
if ($result -notmatch 'COMPLETE \d+ runtime checks' -or $result -match 'FAIL') { throw 'Runtime UI validation failed.' }
$unityLog = Get-Content -LiteralPath (Join-Path $probeDir 'unity-aspect-filter.log') -Raw
if ($unityLog -match 'BepInEx .* - bh|Chainloader started') { throw 'BepInEx unexpectedly loaded during native test.' }
if ($unityLog -match '\[Aspect Intersection Filter\].*(Disabled:|failed;)') { throw 'Production filter logged a failure.' }
if ($WithOtherMods) {
    foreach ($other in @('BookMemoryHintsNative','MemorySourceHighlightsNative')) {
        if ($unityLog -notmatch ('Successfully invoked Initialise\(\) on a type named ' + $other)) { throw "$other did not initialise in coexistence test." }
    }
    Write-Host 'Coexistence: both other native mods initialised successfully.'
}
Write-Host "Screenshot: $(Join-Path $probeDir 'aspect-filter-preview-zh.png')"
