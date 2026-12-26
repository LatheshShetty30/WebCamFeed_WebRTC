# Runs the sender and the PCVR viewer on this PC and prints the measured latency.
# Build both first (Tools > WebCam Stream). No headset is needed.
# The figure covers encoding, network and decoding, not camera capture or the display.
param([int]$Seconds = 60)

$root = Split-Path $PSScriptRoot
$sender = Join-Path $root 'Builds\Sender\WebcamSender.exe'
$viewer = Join-Path $root 'Builds\PCVR\WebcamViewer.exe'
foreach ($exe in $sender, $viewer) { if (-not (Test-Path $exe)) { throw "Not built: $exe" } }

$log = Join-Path $env:TEMP 'webcam-latency-viewer.log'
if (Test-Path $log) { Remove-Item $log }

$running = @()
try {
    $running += Start-Process $sender -ArgumentList '-measureLatency' -PassThru
    Start-Sleep 5
    $running += Start-Process $viewer -ArgumentList '-measureLatency', '-logFile', "`"$log`"" -PassThru
    Start-Sleep $Seconds
}
finally {
    $running | Where-Object { -not $_.HasExited } | Stop-Process -Force
}

$found = @(Select-String -Path $log -Pattern 'latency ms median: (\d+), p95: (\d+), min: (\d+), max: (\d+), samples: (\d+)')
# The first report is dropped: the bitrate is still ramping up.
if ($found.Count -gt 1) { $found = $found[1..($found.Count - 1)] }
if ($found.Count -eq 0) { throw "No latency samples. See $log" }

$rows = $found | ForEach-Object { , ([int[]]$_.Matches[0].Groups[1..5].Value) }
$medians = @($rows | ForEach-Object { $_[0] } | Sort-Object)
"Median latency : $($medians[[int][math]::Floor($medians.Count / 2)]) ms"
"Worst p95      : $(($rows | ForEach-Object { $_[1] } | Measure-Object -Maximum).Maximum) ms"
"Range          : $(($rows | ForEach-Object { $_[2] } | Measure-Object -Minimum).Minimum) - $(($rows | ForEach-Object { $_[3] } | Measure-Object -Maximum).Maximum) ms"
"Frames sampled : $(($rows | ForEach-Object { $_[4] } | Measure-Object -Sum).Sum)"
"Log            : $log"
