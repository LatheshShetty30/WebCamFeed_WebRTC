# Latency report: Quest 3S over a 5 GHz router, 30 December 2026

## Result

- **About 185-195 ms** typical delay while video ran at 25-30 fps.
- **About 255 ms** when the frame rate fell to 10-23 fps, which happened in the second half of run 2.

This covers encoding, Wi-Fi and decoding. It does **not** include camera capture or the headset display, so the delay a person sees is higher.

## Setup

| Item | Value |
|---|---|
| Sender | Windows 11 laptop (NVIDIA RTX 3050 Laptop GPU), built sender app, laptop webcam |
| Viewer | Meta Quest 3S, standalone APK |
| Network | Both on the same 5 GHz Wi-Fi 6 router (5200 MHz) |
| Signal | Laptop 85% (-48 dBm), headset -38 dBm |
| Video | 1280x720, 30 fps target, 8 Mbps maximum |
| Code | Commit `54f8f93`, built with Unity 6000.3.17f1 and **Measure Latency** on |

The headset was on USB to install the app and read its log. The video went over Wi-Fi.

## Method

The sender stamps its clock into each frame and the viewer reads it from the decoded picture. The viewer logs a summary every five seconds. Each run lasted 120 seconds from app launch, and the first summary of each run is left out, as in `tools/measure-latency.ps1`. The median of a run is the median of its five-second medians.

## Runs

| | Run 1 | Run 2 |
|---|---|---|
| Video measured | 45 s | 110 s |
| Headset | Worn | Set down, screen out of view |
| Video frame rate | 26-30 fps | 10-30 fps |
| **Median latency** | **184 ms** | **235 ms** |
| Worst 5-second p95 | 245 ms | 598 ms |
| Range | 130-416 ms | 130-1215 ms |
| Frames sampled | 594 | 1335 |
| Packets lost | 0 | 0, then 53 in the last interval |
| Frames dropped | 0 | 0 |
| Clock sync round trip | 13 ms | 13 ms |

Run 1 was cut short: the sender was closed part way through, not by the test, and the headset app was closed shortly after. In run 1 the sender also took about 20 s to be found. Run 2 ran to the end and connected at once.

## Frame rate and latency

| Five-second intervals | Run 1 median | Run 2 median |
|---|---|---|
| 25 fps or more | 184 ms (8 intervals) | 195 ms (8 intervals) |
| Below 25 fps | none | 257 ms (13 intervals) |

The cause of the slowdown was **not tested**. Packet loss stayed at zero until the last interval, so lost packets do not explain it. The sender sends a new picture only when the webcam delivers one, so a webcam slowing down, for example in dim light, is one possibility.

## Compared with earlier tests

| Test (26 December) | Figure | Comparable? |
|---|---|---|
| Sender and PCVR viewer on one laptop | 153 ms median | Partly: no Wi-Fi, and the laptop decoded instead of the headset |
| Quest 3S over an Android phone's Wi-Fi | "Under 2 seconds" | No: an informal observation, not a measurement |

These results do not show how much faster the router is than the phone's Wi-Fi.

## Setup note: Windows firewall

The existing firewall rule for the sender covered only **Public** networks, and Windows treats this router as **Private**. The rule was extended to both before testing. See [Windows firewall](../README.md#windows-firewall).

## Not covered

- Camera-to-screen delay, as a person sees it ([how to measure it](LATENCY_TEST.md#camera-to-screen-by-hand))
- Runs longer than two minutes, weak signal, or a busy network

## Five-second intervals

Time is seconds from the first summary. The first row of each run is not used in the figures above.

### Run 1

| Time (s) | Video fps | Median (ms) | p95 (ms) | Max (ms) | Samples | Packets lost |
|---|---|---|---|---|---|---|
| 0 | 23 | 147 | 178 | 193 | 55 | 0 |
| 5 | 30 | 160 | 190 | 196 | 75 | 0 |
| 10 | 26 | 214 | 245 | 416 | 69 | 0 |
| 15 | 29 | 202 | 226 | 232 | 75 | 0 |
| 20 | 30 | 187 | 206 | 220 | 75 | 0 |
| 25 | 30 | 182 | 204 | 210 | 76 | 0 |
| 30 | 30 | 178 | 198 | 210 | 76 | 0 |
| 35 | 29 | 176 | 203 | 208 | 75 | 0 |
| 40 | 27 | 184 | 215 | 238 | 73 | 0 |

### Run 2

| Time (s) | Video fps | Median (ms) | p95 (ms) | Max (ms) | Samples | Packets lost |
|---|---|---|---|---|---|---|
| 0 | 25 | 153 | 194 | 211 | 61 | 0 |
| 5 | 30 | 165 | 185 | 200 | 72 | 0 |
| 10 | 26 | 169 | 204 | 243 | 71 | 0 |
| 15 | 26 | 218 | 244 | 262 | 71 | 0 |
| 20 | 29 | 223 | 245 | 257 | 74 | 0 |
| 25 | 28 | 208 | 229 | 300 | 69 | 0 |
| 30 | 28 | 195 | 229 | 243 | 72 | 0 |
| 35 | 29 | 190 | 218 | 280 | 72 | 0 |
| 40 | 26 | 192 | 225 | 251 | 74 | 0 |
| 45 | 18 | 204 | 247 | 268 | 62 | 0 |
| 50 | 16 | 199 | 257 | 1083 | 55 | 0 |
| 55 | 12 | 235 | 336 | 527 | 50 | 0 |
| 60 | 14 | 250 | 336 | 496 | 54 | 0 |
| 65 | 12 | 250 | 303 | 1215 | 45 | 0 |
| 70 | 19 | 257 | 297 | 336 | 69 | 0 |
| 75 | 23 | 257 | 291 | 301 | 72 | 0 |
| 80 | 20 | 253 | 294 | 529 | 66 | 0 |
| 85 | 10 | 263 | 598 | 1009 | 42 | 0 |
| 90 | 16 | 263 | 300 | 341 | 63 | 0 |
| 95 | 17 | 262 | 301 | 356 | 64 | 0 |
| 100 | 20 | 271 | 307 | 409 | 73 | 0 |
| 105 | 13 | 270 | 531 | 654 | 45 | 53 |
