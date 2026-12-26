# Making a sender without Unity

The viewer works with any sender that speaks the protocol below. The video is ordinary WebRTC; discovery and signaling are specific to this project, so OBS, browsers and IP cameras cannot connect directly.

This describes version 0.1.0. The protocol may change before 1.0.

- [Quick start with the Python example](#quick-start-with-the-python-example)
- [Overview](#overview)
- [Pairing key](#1-pairing-key)
- [Discovery](#2-discovery-udp-47801)
- [Framing](#3-framing-tcp-47800)
- [Authentication](#4-authentication)
- [Session flow](#5-session-flow)
- [WebRTC requirements](#6-webrtc-requirements)
- [Test values](#7-test-values)
- [Do's and don'ts](#dos-and-donts)
- [Troubleshooting](#troubleshooting)

## Quick start with the Python example

[`examples/python_sender/sender.py`](../examples/python_sender/sender.py) is a complete sender built on [aiortc](https://github.com/aiortc/aiortc).

It was tested on Windows with Python 3.15.3 and aiortc 1.18.0 against the Unity PCVR viewer on the same PC, without a headset. It has not been tested against the Quest app, from a second computer, or on Linux.

1. Build the viewer as described in the [README](../README.md). This creates the settings file that holds your pairing key.
2. Install the dependency:
   ```sh
   cd examples/python_sender
   python -m venv .venv
   .venv\Scripts\activate          # Linux: source .venv/bin/activate
   pip install -r requirements.txt
   ```
3. Check the connection with a test picture (no camera needed):
   ```sh
   python sender.py --settings ../../Assets/WebcamStream/Resources/WebcamStreamSettings.asset --test-pattern
   ```
4. Start the viewer. You should see a moving bar.
5. Stream a camera. On Windows, give its exact name, which the Unity **Webcam** dropdown shows:
   ```sh
   python sender.py --settings ../../Assets/WebcamStream/Resources/WebcamStreamSettings.asset --camera "USB2.0 HD UVC WebCam"
   ```
   On Linux, give the device path, such as `--camera /dev/video0`.

Do not run the Unity sender at the same time, because both use the same ports.

The example asks the camera for 1280x720 at 30 fps. If your camera does not support that, change `options` in `main()`.

## Overview

```
Viewer                                   Your sender
  |-- UDP broadcast query  ---------------->|   discovery (optional)
  |<-------------------- UDP signed reply --|
  |== TCP connect ========================>|
  |<------------------------------- hello --|
  |-- join ------------------------------->|
  |<------------------------------- offer --|
  |-- answer ----------------------------->|
  |<------------------------- ice <-------> |
  |<=============== WebRTC video ===========|
```

The sender is the TCP **server** and the WebRTC **offerer**.

## 1. Pairing key

The key is the `pairingKey` value in `Assets/WebcamStream/Resources/WebcamStreamSettings.asset` of the project that built the viewer.

Use the text **as it is**, encoded as UTF-8. It looks like Base64, but do not decode it.

## 2. Discovery (UDP 47801)

Skip this if you build the viewer with **Sender Address** set to your sender's IP.

The viewer sends this ASCII text, by broadcast and to loopback:

```
WEBCAMSTREAM?1:<nonce>
```

Reply to the address and port it came from:

```
WEBCAMSTREAM!1:<tcpPort>:<proof>
```

`proof` = Base64( HMAC-SHA256( key, `"discovery\n" + nonce + "\n" + tcpPort` ) ), where `\n` is a single line feed. Ignore queries that are longer than 64 characters or have another prefix.

## 3. Framing (TCP 47800)

Each message is:

| Bytes | Content |
|---|---|
| 4 | Length of the body, unsigned, big-endian |
| length | UTF-8 JSON, at most 64 KiB |

```json
{ "type": "offer", "nonce": "", "data": "v=0...", "mid": "", "mLine": 0, "mac": "..." }
```

| Field | Used by | Meaning |
|---|---|---|
| `type` | all | `hello`, `join`, `offer`, `answer` or `ice` |
| `nonce` | `hello`, `join` | Random text, new for every connection |
| `data` | `offer`, `answer`, `ice` | SDP, or the candidate line |
| `mid` | `ice` | SDP media ID |
| `mLine` | `ice` | SDP media line index |
| `mac` | all but `hello` | Signature, see below |

Missing text fields count as empty, and a missing `mLine` counts as 0.

## 4. Authentication

`mac` = Base64( HMAC-SHA256( key, signed text ) )

The signed text is these eight fields in order, each written as `<length>:<value>` with nothing between them:

1. Sender nonce (from `hello`)
2. Viewer nonce (from `join`)
3. Direction: `S` for sender to viewer, `V` for viewer to sender
4. Sequence number, in decimal
5. `type`
6. `data`
7. `mid`
8. `mLine`, in decimal

`length` counts **UTF-16 code units** (what C# `string.Length` returns). For ASCII text, which is what you will normally see, this equals the number of characters.

Sequence numbers start at 0 and count **separately for each direction**. `hello` is not signed and not counted, so your `offer` is sender message 0 and the viewer's `join` is viewer message 0.

Verify every message from the viewer, compare the values in constant time, and close the connection on a mismatch.

## 5. Session flow

1. On a new TCP connection, send `hello` with a random nonce **immediately**.
2. Wait for `join`. Take the viewer nonce from it, then verify it. Give up after a few seconds.
3. Only now create the peer connection. If another viewer was connected, close it.
4. Create an offer with **one video track**, send `offer`, then apply it as your local description.
5. Apply the viewer's `answer` as the remote description.
6. Exchange `ice` messages:
   - `data` is the candidate line, starting with `candidate:`.
   - Send your candidates **after** the `offer`. If your library puts all candidates in the SDP (aiortc does), send none.
7. Keep the TCP connection open. When it closes, close the peer connection. The viewer reconnects on its own after about two seconds.

The viewer gives up if it hears nothing for 10 seconds before negotiation finishes.

## 6. WebRTC requirements

| Item | Requirement |
|---|---|
| ICE servers | None. Host candidates on the local network only |
| Tracks | One video track, sent from the sender. The viewer plays no audio |
| Codec | Offer **VP8**. Other codecs depend on the headset and have not been tested |
| Resolution | Any; the viewer sizes its screen to the video. 1280x720 at 30 fps is the project default |
| Changing resolution | If in doubt, close the connection and let the viewer reconnect |

## 7. Test values

Use these to check your signing code. They are made-up values, not a real key.

| Input | Value |
|---|---|
| key | `test-key` |
| sender nonce | `AAAA` |
| viewer nonce | `BBBB` |

Signed text for sender message 0, `type` = `offer`, `data` = `v=0`:

```
4:AAAA4:BBBB1:S1:05:offer3:v=00:1:0
```

`mac` = `U/DQySafPmIJ5Pl5bCd5xlNLgTzLd6RH7gUF39z1+jc=`

Discovery proof for nonce `CCCC` and TCP port 47800:

`proof` = `QIgjDx6ktYib5ZVaMJ4fKODkky4fKy4ru29C36l97QI=`

## Do's and don'ts

| Do | Don't |
|---|---|
| Read the key from a file or environment variable | Don't hard-code it or commit it to git |
| Use a new random nonce for every connection | Don't reuse nonces |
| Verify every viewer message before acting on it | Don't replace the current viewer before `join` is verified |
| Limit message size, waiting time and the number of unauthenticated connections | Don't expose the ports to the internet |
| Test with a generated picture first | Don't stream a camera without the consent of the people in view |

The Python example is deliberately small. Unlike the Unity sender, it does not limit the number of unauthenticated connections. Add that before using it on a network with people you do not trust.

## Troubleshooting

| Symptom | Likely cause |
|---|---|
| Viewer stays on "Looking for the sender..." | No discovery reply, wrong proof, different key, or the firewall blocks UDP 47801 |
| Viewer connects, then disconnects at once | Wrong signature: check field order, direction letter and sequence numbers |
| Signaling completes but no video | Firewall blocks UDP for your program, or a codec the viewer cannot decode |
| "No pairingKey in ..." | Wrong `--settings` path, or the viewer has not been built yet |
| Camera fails to open | Wrong name, camera in use, or the size or frame rate is not supported |

The viewer logs lines starting with `[WebcamStream]`. See [Troubleshooting in the README](../README.md#troubleshooting) for where to find the logs.

The C# reference is in [`Packages/com.webcamstream.webrtc/Runtime`](../Packages/com.webcamstream.webrtc/Runtime): `SignalConnection.cs`, `Discovery.cs` and `WebcamSender.cs`.
