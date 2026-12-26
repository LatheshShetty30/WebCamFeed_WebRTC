# Test log

## 2026-12-26: PCVR, Meta Quest 3S over USB Link

**Setup:** sender and viewer on one Windows laptop (NVIDIA RTX 3050 Laptop GPU), Meta OpenXR runtime 1.210.0, Unity 6000.3.17f1, webcam at 1280x720.

### Result

The PCVR viewer showed a **black screen with Direct3D 12**, although video was arriving. It is now built with **Direct3D 11**, and the picture appears in the viewer's window.

The in-headset picture with the Direct3D 11 build has not yet been confirmed by a person.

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

- The Quest standalone APK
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
