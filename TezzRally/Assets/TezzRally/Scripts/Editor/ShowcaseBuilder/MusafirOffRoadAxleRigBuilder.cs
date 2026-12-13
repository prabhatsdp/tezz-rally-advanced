using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TezzRally.Editor
{
    internal static class MusafirOffRoadAxleRigBuilder
    {
        public static void UpdatePrefab()
        {
            string path = MusafirOffRoadPlaygroundBuilder.PrefabPath;
            var truck = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Fit(truck);
                if (!PrefabUtility.SaveAsPrefabAsset(truck, path))
                    throw new IOException($"Could not save the Off-road axle rig to {path}.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(truck);
            }
        }

        internal static void Fit(GameObject truck)
        {
            var visuals = new SerializedObject(truck.GetComponent<MusafirTerrainSuspensionVisuals>());
            var hubPivots = visuals.FindProperty("hubPivots");
            if (hubPivots.arraySize == 4) return;

            var root = truck.transform;
            var parts = truck.GetComponentsInChildren<Transform>(true).ToLookup(part => part.name);
            var gear = Part("Articulated Running Gear");
            var wheelSettings = new SerializedObject(truck.GetComponent<MusafirTerrainVehicleController>()).FindProperty("wheels");
            var links = visuals.FindProperty("links");
            var housings = visuals.FindProperty("axleHousings");
            housings.arraySize = 2;
            hubPivots.arraySize = 4;

            for (int axle = 0; axle < 2; axle++)
            {
                string end = axle == 0 ? "Front" : "Rear";
                var housing = Part($"Axle_{end}_Housing");
                housing.position = Part($"{end} Physical Axle").position;
                PrefabUtility.RecordPrefabInstancePropertyModifications(housing);
                housings.GetArrayElementAtIndex(axle).objectReferenceValue = housing;

                var importedHubs = Part($"Axle_{end}_Hubs").GetComponent<MeshRenderer>();
                Material steel = importedHubs.sharedMaterial;
                importedHubs.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(importedHubs);

                for (int side = 0; side < 2; side++)
                {
                    int wheel = axle * 2 + side;
                    string label = side == 0 ? "Left" : "Right";
                    var mount = (Transform)wheelSettings.GetArrayElementAtIndex(wheel)
                        .FindPropertyRelative("mount").objectReferenceValue;
                    Vector3 center = root.InverseTransformPoint(mount.position);
                    Vector3 inward = side == 0 ? Vector3.right : Vector3.left;
                    var pivot = new GameObject($"{end} {label} Hub Pivot").transform;
                    pivot.SetParent(gear, false);
                    pivot.localPosition = center;
                    hubPivots.GetArrayElementAtIndex(wheel).objectReferenceValue = pivot;

                    // The carrier overlaps the inner spindle; the spindle ends inside the rim's center.
                    AddTube(pivot, "Hub Carrier", inward * .15f, inward * .035f, .176f, steel);
                    AddTube(pivot, "Wheel Spindle", inward * .065f, -inward * .055f, .094f, steel);

                    if (axle != 0) continue;
                    Vector3 steeringJoint = inward * .14f + new Vector3(0, .04f, .09f);
                    AddTube(pivot, "Steering Arm", inward * .095f, steeringJoint, .044f, steel);
                    FitEnd($"Front {label} Halfshaft", "restB", center + inward * .115f);
                    FitEnd("Front Tie Rod", side == 0 ? "restA" : "restB", center + steeringJoint);
                    if (side == 0)
                        FitEnd("Front Drag Link", "restA", center + steeringJoint);
                }
            }
            visuals.ApplyModifiedPropertiesWithoutUndo();

            Transform Part(string name) => parts[name].Single();

            void FitEnd(string name, string endpoint, Vector3 target)
            {
                var link = Enumerable.Range(0, links.arraySize).Select(links.GetArrayElementAtIndex)
                    .Single(item => item.FindPropertyRelative("visual").objectReferenceValue.name == name);
                var a = link.FindPropertyRelative("restA");
                var b = link.FindPropertyRelative("restB");
                var rotation = link.FindPropertyRelative("restRotation");
                var node = (Transform)link.FindPropertyRelative("visual").objectReferenceValue;
                Vector3 bind = b.vector3Value - a.vector3Value;
                link.FindPropertyRelative(endpoint).vector3Value = target;
                Vector3 span = b.vector3Value - a.vector3Value;
                rotation.quaternionValue = Quaternion.FromToRotation(bind, span) * rotation.quaternionValue;
                node.SetLocalPositionAndRotation((a.vector3Value + b.vector3Value) * .5f, rotation.quaternionValue);
                Vector3 scale = node.localScale;
                scale.z *= span.magnitude / bind.magnitude;
                node.localScale = scale;
            }
        }

        private static void AddTube(Transform pivot, string name, Vector3 from, Vector3 to, float diameter, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            var tube = part.transform;
            tube.SetParent(pivot, false);
            Vector3 span = to - from;
            tube.SetLocalPositionAndRotation((from + to) * .5f, Quaternion.FromToRotation(Vector3.up, span));
            tube.localScale = new Vector3(diameter, span.magnitude * .5f, diameter);
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
