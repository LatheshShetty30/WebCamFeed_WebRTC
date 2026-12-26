# Architecture

```
PC                                            Headset (or PCVR app on the same PC)
WebcamSender                                  WebcamViewer
  webcam -> RenderTexture -> VideoStreamTrack ==== WebRTC (DTLS-SRTP, UDP) ====> screen quad
  TCP listener   <------------- signaling (TCP 47800) ------------->  TCP client
  UDP responder  <------------- discovery (UDP 47801) --------------  broadcast query
```

## Components (`Packages/com.webcamstream.webrtc/Runtime`)

| File | Role |
|---|---|
| `WebcamStreamSettings.cs` | ScriptableObject baked into both builds: camera, resolution, bitrate, ports, pairing key, screen size |
| `WebcamSender.cs` | Captures the webcam, accepts connections, creates the WebRTC offer |
| `WebcamViewer.cs` | Finds the sender, answers the offer, shows the video, reconnects |
| `SignalConnection.cs` | Length-prefixed JSON over TCP with HMAC authentication |
| `Discovery.cs` | UDP discovery |
| `HeadTracker.cs` | Applies the headset pose to the viewer camera |
| `Resources/WebcamScreen.shader` | Unlit screen shader with stereo instancing |

Settings are stored in the consuming project at `Assets/WebcamStream/Resources`, outside the package and outside git.

## Connection flow

1. The viewer broadcasts a query (unless a sender address is set). The sender replies directly to it with its signaling port, signed with the pairing key so that replies from anyone else are ignored. Because the headset never has to receive broadcasts, Android needs no multicast lock. Loopback is also queried, for PCVR.
2. The viewer opens a TCP connection. The sender sends `hello` with a random nonce.
3. The viewer replies `join` with its own nonce, authenticated with the pairing key.
4. The sender replaces any current viewer and sends an `offer`. The viewer returns an `answer`. Both exchange `ice` candidates.
5. Media flows peer to peer. ICE uses no STUN or TURN servers.

## Signaling messages

Each frame is a 4-byte big-endian length followed by JSON, at most 64 KiB. Every message except `hello` carries an HMAC-SHA256 over both nonces, the direction, a sequence number and the message fields. A message that fails the check closes the connection.

## Behavior worth knowing

- The video track is created from the first real camera frame, because a camera may not deliver the requested resolution.
- Switching cameras in the sender ends the session; the viewer reconnects and picks up the new resolution.
- The viewer retries every two seconds after a failure.
