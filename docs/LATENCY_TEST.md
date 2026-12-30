# Latency test: user manual

Measures how long a frame takes to get from the sender to the viewer. The sender stamps its clock into each frame as a strip of black and white blocks, and the viewer reads it from the decoded picture.

It covers encoding, networking and decoding. It does **not** include camera capture or the display, so the delay a person sees is higher. To measure that, use [the camera-to-screen method](#camera-to-screen-by-hand).

## Before you start

You need:

- A Windows PC with a webcam.
- Unity 6000.3 (developed with 6000.3.17f1).
- This project set up as in the [README](../README.md#1-set-up-the-project). The script is only in a cloned copy of the repository, not in the package alone.
- For a Quest: the Android modules listed in the [README](../README.md#requirements) and developer mode on the headset.

On first use, open **Tools > WebCam Stream** once. This creates your settings and pairing key.

## Which method

| Method | Needs | Measures |
|---|---|---|
| [Test scene](#test-scene) | Unity editor, webcam | One PC, quickest |
| [Script](#script) | Both Windows builds, webcam | One PC, with a summary |
| [Standalone Quest](#standalone-quest-over-wi-fi) | Quest, both builds | Over Wi-Fi |
| [Comparing networks](#comparing-networks) | Quest, both builds | Each stage, on several networks |
| [By hand](#camera-to-screen-by-hand) | A phone with a stopwatch | What a person sees |

## Test scene

1. Close any running sender or viewer, as they use the same network ports.
2. Open **Tools > WebCam Stream** and press **Create Latency Test Scene**. This creates and opens `Assets/WebcamStream/Scenes/LatencyTest.unity`.
3. Press **Play**.

The scene runs a sender and a viewer together and turns measurement on by itself. You see the camera picture, and the latest result along the bottom of the Game view. The Console has the same figures every five seconds. No headset is needed.

Ignore the first one or two results while the bitrate ramps up. The editor adds its own load, so use the builds for figures you want to quote.

## Script

Build the PC sender and PCVR viewer from **Tools > WebCam Stream**, then run this from the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File tools\measure-latency.ps1
```

It runs both apps for 60 seconds, closes them, prints a summary with the delay of [each stage](#delay-by-stage) and adds a row to `docs/latency-results.csv`. Use `-Seconds 120` for a longer run. The first five-second report is left out.

## Standalone Quest over Wi-Fi

For measured figures, see the [latency report](LATENCY_REPORT.md).

1. In **Tools > WebCam Stream**, tick **Measure Latency**.
2. Rebuild the sender and the Quest viewer, then install the APK.
3. Run both and read the log with `adb logcat -s Unity`. Look for `latency ms median`. If `adb` is not found, Unity has a copy under `Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools` in its install folder.
4. Untick **Measure Latency** and rebuild when finished.

The viewer syncs its clock with the sender, so the two devices do not need matching clocks.

## Delay by stage

| Column | Stage |
|---|---|
| `encode_ms` | Compressing a frame on the sender |
| `send_queue_ms` | Waiting on the sender to be sent |
| `network_ms` | Half the network round trip |
| `receive_buffer_ms` | From the first packet of a frame arriving to decoding starting |
| `decode_ms` | Decompressing on the viewer |
| `other_ms` | `total_ms` minus the stages above: mostly waiting between steps |
| `total_ms` | Clock stamp on the sender to the picture on the viewer |

The stages are averages from the WebRTC statistics and `total_ms` is a median, so treat `other_ms` as approximate. Camera capture and the display are not in any of them.

## Comparing networks

Run the same test on a phone hotspot, a 2.4 GHz network and a 5 GHz network.

1. In **Tools > WebCam Stream**, tick **Measure Latency** and build the sender and the Quest viewer.
2. Put the PC and the headset on the same network. If a router uses one name for both bands, give each band its own name, or the two devices may pick different bands.
3. Connect the headset by USB. USB only installs the app and reads its log. The video goes over Wi-Fi.
4. Run from the repository root, with `hotspot`, `2.4ghz` or `5ghz` as the condition:

```powershell
powershell -ExecutionPolicy Bypass -File tools\measure-latency.ps1 -Quest -Install -Condition 2.4ghz -Seconds 120
```

`-Install` is only needed the first time after a build. Each run adds a row to `docs/latency-results.csv`, with the Wi-Fi band, channel and signal. The network name is left out.

To compare fairly, run each condition three times and keep everything else the same: distance to the router or phone, lighting, camera view and whether the headset is worn. Check `camera_fps`: a camera that slows down in dim light changes the delay whatever the network.

## Camera capture, by hand

The apps cannot see how long the camera takes to deliver a frame. It does not depend on the network, so measure it once.

1. Show a millisecond stopwatch on a phone and point the webcam at it.
2. Hold the phone next to the preview in the sender window.
3. Photograph both in one shot and subtract the time in the preview from the time on the phone.
4. Repeat about 10 times and take the average.

The figure also includes the delay of the PC screen.

## Camera to screen, by hand

1. Show a millisecond stopwatch on a phone and point the webcam at it.
2. Put the received picture next to the phone: the PCVR viewer window, or the headset view cast to a screen. Casting adds its own delay.
3. Photograph both in one shot and subtract the time in the received picture from the time on the phone.
4. Repeat about 10 times and take the average.

## Reading the result

| Field | Meaning |
|---|---|
| `median` | The typical delay. Quote this one. |
| `p95` | 95% of frames arrived within this time |
| `min`, `max` | Fastest and slowest frame |
| `samples` | Frames measured in the last five seconds |
| `clock sync round trip ms` | Time for the clock exchange. A large value means a less accurate result. |

`latency: no samples` means the viewer could not read the stamp. Check that measurement is on in both apps.

## Troubleshooting

| Problem | What to do |
|---|---|
| `Network port unavailable` | Another sender is running. Close it and try again. |
| `No webcam found` or a black picture | Close other apps that use the camera, and allow camera access for desktop apps in Windows privacy settings. |
| Stays on `Looking for the sender...` | Check the sender is running. Over Wi-Fi, check both devices are on the same network and see [Windows firewall](../README.md#windows-firewall). |
| `latency: no samples` | The viewer could not read the stamp. Check that measurement is on in both apps and rebuild both. |
| The bottom line stays on `Measuring` | Check the Console for `[WebcamStream]` messages. |
| The script stops with `Not built` | Build the PC sender and PCVR viewer first. |
| The script stops with `No latency samples` | Open the log file named in the message. |

## Recording a result

Add the date, devices, network, method and median to [TESTING.md](TESTING.md).
