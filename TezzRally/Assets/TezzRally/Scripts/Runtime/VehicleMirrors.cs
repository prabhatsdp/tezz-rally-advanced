using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TezzRally
{
    [DefaultExecutionOrder(200), DisallowMultipleComponent]
    public sealed class VehicleMirrors : MonoBehaviour
    {
        [Serializable]
        public sealed class Surface
        {
            public Renderer glass;
            public Transform bottomLeft, bottomRight, topLeft;
            [NonSerialized] public RenderTexture texture;
        }

        [SerializeField] private Surface[] mirrors = Array.Empty<Surface>();
        private static readonly int MirrorTexture = Shader.PropertyToID("_MirrorTex");
        private static readonly int ReflectionOn = Shader.PropertyToID("_ReflectionOn");
        private MaterialPropertyBlock block;
        private readonly UniversalRenderPipeline.SingleCameraRequest request = new();
        private Camera reflectionCamera;
        private float nextUpdate;
        private bool active;
        private const float UpdateInterval = 1f / 30;

        public void Configure(Surface[] surfaces) => mirrors = surfaces;

        private void LateUpdate()
        {
            var viewer = Camera.main;
            var inspection = viewer ? viewer.GetComponent<MusafirInspectionCamera>() : null;
            if (!inspection || !inspection.IsCockpitFor(transform))
            {
                if (active) ShowFallback();
                return;
            }

            if (Time.unscaledTime < nextUpdate && active) return;
            nextUpdate = Time.unscaledTime + UpdateInterval;
            RenderViews(viewer);
        }

        public int RenderViews(Camera viewer)
        {
            if (!viewer || mirrors.Length == 0) return 0;
            EnsureCamera(viewer);
            if (!RenderPipeline.SupportsRenderRequest(reflectionCamera, request)) return 0;

            // Mirrors use one bounce. Keep the panes out of their own camera passes.
            foreach (var mirror in mirrors)
                mirror.glass.forceRenderingOff = true;
            int views = 0;
            try
            {
                foreach (var mirror in mirrors)
                {
                    if (!Reflect(viewer.transform.position, mirror))
                    {
                        SetGlass(mirror, false);
                        continue;
                    }
                    request.destination = mirror.texture;
                    RenderPipeline.SubmitRenderRequest(reflectionCamera, request);
                    SetGlass(mirror, true);
                    views++;
                }
            }
            finally
            {
                foreach (var mirror in mirrors)
                    mirror.glass.forceRenderingOff = false;
            }
            active = views != 0;
            return views;
        }

        private bool Reflect(Vector3 eye, Surface mirror)
        {
            Vector3 left = mirror.bottomRight.position;
            Vector3 right = mirror.bottomLeft.position;
            Vector3 across = (right - left).normalized;
            Vector3 up = (mirror.topLeft.position - right).normalized;
            Vector3 normal = Vector3.Cross(across, up).normalized;
            float distance = Vector3.Dot(eye - left, normal);
            if (distance <= .025f) return false;

            Vector3 reflectedEye = eye - normal * (2 * distance);
            float near = distance + .002f;
            float scale = near / distance;
            Vector3 lower = left - reflectedEye;
            float l = Vector3.Dot(across, lower) * scale;
            float r = Vector3.Dot(across, right - reflectedEye) * scale;
            float b = Vector3.Dot(up, lower) * scale;
            float t = Vector3.Dot(up, mirror.topLeft.position - reflectedEye) * scale;

            reflectionCamera.transform.SetPositionAndRotation(reflectedEye, Quaternion.LookRotation(normal, up));
            reflectionCamera.nearClipPlane = near;
            reflectionCamera.projectionMatrix = Matrix4x4.Frustum(l, r, b, t, near, reflectionCamera.farClipPlane);

            if (!mirror.texture)
            {
                int height = Mathf.Clamp(Mathf.RoundToInt(256 * (t - b) / (r - l)), 64, 160);
                mirror.texture = new RenderTexture(256, height, 16, RenderTextureFormat.ARGB32)
                    { name = mirror.glass.name + " view", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            }
            return true;
        }

        private void EnsureCamera(Camera viewer)
        {
            if (!reflectionCamera)
            {
                var node = new GameObject("Mirror Render Camera");
                node.transform.SetParent(transform, false);
                reflectionCamera = node.AddComponent<Camera>();
                reflectionCamera.enabled = false;
                reflectionCamera.clearFlags = CameraClearFlags.Skybox;
                reflectionCamera.farClipPlane = 120;
                reflectionCamera.allowHDR = false;
                reflectionCamera.allowMSAA = false;
                reflectionCamera.GetUniversalAdditionalCameraData().renderShadows = false;
            }
            reflectionCamera.backgroundColor = viewer.backgroundColor;
            reflectionCamera.clearFlags = viewer.clearFlags;
            reflectionCamera.cullingMask = viewer.cullingMask;
        }

        private void SetGlass(Surface mirror, bool show)
        {
            if (!mirror.glass) return;
            block ??= new MaterialPropertyBlock();
            mirror.glass.GetPropertyBlock(block);
            if (show) block.SetTexture(MirrorTexture, mirror.texture);
            block.SetFloat(ReflectionOn, show ? 1 : 0);
            mirror.glass.SetPropertyBlock(block);
        }

        private void ShowFallback()
        {
            foreach (var mirror in mirrors)
                SetGlass(mirror, false);
            active = false;
        }

        private void OnDisable() => ShowFallback();

        private void OnDestroy()
        {
            foreach (var mirror in mirrors)
                if (mirror.texture)
                {
                    mirror.texture.Release();
                    Destroy(mirror.texture);
                }
            if (reflectionCamera) Destroy(reflectionCamera.gameObject);
        }
    }
}
