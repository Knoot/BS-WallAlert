#requires -Version 7.0
[CmdletBinding()]
param(
    [string]$MapsRoot
)

$ErrorActionPreference = 'Stop'
$source = Get-Content -LiteralPath (Join-Path $PSScriptRoot '../WallAlert/Services/WallAnalyzer.cs') -Raw
$bridge = @'
public class ObstacleData
{
    public int width, height, lineLayer, lineIndex;
    public float beat, endBeat, duration;
}

public static class WallAnalyzerTestBridge
{
    public static int Count(string json)
    {
        return WallAlert.Services.WallAnalyzer.AnalyzeCrouchWalls(json, 120).SquatCount;
    }

    public static bool Runtime(int layer, int height)
    {
        return WallAlert.Services.WallAnalyzer.IsCrouchWall(new ObstacleData
        {
            width = 4, height = height, lineLayer = layer
        });
    }

    public static bool RuntimeCoverage(int layer, int height)
    {
        return WallAlert.Services.WallAnalyzer.ApplyLaneCoverage(
            new[] { float.MinValue, float.MinValue, float.MinValue, float.MinValue },
            new ObstacleData
            {
                lineIndex = 0, width = 4, height = height, lineLayer = layer,
                beat = 10, endBeat = 11, duration = 1
            });
    }
}
'@

if ('WallAnalyzerTestBridge' -as [type]) { throw 'Run tests in a fresh pwsh process.' }
$references = @((Get-ChildItem -LiteralPath (Join-Path $PSHOME 'ref') -Filter '*.dll').FullName)
$references += [Newtonsoft.Json.Linq.JObject].Assembly.Location
Add-Type -TypeDefinition ($source + $bridge) -ReferencedAssemblies $references -CompilerOptions '/nowarn:1701'

$script:checks = 0
function Assert-Equal($Actual, $Expected, [string]$Name) {
    if ($Actual -ne $Expected) { throw "$Name`: expected $Expected, got $Actual" }
    $script:checks++
}

$cases = @(
    @{ Name = 'Overhead y5'; Y = 5; H = 2; Expected = 0 },
    @{ Name = 'Above playable rows'; Y = 3; H = 3; Expected = 0 },
    @{ Name = 'Raised beyond field'; Y = 100; H = 3; Expected = 0 },
    @{ Name = 'Standard crouch'; Y = 2; H = 3; Expected = 1 },
    @{ Name = 'Thin top wall'; Y = 2; H = 1; Expected = 1 },
    @{ Name = 'Middle and top'; Y = 1; H = 2; Expected = 1 },
    @{ Name = 'Middle only'; Y = 1; H = 1; Expected = 0 },
    @{ Name = 'Low wall'; Y = 0; H = 2; Expected = 0 },
    @{ Name = 'Tall base wall'; Y = 0; H = 5; Expected = 0 }
)
foreach ($case in $cases) {
    $wall = @{ b = 10; x = 0; y = $case.Y; d = 1; w = 4; h = $case.H }
    $v3 = @{ version = '3.3.0'; obstacles = @($wall) } | ConvertTo-Json -Depth 5 -Compress
    $v4 = @{ version = '4.1.0'; obstacles = @(@{ b = 10; i = 0 }); obstaclesData = @(@{ x = 0; y = $case.Y; d = 1; w = 4; h = $case.H }) } | ConvertTo-Json -Depth 5 -Compress
    Assert-Equal ([WallAnalyzerTestBridge]::Count($v3)) $case.Expected "$($case.Name) v3"
    Assert-Equal ([WallAnalyzerTestBridge]::Count($v4)) $case.Expected "$($case.Name) v4"
    $headCovered = $case.Y -le 2 -and ($case.Y + $case.H) -gt 2
    Assert-Equal ([WallAnalyzerTestBridge]::Runtime($case.Y, $case.H)) $headCovered "$($case.Name) runtime filter"
    Assert-Equal ([WallAnalyzerTestBridge]::RuntimeCoverage($case.Y, $case.H)) $headCovered "$($case.Name) runtime coverage"
}

$jumpWall = '{"version":"3.3.0","obstacles":[{"b":92.25,"x":0,"y":5,"d":0.039,"w":4,"h":2,"customData":{"coordinates":[-2,2.8],"size":[4,2.2]}}]}'
Assert-Equal ([WallAnalyzerTestBridge]::Count($jumpWall)) 0 'JUMP overhead regression'
$sideWall = '{"version":"3.3.0","obstacles":[{"b":10,"x":0,"y":2,"d":1,"w":2,"h":3}]}'
Assert-Equal ([WallAnalyzerTestBridge]::Count($sideWall)) 0 'One center lane free'
$composite = '{"version":"3.3.0","obstacles":[{"b":10,"x":0,"y":0,"d":1,"w":2,"h":5},{"b":10,"x":2,"y":2,"d":1,"w":2,"h":3}]}'
Assert-Equal ([WallAnalyzerTestBridge]::Count($composite)) 1 'Tall side wall with upper counterpart'
$v2 = '{"_version":"2.2.0","_obstacles":[{"_time":10,"_lineIndex":0,"_type":1,"_duration":1,"_width":4}]}'
Assert-Equal ([WallAnalyzerTestBridge]::Count($v2)) 1 'v2 crouch preserved'
$paradiseParts = @(
    @{ b = 84.5; x = 0; y = 2; d = 0.25; w = 4; h = 3 },
    @{ b = 212.5; x = 0; y = 2; d = 0.25; w = 4; h = 3 },
    @{ b = 260.25; x = 0; y = 2; d = 0.25; w = 4; h = 3 },
    @{ b = 292.5; x = 2; y = 0; d = 0.5; w = 2; h = 5 },
    @{ b = 292.75; x = 0; y = 2; d = 0.25; w = 2; h = 3 },
    @{ b = 294; x = 0; y = 0; d = 0.5; w = 2; h = 5 },
    @{ b = 294.25; x = 2; y = 2; d = 0.25; w = 2; h = 3 },
    @{ b = 328; x = 1; y = 2; d = 0.25; w = 2; h = 3 }
)
foreach ($beat in @(162.5, 162.75, 163, 163.25, 163.5, 163.75)) {
    $paradiseParts += @{ b = $beat; x = 1; y = 2; d = 0.25; w = 3; h = 3 }
}
$paradiseJson = @{ version = '3.3.0'; obstacles = $paradiseParts } | ConvertTo-Json -Depth 5 -Compress
Assert-Equal ([WallAnalyzerTestBridge]::Count($paradiseJson)) 7 'Paradise representative sequence and composites'

if ($MapsRoot) {
    $fixtures = @(
        @('4af66 (JUMP - meoaww)', 'HardStandard.dat', 22),
        @('4af66 (JUMP - meoaww)', 'ExpertStandard.dat', 24),
        @('4af66 (JUMP - meoaww)', 'ExpertPlusStandard.dat', 30),
        @('4af66 (JUMP - meoaww)', 'ExpertPlusLawless.dat', 30),
        @('52e20 (Ballad of the Wind Fish - The Lunar Carver)', 'ExpertPlusStandard.dat', 0),
        @('11f5f (Constance - ExistenceExpire)', 'ExpertStandard.dat', 0),
        @('1783b (Infected - ExistenceExpire)', 'ExpertStandard.dat', 0),
        @('3a4f9 (Paradise (R3HAB Remix) - Oskar)', 'ExpertStandard.dat', 7),
        @('2ea67 (Bad Intentions [v3 Fitbeat] - Scarladore)', 'HardStandard.dat', 24),
        @('2ea67 (Bad Intentions [v3 Fitbeat] - Scarladore)', 'ExpertStandard.dat', 31),
        @('2ea67 (Bad Intentions [v3 Fitbeat] - Scarladore)', 'ExpertPlusStandard.dat', 35),
        @('4f601 ([FITBEAT] Ride - Dark_Waffle)', 'ExpertPlusStandard.dat', 22),
        @('2d061 (Industry Baby - RateGyro)', 'ExpertStandard.dat', 33),
        @('2d061 (Industry Baby - RateGyro)', 'ExpertPlusStandard.dat', 33)
    )
    foreach ($fixture in $fixtures) {
        $path = Join-Path (Join-Path $MapsRoot $fixture[0]) $fixture[1]
        if (-not (Test-Path -LiteralPath $path)) {
            Write-Warning "Fixture unavailable, skipped: $path"
            continue
        }
        $count = [WallAnalyzerTestBridge]::Count((Get-Content -LiteralPath $path -Raw))
        Assert-Equal $count $fixture[2] "$($fixture[0]) / $($fixture[1])"
        Write-Output "$($fixture[0]) / $($fixture[1]): $count"
    }
}
Write-Output "Passed $script:checks checks. Runtime checks use an ObstacleData stub, not a running game."
