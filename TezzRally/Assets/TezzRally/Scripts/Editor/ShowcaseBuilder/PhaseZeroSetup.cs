using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TezzRally.Editor
{
    public static class PhaseZeroSetup
    {
        internal const string ScenePath = AssetPipeline.Root + "Scenes/Templates/ShowcaseTemplate.unity";
        private const string LightingRoot = AssetPipeline.Root + "Rendering/Lighting/";
        private const string SurfaceRoot = AssetPipeline.Root + "Physics/Materials/";
        private const string VolumeRoot = AssetPipeline.Root + "Rendering/Volumes/";
        private const string SkyRoot = AssetPipeline.Root + "Art/Skyboxes/";

        [Serializable] private sealed class LightingSource
        {
            public string id, sun, skyTop, skyHorizon, ambientSky, ambientGround, fog;
            public float elevation, azimuth, intensity, fogDensity, ambientStrength, shadowStrength, bloom, exposure;
        }

        [Serializable] private sealed class LightingSources
        {
            public LightingSource[] profiles;
        }

        public static void Create()
        {
            if (File.Exists(ScenePath))
                throw new IOException("The showcase scene already exists. Preserve it and create new scenes from a copy.");
            var source = JsonUtility.FromJson<LightingSources>(File.ReadAllText("../Config/lighting.json"));
            var profiles = new System.Collections.Generic.Dictionary<string, ShowcaseLightingProfile>();
            foreach (var profile in source.profiles)
                profiles.Add(profile.id, SaveLighting(profile));
            ConfigureLayers();
            ConfigureSurfaces();
            BuildScene(profiles["GoldenHour"], profiles["Neutral"]);
            Debug.Log("TEZZ Phase 0 showcase, five lighting profiles and physics settings generated.");
        }

        internal static ShowcaseLightingProfile LoadLighting(string id) =>
            AssetDatabase.LoadAssetAtPath<ShowcaseLightingProfile>(LightingRoot + id + ".asset");

        private static ShowcaseLightingProfile SaveLighting(LightingSource source)
        {
            string path = LightingRoot + source.id + ".asset";
            var existing = LoadLighting(source.id);
            if (existing)
                return existing;

            string skyPath = SkyRoot + "Sky_" + source.id + ".mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (!sky)
            {
                sky = new Material(Shader.Find("TezzRally/Showcase Sky"));
                sky.SetColor("_SkyTop", ParseColor(source.skyTop));
                sky.SetColor("_SkyHorizon", ParseColor(source.skyHorizon));
                AssetDatabase.CreateAsset(sky, skyPath);
            }

            string volumePath = VolumeRoot + source.id + ".asset";
            var volume = AssetDatabase.LoadAssetAtPath<VolumeProfile>(volumePath);
            if (!volume)
            {
                volume = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(volume, volumePath);
                var tonemapping = volume.Add<Tonemapping>(true);
                tonemapping.mode.value = TonemappingMode.ACES;
                AssetDatabase.AddObjectToAsset(tonemapping, volume);
                var color = volume.Add<ColorAdjustments>(true);
                color.postExposure.value = source.exposure;
                AssetDatabase.AddObjectToAsset(color, volume);
                if (source.bloom > 0)
                {
                    var bloom = volume.Add<Bloom>();
                    bloom.intensity.Override(source.bloom);
                    bloom.threshold.Override(1.2f);
                    AssetDatabase.AddObjectToAsset(bloom, volume);
                }
            }

            var profile = ScriptableObject.CreateInstance<ShowcaseLightingProfile>();
            profile.sunAngles = new Vector2(source.elevation, source.azimuth);
            profile.sunColor = ParseColor(source.sun);
            profile.sunIntensity = source.intensity;
            profile.shadowStrength = source.shadowStrength;
            profile.ambientSky = ParseColor(source.ambientSky);
            profile.ambientGround = ParseColor(source.ambientGround);
            profile.ambientStrength = source.ambientStrength;
            profile.fogColor = ParseColor(source.fog);
            profile.fogDensity = source.fogDensity;
            profile.skybox = sky;
            profile.volume = volume;
            AssetDatabase.CreateAsset(profile, path);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static void ConfigureLayers()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = settings.FindProperty("layers");
            string[] names = {"RallyEnvironment", "RallyDynamic", "RallyVehicle", "RallyWater"};
            for (int index = 0; index < names.Length; index++)
            {
                var layer = layers.GetArrayElementAtIndex(index + 8);
                if (!string.IsNullOrEmpty(layer.stringValue) && layer.stringValue != names[index])
                    throw new InvalidOperationException($"Layer {index + 8} is already occupied.");
                layer.stringValue = names[index];
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureSurfaces()
        {
            SaveSurface("Asphalt", 0.75f, 0.65f);
            SaveSurface("Gravel", 0.62f, 0.52f);
            SaveSurface("Dirt", 0.59f, 0.48f);
            SaveSurface("Mud", 0.47f, 0.35f);
            SaveSurface("Grass", 0.53f, 0.44f);
            SaveSurface("Rock", 0.70f, 0.59f);
            SaveSurface("Wood", 0.59f, 0.50f);
            SaveSurface("Metal", 0.48f, 0.38f);
            SaveSurface("Rubber", 0.88f, 0.76f);
            SaveSurface("Plastic", 0.42f, 0.34f);
            SaveSurface("Concrete", 0.74f, 0.64f);
            AssetDatabase.SaveAssets();
        }

        private static void SaveSurface(string name, float staticFriction, float dynamicFriction)
        {
            string path = SurfaceRoot + "PM_" + name + ".physicMaterial";
            if (AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path))
                return;
            var material = new PhysicsMaterial("PM_" + name)
            {
                staticFriction = staticFriction,
                dynamicFriction = dynamicFriction,
                bounciness = name == "Rubber" ? 0.22f : 0.04f,
                frictionCombine = PhysicsMaterialCombine.Average,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            AssetDatabase.CreateAsset(material, path);
        }

        private static void BuildScene(ShowcaseLightingProfile golden, ShowcaseLightingProfile neutral)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var catalog = new GameObject("A | Catalog");
            var environment = new GameObject("B | Environment");
            var stage = new GameObject("Stage ground");
            var cameras = new GameObject("Cameras");
            var lights = new GameObject("Lighting");
            var sun = new GameObject("Directional Sun").AddComponent<Light>();
            sun.transform.SetParent(lights.transform);
            sun.type = LightType.Directional;
            var volume = new GameObject("Global Volume").AddComponent<Volume>();
            volume.transform.SetParent(lights.transform);
            volume.isGlobal = true;
            var rig = lights.AddComponent<ShowcaseLighting>();
            rig.Configure(sun, volume, golden, neutral);

            var ground = SaveStageMaterial("Ground", "#888970");
            var pad = SaveStageMaterial("Catalog", "#C5B5A1");
            var grass = SaveStageMaterial("Environment", "#9BAA50");
            var marks = SaveStageMaterial("Scale", "#64636B");
            CreateBox("Ground plane", stage, new Vector3(0, -0.17f, 0), new Vector3(180, 0.30f, 180), ground, true);
            CreateBox("Catalog platform", catalog, new Vector3(-7.3f, 0.05f, 0), new Vector3(12.8f, 0.18f, 12), pad, true);
            CreateBox("Environment platform", environment, new Vector3(7.3f, 0.035f, 0), new Vector3(13, 0.15f, 12), grass, true);
            foreach (float column in new[] {-11f, -7.3f, -3.6f})
            foreach (float row in new[] {-3.6f, 0f, 3.6f})
            foreach (float offset in new[] {-0.14f, 0.14f})
                CreateBox("Asset position mark", catalog, new Vector3(column + offset, 0.146f, row),
                    new Vector3(0.14f, 0.006f, 0.024f), marks, false);
            CreateBox("5 m ground rule", catalog, new Vector3(-10, 0.148f, -5),
                new Vector3(5, 0.009f, 0.035f), marks, false);
            for (int metre = 0; metre <= 5; metre++)
                CreateBox($"Rule {metre} m", catalog, new Vector3(-12.5f + metre, 0.148f, -5),
                    new Vector3(0.027f, 0.01f, metre is 0 or 5 ? 0.30f : 0.14f), marks, false);

            CreateCamera("Overview", cameras, new Vector3(10, 13, -42), new Vector3(0, 3, 0), 38, true);
            CreateCamera("Catalog Orthographic", cameras, new Vector3(-7.3f, 15, -11),
                new Vector3(-7.3f, 0, 0), 8, false, true);
            CreateCamera("Perspective Inspection", cameras, new Vector3(-10, 5, -8), new Vector3(-7, 1, 0), 45, false);
            CreateCamera("Gameplay Elevated", cameras, new Vector3(12, 11, -10), new Vector3(7, 0, 0), 48, false);

            rig.Apply(golden);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Could not save showcase template.");
            EditorBuildSettings.scenes = new[] {new EditorBuildSettingsScene(ScenePath, true)};
            AssetDatabase.SaveAssets();
        }

        private static GameObject CreateBox(string name, GameObject parent, Vector3 center,
            Vector3 dimensions, Material material, bool solid)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent.transform);
            box.transform.localPosition = center;
            box.transform.localScale = dimensions;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!solid)
                UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
            return box;
        }

        private static void CreateCamera(string name, GameObject parent, Vector3 position, Vector3 aim,
            float view, bool enabled, bool orthographic = false)
        {
            var camera = new GameObject(name).AddComponent<Camera>();
            camera.transform.SetParent(parent.transform);
            camera.transform.position = position;
            camera.transform.LookAt(aim);
            camera.orthographic = orthographic;
            if (orthographic)
                camera.orthographicSize = view;
            else
                camera.fieldOfView = view;
            camera.farClipPlane = 220;
            camera.allowHDR = true;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            camera.enabled = enabled;
            if (enabled)
                camera.tag = "MainCamera";
        }

        private static Material SaveStageMaterial(string name, string hex)
        {
            string path = AssetPipeline.Root + $"Art/Materials/M_Showcase_{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing)
                return existing;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", ParseColor(hex));
            material.SetFloat("_Smoothness", 0.12f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Color ParseColor(string hex) => ColorUtility.TryParseHtmlString(hex, out Color color)
            ? color : throw new InvalidDataException($"Invalid lighting color {hex}.");
    }
}
