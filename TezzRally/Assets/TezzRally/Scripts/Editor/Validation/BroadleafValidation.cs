using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TezzRally.Editor
{
    public static class BroadleafValidation
    {
        public static void Run()
        {
            var config = BroadleafShowcase.ReadConfig();
            foreach (var tree in config.trees)
                TreePrefabValidation.Check(tree.id, tree.capsuleRadius, tree.capsuleHeight, config.lodScreenHeights);
            foreach (var variant in config.variants)
                TreePrefabValidation.CheckVariant(variant.id, variant.baseId, "_Crown_");
            Debug.Log("TEZZ Broadleaf prefab validation passed.");
        }
    }

    internal static class TreePrefabValidation
    {
        internal static void Check(string id, float radius, float height, float[] heights)
        {
            var prefab = Prefab(id);
            var group = prefab.GetComponent<LODGroup>();
            var trunk = prefab.GetComponentInChildren<CapsuleCollider>(true);
            Require(group && prefab.GetComponentsInChildren<LODGroup>(true).Length == 1 &&
                trunk && prefab.GetComponentsInChildren<Collider>(true).Length == 1 &&
                !prefab.GetComponentInChildren<Rigidbody>(true), $"Unexpected LOD or physics components on {id}");
            Require(trunk.direction == 1 && trunk.center.y > 0 &&
                Mathf.Abs(trunk.center.y - trunk.height / 2 + .035f) < .002f &&
                Mathf.Approximately(trunk.radius, radius) && Mathf.Approximately(trunk.height, height) &&
                trunk.sharedMaterial && trunk.sharedMaterial.name == "PM_Wood" &&
                prefab.layer == LayerMask.NameToLayer("RallyEnvironment"), $"Trunk collider mismatch on {id}");

            var levels = group.GetLODs();
            Require(levels.Length == 3 &&
                levels.Select(level => level.screenRelativeTransitionHeight).SequenceEqual(heights),
                $"LOD thresholds differ on {id}");
            var counts = levels.Select(level => level.renderers.Sum(ValidateRenderer)).ToArray();
            var path = AssetPipeline.ModelRoot + $"Vegetation/{id}.asset.json";
            var manifest = JsonUtility.FromJson<AssetPipeline.Manifest>(File.ReadAllText(path));
            Require(counts[0] == manifest.triangleCount && counts[0] > counts[1] && counts[1] > counts[2],
                $"Triangle counts differ on {id}");

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var level = instance.GetComponent<LODGroup>().GetLODs()[0];
                var points = level.renderers.SelectMany(renderer =>
                    renderer.GetComponent<MeshFilter>().sharedMesh.vertices.Select(renderer.transform.TransformPoint)).ToArray();
                var bounds = new Bounds(points[0], Vector3.zero);
                foreach (var point in points)
                    bounds.Encapsulate(point);
                Require((bounds.size - manifest.unityDimensions).magnitude < .022f &&
                    Mathf.Abs(bounds.min.y) < .002f, $"Bounds or ground datum differ on {id}");
                Debug.Log($"TEZZ {id}: {string.Join("/", counts)} triangles, {bounds.size:F2} m, static Wood capsule.");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        internal static void CheckVariant(string id, string baseId, string treatmentToken)
        {
            var prefab = Prefab(id);
            var source = Prefab(baseId);
            Require(PrefabUtility.GetPrefabAssetType(prefab) == PrefabAssetType.Variant,
                $"{id} is not linked as a prefab variant.");
            var parts = prefab.GetComponentsInChildren<MeshFilter>(true);
            var sourceParts = source.GetComponentsInChildren<MeshFilter>(true).ToDictionary(part => part.name);
            Require(parts.Length == sourceParts.Count && parts.All(part =>
                sourceParts.TryGetValue(part.name, out var original) && part.sharedMesh == original.sharedMesh),
                $"{id} changes source geometry.");
            var foliage = parts.Where(part => part.name.Contains(treatmentToken, StringComparison.Ordinal)).ToArray();
            Require(foliage.Length > 0 && foliage.All(part =>
                part.GetComponent<Renderer>().sharedMaterial != sourceParts[part.name].GetComponent<Renderer>().sharedMaterial),
                $"{id} lacks the foliage material override on one or more LODs.");
            Debug.Log($"TEZZ {id} reuses all {parts.Length} base meshes and overrides foliage across its LODs.");
        }

        private static int ValidateRenderer(Renderer renderer)
        {
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            Require(mesh && mesh.HasVertexAttribute(VertexAttribute.Normal) && mesh.HasVertexAttribute(VertexAttribute.TexCoord0),
                $"Missing transferred normals or UVs on {renderer.name}");
            foreach (var material in renderer.sharedMaterials)
            {
                Require(material && material.shader.name == "Universal Render Pipeline/Lit" &&
                    material.GetTexture("_BaseMap") is Texture2D texture && texture.width == 512 && texture.height == 512 &&
                    texture.mipmapCount == 10, $"Missing 512px mipmapped atlas on {renderer.name}");
                if (renderer.name.Contains("_Spray_", StringComparison.Ordinal))
                    Require(material.IsKeywordEnabled("_ALPHATEST_ON") && material.GetFloat("_Cull") == 0 &&
                        Mathf.Approximately(material.GetFloat("_Cutoff"), .42f), $"Invalid foliage clip on {renderer.name}");
            }
            return Enumerable.Range(0, mesh.subMeshCount).Sum(index => (int)mesh.GetIndexCount(index) / 3);
        }

        private static GameObject Prefab(string id)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BroadleafShowcase.Prefabs + id + ".prefab");
            return prefab ? prefab : throw new FileNotFoundException($"Missing vegetation prefab {id}");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidDataException(message);
        }
    }
}
