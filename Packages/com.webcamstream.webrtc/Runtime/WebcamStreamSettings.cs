using UnityEngine;

namespace WebcamStream
{
    /// <summary>
    /// Settings baked into both builds. Edit through Tools &gt; WebCam Stream.
    /// The asset lives in the consuming project's Assets/WebcamStream/Resources.
    /// </summary>
    public class WebcamStreamSettings : ScriptableObject
    {
        public const string ResourceName = "WebcamStreamSettings";

        [Header("Camera (sender)")]
        [Tooltip("WebCamTexture device name. Empty means the first camera found.")]
        public string cameraName = "";
        public int width = 1280;
        public int height = 720;
        public int fps = 30;
        public int maxBitrateKbps = 8000;

        [Header("Network")]
        public int signalingPort = 47800;
        public int discoveryPort = 47801;
        [Tooltip("Viewer only. Leave empty to find the sender automatically.")]
        public string senderAddress = "";
        [Tooltip("Shared secret. Sender and viewer must be built with the same value.")]
        public string pairingKey = "";

        [Header("Testing")]
        [Tooltip("Stamps a clock into the picture and logs the delay in the viewer. Set in both builds.")]
        public bool measureLatency;

        [Header("Viewer screen")]
        [Tooltip("Scene the viewer build buttons use. Empty means a generated default scene.")]
        public string viewerScene = "";
        public float screenWidthMeters = 2.4f;
        public float screenDistanceMeters = 2f;

        public static WebcamStreamSettings Load()
        {
            return Resources.Load<WebcamStreamSettings>(ResourceName);
        }
    }
}
