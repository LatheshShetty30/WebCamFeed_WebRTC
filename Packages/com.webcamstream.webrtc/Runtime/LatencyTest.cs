using UnityEngine;

namespace WebcamStream
{
    /// <summary>
    /// For a scene that holds both a sender and a viewer: turns latency measurement on for
    /// that scene and shows the latest result on screen.
    /// </summary>
    public class LatencyTest : MonoBehaviour
    {
        // Awake runs before the sender and viewer read the setting in Start.
        void Awake()
        {
            LatencyProbe.Forced = true;
            LatencyProbe.LastReport = null;
        }

        void OnDestroy() => LatencyProbe.Forced = false;

        void OnGUI()
        {
            var text = LatencyProbe.LastReport ?? "Measuring. The first result takes about 10 seconds.";
            GUI.Box(new Rect(10, Screen.height - 50, Screen.width - 20, 40), text);
        }
    }
}
