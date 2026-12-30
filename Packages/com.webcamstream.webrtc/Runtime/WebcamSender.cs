using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using Unity.WebRTC;
using UnityEngine;

namespace WebcamStream
{
    /// <summary>
    /// Captures a webcam on the PC and streams it to one viewer at a time.
    /// A newly authenticated viewer replaces the previous one.
    /// </summary>
    public class WebcamSender : MonoBehaviour
    {
        const int MaxPendingConnections = 4;

        WebcamStreamSettings settings;
        WebCamTexture webcam;
        RenderTexture frame;
        TcpListener listener;
        UdpClient discovery;
        readonly List<SignalConnection> pending = new List<SignalConnection>();
        SignalConnection viewer;
        RTCPeerConnection peer;
        VideoStreamTrack track;
        string status = "Starting";
        string loggedStatus;
        bool choosingCamera;
        LatencyProbe latency;
        StageStats stages;
        int cameraFrames;

        void Start()
        {
            Application.runInBackground = true;
            settings = WebcamStreamSettings.Load();
            if (settings == null || string.IsNullOrEmpty(settings.pairingKey))
            {
                status = "No settings. Open Tools > WebCam Stream and save them.";
                enabled = false;
                return;
            }

            if (LatencyProbe.Enabled(settings)) latency = new LatencyProbe();
            StartCoroutine(WebRTC.Update());
            if (latency != null) StartCoroutine(LogStages());
            OpenCamera(settings.cameraName);
            try
            {
                listener = new TcpListener(IPAddress.Any, settings.signalingPort);
                listener.Start();
                discovery = Discovery.StartResponder(settings.discoveryPort, settings.signalingPort, settings.pairingKey);
                status = "Waiting for a headset";
            }
            catch (SocketException e)
            {
                status = "Network port unavailable: " + e.Message;
            }
        }

        void OpenCamera(string wanted)
        {
            var devices = WebCamTexture.devices;
            if (devices.Length == 0)
            {
                status = "No webcam found";
                return;
            }

            var name = devices.Any(d => d.name == wanted) ? wanted : devices[0].name;
            if (!string.IsNullOrEmpty(wanted) && name != wanted)
                Debug.LogWarning($"[WebcamStream] Camera '{wanted}' not found, using '{name}'.");

            if (webcam != null) { webcam.Stop(); Destroy(webcam); }
            webcam = new WebCamTexture(name, settings.width, settings.height, settings.fps);
            webcam.Play();
            Debug.Log($"[WebcamStream] Opening camera '{name}'");
        }

        void Update()
        {
            LogStatus();
            AcceptConnections();
            CopyFrame();

            for (var i = pending.Count - 1; i >= 0; i--)
            {
                var candidate = pending[i];
                if (candidate.TryReceive(out var message) && message.type == "join")
                {
                    pending.RemoveAt(i);
                    StartSession(candidate);
                }
                else if (candidate.Closed || (DateTime.UtcNow - candidate.CreatedUtc).TotalSeconds > 5)
                {
                    candidate.Dispose();
                    pending.RemoveAt(i);
                }
            }

            if (viewer != null && viewer.Closed) EndSession("Viewer disconnected. Waiting for a headset");
        }

        // Only while measuring: the sender's share of the delay, every five seconds.
        IEnumerator LogStages()
        {
            const float interval = 5;
            while (true)
            {
                yield return new WaitForSecondsRealtime(interval);
                var line = $"[WebcamStream] sender stages, camera fps: {cameraFrames / interval:0}";
                cameraFrames = 0;

                var session = peer;
                if (session == null || session.ConnectionState != RTCPeerConnectionState.Connected) continue;
                var request = session.GetStats();
                yield return request;
                if (session != peer || request.IsError) continue;
                Debug.Log(line + stages.Sender(request.Value));
                request.Value.Dispose();
            }
        }

        void LogStatus()
        {
            if (status == loggedStatus) return;
            loggedStatus = status;
            Debug.Log("[WebcamStream] " + status);
        }

        void AcceptConnections()
        {
            for (var accepted = 0; accepted < 8 && listener != null && listener.Server.IsBound && listener.Pending(); accepted++)
            {
                TcpClient client = null;
                try
                {
                    client = listener.AcceptTcpClient();
                    var connection = new SignalConnection(client, settings.pairingKey, true);
                    connection.SendHello();
                    // Drop the oldest, so idle sockets cannot lock out the real headset.
                    if (pending.Count >= MaxPendingConnections)
                    {
                        pending[0].Dispose();
                        pending.RemoveAt(0);
                    }
                    pending.Add(connection);
                }
                catch (Exception e) when (e is InvalidOperationException || e is IOException || e is SocketException)
                {
                    client?.Close();
                }
            }
        }

        // The track is created from the first real frame, because the camera may not
        // deliver the requested resolution.
        void CopyFrame()
        {
            if (webcam == null || !webcam.didUpdateThisFrame || webcam.width <= 16) return;

            if (frame == null)
            {
                var format = WebRTC.GetSupportedRenderTextureFormat(SystemInfo.graphicsDeviceType);
                frame = new RenderTexture(webcam.width, webcam.height, 0, format);
                frame.Create();
                Debug.Log($"[WebcamStream] First camera frame {webcam.width}x{webcam.height}");
            }

            cameraFrames++;
            var mirrored = webcam.videoVerticallyMirrored;
            Graphics.Blit(webcam, frame, new Vector2(1, mirrored ? -1 : 1), new Vector2(0, mirrored ? 1 : 0));
            latency?.Stamp(frame);
        }

        void StartSession(SignalConnection connection)
        {
            if (frame == null)
            {
                Debug.Log("[WebcamStream] Viewer joined before the camera was ready; it will retry.");
                connection.Dispose();
                return;
            }

            EndSession(null);
            viewer = connection;
            stages = new StageStats();

            var configuration = new RTCConfiguration { iceServers = new RTCIceServer[0] }; // LAN only
            peer = new RTCPeerConnection(ref configuration);
            peer.OnIceCandidate = candidate => connection.Send(new SignalMessage
            {
                type = "ice",
                data = candidate.Candidate,
                mid = candidate.SdpMid,
                mLine = candidate.SdpMLineIndex ?? 0
            });
            peer.OnConnectionStateChange = state =>
            {
                status = "Viewer: " + state;
                if (state == RTCPeerConnectionState.Failed) connection.Dispose();
            };

            track = new VideoStreamTrack(frame);
            var rtpSender = peer.AddTrack(track);
            var parameters = rtpSender.GetParameters();
            foreach (var encoding in parameters.encodings)
            {
                encoding.maxBitrate = (ulong)settings.maxBitrateKbps * 1000;
                encoding.maxFramerate = (uint)settings.fps;
            }
            rtpSender.SetParameters(parameters);

            StartCoroutine(Negotiate(peer, connection));
        }

        IEnumerator Negotiate(RTCPeerConnection session, SignalConnection connection)
        {
            var offer = session.CreateOffer();
            yield return offer;
            if (session != peer) yield break;
            if (offer.IsError) { Fail(offer.Error); yield break; }

            var description = offer.Desc;
            // Sent before SetLocalDescription so the offer reaches the viewer ahead of any candidate.
            connection.Send(new SignalMessage { type = "offer", data = description.sdp });
            var local = session.SetLocalDescription(ref description);
            yield return local;
            if (session != peer) yield break;
            if (local.IsError) { Fail(local.Error); yield break; }

            while (session == peer && !connection.Closed)
            {
                if (!connection.TryReceive(out var message))
                {
                    yield return null;
                    continue;
                }

                if (message.type == "answer")
                {
                    var answer = new RTCSessionDescription { type = RTCSdpType.Answer, sdp = message.data };
                    var remote = session.SetRemoteDescription(ref answer);
                    yield return remote;
                    if (session != peer) yield break;
                    if (remote.IsError) { Fail(remote.Error); yield break; }
                }
                else if (message.type == "ping")
                {
                    connection.Send(LatencyProbe.Pong(message));
                }
                else if (message.type == "ice")
                {
                    session.AddIceCandidate(new RTCIceCandidate(new RTCIceCandidateInit
                    {
                        candidate = message.data,
                        sdpMid = message.mid,
                        sdpMLineIndex = message.mLine
                    }));
                }
            }
        }

        void Fail(RTCError error)
        {
            Debug.LogError("[WebcamStream] " + error.message);
            EndSession("Negotiation failed: " + error.message);
        }

        void EndSession(string newStatus)
        {
            viewer?.Dispose();
            viewer = null;
            peer?.Dispose();
            peer = null;
            track?.Dispose();
            track = null;
            if (newStatus != null) status = newStatus;
        }

        void SelectCamera(string name)
        {
            // The new camera may have another resolution, so rebuild and let the viewer reconnect.
            EndSession("Switched camera. Waiting for a headset");
            if (frame != null) { frame.Release(); Destroy(frame); frame = null; }
            OpenCamera(name);
        }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 420, Screen.height - 20));
            GUILayout.Label(status);
            var current = webcam != null ? webcam.deviceName : "none";
            if (GUILayout.Button("Camera: " + current)) choosingCamera = !choosingCamera;
            if (choosingCamera)
            {
                foreach (var device in WebCamTexture.devices)
                {
                    if (!GUILayout.Button(device.name)) continue;
                    choosingCamera = false;
                    SelectCamera(device.name);
                }
            }
            if (frame != null && !choosingCamera)
                GUILayout.Box(frame, GUILayout.Width(400), GUILayout.Height(400f * frame.height / frame.width));
            GUILayout.EndArea();
        }

        void OnDestroy()
        {
            EndSession(null);
            foreach (var connection in pending) connection.Dispose();
            listener?.Stop();
            discovery?.Close();
            if (webcam != null) webcam.Stop();
            if (frame != null) frame.Release();
        }
    }
}
