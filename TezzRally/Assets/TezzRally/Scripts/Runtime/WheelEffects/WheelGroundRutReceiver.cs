using System.Collections.Generic;
using UnityEngine;

namespace TezzRally
{
    [DisallowMultipleComponent]
    [AddComponentMenu("TezzRally/Wheel Ground Rut Receiver")]
    public sealed class WheelGroundRutReceiver : MonoBehaviour
    {
        [SerializeField, Tooltip("Optional rendered Unity Terrain. The receiver makes a private Terrain Data copy during play.")]
        private Terrain terrain;
        [SerializeField, Tooltip("Optional readable, subdivided render mesh. Set its local Y axis up. Uses the mesh on this object if unassigned.")]
        private MeshFilter meshFilter;
        [SerializeField, Min(.005f), Tooltip("Maximum depth in metres relative to the original surface.")]
        private float maximumDepth = .06f;
        [SerializeField, Min(.02f), Tooltip("Seconds between batches of visual ground updates.")]
        private float updateInterval = .10f;

        private readonly struct Stamp
        {
            internal readonly Vector2 start, end;
            internal readonly float radius, depth;

            internal Stamp(Vector2 start, Vector2 end, float radius, float depth)
            {
                this.start = start;
                this.end = end;
                this.radius = radius;
                this.depth = depth;
            }

            internal Vector2 Min => Vector2.Min(start, end) - Vector2.one * radius;
            internal Vector2 Max => Vector2.Max(start, end) + Vector2.one * radius;

            internal float DepthAt(Vector2 position)
            {
                Vector2 segment = end - start;
                float fraction = Mathf.Clamp01(Vector2.Dot(position - start, segment) / Mathf.Max(.000001f, segment.sqrMagnitude));
                float distance = Vector2.Distance(position, start + fraction * segment) / radius;
                return depth * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.48f, 1, distance)));
            }
        }

        private const float MeshCellMetres = .5f;
        private readonly List<Stamp> pending = new(64);
        private readonly Dictionary<Vector2Int, List<int>> meshCells = new();
        private Mesh originalMesh, rutMesh;
        private Vector3[] restVertices, rutVertices;
        private TerrainData originalTerrain, rutTerrain;
        private TerrainCollider terrainCollider;
        private float[,] restHeights, rutHeights;
        private Vector3 worldScale;
        private Transform groundTransform;
        private float timeToFlush;
        private bool initializationFailed;

        public void StampRut(Vector3 from, Vector3 to, float width, float depth)
        {
            if (!Application.isPlaying || !isActiveAndEnabled || depth <= 0 || initializationFailed) return;
            if (!rutMesh && !rutTerrain && !Initialize()) return;
            pending.Add(new Stamp(PlanarPoint(groundTransform.InverseTransformPoint(from)),
                PlanarPoint(groundTransform.InverseTransformPoint(to)), Mathf.Max(.02f, width * .5f),
                Mathf.Min(depth, maximumDepth)));
            if (pending.Count >= 256) FlushRuts();
        }

        private bool Initialize()
        {
            if (!terrain) terrain = GetComponent<Terrain>();
            if (terrain && terrain.terrainData)
            {
                groundTransform = terrain.transform;
                worldScale = PositiveScale(groundTransform.lossyScale);
                originalTerrain = terrain.terrainData;
                rutTerrain = Instantiate(originalTerrain);
                rutTerrain.name = originalTerrain.name + " (Wheel Ruts)";
                rutTerrain.hideFlags = HideFlags.DontSave;
                int resolution = rutTerrain.heightmapResolution;
                restHeights = originalTerrain.GetHeights(0, 0, resolution, resolution);
                rutHeights = (float[,])restHeights.Clone();
                terrainCollider = terrain.GetComponent<TerrainCollider>();
                TerrainData originalColliderData = terrainCollider ? terrainCollider.terrainData : null;
                terrain.terrainData = rutTerrain;
                if (terrainCollider && terrainCollider.terrainData != originalColliderData)
                    terrainCollider.terrainData = originalColliderData;
                return true;
            }

            if (!meshFilter) meshFilter = GetComponent<MeshFilter>();
            if (!meshFilter || !meshFilter.sharedMesh || !meshFilter.sharedMesh.isReadable)
            {
                initializationFailed = true;
                Debug.LogWarning("Wheel Ground Rut Receiver needs a Unity Terrain or a readable, subdivided render mesh.", this);
                return false;
            }

            groundTransform = meshFilter.transform;
            worldScale = PositiveScale(groundTransform.lossyScale);
            originalMesh = meshFilter.sharedMesh;
            rutMesh = Instantiate(originalMesh);
            rutMesh.name = originalMesh.name + " (Wheel Ruts)";
            rutMesh.hideFlags = HideFlags.DontSave;
            rutMesh.MarkDynamic();
            restVertices = originalMesh.vertices;
            rutVertices = (Vector3[])restVertices.Clone();
            var normals = originalMesh.normals;
            for (int i = 0; i < restVertices.Length; i++)
            {
                if (normals.Length == restVertices.Length && normals[i].y < .3f) continue;
                var cell = MeshCell(PlanarPoint(restVertices[i]));
                if (!meshCells.TryGetValue(cell, out var indices)) meshCells.Add(cell, indices = new List<int>());
                indices.Add(i);
            }
            meshFilter.sharedMesh = rutMesh;
            return true;
        }

        private void LateUpdate()
        {
            if (pending.Count == 0 || Time.time < timeToFlush) return;
            FlushRuts();
            timeToFlush = Time.time + updateInterval;
        }

        public void FlushRuts()
        {
            if (pending.Count == 0) return;
            if (rutTerrain) UpdateTerrain();
            else if (rutMesh) UpdateMesh();
            pending.Clear();
        }

        private void UpdateMesh()
        {
            bool changed = false;
            foreach (var stamp in pending)
            {
                var min = MeshCell(stamp.Min);
                var max = MeshCell(stamp.Max);
                for (int z = min.y; z <= max.y; z++)
                for (int x = min.x; x <= max.x; x++)
                {
                    if (!meshCells.TryGetValue(new Vector2Int(x, z), out var indices)) continue;
                    foreach (int i in indices)
                    {
                        float height = restVertices[i].y - stamp.DepthAt(PlanarPoint(restVertices[i])) / worldScale.y;
                        if (height >= rutVertices[i].y) continue;
                        rutVertices[i].y = height;
                        changed = true;
                    }
                }
            }

            if (!changed) return;
            rutMesh.SetVertices(rutVertices);
            rutMesh.RecalculateNormals();
            rutMesh.RecalculateBounds();
        }

        private void UpdateTerrain()
        {
            int last = rutTerrain.heightmapResolution - 1;
            Vector3 size = Vector3.Scale(rutTerrain.size, worldScale);
            var spacing = new Vector2(size.x / last, size.z / last);
            int minX = last, minZ = last, maxX = -1, maxZ = -1;
            foreach (var stamp in pending)
            {
                Vector2 min = stamp.Min, max = stamp.Max;
                int x0 = Mathf.Max(0, Mathf.CeilToInt(min.x / spacing.x));
                int x1 = Mathf.Min(last, Mathf.FloorToInt(max.x / spacing.x));
                int z0 = Mathf.Max(0, Mathf.CeilToInt(min.y / spacing.y));
                int z1 = Mathf.Min(last, Mathf.FloorToInt(max.y / spacing.y));
                for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    float height = Mathf.Max(0, restHeights[z, x] - stamp.DepthAt(new Vector2(x * spacing.x, z * spacing.y)) / size.y);
                    if (height >= rutHeights[z, x]) continue;
                    rutHeights[z, x] = height;
                    minX = Mathf.Min(minX, x);
                    minZ = Mathf.Min(minZ, z);
                    maxX = Mathf.Max(maxX, x);
                    maxZ = Mathf.Max(maxZ, z);
                }
            }

            if (maxX < minX) return;
            var block = new float[maxZ - minZ + 1, maxX - minX + 1];
            for (int z = minZ; z <= maxZ; z++)
            for (int x = minX; x <= maxX; x++) block[z - minZ, x - minX] = rutHeights[z, x];
            rutTerrain.SetHeightsDelayLOD(minX, minZ, block);
            rutTerrain.SyncHeightmap();
        }

        [ContextMenu("Clear Ground Ruts")]
        public void ClearGroundRuts()
        {
            pending.Clear();
            meshCells.Clear();
            if (rutMesh)
            {
                if (meshFilter && meshFilter.sharedMesh == rutMesh) meshFilter.sharedMesh = originalMesh;
                Destroy(rutMesh);
                rutMesh = null;
            }
            if (rutTerrain)
            {
                if (terrain && terrain.terrainData == rutTerrain)
                {
                    TerrainData colliderData = terrainCollider ? terrainCollider.terrainData : null;
                    terrain.terrainData = originalTerrain;
                    if (terrainCollider && terrainCollider.terrainData != colliderData) terrainCollider.terrainData = colliderData;
                }
                Destroy(rutTerrain);
                rutTerrain = null;
            }
            restVertices = rutVertices = null;
            restHeights = rutHeights = null;
            initializationFailed = false;
        }

        private void OnDisable() => ClearGroundRuts();

        private Vector2 PlanarPoint(Vector3 point) => new(point.x * worldScale.x, point.z * worldScale.z);
        private static Vector2Int MeshCell(Vector2 point) => Vector2Int.FloorToInt(point / MeshCellMetres);
        private static Vector3 PositiveScale(Vector3 scale) => new(Mathf.Max(.0001f, Mathf.Abs(scale.x)),
            Mathf.Max(.0001f, Mathf.Abs(scale.y)), Mathf.Max(.0001f, Mathf.Abs(scale.z)));
    }
}
