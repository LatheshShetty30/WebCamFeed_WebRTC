# Measures the delay of each stage and adds one row per run to docs\latency-results.csv.
# Build first (Tools > WebCam Stream).
#   This PC only:  measure-latency.ps1
#   Quest:         measure-latency.ps1 -Quest -Condition 5ghz -Seconds 120
# -Quest needs the headset on USB (for adb) and an APK built with Measure Latency ticked.
# Add -Install to put that APK on the headset first.
# Camera capture and the display are not included.
param(
    [int]$Seconds = 60,
    [string]$Condition = 'this-pc',
    [switch]$Quest,
    [switch]$Install
)

$root = Split-Path $PSScriptRoot
$sender = Join-Path $root 'Builds\Sender\WebcamSender.exe'
$viewer = Join-Path $root 'Builds\PCVR\WebcamViewer.exe'
$apk = Join-Path $root 'Builds\Quest\WebcamViewer.apk'
$package = 'org.webcamstream.viewer'
$needed = if ($Quest) { $sender, $apk } else { $sender, $viewer }
foreach ($file in $needed) { if (-not (Test-Path $file)) { throw "Not built: $file" } }

$logs = Join-Path $root 'Logs\latency'
New-Item -ItemType Directory -Force $logs | Out-Null
$name = '{0}-{1:yyyyMMdd-HHmmss}' -f $Condition, (Get-Date)
$senderLog = Join-Path $logs "$name-sender.log"
$viewerLog = Join-Path $logs "$name-viewer.log"

# The Wi-Fi this PC is on. Over loopback it plays no part.
$wifi = @(netsh wlan show interfaces)
function Get-WifiField($field) {
    foreach ($line in $wifi) { if ($line -match "^\s*$field\s*:\s*(.+?)\s*$") { return $Matches[1] } }
}

$run = [ordered]@{
    time = Get-Date -Format 's'; condition = $Condition; viewer = if ($Quest) { 'Quest' } else { 'this PC' }
    band = ''; radio = ''; channel = ''; signal = ''; headset_mhz = ''
}
if ($Quest) {
    $run.band = Get-WifiField 'Band'; $run.radio = Get-WifiField 'Radio type'
    $run.channel = Get-WifiField 'Channel'; $run.signal = Get-WifiField 'Signal'

    $adb = (Get-Command adb -ErrorAction SilentlyContinue).Source
    if (-not $adb) {
        $adb = Get-ChildItem 'C:\Program Files\Unity\Hub\Editor\*\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe' |
            Select-Object -First 1 -ExpandProperty FullName
    }
    if (-not $adb) { throw 'adb not found.' }
    if ((& $adb get-state) -ne 'device') { throw 'No headset. Connect it by USB and accept the debugging prompt.' }
    if ($Install) { & $adb install -r $apk; if ($LASTEXITCODE -ne 0) { throw 'Install failed.' } }

    if ((& $adb shell cmd wifi status) -join "`n" -match 'Frequency: (\d+)\s*MHz') { $run.headset_mhz = $Matches[1] }
    # The network name is shown but not saved: the results file is meant to be shared.
    "PC Wi-Fi: $(Get-WifiField 'SSID'), $($run.band). Headset: $($run.headset_mhz) MHz."
}

$running = @()
try {
    $running += Start-Process $sender -ArgumentList '-measureLatency', '-logFile', "`"$senderLog`"" -PassThru
    Start-Sleep 5
    if ($Quest) {
        & $adb shell am force-stop $package
        & $adb logcat -G 16M # the default is too small to hold a whole run
        & $adb logcat -c
        & $adb shell monkey -p $package 1 | Out-Null
    }
    else {
        $running += Start-Process $viewer -ArgumentList '-measureLatency', '-logFile', "`"$viewerLog`"" -PassThru
    }
    Start-Sleep $Seconds
    if ($Quest) {
        & $adb logcat -d -s Unity | Set-Content $viewerLog -Encoding utf8
        & $adb shell am force-stop $package
    }
}
finally {
    $running | Where-Object { -not $_.HasExited } | Stop-Process -Force
}

# The first report of each log is dropped: the bitrate is still ramping up.
function Get-Reports($log, $pattern) {
    $found = @(Select-String -Path $log -Pattern $pattern | ForEach-Object { $_.Line })
    if ($found.Count -gt 1) { $found = $found[1..($found.Count - 1)] }
    , $found
}

function Get-Mean($lines, $label) {
    $values = @($lines | ForEach-Object { if ($_ -match ", $label`: ([\d.]+)") { [double]$Matches[1] } })
    if ($values.Count) { [math]::Round(($values | Measure-Object -Average).Average, 1) }
}

$viewed = Get-Reports $viewerLog 'latency ms median:'
if ($viewed.Count -eq 0) { throw "No latency samples. See $viewerLog" }
$sent = Get-Reports $senderLog 'sender stages'

$medians = @($viewed | ForEach-Object { if ($_ -match 'latency ms median: (\d+)') { [int]$Matches[1] } } | Sort-Object)
$run.total_ms = $medians[[int][math]::Floor($medians.Count / 2)]
$run.worst_p95_ms = ($viewed | ForEach-Object { if ($_ -match 'p95: (\d+)') { [int]$Matches[1] } } | Measure-Object -Maximum).Maximum
$run.camera_fps = Get-Mean $sent 'camera fps'
$run.video_fps = Get-Mean $viewed 'video fps'
$run.encode_ms = Get-Mean $sent 'encode ms'
$run.send_queue_ms = Get-Mean $sent 'send queue ms'
$rtt = Get-Mean $viewed 'network rtt ms'
$run.network_rtt_ms = $rtt
$run.network_ms = if ($null -ne $rtt) { [math]::Round($rtt / 2, 1) }
$received = Get-Mean $viewed 'receive to decoded ms'
$run.decode_ms = Get-Mean $viewed 'decode ms'
$run.receive_buffer_ms = if ($null -ne $received -and $null -ne $run.decode_ms) { [math]::Round($received - $run.decode_ms, 1) }
$run.jitter_buffer_ms = Get-Mean $viewed 'jitter buffer ms'
$run.jitter_ms = Get-Mean $viewed 'jitter ms'
$parts = $run.encode_ms, $run.send_queue_ms, $run.network_ms, $run.receive_buffer_ms, $run.decode_ms
$run.other_ms = if ($parts -notcontains $null) { [math]::Round($run.total_ms - ($parts | Measure-Object -Sum).Sum, 1) }
# The counter is a running total, so the last report holds the figure for the run.
$run.packets_lost = if ($viewed[-1] -match 'packets lost: (-?\d+)') { [int]$Matches[1] }

$results = Join-Path $root 'docs\latency-results.csv'
[pscustomobject]$run | Export-Csv $results -Append -NoTypeInformation -Encoding utf8

[pscustomobject]$run | Format-List
"Added to $results"
"Logs: $logs\$name-*.log"
