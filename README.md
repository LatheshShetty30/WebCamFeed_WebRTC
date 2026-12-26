# WebCam Stream to VR (WebRTC)

A Unity tool that streams a webcam connected to a PC into a VR headset over your local network, using WebRTC.

- **Sender:** a Windows app that captures the webcam.
- **Viewer:** shows the video on a flat screen in front of you, either in PCVR (Windows) or standalone (Quest APK).

> **Status: early (0.1.0). Nothing has been tested on a headset yet.** All three builds compile, and sender to PCVR viewer streaming has been checked on one Windows PC without a headset. The target test device is a Meta Quest 3S, both over Link and standalone. Expect bugs, and please report what you find.

## Requirements

- Windows PC with a webcam
- Unity 6000.3 (developed with 6000.3.17f1), with **Windows Build Support**, plus **Android Build Support** (SDK, NDK, OpenJDK) and IL2CPP for Quest
- A VR headset with OpenXR support. Quest is the only target set up so far
- PC and headset on the same local network

## Install

### Option A: clone the project

```sh
git clone https://github.com/LatheshShetty30/WebCamFeed_WebRTC.git
```

Open the folder in Unity Hub.

### Option B: add the package to your own project

In Unity: **Window > Package Manager > + > Add package from git URL**

```
https://github.com/LatheshShetty30/WebCamFeed_WebRTC.git?path=Packages/com.webcamstream.webrtc
```

## Build

1. Open **Tools > WebCam Stream**.
2. Pick the camera from the dropdown, adjust resolution or bitrate if you like, and save.
3. Press the build button you need. Output goes to `Builds/`.

| Button | Produces | Runs on |
|---|---|---|
| Build PC Sender | Windows app | The PC with the webcam |
| Build PCVR Viewer | Windows app | A PC with a tethered headset |
| Build Quest APK | Android APK | The headset itself |

The sender and viewer only connect if they were built with the same settings asset, because it holds the pairing key. If you regenerate the key, rebuild both.

The camera you pick is baked into the sender. If that camera is missing at run time, the first one found is used, and you can switch cameras in the sender window.

## Run on Quest 3S, standalone

1. Enable developer mode for the headset in the Meta Horizon mobile app.
2. Connect the headset to the PC with USB and accept the USB debugging prompt inside the headset.
3. Install the APK, either with Meta Quest Developer Hub or with adb:
   ```sh
   adb install -r path/to/WebcamViewer.apk
   ```
4. Start the sender on the PC.
5. In the headset, open the app from **Library > Unknown Sources**. It finds the sender by itself.

## Run in PCVR (Quest 3S over Link)

1. Install the Meta Horizon Link PC app and set it as the active OpenXR runtime (in its **Settings > General**).
2. Connect the headset with a USB cable (Link) or use Air Link, and enter Link mode.
3. Start the sender on the PC.
4. Start the PCVR viewer on the same PC.

## Windows firewall

The first time the sender runs, Windows asks whether to allow it. Allow it on **Private** networks. If you missed the prompt, add inbound rules for the sender executable, or for these ports:

| Port | Protocol | Purpose |
|---|---|---|
| 47800 | TCP | Signaling |
| 47801 | UDP | Discovery |

WebRTC media uses additional UDP ports chosen at run time, so allowing the program is easier than allowing ports. Make sure your network is set to **Private** in Windows settings.

## Troubleshooting

- Do not force OpenGL (`-force-glcore`) on the Windows apps: WebRTC video does not support it. The default Direct3D works.
- If a build stops with "Enabled the Input System", restart the Unity editor and build again.

**The viewer stays on "Looking for the sender..."**
- Check that the sender is running and its window says it is waiting for a headset.
- Check that PC and headset are on the same network and subnet. A guest Wi-Fi network is a common cause.
- Many routers have **client isolation** (also "AP isolation"), which blocks devices from talking to each other. Turn it off, or use another network.
- Some networks drop broadcast packets. Enter the PC's IP address as the sender address in **Tools > WebCam Stream**, then rebuild the viewer.
- VPNs on the PC or headset can redirect local traffic. Disconnect them while testing.

**It connects, then disconnects right away, or never shows video**
- Rebuild both sender and viewer so they share the same pairing key.
- Check the firewall rules above.

**No webcam found**
- Close other apps using the camera, and check that camera access for desktop apps is allowed in Windows privacy settings.

## Security model

- Video is encrypted in transit by WebRTC (DTLS-SRTP).
- Signaling is plain TCP, **not encrypted**. Each message after the initial greeting is authenticated with HMAC-SHA256 using the pairing key, so a device without the key cannot join, and messages cannot be altered or replayed. Someone on your network can still read the signaling, including IP addresses.
- The pairing key is stored **inside every build**. Anyone who has your APK or viewer app can extract it and watch your camera while on your network. Do not share builds you made for yourself.
- The sender accepts one viewer at a time. A new viewer with a valid key replaces the current one.
- Any device on the network can learn that a sender is running. Discovery replies are signed with the pairing key, so the viewer ignores replies from anyone else.
- A device on your network can disrupt the service, for example by flooding the sender with connections.
- This is meant for trusted local networks. Do not expose the ports to the internet.
- The code has not had an independent security review.

## Limitations

- One mono camera, shown on a flat screen
- Video only, no audio
- Local network only (no STUN or TURN)
- Sender is Windows only so far

## License

This project's code is under the [MIT License](LICENSE).

It depends on [`com.unity.webrtc`](https://docs.unity3d.com/Packages/com.unity.webrtc@3.0/manual/index.html) and other Unity packages, which are **not** MIT: they are distributed under Unity's own license terms and their third-party notices. Check those before redistributing builds.

See also [CONTRIBUTING.md](CONTRIBUTING.md) and [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).
