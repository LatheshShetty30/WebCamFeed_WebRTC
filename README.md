# WebCam Stream to VR (WebRTC)

A Unity tool that streams a webcam connected to a PC into a VR headset over your local network, using WebRTC.

- **Sender:** a Windows app that captures the webcam.
- **Viewer (receiver):** shows the video on a flat screen in front of you, either in PCVR (Windows) or standalone (Quest APK).

> **Status: early (0.1.0).** PCVR (over USB Link) and the standalone app (over Wi-Fi) have been run on a Meta Quest 3S. See the [test log](docs/TESTING.md). Expect bugs, and please report what you find.

**Contents:** [How it works](#how-it-works) · [Requirements](#requirements) · [1. Set up the project](#1-set-up-the-project) · [2. Configure](#2-configure) · [3. Sender](#3-build-and-run-the-sender) · [4. Receiver](#4-build-and-run-the-receiver) · [Sender without Unity](#set-up-the-viewer-for-a-sender-not-made-with-unity) · [Do's and don'ts](#dos-and-donts) · [Troubleshooting](#troubleshooting)

## How it works

```
 PC with webcam                       Headset (or PCVR app on the same PC)
 +----------------+    local network    +------------------+
 |  Sender app    | ==================> |  Viewer app      |
 +----------------+        WebRTC       +------------------+
```

The viewer finds the sender by itself. Both apps are built from the same Unity project, which gives them a shared **pairing key**, so there is nothing to type inside the headset.

## Requirements

| What | Details |
|---|---|
| PC | Windows, with a webcam |
| Unity | 6000.3 (developed with 6000.3.17f1) |
| Unity modules for PC builds | Windows Build Support (included with a Windows editor) |
| Unity modules for Quest | Android Build Support, including **OpenJDK** and **Android SDK & NDK Tools** |
| Headset | Quest (the only headset set up so far) |
| Network | PC and headset on the same local network |

To add modules: **Unity Hub > Installs > the gear icon next to 6000.3 > Add modules**.

## 1. Set up the project

Choose **one** of these.

### Option A: clone the project (easiest)

```sh
git clone https://github.com/LatheshShetty30/WebCamFeed_WebRTC.git
```

In Unity Hub, choose **Add > Add project from disk**, select the folder and open it. The first open downloads packages and takes a few minutes.

### Option B: add the package to your own project

In Unity, open **Window > Package Manager**, press **+**, choose **Add package from git URL** and paste:

```
https://github.com/LatheshShetty30/WebCamFeed_WebRTC.git?path=Packages/com.webcamstream.webrtc
```

This needs [Git](https://git-scm.com/) installed. Back up or commit your project first: the build buttons change its XR, player and Android settings.

> The first viewer build in a project may stop with **"Enabled the Input System, which OpenXR needs"**. That is expected once. Restart the Unity editor and press the button again.

## 2. Configure

Open **Tools > WebCam Stream** from the Unity menu bar.

<img src="docs/images/tool-window.png" alt="The WebCam Stream window in Unity, with camera, network, viewer screen and build sections" width="430">

Changes save as you make them. There is no Save button.

| Setting | What it does | If you change it, rebuild |
|---|---|---|
| **Webcam** | Which camera to stream. Press **Refresh** after plugging one in | Sender |
| **Width / Height / Fps** | Requested capture format. The camera may give something else | Sender |
| **Max Bitrate Kbps** | Upper limit for video quality. Lower it on weak Wi-Fi | Sender |
| **Signaling Port / Discovery Port** | Network ports | Sender and viewer |
| **Sender Address** | Leave empty to find the sender automatically. Otherwise the PC's IP address | Viewer |
| **Viewer Scene** | Scene the viewer buttons build. Empty generates the default one | Viewer |
| **Screen Width / Distance Meters** | Size and distance of the screen in VR | Viewer |
| **New pairing key** | Replaces the shared secret | Sender and viewer |

**Configure XR (PCVR + Quest)** sets up OpenXR. The viewer build buttons also do this, so pressing it is optional.

## 3. Build and run the sender

1. Plug in the webcam and pick it under **Webcam**.
2. Press **Build PC Sender**. The app is written to `Builds/Sender/WebcamSender.exe`.
3. Run it. If Windows Firewall asks, allow it on **Private** networks.

<img src="docs/images/sender-window.png" alt="The sender window showing Waiting for a headset, the camera button and the preview area" width="520">

- The top line shows the status. **Waiting for a headset** means it is ready.
- Press the **Camera:** button to switch cameras while it runs. The viewer reconnects by itself.
- Your live picture appears below the button. It is covered in this screenshot.
- Keep the whole `Builds/Sender` folder together. The `.exe` does not run on its own.

### Windows firewall

If you missed the prompt, allow the sender in **Windows Security > Firewall & network protection > Allow an app through firewall**, and check that your network is set to **Private**.

| Port | Protocol | Purpose |
|---|---|---|
| 47800 | TCP | Signaling |
| 47801 | UDP | Discovery |

The video itself uses other UDP ports chosen at run time, so allow the program, not only these ports.

## 4. Build and run the receiver

The receiver is the **viewer** app. Build the one that matches how you use the headset.

### Quest standalone

1. **Turn on developer mode** in the Meta Horizon phone app, under your headset's settings. Meta requires a developer account for this.
2. **Connect the headset** to the PC with USB, put it on and allow USB debugging.
3. In Unity, press **Build Quest APK**. The first build can take 10 minutes or more. The result is `Builds/Quest/WebcamViewer.apk`.
4. **Install it** with [Meta Quest Developer Hub](https://developers.meta.com/horizon/documentation/unity/ts-mqdh/) (drag the APK onto your device), or with adb:
   ```sh
   adb install -r Builds/Quest/WebcamViewer.apk
   ```
5. Start the sender on the PC.
6. In the headset, open the app from **Library > Unknown Sources**.

### PCVR (Quest over Link or Air Link)

1. Install the Meta Horizon Link PC app and set it as the active OpenXR runtime (**Settings > General**).
2. In Unity, press **Build PCVR Viewer**. The result is `Builds/PCVR/WebcamViewer.exe`.
3. Connect the headset and enter Link mode **before** starting the viewer.
4. Start the sender, then the viewer.

### What you should see

While the viewer is searching or reconnecting, it shows a status message:

<img src="docs/images/viewer-searching.png" alt="The viewer on a black background showing Waiting for the sender" width="520">

(This screenshot is the PCVR viewer running without a headset.) Once connected, the message is replaced by the video screen. The screen is placed in front of where you are looking when the app starts, so **face the direction you want it** as you open the app.

## Use your own viewer scene

The package includes an example scene with a framed screen and status text.

1. Open **Window > Package Manager**, select **WebCam Stream to VR (WebRTC)**, open **Samples** and press **Import** next to **Viewer example scene**.
2. Open the imported `ViewerExample` scene. Move or resize **Screen**, change the background or add your own room. Keep the screen a Quad and keep **Status Text** outside it.
3. In **Tools > WebCam Stream**, set **Viewer Scene** to your scene.
4. Press **Build PCVR Viewer** or **Build Quest APK**.

With your own screen, the **Screen Width** and **Distance** settings are ignored: the screen stays where you put it and keeps its width, and its height follows the video.

To set up a scene from scratch, add a camera with **Head Tracker**, and an object with **Webcam Viewer** whose **Head** is that camera. **Custom Screen** and **Status Text** are optional.

The example was tested with the PCVR viewer on the Built-in render pipeline. Quest and URP are untested.

## Set up the viewer for a sender not made with Unity

Use this when the camera side is the [Python sender app](https://github.com/LatheshShetty30/WebCamStream-Sender), or any other app that follows the [protocol](docs/CUSTOM_SENDER.md). You still build the **viewer** in Unity, but you do **not** build the PC sender.

OBS, web pages and IP cameras cannot connect directly, even though they may support WebRTC. The viewer only accepts senders that follow this project's protocol.

### 1. Create the settings and pairing key

Set up the project as in [step 1](#1-set-up-the-project), then open **Tools > WebCam Stream**. Opening the window creates `Assets/WebcamStream/Resources/WebcamStreamSettings.asset` with a new pairing key.

### 2. Set only what the viewer uses

| Setting | What to do |
|---|---|
| **Webcam, Width, Height, Fps, Max Bitrate Kbps** | Leave them. They only affect the Unity sender; choose these in your own sender |
| **Signaling Port / Discovery Port** | Keep 47800 and 47801 unless your sender uses others. Both sides must match |
| **Sender Address** | Leave empty if your sender answers discovery (the Python app does). Otherwise enter the sending computer's IPv4 address |
| **Viewer Scene** | Leave empty for the default screen, or [use your own scene](#use-your-own-viewer-scene) |

### 3. Build the viewer

Press **Build PCVR Viewer** or **Build Quest APK**, then install it as in [step 4](#4-build-and-run-the-receiver).

### 4. Give your sender the same pairing key

- **Python sender app:** press **Browse** and choose the `WebcamStreamSettings.asset` file from step 1. If the sender runs on another computer, copy the file there privately.
- **Your own sender:** read the text after `pairingKey:` in that file, and use it exactly as written. Do not Base64-decode it.

If you press **New pairing key** later, rebuild the viewer and give the sender the new file.

### 5. Run it

1. Close the Unity sender if it is running, because it uses the same ports.
2. Start your sender and allow it through the firewall of that computer.
3. Start the viewer. It shows **Looking for the sender...** and then the video.

### Check your sender

| It must | Detail |
|---|---|
| Listen on the signaling port (TCP) | The viewer connects to the sender |
| Send `hello`, check `join`, then send the `offer` | The sender makes the offer |
| Sign its messages with the pairing key and check the viewer's | [Authentication](docs/CUSTOM_SENDER.md#4-authentication) |
| Send one video track, VP8 recommended | Audio is not played |
| Answer discovery, or rely on **Sender Address** | [Discovery](docs/CUSTOM_SENDER.md#2-discovery-udp-47801) |

Only the Python sender has been tested this way, against the PCVR viewer on the same PC.

## Measure latency

See the [latency test user manual](docs/LATENCY_TEST.md).

## Do's and don'ts

| Do | Don't |
|---|---|
| Build the sender and viewer from the **same project**, so they share a pairing key | Don't mix apps built from two different clones. They will not connect |
| Rebuild **both** after changing ports or the pairing key | Don't press **New pairing key** and rebuild only one of them |
| Use 5 GHz or 6 GHz Wi-Fi, or a wired PC, for smoother video | Don't use guest Wi-Fi or public networks |
| Set your Windows network to **Private** and allow the sender | Don't turn the whole firewall off |
| Keep your builds to yourself | **Don't share your built `.exe` or `.apk`.** The pairing key inside lets the holder watch your camera on your network |
| Keep `Assets/WebcamStream/` out of git (this repo's `.gitignore` already does) | Don't commit the settings asset. It contains your key. In your own project, add it to `.gitignore` |
| Close other apps that use the webcam before starting the sender | Don't forward these ports on your router or expose them to the internet |
| Start at 1280x720, 30 fps, then raise it if all is well | Don't force OpenGL (`-force-glcore`) on the Windows apps. WebRTC video does not support it |
| Tell people when a camera is streaming them | Don't use it to watch anyone without their consent |

## Troubleshooting

**The build stops with "Enabled the Input System"**: restart the Unity editor and build again.

**The build says to install build support**: add the modules listed under [Requirements](#requirements).

**The viewer stays on "Looking for the sender..." or "Waiting for the sender..."**
- Check that the sender is running and says **Waiting for a headset**.
- Check that PC and headset are on the same network and subnet.
- Turn off **client isolation** (also "AP isolation") on your router, or use another network.
- Disconnect VPNs on the PC and headset.
- If your network drops broadcasts, find the PC's IPv4 address with `ipconfig`, enter it as **Sender Address**, and rebuild the viewer.

**It connects and then drops, or never shows video**
- Rebuild both sender and viewer.
- Check the [firewall settings](#windows-firewall).

**No webcam found, or a black preview**
- Close other apps using the camera.
- Allow camera access for desktop apps in **Windows Settings > Privacy & security > Camera**.

**The PCVR viewer is black but the sender preview is fine**
- Build the viewer with the **Build PCVR Viewer** button, which uses Direct3D 11. Direct3D 12 rendered black in testing.

**Logs** (lines start with `[WebcamStream]`; see the [test log](docs/TESTING.md#reading-the-viewer-log) for what they mean)
- Sender and PCVR viewer: `%USERPROFILE%\AppData\LocalLow\<company>\<product>\Player.log`
- Quest: `adb logcat -s Unity`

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

**No Unity on the sending PC?** Use the [Python sender app, WebCamStream-Sender](https://github.com/LatheshShetty30/WebCamStream-Sender), or write your own with [docs/CUSTOM_SENDER.md](docs/CUSTOM_SENDER.md).

See also [CONTRIBUTING.md](CONTRIBUTING.md) and [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).
