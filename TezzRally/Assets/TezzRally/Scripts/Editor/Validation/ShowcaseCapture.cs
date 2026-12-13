using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TezzRally.Editor
{
    internal static class ShowcaseCapture
    {
        internal static void Capture(Camera camera, string path, int width = 1440, int height = 900)
        {
            var request = new UniversalRenderPipeline.SingleCameraRequest();
            if (!RenderPipeline.SupportsRenderRequest(camera, request))
                throw new InvalidOperationException("URP capture is unavailable.");
            var previous = RenderTexture.active;
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            bool previousBatcherSetting = pipeline.useSRPBatcher;
            bool previousGraphicsBatcherSetting = GraphicsSettings.useScriptableRenderPipelineBatching;
            var destination = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                // On the tested Metal editor, consecutive offscreen draws reused a material constant buffer.
                // The override is limited to evidence capture. Project quality settings stay enabled.
                pipeline.useSRPBatcher = false;
                GraphicsSettings.useScriptableRenderPipelineBatching = false;
                request.destination = destination;
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = destination;
                pixels.ReadPixels(new Rect(0, 0, destination.width, destination.height), 0, 0);
                pixels.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                pipeline.useSRPBatcher = previousBatcherSetting;
                GraphicsSettings.useScriptableRenderPipelineBatching = previousGraphicsBatcherSetting;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(destination);
                UnityEngine.Object.DestroyImmediate(pixels);
            }
        }
    }
}
