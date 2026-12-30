# Test log

## 2026-12-30: latency over a 5 GHz router, standalone Quest 3S

Sender on a Windows laptop and viewer on a Meta Quest 3S, both on the same 5 GHz router. Full details are in the [latency report](LATENCY_REPORT.md).

| Result | Run 1 (45 s of video) | Run 2 (110 s of video) |
|---|---|---|
| Median | 184 ms | 235 ms |
| Worst 5-second p95 | 245 ms | 598 ms |
| Video frame rate | 26-30 fps | 10-30 fps |
| Frames sampled | 594 | 1335 |

While video ran at 25-30 fps the typical delay was about 185-195 ms. It was about 255 ms when the frame rate fell, for a reason that was not tested. The figures exclude camera capture and the headset display.

## 2026-12-26: automated latency test, sender and PCVR viewer on one laptop

Run with `tools/measure-latency.ps1`. The sender stamps its clock into each frame and the viewer reads it from the decoded picture.

| Result | Value |
|---|---|
| Median | 153 ms |
| Worst 5-second p95 | 181 ms |
| Range | 112-196 ms (after the first 5 seconds) |
| Frames sampled | 401 |

This covers encoding, loopback networking and decoding. It excludes camera capture and the headset display, so the delay seen by a person is higher. It was not measured over Wi-Fi.

## 2026-12-26: informal latency observation, Quest 3S over an Android device's Wi-Fi

Reported by the user: latency was under 2 seconds. This is an observation, not a measurement with `tools/measure-latency.ps1`, and it may improve with better network equipment.

## 2026-12-26: standalone app on Meta Quest 3S over Wi-Fi

**Setup:** Quest APK built with the default viewer scene, installed with `adb`. Unity sender on a Windows laptop. Headset (Android API 34) and laptop on the same Wi-Fi subnet. The Windows network profile was Public, with a firewall rule allowing the sender.

| Check | Result |
|---|---|
| Discovery and pairing | Connected without a typed address |
| Network path | Headset Wi-Fi address to laptop, with no `adb` forwarding |
| XR and head tracking | Running, 73 fps |
| Video | 1280x720, 30 fps, about 8 Mbps |
| Picture | Decoded texture held a picture (brightness 126-132) and the screen was drawn |
| Losses | 0 frames dropped; 5 packets lost in one sample after the restart |
| Sender restart | Reconnected by itself |
| Errors | No Unity exceptions in `logcat` |

The figures come from the app's own log. Whether the picture looks right in the headset still needs confirmation by a person. Latency was not measured.

## 2026-12-26: PCVR, Meta Quest 3S over USB Link

**Setup:** sender and viewer on one Windows laptop (NVIDIA RTX 3050 Laptop GPU), Meta OpenXR runtime 1.210.0, Unity 6000.3.17f1, webcam at 1280x720.

### Result

The PCVR viewer showed a **black screen with Direct3D 12**, although video was arriving. It is now built with **Direct3D 11**, and the picture appears in the viewer's window.

With the Direct3D 11 build, the user confirmed seeing the camera picture in the headset.

### What worked in every run

| Check | Value |
|---|---|
| Headset session | Running and focused |
| Head tracking | Pose updating |
| App frame rate | 70-73 fps |
| Video | 30 fps, up to about 8 Mbps (starts near 3 Mbps) |
| Frames dropped / packets lost | 0 / 0 |

### Black screen investigation

Brightness of the viewer window, 0 is pure black:

| Test | Result |
|---|---|
| Direct3D 12, four controlled launches | 0.0 in all, including one reconnect |
| Direct3D 11 forced with `-force-d3d11`, two launches, each with a reconnect | 42-50 in all |
| Rebuilt Direct3D 11 viewer, three normal launches | 46-60 in all |

With Direct3D 12 the received texture still held a picture (average about 130) and Unity reported the screen as drawn. The picture was lost during rendering. **The underlying cause is not known.**

One observation does not fit a pure Direct3D 12 explanation:

- One early Direct3D 11 launch was also black, then showed video after reconnecting. It did not recur.

### Why earlier tests missed this

They checked that the viewer logged `Receiving video`, not that the picture was visible. Test what is on screen, not only what was received.

## Not yet tested

- The Quest standalone APK with the Python sender or a custom viewer scene
- Latency including camera and display, long sessions and weak Wi-Fi
- Sender and viewer on two different machines
- Screen placement and comfort, as judged by someone wearing the headset

## Reading the viewer log

Every five seconds the viewer writes a line like this:

```
[WebcamStream] XR display running: True, headset: Head Tracking - OpenXR, app fps: 72, head pos (...) rot (...), screen pos (...), degrees off centre: 8, video fps: 30, kbps: 8102, frames dropped: 0, packets lost: 0, screen active: True, drawn: True, picture brightness: 131.8
```

| Field | If it looks wrong |
|---|---|
| `XR display running: False` | The headset is not in Link mode, or another OpenXR runtime is active |
| `degrees off centre` above about 50 | You are looking away from the screen |
| `video fps: 0` | The stream has stalled |
| `picture brightness: 0` | The camera is sending black (cover, privacy switch) |
| Good brightness but a black view | A rendering problem, as described above |

## How to test latency

See [LATENCY_TEST.md](LATENCY_TEST.md).
