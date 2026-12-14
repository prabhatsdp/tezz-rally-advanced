using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TezzRally
{
    internal sealed class TireMarkMeshPool
    {
        internal readonly struct Edge
        {
            internal readonly Vector3 left, right;
            internal readonly float phase, opacity;

            internal Edge(Vector3 left, Vector3 right, float phase, float opacity)
            {
                this.left = left;
                this.right = right;
                this.phase = phase;
                this.opacity = opacity;
            }
        }

        private static readonly int MarkTime = Shader.PropertyToID("_MarkTime");
        private static readonly int SourceBlend = Shader.PropertyToID("_SourceBlend");
        private static readonly int SurfaceBlend = Shader.PropertyToID("_SurfaceBlend");
        private readonly Transform root;
        private readonly int maxChunks, segmentsPerChunk;
        private readonly List<Chunk> chunks = new();
        private readonly Dictionary<Material, Material> surfaceMaterials = new();
        private readonly MaterialPropertyBlock properties = new();
        private uint sequence;

        internal TireMarkMeshPool(Transform root, int maxChunks, int segmentsPerChunk)
        {
            this.root = root;
            this.maxChunks = maxChunks;
            this.segmentsPerChunk = segmentsPerChunk;
        }

        internal int SegmentCount
        {
            get
            {
                int count = 0;
                foreach (var chunk in chunks) count += chunk.Segments;
                return count;
            }
        }

        internal void Add(Edge from, Edge to, WheelSurfaceEffectProfile.TireMarks settings, float time)
        {
            Material material = ResolveMaterial(settings);
            Chunk free = null, oldest = null;
            foreach (var chunk in chunks)
            {
                if (chunk.Segments == 0 || chunk.Expires <= time)
                {
                    free ??= chunk;
                    continue;
                }

                if (chunk.Material == material && chunk.Segments < segmentsPerChunk)
                {
                    Write(chunk);
                    return;
                }

                if (oldest == null || chunk.LastWrite < oldest.LastWrite) oldest = chunk;
            }

            if (free == null && chunks.Count < maxChunks)
            {
                free = new Chunk(root, segmentsPerChunk);
                chunks.Add(free);
            }

            free ??= oldest;
            free.Clear();
            free.Renderer.sharedMaterial = material;
            Write(free);

            void Write(Chunk target) => target.Add(from, to, settings, time, ++sequence);
        }

        private Material ResolveMaterial(WheelSurfaceEffectProfile.TireMarks settings)
        {
            Material original = settings.material;
            if (settings.finish == WheelSurfaceEffectProfile.MarkFinish.TintedOverlay || !original.HasProperty(SurfaceBlend))
                return original;
            if (surfaceMaterials.TryGetValue(original, out var material)) return material;

            material = new Material(original) { name = original.name, hideFlags = HideFlags.DontSave };
            material.SetFloat(SourceBlend, (float)BlendMode.DstColor);
            material.SetFloat(SurfaceBlend, 1);
            surfaceMaterials.Add(original, material);
            return material;
        }

        internal void Draw(float time)
        {
            properties.SetFloat(MarkTime, time);
            foreach (var chunk in chunks)
            {
                if (chunk.Segments == 0) continue;
                if (chunk.Expires <= time) chunk.Clear();
                else
                {
                    chunk.Upload();
                    chunk.Renderer.SetPropertyBlock(properties);
                }
            }
        }

        internal void Clear()
        {
            foreach (var chunk in chunks) chunk.Clear();
        }

        internal void Release()
        {
            foreach (var chunk in chunks) Object.Destroy(chunk.Mesh);
            foreach (var material in surfaceMaterials.Values) Object.Destroy(material);
            surfaceMaterials.Clear();
        }

        private sealed class Chunk
        {
            private readonly List<Vector3> positions;
            private readonly List<Vector2> textureCoords;
            private readonly List<Vector4> fadeData;
            private readonly List<Vector4> finishData;
            private readonly List<Vector3> acrossDirections;
            private readonly List<Color32> colors;
            private readonly List<int> triangles;
            private bool dirty;

            internal readonly Mesh Mesh;
            internal readonly MeshRenderer Renderer;
            internal Material Material => Renderer.sharedMaterial;
            internal int Segments => triangles.Count / 6;
            internal float Expires { get; private set; }
            internal uint LastWrite { get; private set; }

            internal Chunk(Transform root, int capacity)
            {
                positions = new List<Vector3>(capacity * 4);
                textureCoords = new List<Vector2>(capacity * 4);
                fadeData = new List<Vector4>(capacity * 4);
                finishData = new List<Vector4>(capacity * 4);
                acrossDirections = new List<Vector3>(capacity * 4);
                colors = new List<Color32>(capacity * 4);
                triangles = new List<int>(capacity * 6);
                var item = new GameObject("Tire marks", typeof(MeshFilter), typeof(MeshRenderer));
                item.transform.SetParent(root, false);
                Mesh = new Mesh { name = "Tire mark strip" };
                Mesh.MarkDynamic();
                item.GetComponent<MeshFilter>().sharedMesh = Mesh;
                Renderer = item.GetComponent<MeshRenderer>();
                Renderer.shadowCastingMode = ShadowCastingMode.Off;
                Renderer.receiveShadows = false;
                Renderer.lightProbeUsage = LightProbeUsage.Off;
                Renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                Renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                Renderer.enabled = false;
            }

            internal void Add(Edge from, Edge to, WheelSurfaceEffectProfile.TireMarks settings, float time, uint sequence)
            {
                int start = positions.Count;
                float lifetime = Mathf.Max(.1f, settings.lifetime);
                Vector4 fade = new(time, lifetime, Mathf.Clamp(settings.fadeTime, 0, lifetime), settings.vanishDistance);
                positions.Add(from.left);
                positions.Add(from.right);
                positions.Add(to.left);
                positions.Add(to.right);
                textureCoords.Add(new Vector2(0, from.phase));
                textureCoords.Add(new Vector2(1, from.phase));
                textureCoords.Add(new Vector2(0, to.phase));
                textureCoords.Add(new Vector2(1, to.phase));
                Color startColor = settings.color, endColor = settings.color;
                startColor.a *= from.opacity;
                endColor.a *= to.opacity;
                colors.Add(startColor);
                colors.Add(startColor);
                colors.Add(endColor);
                colors.Add(endColor);
                bool rut = settings.finish == WheelSurfaceEffectProfile.MarkFinish.ShadedRut;
                Vector4 finish = new(settings.surfaceDarkening, rut ? settings.reliefDepth : 0, settings.rutWidth, settings.rimHighlight);
                Vector3 fromAcross = (from.right - from.left).normalized;
                Vector3 toAcross = (to.right - to.left).normalized;
                for (int i = 0; i < 4; i++)
                {
                    fadeData.Add(fade);
                    finishData.Add(finish);
                    acrossDirections.Add(i < 2 ? fromAcross : toAcross);
                }
                triangles.Add(start);
                triangles.Add(start + 2);
                triangles.Add(start + 1);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
                triangles.Add(start + 3);
                Expires = Mathf.Max(Expires, time + lifetime);
                LastWrite = sequence;
                dirty = true;
            }

            internal void Upload()
            {
                if (!dirty) return;
                dirty = false;
                Mesh.SetVertices(positions);
                Mesh.SetUVs(0, textureCoords);
                Mesh.SetUVs(1, fadeData);
                Mesh.SetUVs(2, finishData);
                Mesh.SetUVs(3, acrossDirections);
                Mesh.SetColors(colors);
                Mesh.SetTriangles(triangles, 0);
                Renderer.enabled = true;
            }

            internal void Clear()
            {
                positions.Clear();
                textureCoords.Clear();
                fadeData.Clear();
                finishData.Clear();
                acrossDirections.Clear();
                colors.Clear();
                triangles.Clear();
                Mesh.Clear();
                Renderer.enabled = dirty = false;
                Expires = 0;
            }
        }
    }
}
