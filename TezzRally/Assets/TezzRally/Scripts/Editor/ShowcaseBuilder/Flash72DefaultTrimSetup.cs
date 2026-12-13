using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static TezzRally.VehicleColorCustomizer;

namespace TezzRally.Editor
{
    internal static class Flash72DefaultTrimSetup
    {
        private const string Model = AssetPipeline.ModelRoot + "Vehicles/Vehicle_Flash72_01_Default";
        private const string Prefab = AssetPipeline.Root + "Prefabs/Vehicles/Vehicle_Flash72_01_Default.prefab";
        private const string MirrorMaterial = AssetPipeline.Root + "Art/Materials/Vehicles/M_Flash72_Mirror.mat";

        public static void UpdateCurrentVariant()
        {
            AssetDatabase.ImportAsset(Model + ".fbx", ImportAssetOptions.ForceSynchronousImport);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Model + ".fbx");
            var manifest = JsonUtility.FromJson<AssetPipeline.Manifest>(File.ReadAllText(Model + ".asset.json"));
            PrepareMirrorMaterial(manifest);
            var definitions = manifest.materials.ToDictionary(slot => slot.slot);
            var imported = model.GetComponentsInChildren<MeshRenderer>(true).ToLookup(renderer => renderer.name);
            Update(Prefab, root =>
            {
                foreach (var part in root.GetComponentsInChildren<MeshRenderer>(true).Where(ModifiedRenderer))
                {
                    part.sharedMaterials = imported[part.name].Single().sharedMaterials
                        .Select(material => AssetPipeline.ResolveMaterial(manifest.category, definitions[material.name])).ToArray();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(part);
                }
                AttachDefaultControls(root);
            });
            Update(MusafirOffRoadPlaygroundBuilder.PrefabPath, BindArticulatedSuspension);
            AssetDatabase.SaveAssets();
        }

        internal static void PrepareMirrorMaterial(AssetPipeline.Manifest manifest)
        {
            if (!manifest.materials.Any(slot => slot.slot == "M_Flash72_Mirror")) return;
            var shader = Shader.Find("TezzRally/Vehicle Mirror");
            if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidDataException("Missing vehicle mirror shader.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(MirrorMaterial);
            if (!material)
            {
                material = new Material(shader) { name = "M_Flash72_Mirror" };
                AssetDatabase.CreateAsset(material, MirrorMaterial);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
                EditorUtility.SetDirty(material);
            }
        }

        internal static void AttachDefaultControls(GameObject root)
        {
            var parts = root.GetComponentsInChildren<Transform>(true).ToLookup(part => part.name);
            var customizer = root.GetComponent<VehicleColorCustomizer>();
            var channels = customizer.Channels.ToList();
            Slot[] slots = ReadSlots(root);
            var priorSteps = channels.FirstOrDefault(channel => channel.label == "Rock Sliders");
            if (priorSteps != null) priorSteps.label = "Side Steps / Rock Sliders";
            Add("Side Steps / Rock Sliders", "Exterior Trim", s => s.Part.StartsWith("RockSlider_"));
            Add("Door Handles", "Exterior Trim", s => s.Part.StartsWith("Door_") && s.Part.EndsWith("_Handle") && s.Finish == "Steel");
            Add("Side Mirror Housings", "Exterior Trim", s => (s.Part == "Mirror_Housing_L" || s.Part == "Mirror_Housing_R") && s.Finish == "Bumper");
            Add("Wheel Centers", "Wheels", s => s.Part.Contains("_Rim") && s.Finish == "Rim");
            Add("Rim Spokes", "Wheels", s => s.Finish == "Spoke");
            Add("Rim Bolts", "Wheels", s => s.Finish == "WheelBolt");
            Add("Rim Lips", "Wheels", s => s.Finish == "RimLip");
            Add("Chassis and Axles", "Underbody", s => s.Part.StartsWith("Chassis_") || s.Part.StartsWith("Driveshafts_") ||
                s.Part.StartsWith("Axle_") || s.Part == "Front_SteeringLinkage");
            Add("Suspension", "Underbody", s => s.Part.StartsWith("Suspension_"));
            customizer.Configure(channels.ToArray());

            var mirrors = root.GetComponent<VehicleMirrors>();
            if (!mirrors) mirrors = root.AddComponent<VehicleMirrors>();
            mirrors.Configure(new[] { "L", "R", "Center" }.Select(tag => new VehicleMirrors.Surface
            {
                glass = Part("Mirror_Insert_" + tag).GetComponent<Renderer>(),
                bottomLeft = Part($"Mirror_{tag}_BL"),
                bottomRight = Part($"Mirror_{tag}_BR"),
                topLeft = Part($"Mirror_{tag}_TL")
            }).ToArray());

            Transform Part(string name) => parts[name].Single();

            void Add(string label, string group, Func<Slot, bool> predicate)
            {
                var matching = slots.Where(predicate).ToArray();
                if (matching.Length == 0) throw new InvalidDataException($"No Default Flash 72 material slots match {label}.");
                var channel = channels.FirstOrDefault(value => value.label == label);
                if (channel == null)
                {
                    Color color = matching[0].material.GetColor("_BaseColor");
                    channel = new Channel { label = label, group = group, startingColor = color, color = color };
                    channels.Add(channel);
                }
                channel.targets = matching.Select(slot => slot.Bind()).ToArray();
            }
        }

        internal static void BindArticulatedSuspension(GameObject root)
        {
            var customizer = root.GetComponentInChildren<VehicleColorCustomizer>(true);
            var channels = customizer.Channels.ToArray();
            var suspension = channels.FirstOrDefault(channel => channel.label == "Suspension");
            if (suspension == null) return;

            // The active suspension pieces live on the Off-road prefab outside its imported artwork.
            suspension.targets = ReadSlots(root).Where(s => s.Part.StartsWith("Shock and Spring ") ||
                s.Part.StartsWith("Radius Arm ")).Select(s => s.Bind()).ToArray();
            if (suspension.targets.Length == 0) throw new InvalidDataException("Missing articulated suspension material slots.");
            customizer.Configure(channels);
            PrefabUtility.RecordPrefabInstancePropertyModifications(customizer);
        }

        private static bool ModifiedRenderer(Renderer renderer) => renderer.name.StartsWith("Mirror_") ||
            renderer.name.Contains("_Rim") || renderer.name == "Bed_SpareCarrier";

        private static Slot[] ReadSlots(GameObject root) => root.GetComponentsInChildren<MeshRenderer>(true)
            .SelectMany(renderer => renderer.sharedMaterials.Select((material, index) => new Slot(renderer, index, material)))
            .Where(slot => slot.material).ToArray();

        private readonly struct Slot
        {
            public readonly Renderer renderer;
            public readonly int index;
            public readonly Material material;

            public Slot(Renderer renderer, int index, Material material) =>
                (this.renderer, this.index, this.material) = (renderer, index, material);

            public string Part => renderer.name;
            public string Finish => material.name.Replace("M_Flash72_", "");
            public Binding Bind() => new Binding { renderer = renderer, materialSlot = index, property = "_BaseColor" };
        }

        private static void Update(string path, Action<GameObject> apply)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                apply(root);
                if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                    throw new IOException($"Could not save {path}.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
