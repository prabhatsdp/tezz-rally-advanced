using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Axle = TezzRally.MusafirSuspensionVisuals.Axle;
using Anchor = TezzRally.MusafirSuspensionVisuals.Anchor;
using Link = TezzRally.MusafirSuspensionVisuals.Link;

namespace TezzRally.Editor
{
    internal static class MusafirRunningGearBuilder
    {
        public static void Build(GameObject truck, string meshPath)
        {
            var root = truck.transform;
            var parts = truck.GetComponentsInChildren<Transform>(true);
            var gear = new GameObject("Articulated Running Gear").transform;
            gear.SetParent(root, false);
            var controller = truck.GetComponent<MusafirVehicleController>();
            var wheelSettings = new SerializedObject(controller).FindProperty("wheels");
            var wheels = Enumerable.Range(0, wheelSettings.arraySize).Select(i =>
            {
                var wheel = wheelSettings.GetArrayElementAtIndex(i);
                return (mount: (Transform)wheel.FindPropertyRelative("mount").objectReferenceValue,
                    visual: (Transform)wheel.FindPropertyRelative("visual").objectReferenceValue);
            }).ToDictionary(wheel => wheel.mount.name);
            var front = CaptureAxle("Front");
            var rear = CaptureAxle("Rear");
            var moving = new List<Link>();
            Directory.CreateDirectory(Path.GetDirectoryName(meshPath));
            AssetDatabase.Refresh();
            bool hasContainer = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);

            foreach (string axle in new[] { "Front", "Rear" })
            foreach (string side in new[] { "L", "R" })
            {
                string suffix = $"{axle}_{side}";
                var source = Read($"Suspension_{suffix}");
                var arms = source.Islands.Where(i => source.Bounds(i).size.z > .26f).ToArray();
                var shocks = source.Islands.Except(arms).ToArray();
                if (arms.Length != 1 || shocks.Length != 3)
                    throw new InvalidOperationException($"Unexpected suspension islands for {suffix}: {arms.Length} arms and {shocks.Length} shock pieces.");
                Anchor axleAnchor = axle == "Front" ? Anchor.FrontAxle : Anchor.RearAxle;
                AddLink($"Shock and Spring {suffix}", source, shocks, Vector3.up, axleAnchor, Anchor.Chassis);
                AddLink($"Radius Arm {suffix}", source, arms, axle == "Front" ? Vector3.back : Vector3.forward, axleAnchor, Anchor.Chassis);
            }

            var steering = Read("Front_SteeringLinkage");
            var steeringIslands = steering.Islands.OrderByDescending(i => steering.Bounds(i).size.x).ToArray();
            if (steeringIslands.Length != 2)
                throw new InvalidOperationException($"Expected two front steering links, got {steeringIslands.Length}.");
            AddLink("Front Tie Rod", steering, new[] { steeringIslands[0] }, Vector3.right, Anchor.FrontLeftKnuckle, Anchor.FrontRightKnuckle);
            AddLink("Front Drag Link", steering, new[] { steeringIslands[1] }, Vector3.right, Anchor.FrontLeftKnuckle, Anchor.Chassis);
            AddFrontHalfshaft(front.leftMount, Anchor.FrontLeftKnuckle, "Front Left Halfshaft");
            AddFrontHalfshaft(front.rightMount, Anchor.FrontRightKnuckle, "Front Right Halfshaft");

            var driveline = Read("Driveshafts_TransferCase");
            var shafts = driveline.Islands.Where(i => driveline.Bounds(i).size.z > .50f).ToArray();
            if (shafts.Length != 2 || driveline.Islands.Length < 3)
                throw new InvalidOperationException("Expected a transfer case and two separate driveshafts.");
            foreach (var shaft in shafts)
            {
                bool isFront = driveline.Bounds(shaft).center.z > 0;
                AddLink(isFront ? "Front Driveshaft" : "Rear Driveshaft", driveline, new[] { shaft }, Vector3.forward,
                    isFront ? Anchor.Chassis : Anchor.RearAxle, isFront ? Anchor.FrontAxle : Anchor.Chassis,
                    isFront ? 0 : .075f, isFront ? .075f : 0);
            }
            AddPiece("Transfer Case", driveline, driveline.Islands.Except(shafts), Vector3.zero, Quaternion.identity);

            truck.AddComponent<MusafirSuspensionVisuals>().Configure(controller, front, rear, moving.ToArray());
            EditorUtility.SetDirty(truck);
            AssetDatabase.SaveAssets();
            Debug.Log($"Articulated suspension baked with {moving.Count} live links and two axle assemblies.");

            Transform Part(string name) => parts.Single(part => part.name == name);

            Axle CaptureAxle(string name) => new Axle
            {
                leftMount = wheels[$"Mount_{name}_L"].mount,
                rightMount = wheels[$"Mount_{name}_R"].mount,
                leftWheel = wheels[$"Mount_{name}_L"].visual,
                rightWheel = wheels[$"Mount_{name}_R"].visual,
                pieces = new[] { Part($"Axle_{name}_Housing"), Part($"Axle_{name}_Hubs") }
            };

            SourceMesh Read(string name)
            {
                var part = Part(name);
                var renderer = part.GetComponent<MeshRenderer>();
                var mesh = new SourceMesh(part.GetComponent<MeshFilter>().sharedMesh,
                    root.worldToLocalMatrix * part.localToWorldMatrix, renderer.sharedMaterials);
                renderer.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                return mesh;
            }

            void AddFrontHalfshaft(Transform mount, Anchor knuckle, string name)
            {
                Vector3 hub = root.InverseTransformPoint(mount.position);
                float side = Mathf.Sign(hub.x);
                Vector3 axle = new Vector3(.48f * side, hub.y, hub.z);
                Vector3 end = hub - Vector3.right * (.035f * side);
                Quaternion rotation = Quaternion.LookRotation(end - axle, Vector3.up);
                var node = new GameObject(name).transform;
                node.SetParent(gear, false);
                node.SetLocalPositionAndRotation((axle + end) * .5f, rotation);
                var shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                shaft.name = "Shaft";
                shaft.transform.SetParent(node, false);
                shaft.transform.localRotation = Quaternion.Euler(90, 0, 0);
                shaft.transform.localScale = new Vector3(.084f, Vector3.Distance(axle, end) * .5f, .084f);
                UnityEngine.Object.DestroyImmediate(shaft.GetComponent<Collider>());
                shaft.GetComponent<MeshRenderer>().sharedMaterial = Part("Axle_Front_Hubs").GetComponent<MeshRenderer>().sharedMaterial;
                moving.Add(new Link { visual = node, restA = axle, restB = end, restRotation = rotation,
                    anchorA = Anchor.FrontAxle, anchorB = knuckle });
            }

            void AddLink(string name, SourceMesh mesh, int[] islands, Vector3 longitudinal, Anchor anchorA, Anchor anchorB,
                         float extendA = 0, float extendB = 0)
            {
                var points = mesh.Points(islands).ToArray();
                float lo = points.Min(v => Vector3.Dot(v, longitudinal));
                float hi = points.Max(v => Vector3.Dot(v, longitudinal));
                float band = (hi - lo) * .12f;
                Vector3 a = Center(points.Where(v => Vector3.Dot(v, longitudinal) <= lo + band));
                Vector3 b = Center(points.Where(v => Vector3.Dot(v, longitudinal) >= hi - band));
                float length = Vector3.Distance(a, b);
                Vector3 axis = (b - a).normalized;
                Quaternion orientation = Quaternion.LookRotation(axis, Mathf.Abs(axis.y) > .92f ? Vector3.forward : Vector3.up);
                Vector3 start = a - axis * extendA;
                Vector3 end = b + axis * extendB;
                moving.Add(new Link
                {
                    visual = AddPiece(name, mesh, islands, (start + end) * .5f, orientation,
                        (length + extendA + extendB) / length, (a + b) * .5f),
                    restA = start,
                    restB = end,
                    restRotation = orientation,
                    anchorA = anchorA,
                    anchorB = anchorB
                });
            }

            Transform AddPiece(string name, SourceMesh source, IEnumerable<int> islands, Vector3 position, Quaternion rotation,
                               float lengthScale = 1, Vector3? geometryCenter = null)
            {
                var item = new GameObject(name);
                item.transform.SetParent(gear, false);
                item.transform.SetLocalPositionAndRotation(position, rotation);
                var data = source.CreatePiece(name, islands, geometryCenter ?? position, rotation, lengthScale);
                var existing = AssetDatabase.LoadAllAssetsAtPath(meshPath).OfType<Mesh>().SingleOrDefault(mesh => mesh.name == name);
                if (existing)
                {
                    EditorUtility.CopySerialized(data, existing);
                    UnityEngine.Object.DestroyImmediate(data);
                    data = existing;
                }
                else if (hasContainer)
                    AssetDatabase.AddObjectToAsset(data, meshPath);
                else
                {
                    AssetDatabase.CreateAsset(data, meshPath);
                    hasContainer = true;
                }
                item.AddComponent<MeshFilter>().sharedMesh = data;
                item.AddComponent<MeshRenderer>().sharedMaterials = source.Materials;
                return item.transform;
            }
        }

        private static Vector3 Center(IEnumerable<Vector3> vertices)
        {
            var sum = Vector3.zero;
            int count = 0;
            foreach (var point in vertices)
            {
                sum += point;
                count++;
            }
            return sum / count;
        }

        private sealed class SourceMesh
        {
            private readonly Vector3[] points, normals;
            private readonly Vector2[] uv;
            private readonly int[][] triangles;
            private readonly int[] islands;
            public Material[] Materials { get; }
            public int[] Islands { get; }

            public SourceMesh(Mesh source, Matrix4x4 toRoot, Material[] materials)
            {
                Materials = materials;
                using var allData = MeshUtility.AcquireReadOnlyMeshData(source);
                var data = allData[0];
                using var vertices = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
                data.GetVertices(vertices);
                points = vertices.ToArray();
                data.GetNormals(vertices);
                normals = vertices.ToArray();
                if (source.HasVertexAttribute(VertexAttribute.TexCoord0))
                {
                    using var coords = new NativeArray<Vector2>(data.vertexCount, Allocator.Temp);
                    data.GetUVs(0, coords);
                    uv = coords.ToArray();
                }

                // Weld only for connectivity. Retain original vertices, normals and UV seams for rendering.
                var parent = Enumerable.Range(0, points.Length).ToArray();
                var welded = new Dictionary<Vector3Int, int>();
                var normalTransform = toRoot.inverse.transpose;
                for (int i = 0; i < points.Length; i++)
                {
                    var key = Vector3Int.RoundToInt(points[i] * 100000);
                    if (welded.TryGetValue(key, out int match))
                        parent[i] = match;
                    else
                        welded.Add(key, i);
                    points[i] = toRoot.MultiplyPoint3x4(points[i]);
                    normals[i] = normalTransform.MultiplyVector(normals[i]).normalized;
                }

                triangles = new int[data.subMeshCount][];
                for (int i = 0; i < triangles.Length; i++)
                {
                    using var indices = new NativeArray<int>(data.GetSubMesh(i).indexCount, Allocator.Temp);
                    data.GetIndices(indices, i);
                    triangles[i] = indices.ToArray();
                    for (int j = 0; j < indices.Length; j += 3)
                    {
                        int a = Find(indices[j]);
                        parent[Find(indices[j + 1])] = a;
                        parent[Find(indices[j + 2])] = a;
                    }
                }
                islands = Enumerable.Range(0, points.Length).Select(Find).ToArray();
                Islands = triangles.SelectMany(list => list).Select(index => islands[index]).Distinct().ToArray();

                int Find(int i)
                {
                    while (parent[i] != i)
                    {
                        parent[i] = parent[parent[i]];
                        i = parent[i];
                    }
                    return i;
                }
            }

            public IEnumerable<Vector3> Points(IEnumerable<int> groups)
            {
                var keep = groups.ToHashSet();
                return Enumerable.Range(0, points.Length).Where(i => keep.Contains(islands[i])).Select(i => points[i]);
            }

            public Bounds Bounds(int group)
            {
                var vertices = Points(new[] { group }).ToArray();
                var bounds = new Bounds(vertices[0], Vector3.zero);
                foreach (var point in vertices)
                    bounds.Encapsulate(point);
                return bounds;
            }

            public Mesh CreatePiece(string name, IEnumerable<int> groups, Vector3 position, Quaternion rotation, float lengthScale)
            {
                var included = groups.ToHashSet();
                var positions = new List<Vector3>();
                var normalList = new List<Vector3>();
                var uvList = new List<Vector2>();
                var map = new Dictionary<int, int>();
                var inverse = Quaternion.Inverse(rotation);
                var indices = new List<int>[triangles.Length];
                for (int i = 0; i < triangles.Length; i++)
                {
                    indices[i] = new List<int>();
                    var src = triangles[i];
                    for (int j = 0; j < src.Length; j += 3)
                    {
                        if (!included.Contains(islands[src[j]])) continue;
                        for (int k = 0; k < 3; k++)
                        {
                            int vertex = src[j + k];
                            if (!map.TryGetValue(vertex, out int output))
                            {
                                output = positions.Count;
                                map.Add(vertex, output);
                                Vector3 point = inverse * (points[vertex] - position);
                                point.z *= lengthScale;
                                positions.Add(point);
                                var normal = inverse * normals[vertex];
                                normal.z /= lengthScale;
                                normalList.Add(normal.normalized);
                                if (uv != null) uvList.Add(uv[vertex]);
                            }
                            indices[i].Add(output);
                        }
                    }
                }
                var mesh = new Mesh { name = name };
                mesh.SetVertices(positions);
                mesh.SetNormals(normalList);
                if (uv != null) mesh.SetUVs(0, uvList);
                mesh.subMeshCount = indices.Length;
                for (int i = 0; i < indices.Length; i++)
                    mesh.SetTriangles(indices[i], i, false);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
