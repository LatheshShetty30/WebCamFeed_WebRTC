# Contributing

Issues and pull requests are welcome. Test reports from real headsets are especially useful, since the project has not been tested on one yet.

## Setup

1. Clone the repository and open it with Unity 6000.3.
2. The code lives in `Packages/com.webcamstream.webrtc`:
   - `Runtime/` sender, viewer, signaling and discovery
   - `Editor/` the Tools > WebCam Stream window and builds

## Reporting a bug

Include the headset model, standalone or PCVR, Unity version, Windows version, what you saw, and the relevant log (`Player.log` on Windows, `adb logcat -s Unity` on Quest).

## Pull requests

- Keep each pull request focused on one change.
- Say what you tested, and on which hardware. "Not tested on a headset" is fine if it is true.
- Commit Unity `.meta` files together with their assets.
- Never commit `Assets/WebcamStream/`. It holds your pairing key.
- Avoid new dependencies where a small amount of code will do.

By contributing you agree that your work is licensed under the MIT License.
