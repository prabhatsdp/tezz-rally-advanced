using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace TezzRally.Editor
{
    internal static class VehicleSetup
    {
        [Serializable] internal sealed class Spec
        {
            public string wheelPrefix;
            public float wheelRadius, suspensionDistance;
            public Vector3 centerOfMass;
            public Beam[] beams;
        }

        [Serializable] internal sealed class Beam
        {
            public string lens, color;
            public float range, angle, intensity;
        }

        internal static void Configure(GameObject root, GameObject visual, Spec spec)
        {
            var body = root.GetComponent<Rigidbody>();
            if (!body || spec.wheelRadius <= 0 || spec.suspensionDistance <= 0)
                throw new InvalidDataException("Vehicle setup needs a root Rigidbody and positive wheel dimensions.");
            body.centerOfMass = spec.centerOfMass;

            var transforms = visual.GetComponentsInChildren<Transform>(true);
            foreach (var hinge in transforms.Where(item => item.name.EndsWith("_Hinge", StringComparison.Ordinal)))
                AlignPivot(hinge, root.transform.rotation);
            var wheels = new GameObject("WheelColliders");
            wheels.layer = root.layer;
            wheels.transform.SetParent(root.transform.Find("Collision"), false);
            foreach (var position in new[] { "FrontLeft", "FrontRight", "RearLeft", "RearRight" })
            {
                var pivot = transforms.SingleOrDefault(item => item.name == spec.wheelPrefix + position);
                if (!pivot || pivot.GetComponent<Renderer>())
                    throw new InvalidDataException($"Missing independent wheel pivot for {position}.");
                AlignPivot(pivot, root.transform.rotation);
                var mount = new GameObject("WheelCollider_" + position);
                mount.layer = root.layer;
                mount.transform.SetParent(wheels.transform, false);
                mount.transform.position = pivot.position + root.transform.up * (spec.suspensionDistance * .5f);
                var wheel = mount.AddComponent<WheelCollider>();
                wheel.radius = spec.wheelRadius;
                wheel.mass = 22f;
                wheel.suspensionDistance = spec.suspensionDistance;
                wheel.forceAppPointDistance = .22f;
                var spring = wheel.suspensionSpring;
                spring.spring = 28500f;
                spring.damper = 3400f;
                spring.targetPosition = .5f;
                wheel.suspensionSpring = spring;
            }

            if (spec.beams == null || spec.beams.Length == 0)
                return;

            var sockets = new GameObject("LightSockets");
            sockets.layer = root.layer;
            sockets.transform.SetParent(root.transform, false);
            var renderers = visual.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var beam in spec.beams)
            {
                var lens = renderers.SingleOrDefault(renderer => renderer.name == beam.lens + "_LOD0");
                if (!lens || !ColorUtility.TryParseHtmlString(beam.color, out Color color) ||
                    beam.range <= 0 || beam.angle <= 0 || beam.intensity <= 0)
                    throw new InvalidDataException($"Invalid beam specification for {beam.lens}.");
                var mount = new GameObject(beam.lens.Replace("_Lens", "_Beam"));
                mount.layer = root.layer;
                mount.transform.SetParent(sockets.transform, false);
                mount.transform.localPosition = root.transform.InverseTransformPoint(lens.bounds.center) + Vector3.forward * .07f;
                mount.transform.localRotation = Quaternion.Euler(4f, 0, 0);
                var spot = mount.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.color = color;
                spot.range = beam.range;
                spot.spotAngle = beam.angle;
                spot.intensity = beam.intensity;
                spot.shadows = LightShadows.None;
                spot.enabled = false;
            }
        }

        private static void AlignPivot(Transform pivot, Quaternion vehicleRotation)
        {
            // FBX keeps the Blender empty's Z-up orientation. Rebase the pivot
            // to Unity Y-up and preserve all the imported child mesh poses.
            var correction = Quaternion.Inverse(vehicleRotation) * pivot.rotation;
            pivot.rotation = vehicleRotation;
            foreach (Transform child in pivot)
                child.SetLocalPositionAndRotation(correction * child.localPosition, correction * child.localRotation);
        }
    }
}
