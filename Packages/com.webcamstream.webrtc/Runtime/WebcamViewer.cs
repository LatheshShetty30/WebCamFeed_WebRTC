using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Unity.WebRTC;
using UnityEngine;
using UnityEngine.XR;

namespace WebcamStream
{
    /// <summary>
    /// Finds the sender on the local network and shows its video on a screen in front of
    /// the user. Reconnects automatically.
    /// </summary>
    public class WebcamViewer : MonoBehaviour
    {
        [Tooltip("The XR camera. The screen is placed in front of it.")]
        public Transform head;

        [Tooltip("Optional. Your own screen: a Quad (1x1). It stays where you put it and keeps its width. "
            + "Leave empty to have one created in front of the user.")]
        public MeshRenderer customScreen;

        [Tooltip("Optional. Your own status text. Keep it outside the screen, which is hidden while there is no video.")]
        public TextMesh statusText;

        WebcamStreamSettings settings;
        Transform screen;
        float screenWidth;
        Material screenMaterial;
        TextMesh label;
        SignalConnection connection;
        RTCPeerConnection peer;
        VideoStreamTrack remoteTrack;
        LatencyProbe latency;
        StageStats stages;

        IEnumerator Start()
        {
            settings = WebcamStreamSettings.Load();
            BuildScreen();
            if (settings == null || string.IsNullOrEmpty(settings.pairingKey))
            {
                SetStatus("No settings in this build.\nSave them in Tools > WebCam Stream and rebuild.");
                yield break;
            }

            // Only one WebRTC update loop: a sender in the same scene already runs it.
            if (FindAnyObjectByType<WebcamSender>() == null) StartCoroutine(WebRTC.Update());
            var measure = LatencyProbe.Enabled(settings);
            if (customScreen == null) StartCoroutine(PlaceInFrontOfUser());
            StartCoroutine(LogDiagnostics());

            while (true)
            {
                latency?.Release();
                latency = measure ? new LatencyProbe() : null; // the clocks are synced per connection
                stages = new StageStats();
                yield return Session();
                CloseSession();
                yield return new WaitForSeconds(2);
            }
        }

        // One line every few seconds, so a bug report shows whether XR, tracking and video work.
        IEnumerator LogDiagnostics()
        {
            const float interval = 5;
            var displays = new List<XRDisplaySubsystem>();
            long lastDecoded = 0, lastBytes = 0;
            var lastFrame = Time.frameCount;
            while (true)
            {
                yield return new WaitForSecondsRealtime(interval);

                SubsystemManager.GetSubsystems(displays);
                var headset = InputDevices.GetDeviceAtXRNode(XRNode.Head);
                var line = $"[WebcamStream] XR display running: {displays.Exists(d => d.running)}"
                    + $", headset: {(headset.isValid ? headset.name : "none")}"
                    + $", app fps: {(Time.frameCount - lastFrame) / interval:0}";
                lastFrame = Time.frameCount;
                if (head != null)
                    line += $", head pos {head.position:F2} rot {head.eulerAngles:F0}"
                        + $", screen pos {screen.position:F2}, degrees off centre: "
                        + $"{Vector3.Angle(head.forward, screen.position - head.position):0}";

                var session = peer;
                if (session != null && session.ConnectionState == RTCPeerConnectionState.Connected)
                {
                    var request = session.GetStats();
                    yield return request;
                    if (session != peer || request.IsError) { Debug.Log(line); continue; }
                    foreach (var stats in request.Value.Stats.Values)
                    {
                        if (stats.Type != RTCStatsType.InboundRtp) continue;
                        var decoded = Number(stats, "framesDecoded");
                        var bytes = Number(stats, "bytesReceived");
                        line += $", video fps: {Math.Max(0, decoded - lastDecoded) / interval:0}"
                            + $", kbps: {Math.Max(0, bytes - lastBytes) * 8 / interval / 1000:0}"
                            + $", frames dropped: {Number(stats, "framesDropped")}"
                            + $", packets lost: {Number(stats, "packetsLost")}";
                        lastDecoded = decoded;
                        lastBytes = bytes;
                    }
                    if (latency != null) line += stages.Viewer(request.Value);
                    request.Value.Dispose();
                }
                var shown = screenMaterial.mainTexture;
                if (shown != null)
                    line += $", screen active: {screen.gameObject.activeInHierarchy}"
                        + $", drawn: {screen.GetComponent<Renderer>().isVisible}"
                        + $", picture brightness: {Brightness(shown):0.0}";
                if (latency != null) line += latency.Report();
                Debug.Log(line);
            }
        }

        void Update()
        {
            if (screenMaterial != null) latency?.Read(screenMaterial.mainTexture);
        }

        // Average of a tiny copy of the picture (0-255). 0 means the video texture is black.
        static float Brightness(Texture texture)
        {
            var small = RenderTexture.GetTemporary(32, 18, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(texture, small);
            var previous = RenderTexture.active;
            RenderTexture.active = small;
            var copy = new Texture2D(32, 18, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, 32, 18), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(small);
            var sum = 0f;
            var pixels = copy.GetPixels32();
            foreach (var p in pixels) sum += (p.r + p.g + p.b) / 3f;
            Destroy(copy);
            return sum / pixels.Length;
        }

        static long Number(RTCStats stats, string name)
        {
            return stats.Dict.TryGetValue(name, out var value) ? Convert.ToInt64(value) : 0;
        }

        // Places the screen right away, then again once head tracking reports a real pose.
        IEnumerator PlaceInFrontOfUser()
        {
            if (head == null) yield break;
            Place();

            var tracker = head.GetComponent<HeadTracker>();
            if (tracker == null) yield break;
            var deadline = Time.realtimeSinceStartup + 3;
            yield return new WaitUntil(() => tracker.HasPose || Time.realtimeSinceStartup > deadline);
            yield return null;
            Place();
        }

        void Place()
        {
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (forward == Vector3.zero) forward = Vector3.forward;
            transform.SetPositionAndRotation(
                head.position + forward * settings.screenDistanceMeters,
                Quaternion.LookRotation(forward));
        }

        IEnumerator Session()
        {
            var host = settings.senderAddress;
            var port = settings.signalingPort;

            if (string.IsNullOrWhiteSpace(host))
            {
                SetStatus("Looking for the sender...");
                var find = Discovery.Find(settings.discoveryPort, settings.pairingKey, 2000);
                yield return new WaitUntil(() => find.IsCompleted);
                if (find.IsFaulted || find.Result == null) yield break;
                host = find.Result.Address.ToString();
                port = find.Result.Port;
            }

            if (port < 1 || port > 65535)
            {
                SetStatus("Invalid port " + port);
                yield break;
            }

            SetStatus("Connecting to " + host);
            var client = new TcpClient(AddressFamily.InterNetwork);
            var connect = client.ConnectAsync(host.Trim(), port);
            var deadline = Time.realtimeSinceStartup + 5;
            yield return new WaitUntil(() => connect.IsCompleted || Time.realtimeSinceStartup > deadline);
            if (!connect.IsCompleted || connect.IsFaulted)
            {
                client.Close();
                yield break;
            }

            var link = connection = new SignalConnection(client, settings.pairingKey, false);
            var configuration = new RTCConfiguration { iceServers = new RTCIceServer[0] };
            var session = peer = new RTCPeerConnection(ref configuration);
            var failed = false;

            session.OnIceCandidate = candidate => link.Send(new SignalMessage
            {
                type = "ice",
                data = candidate.Candidate,
                mid = candidate.SdpMid,
                mLine = candidate.SdpMLineIndex ?? 0
            });
            session.OnConnectionStateChange = state =>
            {
                if (state == RTCPeerConnectionState.Failed || state == RTCPeerConnectionState.Closed) failed = true;
            };
            session.OnTrack = e =>
            {
                if (!(e.Track is VideoStreamTrack video)) return;
                remoteTrack = video;
                video.OnVideoReceived += ShowVideo;
            };

            var lastMessage = Time.realtimeSinceStartup;
            var negotiated = false;
            var nextPing = 0f;
            while (!link.Closed && !failed)
            {
                if (!link.TryReceive(out var message))
                {
                    if (!negotiated && Time.realtimeSinceStartup - lastMessage > 10) yield break;
                    if (negotiated && latency != null && Time.realtimeSinceStartup > nextPing)
                    {
                        nextPing = Time.realtimeSinceStartup + 1;
                        link.Send(LatencyProbe.Ping());
                    }
                    yield return null;
                    continue;
                }
                lastMessage = Time.realtimeSinceStartup;

                if (message.type == "hello")
                {
                    link.Send(new SignalMessage { type = "join" });
                }
                else if (message.type == "offer")
                {
                    var offer = new RTCSessionDescription { type = RTCSdpType.Offer, sdp = message.data };
                    var remote = session.SetRemoteDescription(ref offer);
                    yield return remote;
                    if (remote.IsError) { Debug.LogError(remote.Error.message); yield break; }

                    var answer = session.CreateAnswer();
                    yield return answer;
                    if (answer.IsError) { Debug.LogError(answer.Error.message); yield break; }

                    var description = answer.Desc;
                    link.Send(new SignalMessage { type = "answer", data = description.sdp });
                    var local = session.SetLocalDescription(ref description);
                    yield return local;
                    if (local.IsError) { Debug.LogError(local.Error.message); yield break; }
                    negotiated = true;
                }
                else if (message.type == "pong")
                {
                    latency?.OnPong(message);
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

        void ShowVideo(Texture texture)
        {
            Debug.Log($"[WebcamStream] Receiving video {texture.width}x{texture.height}");
            screenMaterial.mainTexture = texture;
            screen.localScale = new Vector3(screenWidth, screenWidth * texture.height / texture.width, 1);
            screen.gameObject.SetActive(true);
            label.gameObject.SetActive(false);
        }

        void BuildScreen()
        {
            screenMaterial = new Material(Resources.Load<Shader>("WebcamScreen"));

            var renderer = customScreen != null ? customScreen : CreateScreen();
            renderer.material = screenMaterial;
            screen = renderer.transform;
            screenWidth = customScreen != null || settings == null ? screen.localScale.x : settings.screenWidthMeters;
            screen.gameObject.SetActive(false);

            label = statusText != null ? statusText : CreateStatusText();
        }

        // Built by hand: CreatePrimitive adds a collider that IL2CPP stripping can remove.
        MeshRenderer CreateScreen()
        {
            var quad = new GameObject("Video Screen", typeof(MeshFilter), typeof(MeshRenderer));
            quad.GetComponent<MeshFilter>().mesh = new Mesh
            {
                vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) },
                uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) },
                triangles = new[] { 0, 2, 1, 2, 3, 1 }
            };
            quad.transform.SetParent(transform, false);
            return quad.GetComponent<MeshRenderer>();
        }

        TextMesh CreateStatusText()
        {
            var text = new GameObject("Status").AddComponent<TextMesh>();
            text.transform.SetParent(transform, false);
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontSize = 64;
            text.characterSize = 0.01f;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.GetComponent<MeshRenderer>().material = text.font.material;
            return text;
        }

        void SetStatus(string text)
        {
            if (label.text != text) Debug.Log("[WebcamStream] " + text);
            label.text = text;
            label.gameObject.SetActive(true);
            screen.gameObject.SetActive(false);
        }

        void CloseSession()
        {
            connection?.Dispose();
            connection = null;
            ReleaseTrack();
            peer?.Dispose();
            peer = null;
            if (screenMaterial != null) screenMaterial.mainTexture = null;
            if (label != null) SetStatus("Waiting for the sender...");
        }

        void ReleaseTrack()
        {
            if (remoteTrack == null) return;
            remoteTrack.OnVideoReceived -= ShowVideo;
            remoteTrack.Dispose();
            remoteTrack = null;
        }

        void OnDestroy()
        {
            connection?.Dispose();
            ReleaseTrack();
            peer?.Dispose();
            latency?.Release();
        }
    }
}
