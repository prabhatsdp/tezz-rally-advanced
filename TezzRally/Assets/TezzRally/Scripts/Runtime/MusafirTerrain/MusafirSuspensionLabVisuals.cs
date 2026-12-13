using System;
using UnityEngine;
using Anchor = TezzRally.MusafirSuspensionVisuals.Anchor;
using Link = TezzRally.MusafirSuspensionVisuals.Link;

namespace TezzRally
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class MusafirSuspensionLabVisuals : MonoBehaviour
    {
        [SerializeField] private MusafirAdjustableSuspensionController vehicle;
        [SerializeField] private Transform[] axleHousings = Array.Empty<Transform>();
        [SerializeField] private Transform[] hubPivots = Array.Empty<Transform>();
        [SerializeField] private Link[] links = Array.Empty<Link>();
        [SerializeField] private float chassisLift;

        private readonly Pose[] rest = new Pose[(int)Anchor.FrontRightKnuckle + 1];
        private readonly Pose[] live = new Pose[(int)Anchor.FrontRightKnuckle + 1];
        private readonly Quaternion[] housingRotation = new Quaternion[2];
        private Vector3[] linkScale;

        private void Awake()
        {
            for (int i = 0; i < axleHousings.Length; i++)
            {
                var axle = vehicle.GetAxleTransform(i * 2);
                housingRotation[i] = Quaternion.Inverse(axle.rotation) * axleHousings[i].rotation;
            }
            ReadFrames(rest);
            linkScale = Array.ConvertAll(links, link => link.visual.localScale);
        }

        private void LateUpdate() => UpdatePose();

        public void UpdatePose()
        {
            ReadFrames(live);
            for (int i = 0; i < axleHousings.Length; i++)
            {
                var axle = vehicle.GetAxleTransform(i * 2);
                axleHousings[i].SetPositionAndRotation(axle.position, axle.rotation * housingRotation[i]);
            }
            for (int i = 0; i < hubPivots.Length; i++)
            {
                Pose hub = vehicle.GetRenderHubPose(i);
                hubPivots[i].SetPositionAndRotation(hub.position, hub.rotation);
            }
            for (int i = 0; i < links.Length; i++)
            {
                var link = links[i];
                Vector3 a = Point(link.anchorA, link.restA);
                Vector3 b = Point(link.anchorB, link.restB);
                Vector3 bind = link.restB - link.restA;
                Vector3 span = b - a;
                Quaternion rotation = Quaternion.FromToRotation(bind, span) * link.restRotation;
                link.visual.SetLocalPositionAndRotation((a + b) * .5f, rotation);
                Vector3 scale = linkScale[i];
                scale.z *= Mathf.Max(.01f, span.magnitude / bind.magnitude);
                link.visual.localScale = scale;
            }
        }

        private void ReadFrames(Pose[] poses)
        {
            var front = vehicle.GetAxleTransform(0);
            var rear = vehicle.GetAxleTransform(2);
            poses[(int)Anchor.FrontAxle] = InChassis(new Pose(front.position, front.rotation));
            poses[(int)Anchor.RearAxle] = InChassis(new Pose(rear.position, rear.rotation));
            poses[(int)Anchor.FrontLeftKnuckle] = InChassis(vehicle.GetRenderHubPose(0));
            poses[(int)Anchor.FrontRightKnuckle] = InChassis(vehicle.GetRenderHubPose(1));
        }

        private Pose InChassis(Pose pose) => new Pose(transform.InverseTransformPoint(pose.position),
            Quaternion.Inverse(transform.rotation) * pose.rotation);

        private Vector3 Point(Anchor anchor, Vector3 point)
        {
            if (anchor == Anchor.Chassis) return point + Vector3.up * chassisLift;
            Pose bind = rest[(int)anchor];
            Pose frame = live[(int)anchor];
            return frame.position + frame.rotation * (Quaternion.Inverse(bind.rotation) * (point - bind.position));
        }
    }
}
