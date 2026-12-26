using UnityEngine;
using UnityEngine.XR;

namespace WebcamStream
{
    /// <summary>Applies the headset pose to this transform. Does nothing without a headset.</summary>
    public class HeadTracker : MonoBehaviour
    {
        /// <summary>True once the headset has reported a pose.</summary>
        public bool HasPose { get; private set; }

        void OnEnable() => Application.onBeforeRender += Apply;

        void OnDisable() => Application.onBeforeRender -= Apply;

        void LateUpdate() => Apply();

        void Apply()
        {
            var device = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!device.isValid) return;

            if (device.TryGetFeatureValue(CommonUsages.centerEyePosition, out var position))
            {
                transform.localPosition = position;
                if (position != Vector3.zero) HasPose = true;
            }
            if (device.TryGetFeatureValue(CommonUsages.centerEyeRotation, out var rotation))
                transform.localRotation = rotation;
        }
    }
}
