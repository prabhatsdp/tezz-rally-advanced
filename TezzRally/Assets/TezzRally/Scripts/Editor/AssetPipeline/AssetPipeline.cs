using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace TezzRally.Editor
{
    internal sealed class AssetModelImport : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(AssetPipeline.ModelRoot, StringComparison.Ordinal) ||
                !assetPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) ||
                !File.Exists(Path.ChangeExtension(assetPath, ".asset.json")))
                return;

            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1;
            importer.useFileScale = true;
            importer.bakeAxisConversion = true;
            importer.preserveHierarchy = true;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.addCollider = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        }
    }

    public static class AssetPipeline
    {
        internal const string Root = "Assets/TezzRally/";
        internal const string ModelRoot = Root + "Art/Models/";
        private const string PrefabRoot = Root + "Prefabs/";
        private const string SurfaceRoot = Root + "Physics/Materials/";

        [Serializable] internal sealed class MaterialSlot
        {
            public string slot, baseColor, unityMaterialPath, unityBaseTexturePath;
            public MaterialFinish finish;
        }

        [Serializable] internal sealed class MaterialFinish
        {
            public string surface;
            public float smoothness, metallic, emission;
        }

        [Serializable] internal sealed class PrimitiveShape
        {
            public Vector3 center, size;
            public float height, radius;
        }

        [Serializable] internal sealed class PhysicsSpec
        {
            public string classification, collider, surface, proxy;
            public float mass = 1;
            public PrimitiveShape primitive;
            public string[] compound;
            public VehicleSetup.Spec vehicle;
        }

        [Serializable] internal sealed class Manifest
        {
            public int schemaVersion, triangleCount;
            public string assetId, category, unityModelPath, unityPrefabPath;
            public Vector3 unityDimensions;
            public bool requireUv;
            public MaterialSlot[] materials;
            public float[] lodScreenHeights;
            public PhysicsSpec physics;
        }

        [MenuItem("TezzRally/Pipeline/Build Prefab From Selected Manifest")]
        private static void BuildSelected()
        {
            Build(AssetDatabase.GetAssetPath(Selection.activeObject), false);
        }

        public static void BuildFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-tezzManifest");
            if (index < 0 || index + 1 >= args.Length)
                throw new ArgumentException("Provide -tezzManifest Assets/TezzRally/Art/Models/Category/Asset.asset.json.");
            Build(args[index + 1], args.Contains("-tezzReplacePrefab"));
        }

        internal static GameObject Build(string manifestPath, bool replace)
        {
            if (!manifestPath.StartsWith(ModelRoot, StringComparison.Ordinal) ||
                !Regex.IsMatch(manifestPath.Substring(ModelRoot.Length),
                    @"\A[A-Za-z][A-Za-z0-9_]*/[A-Za-z][A-Za-z0-9_]*\.asset\.json\z"))
                throw new ArgumentException("Choose a staged .asset.json manifest under TezzRally/Art/Models.");

            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath));
            if (manifest == null || manifest.schemaVersion != 1 || manifest.physics == null ||
                !SafeSegment(manifest.assetId) || !SafeSegment(manifest.category))
                throw new InvalidDataException("Unsupported or invalid asset manifest.");

            string suffix = $"{manifest.category}/{manifest.assetId}";
            if (manifestPath != ModelRoot + suffix + ".asset.json" ||
                manifest.unityModelPath != ModelRoot + suffix + ".fbx" ||
                manifest.unityPrefabPath != PrefabRoot + suffix + ".prefab")
                throw new InvalidDataException("Manifest paths do not match its asset ID and category.");

            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(manifest.unityPrefabPath);
            if (existing && !replace)
            {
                Debug.Log($"TEZZ preserved existing prefab {manifest.unityPrefabPath}");
                return existing;
            }

            AssetDatabase.ImportAsset(manifest.unityModelPath, ImportAssetOptions.ForceSynchronousImport);
            var model = RequireAsset<GameObject>(manifest.unityModelPath);
            var slots = (manifest.materials ?? Array.Empty<MaterialSlot>()).ToDictionary(slot => slot.slot);
            var root = new GameObject(manifest.assetId);
            try
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
                visual.transform.SetParent(root.transform, false);
                visual.name = "Visual";
                var filters = visual.GetComponentsInChildren<MeshFilter>(true);
                var proxies = filters.Where(filter => filter.name.StartsWith("COL_", StringComparison.Ordinal)).ToArray();
                foreach (var renderer in visual.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (proxies.Any(proxy => proxy.gameObject == renderer.gameObject))
                    {
                        renderer.enabled = false;
                        continue;
                    }

                    renderer.sharedMaterials = renderer.sharedMaterials.Select(material =>
                    {
                        if (!material || !slots.TryGetValue(material.name, out var slot))
                            throw new InvalidDataException($"Unmapped imported material on {renderer.name}.");
                        return ResolveMaterial(manifest.category, slot);
                    }).ToArray();
                }

                Bounds bounds = ValidateGeometry(filters.Except(proxies), manifest);
                ConfigurePhysics(root, proxies, bounds, manifest.physics);
                if (!string.IsNullOrEmpty(manifest.physics.vehicle?.wheelPrefix))
                    VehicleSetup.Configure(root, visual, manifest.physics.vehicle);
                ConfigureLods(root, visual, manifest.lodScreenHeights);
                Directory.CreateDirectory(Path.GetDirectoryName(manifest.unityPrefabPath));
                AssetDatabase.Refresh();
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, manifest.unityPrefabPath, out bool success);
                if (!success)
                    throw new IOException($"Could not save {manifest.unityPrefabPath}");
                AssetDatabase.SaveAssets();
                Debug.Log($"TEZZ built {manifest.unityPrefabPath}, LOD0 bounds {bounds.size:F3} m.");
                return prefab;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static bool SafeSegment(string value) =>
            value != null && Regex.IsMatch(value, @"\A[A-Za-z][A-Za-z0-9_]*\z");

        private static T RequireAsset<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException("Missing Unity asset", path);

        private static void CheckProjectPath(string path, string prefix)
        {
            if (!path.StartsWith(prefix, StringComparison.Ordinal) ||
                path.Split('/').Any(part => part is "." or ".." or "") || path.Contains('\\'))
                throw new InvalidDataException($"Invalid TezzRally asset path {path}.");
        }

        internal static Material ResolveMaterial(string category, MaterialSlot slot)
        {
            if (!string.IsNullOrEmpty(slot.unityMaterialPath))
            {
                CheckProjectPath(slot.unityMaterialPath, Root + "Art/");
                return RequireAsset<Material>(slot.unityMaterialPath);
            }
            if (!SafeSegment(slot.slot) || !ColorUtility.TryParseHtmlString(slot.baseColor, out var color))
                throw new InvalidDataException($"Invalid name or color for slot {slot.slot}.");

            string folder = Root + "Art/Materials/" + category;
            string path = $"{folder}/{slot.slot}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing)
                return existing;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader)
                throw new InvalidOperationException("Missing URP Lit shader.");

            Texture2D texture = null;
            if (!string.IsNullOrEmpty(slot.unityBaseTexturePath))
            {
                CheckProjectPath(slot.unityBaseTexturePath, Root + "Art/Textures/");
                texture = RequireAsset<Texture2D>(slot.unityBaseTexturePath);
            }
            var material = new Material(shader) { name = slot.slot, enableInstancing = true };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.15f);
            if (texture)
                material.SetTexture("_BaseMap", texture);
            if (!string.IsNullOrEmpty(slot.finish?.surface))
            {
                var finish = slot.finish;
                material.SetFloat("_Smoothness", finish.smoothness);
                material.SetFloat("_Metallic", finish.metallic);
                if (finish.surface == "Transparent")
                {
                    material.SetFloat("_Surface", 1);
                    material.SetFloat("_Blend", 0);
                    material.SetFloat("_Cull", 0);
                    material.SetFloat("_PreserveSpecularLighting", 0);
                    material.SetFloat("_ReceiveShadows", 0);
                }
                if (finish.emission > 0)
                {
                    material.SetColor("_EmissionColor", color * finish.emission);
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                BaseShaderGUI.SetMaterialKeywords(material);
            }
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Bounds ValidateGeometry(IEnumerable<MeshFilter> filters, Manifest manifest)
        {
            Bounds? result = null;
            long triangles = 0;
            foreach (var filter in filters)
            {
                var mesh = filter.sharedMesh;
                if (!mesh || mesh.vertexCount == 0 ||
                    !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal) ||
                    (manifest.requireUv && !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)))
                    throw new InvalidDataException($"Missing geometry, normals or required UVs on {filter.name}.");
                if (Regex.IsMatch(filter.name, @"_LOD[1-9]\d*$"))
                    continue;

                for (int submesh = 0; submesh < mesh.subMeshCount; submesh++)
                    triangles += (long)mesh.GetIndexCount(submesh) / 3;
                foreach (var vertex in mesh.vertices)
                {
                    var point = filter.transform.TransformPoint(vertex);
                    if (!float.IsFinite(point.x) || !float.IsFinite(point.y) || !float.IsFinite(point.z))
                        throw new InvalidDataException($"Non-finite imported vertex on {filter.name}.");
                    var combined = result ?? new Bounds(point, Vector3.zero);
                    combined.Encapsulate(point);
                    result = combined;
                }
            }
            if (!result.HasValue || triangles != manifest.triangleCount)
                throw new InvalidDataException($"Expected {manifest.triangleCount} LOD0 triangles, got {triangles}.");
            var difference = result.Value.size - manifest.unityDimensions;
            float tolerance = Mathf.Max(0.01f, manifest.unityDimensions.magnitude * 0.005f);
            if (difference.magnitude > tolerance)
                throw new InvalidDataException($"Expected {manifest.unityDimensions} m, imported {result.Value.size} m.");
            return result.Value;
        }

        internal static void ConfigurePhysics(GameObject root, MeshFilter[] proxies, Bounds bounds, PhysicsSpec spec)
        {
            bool dynamic = spec.classification == "Dynamic" || spec.classification == "Vehicle";
            bool kinematic = spec.classification == "Kinematic";
            if (!dynamic && !kinematic && spec.classification is not ("Static" or "Decorative" or "Water"))
                throw new InvalidDataException($"Unrecognized physics classification {spec.classification}.");
            if (spec.classification == "Static")
                GameObjectUtility.SetStaticEditorFlags(root, StaticEditorFlags.BatchingStatic);
            if ((spec.classification == "Decorative" && spec.collider != "None") ||
                ((dynamic || kinematic) && spec.collider is ("StaticMesh" or "None")) ||
                (spec.classification == "Water" && spec.collider is not ("None" or "TriggerBox")) ||
                (spec.classification != "Water" && spec.collider == "TriggerBox"))
                throw new InvalidDataException("Collider is incompatible with the physics classification.");
            if (spec.collider == "None")
                return;

            var collision = new GameObject("Collision");
            collision.transform.SetParent(root.transform, false);
            SetLayer(root, spec.classification == "Water" ? "RallyWater" :
                spec.classification == "Vehicle" ? "RallyVehicle" :
                dynamic || kinematic ? "RallyDynamic" : "RallyEnvironment");
            var shape = spec.primitive;
            // JsonUtility can supply an empty object for a missing inline class.
            if (shape != null && shape.center == Vector3.zero && shape.size == Vector3.zero &&
                shape.height == 0 && shape.radius == 0)
                shape = null;

            var colliders = new List<Collider>();
            switch (spec.collider)
            {
                case "Box":
                case "TriggerBox":
                    var box = collision.AddComponent<BoxCollider>();
                    var size = shape?.size ?? bounds.size;
                    if (!(size.x > 0 && size.y > 0 && size.z > 0))
                        throw new InvalidDataException("Box collider requires a positive size on each axis.");
                    box.center = shape?.center ?? bounds.center;
                    box.size = size;
                    box.isTrigger = spec.collider == "TriggerBox";
                    colliders.Add(box);
                    break;
                case "Capsule":
                    var capsule = collision.AddComponent<CapsuleCollider>();
                    float height = shape?.height ?? bounds.size.y;
                    float radius = shape?.radius ?? Mathf.Min(bounds.extents.x, bounds.extents.z, bounds.extents.y);
                    if (!(radius > 0 && height >= 2 * radius))
                        throw new InvalidDataException("Capsule needs a positive radius and a height of at least its diameter.");
                    capsule.center = shape?.center ?? bounds.center;
                    capsule.height = height;
                    capsule.radius = radius;
                    colliders.Add(capsule);
                    break;
                case "StaticMesh":
                case "ConvexMesh":
                    var proxy = proxies.SingleOrDefault(filter => filter.name == spec.proxy);
                    if (!proxy)
                        throw new InvalidDataException("Mesh collider requires an explicit COL_ proxy.");
                    collision.transform.SetPositionAndRotation(proxy.transform.position, proxy.transform.rotation);
                    collision.transform.localScale = proxy.transform.lossyScale;
                    var mesh = collision.AddComponent<MeshCollider>();
                    mesh.sharedMesh = proxy.sharedMesh;
                    mesh.convex = spec.collider == "ConvexMesh";
                    colliders.Add(mesh);
                    break;
                case "CompoundBox":
                    if (spec.compound == null || spec.compound.Length == 0 ||
                        spec.compound.Distinct().Count() != spec.compound.Length)
                        throw new InvalidDataException("Compound boxes need unique named COL_ proxies.");
                    foreach (var name in spec.compound)
                    {
                        var source = proxies.SingleOrDefault(filter => filter.name == name);
                        if (!source || !source.sharedMesh)
                            throw new InvalidDataException($"Missing box proxy {name}.");
                        var part = new GameObject(name);
                        part.layer = root.layer;
                        part.transform.SetParent(collision.transform);
                        part.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                        part.transform.localScale = source.transform.lossyScale;
                        var compoundBox = part.AddComponent<BoxCollider>();
                        compoundBox.center = source.sharedMesh.bounds.center;
                        compoundBox.size = source.sharedMesh.bounds.size;
                        colliders.Add(compoundBox);
                    }
                    break;
                default:
                    throw new InvalidDataException($"Unsupported collider {spec.collider}.");
            }
            if (!string.IsNullOrEmpty(spec.surface))
            {
                if (!SafeSegment(spec.surface))
                    throw new InvalidDataException("Invalid surface name.");
                var material = RequireAsset<PhysicsMaterial>(SurfaceRoot + "PM_" + spec.surface + ".physicMaterial");
                foreach (var collider in colliders)
                    collider.sharedMaterial = material;
            }

            if (dynamic || kinematic)
            {
                if (!float.IsFinite(spec.mass) || spec.mass <= 0)
                    throw new InvalidDataException("Rigidbody mass must be a positive number.");
                var body = root.AddComponent<Rigidbody>();
                body.mass = spec.mass;
                body.isKinematic = kinematic;
                body.useGravity = dynamic;
                body.interpolation = dynamic ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
            }
        }

        private static void SetLayer(GameObject root, string name)
        {
            int layer = LayerMask.NameToLayer(name);
            if (layer < 0)
                throw new InvalidOperationException($"Missing project layer {name}.");
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = layer;
        }

        private static void ConfigureLods(GameObject root, GameObject visual, float[] heights)
        {
            if (heights == null || heights.Length == 0)
                return;
            // Unity recognizes FBX _LOD names as well. The manifest owns the prefab thresholds.
            foreach (var imported in visual.GetComponentsInChildren<LODGroup>(true))
                UnityEngine.Object.DestroyImmediate(imported);
            var renderers = visual.GetComponentsInChildren<Renderer>(true).Where(renderer => renderer.enabled).ToArray();
            var lods = new LOD[heights.Length];
            for (int index = 0; index < heights.Length; index++)
            {
                int lodIndex = index;
                var level = renderers.Where(renderer =>
                    renderer.name.EndsWith($"_LOD{lodIndex}", StringComparison.Ordinal)).ToArray();
                if (level.Length == 0 || heights[index] <= 0f || heights[index] > 1f ||
                    (index > 0 && heights[index] >= heights[index - 1]))
                    throw new InvalidDataException("LOD groups require named renderers and descending transition heights.");
                lods[index] = new LOD(heights[index], level);
            }
            if (lods.Sum(lod => lod.renderers.Length) != renderers.Length)
                throw new InvalidDataException("Every visual renderer must belong to a named LOD.");
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
        }
    }
}
