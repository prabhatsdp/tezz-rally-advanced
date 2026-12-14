using System;
using UnityEngine;

namespace TezzRally
{
    [DefaultExecutionOrder(100), DisallowMultipleComponent]
    public sealed class MusafirCoupeRunningGear : MonoBehaviour
    {
        [Serializable]
        public struct Link
        {
            public Transform visual;
            public int wheel;
            public Vector3 chassisPoint;
            public Vector3 hubOffset;
            public Vector3 restSpan;
            public Quaternion restRotation;
        }

        [SerializeField] private MusafirBumpStopLabVehicleController vehicle;
        [SerializeField] private Transform[] hubs = Array.Empty<Transform>();
        [SerializeField] private Link[] links = Array.Empty<Link>();
        private Quaternion[] hubOffsets;

        public void Configure(MusafirBumpStopLabVehicleController controller, Transform[] carriers, Link[] runningGear)
        {
            vehicle = controller;
            hubs = carriers;
            links = runningGear;
        }

        private void Awake()
        {
            hubOffsets = Array.ConvertAll(hubs, hub => Quaternion.Inverse(transform.rotation) * hub.rotation);
        }

        private void LateUpdate() => UpdatePose();

        public void UpdatePose()
        {
            if (!vehicle || !vehicle.enabled || hubOffsets == null)
                return;

            for (int i = 0; i < hubs.Length; i++)
            {
                var hub = vehicle.GetRenderHubPose(i);
                hubs[i].SetPositionAndRotation(hub.position, hub.rotation * hubOffsets[i]);
            }

            foreach (var link in links)
            {
                var hub = vehicle.GetRenderHubPose(link.wheel);
                var end = transform.InverseTransformPoint(hub.position + hub.rotation * link.hubOffset);
                var span = end - link.chassisPoint;
                if (span.sqrMagnitude < 0.000001f)
                    continue;
                link.visual.SetLocalPositionAndRotation(link.chassisPoint,
                    Quaternion.FromToRotation(link.restSpan, span) * link.restRotation);
                link.visual.localScale = new Vector3(1, 1, span.magnitude / link.restSpan.magnitude);
            }
        }
    }
}
