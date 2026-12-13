using System;
using UnityEngine;

namespace TezzRally
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class MusafirSuspensionVisuals : MonoBehaviour
    {
        public enum Anchor { Chassis, FrontAxle, RearAxle, FrontLeftKnuckle, FrontRightKnuckle }

        [Serializable]
        public sealed class Axle
        {
            public Transform leftMount, rightMount, leftWheel, rightWheel;
            public Transform[] pieces;
            private Pose[] restPieces;
            public Vector3 RestLeft { get; private set; }
            public Vector3 RestRight { get; private set; }
            public Vector3 LiveLeft { get; private set; }
            public Vector3 LiveRight { get; private set; }
            private Vector3 restCenter, liveCenter;
            private Quaternion rotation;

            public void Capture(Transform root)
            {
                RestLeft = root.InverseTransformPoint(leftMount.position);
                RestRight = root.InverseTransformPoint(rightMount.position);
                restCenter = (RestLeft + RestRight) * .5f;
                Quaternion toLocal = Quaternion.Inverse(root.rotation);
                restPieces = new Pose[pieces.Length];
                for (int i = 0; i < pieces.Length; i++)
                    restPieces[i] = new Pose(root.InverseTransformPoint(pieces[i].position), toLocal * pieces[i].rotation);
            }

            public void Apply(Transform root)
            {
                LiveLeft = root.InverseTransformPoint(leftWheel.position);
                LiveRight = root.InverseTransformPoint(rightWheel.position);
                liveCenter = (LiveLeft + LiveRight) * .5f;
                rotation = Quaternion.FromToRotation(RestRight - RestLeft, LiveRight - LiveLeft);
                for (int i = 0; i < pieces.Length; i++)
                {
                    var rest = restPieces[i];
                    pieces[i].SetPositionAndRotation(root.TransformPoint(Point(rest.position)), root.rotation * rotation * rest.rotation);
                }
            }

            public Vector3 Point(Vector3 rest) => liveCenter + rotation * (rest - restCenter);
        }

        [Serializable]
        public struct Link
        {
            public Transform visual;
            public Vector3 restA, restB;
            public Quaternion restRotation;
            public Anchor anchorA, anchorB;
        }

        [SerializeField] private MusafirVehicleController vehicle;
        [SerializeField] private Axle front, rear;
        [SerializeField] private Link[] links = Array.Empty<Link>();

        public void Configure(MusafirVehicleController controller, Axle frontAxle, Axle rearAxle, Link[] movingLinks)
        {
            vehicle = controller;
            front = frontAxle;
            rear = rearAxle;
            links = movingLinks;
        }

        private void Awake()
        {
            front.Capture(transform);
            rear.Capture(transform);
        }

        private void LateUpdate() => UpdatePose();

        public void UpdatePose()
        {
            front.Apply(transform);
            rear.Apply(transform);
            Quaternion steer = Quaternion.AngleAxis(vehicle.SteeringAngle, Vector3.up);
            foreach (var link in links)
            {
                Vector3 a = Point(link.anchorA, link.restA, steer);
                Vector3 b = Point(link.anchorB, link.restB, steer);
                Vector3 rest = link.restB - link.restA;
                Vector3 live = b - a;
                Quaternion rotation = Quaternion.FromToRotation(rest, live) * link.restRotation;
                link.visual.SetLocalPositionAndRotation((a + b) * .5f, rotation);
                link.visual.localScale = new Vector3(1, 1, Mathf.Max(.01f, live.magnitude / rest.magnitude));
            }
        }

        private Vector3 Point(Anchor anchor, Vector3 rest, Quaternion steer) => anchor switch
        {
            Anchor.FrontAxle => front.Point(rest),
            Anchor.RearAxle => rear.Point(rest),
            Anchor.FrontLeftKnuckle => front.Point(front.RestLeft + steer * (rest - front.RestLeft)),
            Anchor.FrontRightKnuckle => front.Point(front.RestRight + steer * (rest - front.RestRight)),
            _ => rest
        };
    }
}
