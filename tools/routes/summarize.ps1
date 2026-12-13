param([Parameter(Mandatory)][string] $Folder)
$ErrorActionPreference='Stop'
$lines = Get-Content -LiteralPath (Join-Path $Folder 'frames.txt')
$rows = @(
    foreach ($line in $lines) {
        if ($line -notmatch '^MIN ([0-9]+) ') { throw 'Unexpected frame report.' }
        $r = @{ minute=[int]$Matches[1] }
        foreach ($field in ($line.Split(' ') | Select-Object -Skip 2)) {
            $name,$value = $field.Split('=')
            $r[$name] = [double]::Parse($value,[Globalization.CultureInfo]::InvariantCulture)
        }
        [pscustomobject]$r
    }
)
if (!$rows.Count -or $rows[-1].minute -ne $rows.Count) { throw 'Missing minutes in frame report.' }
# The unit of observation is a complete minute. Do not mix percentiles of
# different windows into an alleged percentile of the entire ride.
$sorted = @($rows.p95_ms | Sort-Object)
[pscustomobject]@{
    Minutes=$rows.Count
    Frames=($rows | Measure-Object frames -Sum).Sum
    SlowFramesOver33ms=($rows | Measure-Object over33 -Sum).Sum
    MinutesP95Within16_7ms=@($rows | Where-Object p95_ms -LE 16.7).Count
    MedianMinuteP95ms=($sorted[[math]::Floor(($rows.Count-1)/2)]+$sorted[[math]::Floor($rows.Count/2)])/2
    WorstMinuteP95ms=$sorted[-1]
    WorstFrameMs=($rows | Measure-Object max_ms -Maximum).Maximum
    MinimumScale=($rows | Measure-Object scale -Minimum).Minimum
    MaxGPUReportedMiB=($rows | Measure-Object video_MiB -Maximum).Maximum
    GodotStaticMiBStart=$rows[0].static_MiB
    GodotStaticMiBEnd=$rows[-1].static_MiB
    PeakDrawCallsAtMinuteMarks=($rows | Measure-Object calls -Maximum).Maximum
}
