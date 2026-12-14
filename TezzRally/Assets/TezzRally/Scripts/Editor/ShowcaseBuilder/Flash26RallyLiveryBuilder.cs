using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TezzRally.Editor
{
    public static class Flash26RallyLiveryBuilder
    {
        private const string Root = "Assets/TezzRally/";
        private const string Id = "Flash26_RallyLivery";
        private const string PhysicsDir = Root + "Physics/OffRoad/";
        private const string MaterialDir = Root + "Art/Materials/Vehicles/" + Id;
        public const string PrefabPath = Root + "Prefabs/Vehicles/" + Id + ".prefab";
        public const string ScenePath = Root + "Scenes/TestLevels/Flash26_RallyLiveryTest.unity";
        private const string ManifestPath = Root + "Art/Models/Vehicles/" + Id + ".asset.json";
        private static readonly string[] Corners = { "Front_L", "Front_R", "Rear_L", "Rear_R" };

        [MenuItem("TezzRally/Vehicles/Build Flash 26 Rally Livery Test")]
        public static void Build()
        {
            if (File.Exists(PrefabPath) || File.Exists(ScenePath))
                throw new IOException("The separate Flash 26 prefab or test scene already exists.");
            int layer = LayerMask.NameToLayer("RallyVehicle");
            int environment = LayerMask.NameToLayer("RallyEnvironment");
            if (layer < 0 || environment < 0)
                throw new InvalidOperationException("The TezzRally vehicle and environment layers are required.");

            CreateMaterials();
            AssetPipeline.Build(ManifestPath, false);
            var tuning = UnityEngine.Object.Instantiate(Load<MusafirVehiclePreset>(PhysicsDir + "Musafir_Flash26_Rally.asset"));
            tuning.SetDisplayName("Flash 26 Rally Livery");
            tuning.name = "Musafir_Flash26_RallyLivery";
            AssetDatabase.CreateAsset(tuning, PhysicsDir + tuning.name + ".asset");
            var tire = UnityEngine.Object.Instantiate(Load<MusafirOffRoadTire>(PhysicsDir + "Tires/Musafir_Flash26_RallyTire.asset"));
            tire.name = "Musafir_Flash26_RallyLiveryTire";
            tire.radius = .355f;
            tire.width = .298f;
            AssetDatabase.CreateAsset(tire, PhysicsDir + "Tires/" + tire.name + ".asset");
            ConfigurePrefab(layer, environment, tuning, tire);
            BuildTestScene(environment, tuning);
            AssetDatabase.SaveAssets();
        }

        public static void RefreshReviewedModel()
        {
            CreateMaterials();
            var manifest = JsonUtility.FromJson<AssetPipeline.Manifest>(File.ReadAllText(ManifestPath));
            AssetDatabase.ImportAsset(manifest.unityModelPath,
                ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var materialSlots = manifest.materials.ToDictionary(slot => slot.slot, StringComparer.Ordinal);
            var prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var visual = prefab.transform.Find("Visual");
                foreach (var renderer in visual.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var imported = PrefabUtility.GetCorrespondingObjectFromOriginalSource(renderer);
                    if (!imported)
                        throw new InvalidOperationException($"Cannot find the imported material slots for {renderer.name}.");
                    renderer.sharedMaterials = imported.sharedMaterials.Select(material =>
                    {
                        if (!material || !materialSlots.TryGetValue(material.name,out var slot))
                            throw new InvalidOperationException($"Unmapped material on {renderer.name}.");
                        return Load<Material>(slot.unityMaterialPath);
                    }).ToArray();
                }
                if (!Flash26LiveryCustomizer.TryBind(visual.gameObject, out var channels, prefab) || channels != 43)
                    throw new InvalidOperationException($"Expected 43 Flash 26 color channels, found {channels}.");
                PrefabUtility.SaveAsPrefabAsset(prefab, PrefabPath, out bool saved);
                if (!saved)
                    throw new IOException("Could not update the reviewed Flash 26 prefab.");
                Debug.Log($"TEZZ refreshed {PrefabPath} with {channels} material channels.");
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            AssetDatabase.SaveAssets();
        }

        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new IOException("Required asset is missing at " + path);

        private static void CreateMaterials()
        {
            var manifest = JsonUtility.FromJson<AssetPipeline.Manifest>(File.ReadAllText(ManifestPath));
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader)
                throw new InvalidOperationException("The URP Lit shader is missing.");
            Directory.CreateDirectory(MaterialDir);
            AssetDatabase.Refresh();
            foreach (var slot in manifest.materials.Where(slot => slot.unityMaterialPath.StartsWith(MaterialDir + "/", StringComparison.Ordinal)))
            {
                if (AssetDatabase.LoadAssetAtPath<Material>(slot.unityMaterialPath))
                    continue;
                if (!ColorUtility.TryParseHtmlString(slot.baseColor, out var color))
                    throw new InvalidDataException("Invalid Flash 26 material " + slot.slot);
                var material = new Material(shader) { name = slot.slot, enableInstancing = true };
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", slot.finish.smoothness);
                material.SetFloat("_Metallic", slot.finish.metallic);
                if (slot.finish.surface == "Transparent")
                {
                    material.SetFloat("_Surface", 1);
                    material.SetFloat("_Cull", 0);
                    material.SetFloat("_ZWrite", 0);
                    material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    material.SetOverrideTag("RenderType", "Transparent");
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    material.renderQueue = (int)RenderQueue.Transparent;
                    material.SetShaderPassEnabled("ShadowCaster", false);
                }
                if (slot.finish.emission > 0)
                {
                    material.SetColor("_EmissionColor", color * slot.finish.emission);
                    material.EnableKeyword("_EMISSION");
                }
                AssetDatabase.CreateAsset(material, slot.unityMaterialPath);
            }
        }

        private static void ConfigurePrefab(int layer, int environment, MusafirVehiclePreset tuning, MusafirOffRoadTire tire)
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                foreach (var item in root.GetComponentsInChildren<Transform>(true))
                    item.gameObject.layer = layer;
                var parts = root.GetComponentsInChildren<Transform>(true).ToLookup(t => t.name);
                Transform Part(string name) => parts[name].Single();
                var visual = root.transform.Find("Visual");
                var chassis = root.AddComponent<Rigidbody>();
                chassis.mass = tuning.mass - 72f;
                chassis.centerOfMass = tuning.centerOfMass;
                chassis.interpolation = RigidbodyInterpolation.Interpolate;
                chassis.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                var collision = Child("Collision", root.transform, layer);
                var skid = Load<PhysicsMaterial>(PhysicsDir + "LowFrictionSkid.physicMaterial");
                AddCollider("Cab", new Vector3(0,1.094f,-.12f), new Vector3(1.012f,.414f,1.23f));
                AddCollider("Shell", new Vector3(0,.593f,.02f), new Vector3(1.32f,.425f,2.60f));
                AddCollider("Front valance", new Vector3(0,.474f,1.66f), new Vector3(1.21f,.307f,.54f));
                AddCollider("Rear valance", new Vector3(0,.48f,-1.62f), new Vector3(1.30f,.35f,.62f));
                AddCollider("Belly rails", new Vector3(0,.269f,-.01f), new Vector3(1.06f,.052f,1.5f), skid);
                AddCollider("Front skid", new Vector3(0,.242f,1.56f), new Vector3(.510f,.06f,.36f), skid);
                AddCollider("Sump guard", new Vector3(0,.244f,-1.565f), new Vector3(.402f,.044f,.30f), skid);

                var wheels = Corners.Select((suffix, i) =>
                {
                    var wheel = Part("Wheel_" + suffix);
                    var mount = Child("Mount_" + suffix, root.transform, layer);
                    mount.position = wheel.position;
                    return new MusafirBumpStopLabVehicleController.Wheel { mount = mount, visual = wheel, front = i < 2, driven = i >= 2 };
                }).ToArray();
                AddAxle(0, "Front");
                AddAxle(2, "Rear");

                var controller = root.AddComponent<MusafirBumpStopLabController>();
                controller.Configure(tuning, 1 << environment, wheels, tire,
                    MusafirBumpStopLabVehicleController.DriveMode.UsePreset, 27);
                var options = new SerializedObject(controller);
                options.FindProperty("authoredTireSize").vector2Value = new Vector2(tire.width, tire.radius);
                options.FindProperty("rideHeightOffsetCm").floatValue = 0;
                options.FindProperty("compressionTravelCm").floatValue = 2.7f;
                options.FindProperty("droopTravelCm").floatValue = 7.5f;
                options.FindProperty("bumpStopStartCm").floatValue = 1.8f;
                options.FindProperty("bumpStopStiffness").floatValue = 95000;
                options.FindProperty("maximumSteeringAngle").floatValue = 27;
                options.FindProperty("highSpeedSteeringFraction").floatValue = .41f;
                options.ApplyModifiedPropertiesWithoutUndo();

                var hubs = Corners.Select(suffix => Part("Hub_Carrier_" + suffix)).ToArray();
                var links = Corners.SelectMany((suffix, i) => new[] {"Shock", "Link", i < 2 ? "Tie_Rod" : "Halfshaft"}
                    .Select(role => AddLink(role + "_" + suffix, i))).ToArray();
                root.AddComponent<MusafirCoupeRunningGear>().Configure(controller, hubs, links);

                visual.gameObject.AddComponent<VehicleMirrors>().Configure(new[] { "L", "R", "Center" }
                    .Select(tag => new VehicleMirrors.Surface
                    {
                        glass = Part("Mirror_Insert_" + tag).GetComponent<Renderer>(),
                        bottomLeft = Part($"Mirror_{tag}_BL"), bottomRight = Part($"Mirror_{tag}_BR"),
                        topLeft = Part($"Mirror_{tag}_TL")
                    }).ToArray());
                var wipers = visual.gameObject.AddComponent<MusafirWindshieldWipers>();
                var wiperData = new SerializedObject(wipers);
                var blades = wiperData.FindProperty("blades");
                blades.arraySize = 2;
                for (int i = 0; i < 2; i++)
                {
                    string side = i == 0 ? "L" : "R";
                    var blade = blades.GetArrayElementAtIndex(i);
                    blade.FindPropertyRelative("pivot").objectReferenceValue = Part($"Wiper_{side}_Pivot");
                    blade.FindPropertyRelative("sweepPose").objectReferenceValue = Part($"Wiper_{side}_Sweep");
                }
                wiperData.ApplyModifiedPropertiesWithoutUndo();

                if (!Flash26LiveryCustomizer.TryBind(visual.gameObject, out var channels, root) || channels != 43)
                    throw new InvalidOperationException($"Expected 43 Flash 26 color channels, found {channels}.");
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool saved);
                if (!saved) throw new IOException("Failed to save the separate Flash 26 rally prefab.");

                void AddCollider(string name, Vector3 center, Vector3 size, PhysicsMaterial material = null)
                {
                    var box = Child(name, collision, layer).gameObject.AddComponent<BoxCollider>();
                    box.center = center;
                    box.size = size;
                    box.sharedMaterial = material;
                }

                void AddAxle(int first, string name)
                {
                    var node = Child(name + " Physical Axle", root.transform, layer);
                    node.position = (wheels[first].mount.position + wheels[first + 1].mount.position) * .5f;
                    var axle = node.gameObject.AddComponent<Rigidbody>();
                    axle.mass = 36;
                    axle.interpolation = RigidbodyInterpolation.Interpolate;
                    axle.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                    axle.linearDamping = .025f;
                    axle.angularDamping = .65f;

                    var guide = node.gameObject.AddComponent<ConfigurableJoint>();
                    guide.connectedBody = chassis;
                    guide.autoConfigureConnectedAnchor = false;
                    guide.connectedAnchor = node.localPosition;
                    guide.xMotion = guide.zMotion = ConfigurableJointMotion.Locked;
                    guide.yMotion = ConfigurableJointMotion.Limited;
                    guide.angularXMotion = guide.angularYMotion = ConfigurableJointMotion.Locked;
                    guide.angularZMotion = ConfigurableJointMotion.Limited;
                    guide.angularZLimit = new SoftJointLimit { limit = 6.5f, contactDistance = .002f };
                    guide.linearLimit = new SoftJointLimit { limit = .055f, contactDistance = .001f };

                    for (int i = first; i < first + 2; i++)
                    {
                        wheels[i].axle = axle;
                        var end = node.gameObject.AddComponent<ConfigurableJoint>();
                        end.connectedBody = chassis;
                        end.autoConfigureConnectedAnchor = false;
                        end.anchor = node.InverseTransformPoint(wheels[i].mount.position);
                        end.connectedAnchor = wheels[i].mount.localPosition;
                        end.yMotion = ConfigurableJointMotion.Limited;
                        end.xMotion = end.zMotion = ConfigurableJointMotion.Free;
                        end.angularXMotion = end.angularYMotion = end.angularZMotion = ConfigurableJointMotion.Free;
                        end.linearLimit = new SoftJointLimit { limit = .055f, contactDistance = .001f };
                    }
                }

                MusafirCoupeRunningGear.Link AddLink(string name, int wheel)
                {
                    var a = Part(name + "_A").position;
                    var b = Part(name + "_B").position;
                    var original = Part(name);
                    var pivot = Child("Rig " + name, root.transform, layer);
                    pivot.SetPositionAndRotation(a, Quaternion.LookRotation(b - a));
                    var mesh = Child(name + " mesh", pivot, layer);
                    mesh.SetPositionAndRotation(original.position, original.rotation);
                    mesh.localScale = original.lossyScale;
                    mesh.gameObject.AddComponent<MeshFilter>().sharedMesh = original.GetComponent<MeshFilter>().sharedMesh;
                    var renderer = original.GetComponent<MeshRenderer>();
                    mesh.gameObject.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                    renderer.enabled = false;
                    return new MusafirCoupeRunningGear.Link
                    {
                        visual = pivot, wheel = wheel, chassisPoint = pivot.localPosition,
                        hubOffset = root.transform.InverseTransformDirection(b - hubs[wheel].position),
                        restSpan = root.transform.InverseTransformDirection(b - a), restRotation = pivot.localRotation
                    };
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void BuildTestScene(int environment, MusafirVehiclePreset tuning)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var car = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(PrefabPath), scene);
            car.name = "Flash 26 Rally Livery";
            car.transform.position = new Vector3(-3, .026f, 0);
            var controls = new GameObject("Rally Input and Test Stations").AddComponent<MusafirBumpStopLabDriver>();
            var testStarts = new[] {("Tarmac", -3f), ("Gravel", 3f), ("Offset curb", 8f)};
            var stations = testStarts.Select(entry =>
            {
                var spawn = Child(entry.Item1 + " Start", controls.transform, 0);
                spawn.position = new Vector3(entry.Item2, .026f, 0);
                return new MusafirMvpDriver.Station { label = entry.Item1, spawn = spawn };
            }).ToArray();
            Ground("Tarmac straight", new Vector3(-3,-.15f,30),new Vector3(6,.30f,85),"Tarmac", new Color(.25f,.27f,.30f));
            Ground("Gravel straight", new Vector3(3,-.15f,30),new Vector3(6,.30f,85),"Gravel",new Color(.43f,.36f,.29f));
            Ground("Suspension lane", new Vector3(8,-.15f,30),new Vector3(4,.30f,85),"Tarmac",new Color(.25f,.27f,.30f));
            Ground("Offset curb", new Vector3(8.67f,.026f,8.5f),new Vector3(.56f,.052f,1.28f),"Rock",new Color(.58f,.54f,.48f));

            var camera = new GameObject("Driving Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.48f,.56f,.68f);
            camera.farClipPlane = 180;
            camera.gameObject.AddComponent<AudioListener>();
            var view = camera.gameObject.AddComponent<MusafirInspectionCamera>();
            view.Configure(car.transform, 1 << environment);
            var viewData = new SerializedObject(view);
            viewData.FindProperty("cockpitEye").vector3Value = new Vector3(-.264f,1.155f,-.325f);
            viewData.FindProperty("cockpitTilt").floatValue = 10.5f;
            viewData.FindProperty("chaseDistance").floatValue = 4.45f;
            viewData.ApplyModifiedPropertiesWithoutUndo();
            controls.Configure(car.GetComponent<MusafirBumpStopLabController>(), view, stations, new[] { tuning }, true);
            var data = new SerializedObject(controls);
            data.FindProperty("vehicleDisplayName").stringValue = "Flash 26";
            data.ApplyModifiedPropertiesWithoutUndo();
            var sun = new GameObject("Daylight").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.55f;
            sun.color = new Color(1,.93f,.84f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(45,-36,0);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.55f,.58f,.65f);
            view.SnapBehind(car.transform.position, car.transform.forward);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Failed to save the separate Flash 26 test scene.");

            void Ground(string name, Vector3 center, Vector3 size, string surface, Color color)
            {
                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name = name;
                block.layer = environment;
                block.transform.SetPositionAndRotation(center, Quaternion.identity);
                block.transform.localScale = size;
                if (surface == "Gravel")
                    block.AddComponent<MusafirTerrainSurface>().Configure(
                        Load<MusafirTerrainProfile>(PhysicsDir + "Surfaces/Musafir_Gravel.asset"));
                else
                    block.AddComponent<MusafirSurface>().Configure(
                        Load<MusafirSurfaceProfile>(Root + $"Physics/SurfaceProfiles/Musafir_{surface}.asset"));
                var path = MaterialDir + $"/M_Flash26Test_{surface}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!material)
                {
                    material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    material.SetColor("_BaseColor", color);
                    AssetDatabase.CreateAsset(material, path);
                }
                block.GetComponent<Renderer>().sharedMaterial = material;
            }
        }

        private static Transform Child(string name, Transform parent, int layer)
        {
            var node = new GameObject(name) { layer = layer };
            node.transform.SetParent(parent, false);
            return node.transform;
        }
    }
}
