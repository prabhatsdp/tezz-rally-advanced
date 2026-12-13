using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static TezzRally.VehicleColorCustomizer;

namespace TezzRally.Editor
{
    public static class Flash72Showcase
    {
        private const string Vehicle = "Vehicle_Flash72_01_";
        private const string MaterialPrefix = "M_Flash72_";
        private const string TextureDir = AssetPipeline.Root + "Art/Textures/Vehicles/Flash72/";
        private const string MaterialDir = AssetPipeline.Root + "Art/Materials/Vehicles/Flash72/";
        private const string ModelDir = AssetPipeline.ModelRoot + "Vehicles/";
        internal const string ScenePath = AssetPipeline.Root + "Scenes/Showcases/Vehicles/Flash72ColorShowcase.unity";

        [Serializable] private sealed class PaletteFile { public Palette[] variants; }
        [Serializable] private sealed class Palette
        {
            public string variant;
            public string[] colors;
            public bool nose;
        }
        private readonly struct Slot
        {
            public readonly Renderer renderer;
            public readonly int index;
            public readonly Material material;
            public string Part => renderer.name;
            public string Finish => material.name.StartsWith(MaterialPrefix)
                ? material.name.Substring(MaterialPrefix.Length) : material.name;
            public Slot(Renderer renderer, int index, Material material)
            {
                this.renderer = renderer;
                this.index = index;
                this.material = material;
            }
            public Binding Bind(string property, bool maskDelta = false, bool tintAlpha = false) =>
                new Binding { renderer = renderer, materialSlot = index, property = property,
                              maskDelta = maskDelta, tintAlpha = tintAlpha };
        }

        [MenuItem("TezzRally/Vehicles/Build Flash 72 Color Showcase")]
        public static void Build()
        {
            var paletteFile = JsonUtility.FromJson<PaletteFile>(File.ReadAllText(TextureDir + "Flash72PaletteDefaults.json"));
            PrepareGlass();
            var prefabs = new Dictionary<string, GameObject>();
            foreach (var palette in paletteFile.variants)
            {
                string manifestPath = ModelDir + Vehicle + palette.variant + ".asset.json";
                var manifest = JsonUtility.FromJson<AssetPipeline.Manifest>(File.ReadAllText(manifestPath));
                if (palette.variant == "Default") Flash72DefaultTrimSetup.PrepareMirrorMaterial(manifest);
                PrepareMaterials(palette.variant, manifest);
                var prefab = AssetPipeline.Build(manifestPath, false);
                if (!prefab.GetComponent<VehicleColorCustomizer>())
                    prefab = ConfigurePrefab(prefab, palette);
                prefabs.Add(palette.variant, prefab);
            }

            var scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath)
                : BuildScene(prefabs);
            if (!scene.IsValid())
                throw new IOException("Could not open the Flash 72 showcase.");
            ValidateScene();
            AssetDatabase.SaveAssets();

            var args = Environment.GetCommandLineArgs();
            int preview = Array.IndexOf(args, "-tezzFlashPreviewDirectory");
            if (preview >= 0 && preview + 1 < args.Length)
                Capture(args[preview + 1]);
        }

        private static void PrepareMaterials(string variant, AssetPipeline.Manifest manifest)
        {
            Directory.CreateDirectory(MaterialDir);
            AssetDatabase.Refresh();
            foreach (var slot in manifest.materials.Where(s => !string.IsNullOrEmpty(s.unityMaterialPath)))
            {
                if (AssetDatabase.LoadAssetAtPath<Material>(slot.unityMaterialPath))
                    continue;
                bool livery = slot.slot == MaterialPrefix + "Livery_" + variant;
                var shader = Shader.Find(livery ? "TezzRally/Vehicle Masked Paint" : "Universal Render Pipeline/Lit");
                if (!shader || ShaderUtil.ShaderHasError(shader))
                    throw new InvalidOperationException($"Missing or broken shader for {slot.slot}.");
                var material = new Material(shader) { name = Path.GetFileNameWithoutExtension(slot.unityMaterialPath) };
                if (livery)
                {
                    material.SetColor("_BaseColor", Color.white);
                    material.SetTexture("_BaseMap", ImportTexture($"T_Flash72_Livery_{variant}.png", true));
                    material.SetTexture("_PaintMaskA", ImportTexture($"T_Flash72_Mask1_{variant}.png", false));
                    material.SetTexture("_PaintMaskB", ImportTexture($"T_Flash72_Mask2_{variant}.png", false));
                }
                else
                {
                    material.SetColor("_BaseColor", ParseColor(slot.baseColor));
                    material.SetFloat("_Smoothness", slot.finish.smoothness);
                    material.SetFloat("_Metallic", slot.finish.metallic);
                }
                AssetDatabase.CreateAsset(material, slot.unityMaterialPath);
            }
        }

        private static void PrepareGlass()
        {
            string path = AssetPipeline.Root + "Art/Materials/Vehicles/M_Flash72_Glass_Clear.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path))
                return;

            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                { name = MaterialPrefix + "Glass_Clear" };
            material.SetColor("_BaseColor", ParseColor("#cbddea13"));
            material.SetFloat("_Surface", 1);
            material.SetFloat("_Blend", 0);
            material.SetFloat("_Cull", 2);
            material.SetFloat("_Smoothness", .56f);
            material.SetFloat("_BlendModePreserveSpecular", 0);
            material.SetFloat("_ReceiveShadows", 0);
            material.SetFloat("_EnvironmentReflections", 0);
            material.SetFloat("_SpecularHighlights", 0);
            UnityEditor.BaseShaderGUI.SetMaterialKeywords(material);
            material.SetShaderPassEnabled("ShadowCaster", false);
            AssetDatabase.CreateAsset(material, path);
        }

        private static Texture2D ImportTexture(string name, bool isColor)
        {
            string path = TextureDir + name;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer)
                throw new FileNotFoundException("Missing livery or paint mask.", path);
            importer.sRGBTexture = isColor;
            importer.alphaSource = isColor ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Color ParseColor(string html)
        {
            if (!ColorUtility.TryParseHtmlString(html, out var result))
                throw new FormatException($"Invalid Flash 72 paint color {html}.");
            return result;
        }

        private static GameObject ConfigurePrefab(GameObject prefab, Palette palette)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var slots = root.GetComponentsInChildren<MeshRenderer>(true)
                    .SelectMany(r => r.sharedMaterials.Select((m, i) => new Slot(r, i, m))).ToArray();
                var colors = new List<Channel>();
                var labels = new[] { "Body Paint", "Bonnet Stripe", "Bonnet and Roof Pinstripe", "Roof Paint",
                                     "Rear Quarter Paint", "Side Sweep", "Accent Stripes", "Nose Accents" };
                var masked = slots.Where(s => s.Finish.StartsWith("Livery_")).ToArray();
                if (masked.Length == 0)
                    throw new InvalidDataException("The imported car has no masked paint panels.");

                for (int i = 0; i < labels.Length; i++)
                {
                    // Red and Yellow have a distinct painted nose treatment.
                    if (i == 7 && !palette.nose)
                        continue;
                    var targets = masked.Select(s => s.Bind($"_PaintDelta{i}", true)).ToList();
                    if (i == (palette.variant == "Red" ? 7 : 0))
                        targets.AddRange(slots.Where(s => s.Finish.StartsWith("Body_")).Select(s => s.Bind("_BaseColor")));
                    Add(labels[i], "Livery", ParseColor(palette.colors[i]), targets.ToArray());
                }

                Solid("Window Tint and Opacity", "Glass", s => s.Finish == "Glass_Clear", true);
                Solid("Window Seals", "Glass", s => s.Part.StartsWith("Cab_") && s.Part.Contains("Seal"));
                Solid("Front Bumper", "Exterior Trim", s => s.Part == "Front_Bumper");
                Solid("Rear Bumper", "Exterior Trim", s => s.Part == "Rear_Bumper");
                Solid("Front Grille", "Exterior Trim", s => s.Part == "Front_RecessedGrille");
                Solid("Tailgate Insert", "Exterior Trim", s => s.Part == "Bed_Tailgate_and_Insert" &&
                    !s.Finish.StartsWith("Livery_"));
                Solid("Roof Rack", "Exterior Trim", s => s.Part == "Roof_LampRack");
                Solid("Bed Roll Cage", "Exterior Trim", s => s.Part.StartsWith("Bed_Cage"));
                Solid("Fender Flares", "Exterior Trim", s => s.Part.StartsWith("WheelArch_"));
                Solid("Rocker Cladding", "Exterior Trim", s => s.Part.Contains("_LowerCladding") || s.Part.StartsWith("Bed_Sill_"));
                Solid("Rock Sliders", "Exterior Trim", s => s.Part.StartsWith("RockSlider_"));
                Solid("Tire Sidewalls", "Wheels", s => s.Finish == "Tire");
                Solid("Tire Tread", "Wheels", s => s.Finish == "Tread");
                Solid("Wheel Centers", "Wheels", s => s.Part.Contains("_Rim") && s.Finish == "Rim");
                Solid("Rim Lips", "Wheels", s => s.Finish == "RimLip");
                Solid("Chassis and Axles", "Underbody", s => s.Part.StartsWith("Chassis_") ||
                    s.Part.StartsWith("Driveshafts_") || s.Part.StartsWith("Axle_") ||
                    s.Part.StartsWith("Suspension_") || s.Part == "Front_SteeringLinkage");
                Solid("Skid Plate", "Underbody", s => s.Part == "Front_SkidPlate_Perforated");
                Solid("Exhaust", "Underbody", s => s.Part.StartsWith("Exhaust_"));
                Solid("Tow Eyes", "Underbody", s => s.Finish == "Tow");

                root.AddComponent<VehicleColorCustomizer>().Configure(colors.ToArray());
                if (palette.variant == "Default" && slots.Any(slot => slot.Part == "Mirror_Insert_Center"))
                    Flash72DefaultTrimSetup.AttachDefaultControls(root);
                var configured = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
                if (!success)
                    throw new IOException($"Could not save the color setup in {path}.");
                return configured;

                void Solid(string label, string group, Func<Slot, bool> match, bool alpha = false)
                {
                    var hits = slots.Where(match).ToArray();
                    if (hits.Length == 0)
                        throw new InvalidDataException($"No slots match {label} in {palette.variant}.");
                    Add(label, group, hits[0].material.GetColor("_BaseColor"),
                        hits.Select(s => s.Bind("_BaseColor", tintAlpha: alpha)).ToArray());
                }

                void Add(string label, string group, Color start, Binding[] targets) =>
                    colors.Add(new Channel { label = label, group = group, startingColor = start,
                                             color = start, targets = targets });
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Scene BuildScene(Dictionary<string, GameObject> prefabs)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var names = new[] { "Yellow", "Olive", "Default", "Blue", "Red" };
            var cameraPosition = new Vector3(.65f, 4.95f, 17.9f);
            for (int i = 0; i < names.Length; i++)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[names[i]], scene);
                int offset = 2 - i;
                var position = new Vector3(offset * 3.66f, 0, 1.30f - Mathf.Abs(offset) * 1.42f);
                var toCamera = cameraPosition - position;
                float yaw = Mathf.Atan2(toCamera.x, toCamera.z) * Mathf.Rad2Deg;
                instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw + 30 + offset * 2, 0));
            }

            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = "Showcase Plane";
            plane.layer = LayerMask.NameToLayer("RallyEnvironment");
            plane.transform.localScale = new Vector3(18, 1, 18);
            const string floorPath = MaterialDir + "M_Flash72_ShowcaseFloor.mat";
            var floor = AssetDatabase.LoadAssetAtPath<Material>(floorPath);
            if (!floor)
            {
                floor = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_Flash72_ShowcaseFloor" };
                floor.SetColor("_BaseColor", ParseColor("#343c4c"));
                floor.SetFloat("_Smoothness", .25f);
                AssetDatabase.CreateAsset(floor, floorPath);
            }
            plane.GetComponent<MeshRenderer>().sharedMaterial = floor;

            var camera = new GameObject("Lineup Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = cameraPosition;
            camera.transform.LookAt(new Vector3(0, .94f, -.63f));
            camera.fieldOfView = 32;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 95;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = ParseColor("#252733");
            var cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.antialiasingQuality = AntialiasingQuality.High;

            var rig = new GameObject("Cinematic Lighting");
            var key = new GameObject("Warm Key").AddComponent<Light>();
            key.transform.SetParent(rig.transform);
            key.transform.rotation = Quaternion.Euler(44, -32, 0);
            key.type = LightType.Directional;
            key.color = ParseColor("#ffe2c3");
            key.intensity = 1.65f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = .82f;
            RenderSettings.sun = key;
            AddSpot(rig.transform, "Cool Fill", new Vector3(8, 6, 6), new Vector3(0, 1, 0), "#acccff", 10);
            AddSpot(rig.transform, "Warm Rim", new Vector3(-5, 6, -8), new Vector3(0, 1, 0), "#ffd0ae", 14);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ParseColor("#a5b3cf");
            RenderSettings.ambientEquatorColor = ParseColor("#878a9c");
            RenderSettings.ambientGroundColor = ParseColor("#646476");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .018f;
            RenderSettings.fogColor = camera.backgroundColor;
            var volume = rig.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(
                AssetPipeline.Root + "Rendering/Volumes/GoldenHour.asset");

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Could not save the Flash 72 showcase.");
            return scene;
        }

        private static void AddSpot(Transform parent, string name, Vector3 position, Vector3 target, string color, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent);
            light.transform.position = position;
            light.transform.LookAt(target);
            light.type = LightType.Spot;
            light.color = ParseColor(color);
            light.range = 32;
            light.spotAngle = 104;
            light.intensity = intensity;
        }

        internal static void ValidateScene()
        {
            var cars = UnityEngine.Object.FindObjectsByType<VehicleColorCustomizer>(FindObjectsSortMode.None);
            if (cars.Length != 5 || GameObject.Find("Showcase Plane") == null || Camera.main == null)
                throw new InvalidDataException("The showcase needs five cars, the plane, and its camera.");

            var block = new MaterialPropertyBlock();
            foreach (var car in cars)
            {
                if (car.Channels.Count < 20 || car.GetComponentsInChildren<MeshFilter>()
                    .Sum(f => f.sharedMesh.GetIndexCount(0)) == 0)
                    throw new InvalidDataException($"Missing color channels or geometry on {car.name}.");
                foreach (var channel in car.Channels)
                    foreach (var binding in channel.targets)
                        if (!binding.renderer || !binding.renderer.sharedMaterials[binding.materialSlot].HasProperty(binding.property))
                            throw new InvalidDataException($"Invalid color binding on {car.name}: {channel.label}.");

                int sweep = car.Channels.ToList().FindIndex(c => c.label == "Side Sweep");
                int bonnet = car.Channels.ToList().FindIndex(c => c.label == "Bonnet Stripe");
                var bindingUnderTest = car.Channels[sweep].targets[0];
                var hood = car.Channels[bonnet].targets[0];
                var previous = car.Channels[sweep].color;
                var other = cars.First(c => c != car).Channels.Single(c => c.label == "Side Sweep").targets[0];
                Vector4 Read(Binding b)
                {
                    b.renderer.GetPropertyBlock(block, b.materialSlot);
                    return block.GetVector(b.property);
                }

                Vector4 oldHood = Read(hood);
                Vector4 oldOther = Read(other);
                Vector4 oldSweep = Read(bindingUnderTest);
                try
                {
                    car.SetColor(sweep, Color.magenta);
                    if (Read(bindingUnderTest) == oldSweep || Read(hood) != oldHood || Read(other) != oldOther)
                        throw new InvalidOperationException("The paint controls are not independent.");
                }
                finally
                {
                    car.SetColor(sweep, previous);
                }
            }
            var sample = cars.First(c => c.name == Vehicle + "Default");
            var twin = UnityEngine.Object.Instantiate(sample.gameObject);
            try
            {
                var copy = twin.GetComponent<VehicleColorCustomizer>();
                int i = sample.Channels.ToList().FindIndex(c => c.label == "Roof Rack");
                var first = sample.Channels[i].targets[0];
                var second = copy.Channels[i].targets[0];
                if (first.renderer.sharedMaterials[first.materialSlot] != second.renderer.sharedMaterials[second.materialSlot])
                    throw new InvalidDataException("The copy should share the same stock roof rack material.");
                second.renderer.GetPropertyBlock(block, second.materialSlot);
                Color untouched = block.GetColor(second.property);
                Color saved = sample.Channels[i].color;
                try
                {
                    sample.SetColor(i, Color.cyan);
                    first.renderer.GetPropertyBlock(block, first.materialSlot);
                    if (block.GetColor(first.property) == untouched)
                        throw new InvalidOperationException("The rack tint was not applied.");
                    second.renderer.GetPropertyBlock(block, second.materialSlot);
                    if (block.GetColor(second.property) != untouched)
                        throw new InvalidOperationException("Tinting the rack changed the copied vehicle.");
                }
                finally { sample.SetColor(i, saved); }
            }
            finally { UnityEngine.Object.DestroyImmediate(twin); }
            if (!Shader.Find("TezzRally/Vehicle Masked Paint").isSupported && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                throw new InvalidOperationException("The paint shader is not supported by this graphics device.");
            Debug.Log("TEZZ Flash72 validated five differently painted instances and independent color channels.");
        }

        private static void Capture(string directory)
        {
            var camera = Camera.main;
            var position = camera.transform.position;
            var rotation = camera.transform.rotation;
            float field = camera.fieldOfView;
            ShowcaseCapture.Capture(camera, Path.Combine(directory, "Flash72_Unity_Lineup.png"), 1680, 945);

            var center = GameObject.Find(Vehicle + "Default").GetComponent<VehicleColorCustomizer>();
            var oldPalette = center.Channels.Select(c => c.color).ToArray();
            var neighbors = UnityEngine.Object.FindObjectsByType<VehicleColorCustomizer>(FindObjectsSortMode.None)
                .Where(c => c != center).ToArray();
            try
            {
                foreach (var car in neighbors)
                    car.gameObject.SetActive(false);
                camera.transform.position = center.transform.TransformPoint(new Vector3(-3.95f, 2.4f, 5.4f));
                camera.transform.LookAt(center.transform.position + Vector3.up);
                camera.fieldOfView = 38;
                ShowcaseCapture.Capture(camera, Path.Combine(directory, "Flash72_Unity_Default.png"));
                SetPreview("Side Sweep", "#30ec72");
                SetPreview("Bonnet Stripe", "#a561fd");
                SetPreview("Front Bumper", "#bc6228");
                SetPreview("Roof Rack", "#2569af");
                ShowcaseCapture.Capture(camera, Path.Combine(directory, "Flash72_Unity_Recolored.png"));
            }
            finally
            {
                for (int i = 0; i < oldPalette.Length; i++)
                    center.Channels[i].color = oldPalette[i];
                center.Apply();
                foreach (var car in neighbors)
                    car.gameObject.SetActive(true);
                camera.transform.SetPositionAndRotation(position, rotation);
                camera.fieldOfView = field;
            }

            void SetPreview(string label, string color) =>
                center.SetColor(center.Channels.ToList().FindIndex(c => c.label == label), ParseColor(color));
        }
    }
}
