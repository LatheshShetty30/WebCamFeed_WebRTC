# Latency report: Quest 3S, 30 December 2026

Two sets of tests from the same day: a [comparison of three networks](#three-networks-stage-by-stage), and an [earlier test on a 5 GHz router](#earlier-test-5-ghz-router).

## Three networks, stage by stage

### Result

- **Typical delay was 237-258 ms** on all three networks. No network was clearly faster: runs on the same network differed by up to 96 ms.
- **The viewer's receive buffer was the largest stage**, about 110-145 ms. On every network, the runs with the larger buffer had the higher total.
- **The network itself added 6-7 ms** (half the round trip).
- **The phone hotspot lost 41-121 packets a run**, the router at most one. Its typical delay was still no higher.

| Stage (ms, median of 3 runs) | Phone hotspot, 5 GHz | Router, 2.4 GHz | Router, 5 GHz |
|---|---|---|---|
| Receive buffer | 112 | 143 | 133 |
| Encoding | 32 | 24 | 29 |
| Waiting to be sent | 19 | 20 | 17 |
| Network | 6 | 7 | 7 |
| Decoding | 11 | 8 | 10 |
| Not accounted for | 54 | 45 | 45 |
| **Total** | **237** | **246** | **258** |

Each row is a median of its own, so the rows do not add up exactly to the total. "Not accounted for" is mostly waiting between steps. Camera capture and the headset display are **not** measured, so the delay a person sees is higher.

A run with the viewer on the sender's own PC, so with no Wi-Fi, also had a receive buffer of 144 ms. The buffering therefore does not come only from the wireless link.

### Runs

| Network | Run | Total (ms) | Worst 5-second p95 (ms) | Receive buffer (ms) | Camera fps | Packets lost |
|---|---|---|---|---|---|---|
| Hotspot | 1 | 267 | 501 | 132 | 7.5 | 48 |
| Hotspot | 2 | 237 | 845 | 112 | 7.7 | 121 |
| Hotspot | 3 | 195 | 256 | 92 | 7.7 | 41 |
| 2.4 GHz | 1 | 246 | 339 | 143 | 9.8 | 0 |
| 2.4 GHz | 2 | 287 | 372 | 184 | 9.2 | 1 |
| 2.4 GHz | 3 | 191 | 297 | 94 | 7.7 | 0 |
| 5 GHz | 1 | 260 | 920 | 164 | 9.0 | 0 |
| 5 GHz | 2 | 258 | 327 | 133 | 7.7 | 0 |
| 5 GHz | 3 | 187 | 355 | 82 | 7.6 | 0 |

All columns for each run are in [latency-results.csv](latency-results.csv).

### Networks

| Network | Wi-Fi standard | Channel | Laptop signal |
|---|---|---|---|
| Phone hotspot | 802.11ax | 161 | 93% |
| Router, 2.4 GHz | 802.11n | 6 | 87% |
| Router, 5 GHz | 802.11ac | 149 | 83% |

Sender, headset and video settings are as in the [earlier test](#setup), with the code now also logging each stage. The headset was on USB. Each network had three runs of 120 seconds, one after another, using `tools/measure-latency.ps1`. The total of a run is the median of its five-second medians, and the stages are averages. The first five-second report is left out.

### What differed besides the network

- The webcam delivered only 7.5-9.8 frames per second. The sender repeats the last picture to keep the video near 30 fps.
- The encoder (libvpx, in software) reported being CPU-limited in 21 of 67 five-second reports on 2.4 GHz, 49 of 70 on 5 GHz and 47 of 68 on the hotspot.
- The 2.4 GHz runs started at 20:42, the 5 GHz runs at 21:38 and the hotspot runs at 22:11.

### Setup note: finding the sender

On the 5 GHz router and on the phone hotspot the headset did not find the sender automatically, although it could connect to the laptop directly. On 2.4 GHz it did. The cause was **not tested**. For those six runs the viewer was built with **Sender Address** set to the laptop's address. This changes only how the viewer finds the sender.

## Earlier test: 5 GHz router

### Result

- **About 185-195 ms** typical delay while video ran at 25-30 fps.
- **About 255 ms** when the frame rate fell to 10-23 fps, which happened in the second half of run 2.

This covers encoding, Wi-Fi and decoding. It does **not** include camera capture or the headset display, so the delay a person sees is higher.

### Setup

| Item | Value |
|---|---|
| Sender | Windows 11 laptop (NVIDIA RTX 3050 Laptop GPU), built sender app, laptop webcam |
| Viewer | Meta Quest 3S, standalone APK |
| Network | Both on the same 5 GHz Wi-Fi 6 router (5200 MHz) |
| Signal | Laptop 85% (-48 dBm), headset -38 dBm |
| Video | 1280x720, 30 fps target, 8 Mbps maximum |
| Code | Commit `54f8f93`, built with Unity 6000.3.17f1 and **Measure Latency** on |

The headset was on USB to install the app and read its log. The video went over Wi-Fi.

### Method

The sender stamps its clock into each frame and the viewer reads it from the decoded picture. The viewer logs a summary every five seconds. Each run lasted 120 seconds from app launch, and the first summary of each run is left out, as in `tools/measure-latency.ps1`. The median of a run is the median of its five-second medians.

### Runs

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

### Frame rate and latency

| Five-second intervals | Run 1 median | Run 2 median |
|---|---|---|
| 25 fps or more | 184 ms (8 intervals) | 195 ms (8 intervals) |
| Below 25 fps | none | 257 ms (13 intervals) |

The cause of the slowdown was **not tested**. Packet loss stayed at zero until the last interval, so lost packets do not explain it. A slow webcam does not explain it either: the sender gives the encoder a picture on every rendered frame, up to 30 fps, and repeats the last one when the webcam has no new one. The frames sampled count only new pictures. In run 1 there were about 15 a second while the video ran at about 30 fps.

### Compared with earlier tests

| Test (26 December) | Figure | Comparable? |
|---|---|---|
| Sender and PCVR viewer on one laptop | 153 ms median | Partly: no Wi-Fi, and the laptop decoded instead of the headset |
| Quest 3S over an Android phone's Wi-Fi | "Under 2 seconds" | No: an informal observation, not a measurement |

The [network comparison](#three-networks-stage-by-stage) later measured a phone hotspot and found no clear difference from the router.

### Setup note: Windows firewall

The existing firewall rule for the sender covered only **Public** networks, and Windows treats this router as **Private**. The rule was extended to both before testing. See [Windows firewall](../README.md#windows-firewall).

### Five-second intervals

Time is seconds from the first summary. The first row of each run is not used in the figures above.

#### Run 1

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

#### Run 2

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

## Not covered

- Camera-to-screen delay, as a person sees it ([how to measure it](LATENCY_TEST.md#camera-to-screen-by-hand))
- Runs longer than two minutes, weak signal, or a busy network
