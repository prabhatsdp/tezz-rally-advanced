using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Anchor = TezzRally.MusafirSuspensionVisuals.Anchor;
using Binding = TezzRally.VehicleColorCustomizer.Binding;
using Channel = TezzRally.VehicleColorCustomizer.Channel;

namespace TezzRally.Editor
{
    public static class Flash26RallyBuilder
    {
        private const string Root = "Assets/TezzRally/";
        private const string Prefabs = Root + "Prefabs/Vehicles/";
        private const string PrefabPath = Prefabs + "Flash26_RallyCoupe.prefab";
        private const string ManifestPath = Root + "Art/Models/Vehicles/Flash26_RallyCoupe.asset.json";
        public const string ScenePath = Root + "Scenes/TestLevels/Flash26_RallyPlayground.unity";
        private const string PhysicsDir = Root + "Physics/OffRoad/";
        private static readonly (string axle, string side)[] Wheels =
            { ("Front", "L"), ("Front", "R"), ("Rear", "L"), ("Rear", "R") };

        [MenuItem("TezzRally/Vehicles/Build Flash 26 Rally Coupe")]
        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) || AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                throw new IOException("Flash 26 already exists. Edit the authored Unity assets in place.");
            int vehicleLayer = LayerMask.NameToLayer("RallyVehicle");
            int ground = LayerMask.GetMask("RallyEnvironment");
            if (vehicleLayer < 0 || ground == 0) throw new InvalidOperationException("Missing TezzRally vehicle layers.");

            var importer = AssetImporter.GetAtPath(ManifestPath.Replace(".asset.json", ".fbx")) as ModelImporter;
            if (!importer) throw new IOException("The staged Flash 26 FBX is missing.");
            importer.bakeAxisConversion = true;
            importer.preserveHierarchy = true;
            importer.useFileUnits = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.SaveAndReimport();
            var asset = AssetPipeline.Build(ManifestPath, false);
            var tune = CreateTune();
            var tire = CreateTire();
            ConfigurePrefab(vehicleLayer, ground, tune, tire);
            ConfigurePulseLettering();
            AssetDatabase.SaveAssets();
            BuildPlayground(asset, tune);
        }

        private static MusafirVehiclePreset CreateTune()
        {
            var tune = ScriptableObject.CreateInstance<MusafirVehiclePreset>();
            tune.SetDisplayName("Flash 26 Rally");
            tune.mass = 1080;
            tune.centerOfMass = new Vector3(0, .42f, -.12f);
            tune.frontWeight = .46f;
            tune.springRate = 28400;
            tune.compressionDamping = 2100;
            tune.reboundDamping = 3350;
            tune.steeringResponse = .96f;
            tune.driveAxles = MusafirVehiclePreset.DriveAxles.Rear;
            tune.driveForce = 8350;
            tune.forwardSpeed = 41;
            tune.reverseSpeed = 7;
            tune.brakeForce = 12000;
            tune.handbrakeForce = 8700;
            tune.frontBrakeBias = .62f;
            tune.handbrakeSideGrip = .49f;
            tune.wheelInertia = 1.65f;
            tune.wheelSpinDrag = .32f;
            tune.downforceAt100Kph = 650;
            AssetDatabase.CreateAsset(tune, PhysicsDir + "Musafir_Flash26_Rally.asset");
            return tune;
        }

        private static MusafirOffRoadTire CreateTire()
        {
            var tire = ScriptableObject.CreateInstance<MusafirOffRoadTire>();
            tire.radius = .355f;
            tire.width = .232f;
            tire.shoulderRadius = .94f;
            tire.hardGrip = 1.16f;
            tire.gravelGrip = 1.03f;
            tire.sandGrip = .82f;
            tire.mudGrip = .82f;
            tire.clayGrip = .88f;
            AssetDatabase.CreateAsset(tire, PhysicsDir + "Tires/Musafir_Flash26_RallyTire.asset");
            return tire;
        }

        private static void ConfigurePrefab(int layer, int ground, MusafirVehiclePreset tune, MusafirOffRoadTire tire)
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var parts = root.GetComponentsInChildren<Transform>(true).ToLookup(t => t.name);
                Transform Part(string name) => parts[name].Single();
                root.layer = layer;
                var visual = root.transform.Find("Visual");
                var body = root.AddComponent<Rigidbody>();
                body.mass = tune.mass - 72;
                body.centerOfMass = tune.centerOfMass;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

                var collision = Child("Collision", root.transform, layer);
                AddBox(collision, "Cab shell", new Vector3(0, 1.09f, -.141f), new Vector3(.997f,.48f,1.25f));
                AddBox(collision, "Main shell", new Vector3(0,.577f,.025f), new Vector3(1.36f,.48f,2.64f));
                AddBox(collision, "Forward valance", new Vector3(0,.46f,1.63f), new Vector3(1.27f,.37f,.56f));
                AddBox(collision, "Rear valance", new Vector3(0,.49f,-1.61f), new Vector3(1.31f,.43f,.57f));
                var skid = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(PhysicsDir + "LowFrictionSkid.physicMaterial");
                AddBox(collision, "Belly protection", new Vector3(0,.27f,.037f), new Vector3(1.02f,.045f,1.25f)).sharedMaterial = skid;
                AddBox(collision, "Front skid", new Vector3(0,.278f,1.53f), new Vector3(.86f,.065f,.42f)).sharedMaterial = skid;
                AddBox(collision, "Rear skid", new Vector3(0,.278f,-1.51f), new Vector3(.86f,.065f,.42f)).sharedMaterial = skid;

                var wheels = new MusafirBumpStopLabVehicleController.Wheel[4];
                for (int i = 0; i < wheels.Length; i++)
                {
                    var (axle, side) = Wheels[i];
                    var wheel = Part($"Wheel_{axle}_{side}");
                    var mount = Child($"Mount_{axle}_{side}", root.transform, layer);
                    mount.position = wheel.position;
                    wheels[i] = new MusafirBumpStopLabVehicleController.Wheel
                    {
                        mount = mount, visual = wheel, front = i < 2, driven = i >= 2
                    };
                }
                AddAxle(0, "Front");
                AddAxle(2, "Rear");

                var controller = root.AddComponent<MusafirBumpStopLabController>();
                controller.Configure(tune, ground, wheels, tire, MusafirBumpStopLabVehicleController.DriveMode.UsePreset, 27);
                var options = new SerializedObject(controller);
                options.FindProperty("authoredTireSize").vector2Value = new Vector2(tire.width, tire.radius);
                options.FindProperty("rideHeightOffsetCm").floatValue = 0;
                options.FindProperty("compressionTravelCm").floatValue = 3.0f;
                options.FindProperty("droopTravelCm").floatValue = 10.5f;
                options.FindProperty("bumpStopStartCm").floatValue = 1.55f;
                options.FindProperty("bumpStopStiffness").floatValue = 95000;
                options.FindProperty("maximumSteeringAngle").floatValue = 27;
                options.FindProperty("highSpeedSteeringFraction").floatValue = .40f;
                options.ApplyModifiedPropertiesWithoutUndo();

                var rig = root.AddComponent<MusafirBumpStopLabVisuals>();
                var binding = new SerializedObject(rig);
                binding.FindProperty("vehicle").objectReferenceValue = controller;
                SetReferences(binding.FindProperty("axleHousings"), new[] { Part("Axle_Housing_Front"), Part("Axle_Housing_Rear") });
                SetReferences(binding.FindProperty("hubPivots"), Wheels.Select(w => Part($"Hub_Carrier_{w.axle}_{w.side}")).ToArray());
                var links = binding.FindProperty("links");
                links.arraySize = 8;
                int index = 0;
                foreach (var (axle, side) in Wheels)
                {
                    AddLink("Shock", axle, side, links.GetArrayElementAtIndex(index++));
                    AddLink("Link", axle, side, links.GetArrayElementAtIndex(index++));
                }
                binding.ApplyModifiedPropertiesWithoutUndo();

                var mirrors = visual.gameObject.AddComponent<VehicleMirrors>();
                mirrors.Configure(new[] { "L", "R", "Center" }.Select(side => new VehicleMirrors.Surface
                {
                    glass = Part("Mirror_Insert_" + side).GetComponent<Renderer>(),
                    bottomLeft = Part($"Mirror_{side}_BL"), bottomRight = Part($"Mirror_{side}_BR"), topLeft = Part($"Mirror_{side}_TL")
                }).ToArray());
                var wipers = visual.gameObject.AddComponent<MusafirWindshieldWipers>();
                var wiperData = new SerializedObject(wipers);
                var blades = wiperData.FindProperty("blades");
                blades.arraySize = 2;
                for (int i = 0; i < 2; i++)
                {
                    string side = i == 0 ? "L" : "R";
                    var arm = blades.GetArrayElementAtIndex(i);
                    arm.FindPropertyRelative("pivot").objectReferenceValue = Part($"Windshield_Wiper_Pivot_{side}");
                    arm.FindPropertyRelative("sweepPose").objectReferenceValue = Part($"Windshield_Wiper_Sweep_{side}");
                }
                wiperData.ApplyModifiedPropertiesWithoutUndo();
                ConfigurePaint(root, visual);
                if (!PrefabUtility.SaveAsPrefabAsset(root, PrefabPath))
                    throw new IOException("Could not save Flash 26 driving setup.");

                BoxCollider AddBox(Transform parent, string name, Vector3 center, Vector3 size)
                {
                    var box = Child(name, parent, layer).gameObject.AddComponent<BoxCollider>();
                    box.center = center;
                    box.size = size;
                    return box;
                }

                void AddAxle(int i, string name)
                {
                    var axleRoot = Child(name + " Physical Axle", root.transform, layer);
                    axleRoot.position = (wheels[i].mount.position + wheels[i + 1].mount.position) * .5f;
                    var axle = axleRoot.gameObject.AddComponent<Rigidbody>();
                    axle.mass = 36;
                    axle.centerOfMass = Vector3.zero;
                    axle.interpolation = RigidbodyInterpolation.Interpolate;
                    axle.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                    axle.linearDamping = .025f;
                    axle.angularDamping = .65f;
                    var link = axleRoot.gameObject.AddComponent<ConfigurableJoint>();
                    link.connectedBody = body;
                    link.autoConfigureConnectedAnchor = false;
                    link.connectedAnchor = axleRoot.localPosition;
                    link.xMotion = link.zMotion = ConfigurableJointMotion.Locked;
                    link.yMotion = ConfigurableJointMotion.Limited;
                    link.angularXMotion = link.angularYMotion = ConfigurableJointMotion.Locked;
                    link.angularZMotion = ConfigurableJointMotion.Limited;
                    link.linearLimit = new SoftJointLimit { limit = .077f, contactDistance = .002f };
                    link.angularZLimit = new SoftJointLimit { limit = 6.5f, contactDistance = .35f };
                    for (int wheel = i; wheel < i + 2; wheel++)
                    {
                        wheels[wheel].axle = axle;
                        var limit = axleRoot.gameObject.AddComponent<ConfigurableJoint>();
                        limit.connectedBody = body;
                        limit.autoConfigureConnectedAnchor = false;
                        limit.anchor = axleRoot.InverseTransformPoint(wheels[wheel].mount.position);
                        limit.connectedAnchor = wheels[wheel].mount.localPosition;
                        limit.yMotion = ConfigurableJointMotion.Limited;
                        limit.xMotion = limit.zMotion = ConfigurableJointMotion.Free;
                        limit.angularXMotion = limit.angularYMotion = limit.angularZMotion = ConfigurableJointMotion.Free;
                        limit.linearLimit = new SoftJointLimit { limit = .077f, contactDistance = .003f };
                    }
                }

                void AddLink(string type, string axle, string side, SerializedProperty settings)
                {
                    string name = $"{type}_{axle}_{side}";
                    var imported = Part(name);
                    var start = Part(name + "_A").position;
                    var end = Part(name + "_B").position;
                    var link = Child("Rig " + name, root.transform, layer);
                    link.SetPositionAndRotation((start + end) * .5f, Quaternion.LookRotation(end - start));
                    var mesh = Child(name + " mesh", link, layer);
                    mesh.SetPositionAndRotation(imported.position, imported.rotation);
                    mesh.localScale = imported.lossyScale;
                    mesh.gameObject.AddComponent<MeshFilter>().sharedMesh = imported.GetComponent<MeshFilter>().sharedMesh;
                    var originalRenderer = imported.GetComponent<MeshRenderer>();
                    mesh.gameObject.AddComponent<MeshRenderer>().sharedMaterials = originalRenderer.sharedMaterials;
                    originalRenderer.enabled = false;
                    settings.FindPropertyRelative("visual").objectReferenceValue = link;
                    settings.FindPropertyRelative("restA").vector3Value = root.transform.InverseTransformPoint(start);
                    settings.FindPropertyRelative("restB").vector3Value = root.transform.InverseTransformPoint(end);
                    settings.FindPropertyRelative("restRotation").quaternionValue = link.localRotation;
                    settings.FindPropertyRelative("anchorA").enumValueIndex = (int)Anchor.Chassis;
                    settings.FindPropertyRelative("anchorB").enumValueIndex = (int)(axle == "Front" ? Anchor.FrontAxle : Anchor.RearAxle);
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void ConfigurePaint(GameObject root, Transform visual)
        {
            var slots = root.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled)
                .SelectMany(r => r.sharedMaterials.Select((m, i) => (renderer: r, slot: i, material: m))).ToArray();
            var channels = new List<Channel>();
            Add("Body Paint", "Livery", "Body");
            Add("Bonnet Stripe", "Livery", "Bonnet_Stripe");
            Add("Bonnet and Roof Pinstripe", "Livery", "Pinstripe");
            Add("Roof Stripe", "Livery", "Roof_Stripe");
            Add("Side Stripe", "Livery", "Side_Stripe");
            Add("Rocker Accent", "Livery", "Rocker_Paint");
            Add("Rear Quarter Accent", "Livery", "Rear_Panel");
            Add("Nose Accent", "Livery", "Nose_Paint");
            Add("Race Roundel", "Livery", "Roundel");
            Add("Roundel Border", "Livery", "Roundel_Edge");
            Add("Race Number", "Livery", "Numbers");
            Add("FLASH Door Mark", "Livery", "Team_Mark");
            Add("Window Tint and Opacity", "Glass", "Glass", true, "M_Flash72_Glass_Clear");
            Add("Window Seals", "Glass", "Seal");
            Add("Front Bumper", "Exterior Trim", "Front_Bumper");
            Add("Rear Bumper", "Exterior Trim", "Rear_Bumper");
            Add("Grille and Lamp Housings", "Exterior Trim", "Grille");
            Add("Fender Flares", "Exterior Trim", "Flare");
            Add("Spoiler", "Exterior Trim", "Spoiler");
            Add("Door Handles", "Exterior Trim", "Handle", part: "Door_Handle_");
            Add("Side Mirror Housings", "Exterior Trim", "Mirror_Housing");
            Add("Tire Sidewalls", "Wheels", "Tire");
            Add("Tire Tread", "Wheels", "Tread");
            Add("Rim Centers", "Wheels", "Rim_Center");
            Add("Rim Spokes", "Wheels", "Rim_Spokes");
            Add("Rim Bolts", "Wheels", "Rim_Bolts");
            Add("Rim Lips", "Wheels", "Rim_Lip");
            Add("Underbody", "Chassis and Suspension", "Underbody");
            Add("Skid Plates", "Chassis and Suspension", "Skid");
            Add("Axles and Driveshaft", "Chassis and Suspension", "Axle");
            Add("Shocks and Springs", "Chassis and Suspension", "Suspension");
            Add("Suspension Links", "Chassis and Suspension", "Linkage");
            Add("Exhaust", "Chassis and Suspension", "Exhaust");
            Add("Tow Eyes", "Chassis and Suspension", "Tow");
            Add("FLASH RALLY TEAM Text", "Tire Lettering", "Ink_Ivory");
            Add("FLASH 26 Text", "Tire Lettering", "Ink_Orange");
            var customizer = visual.gameObject.AddComponent<VehicleColorCustomizer>();
            customizer.Configure(channels.ToArray());
            customizer.ConfigureTireLettering(DedicatedPrints(visual));

            void Add(string label, string group, string slot, bool alpha = false, string shared = null, string part = null)
            {
                var matching = slots.Where(x => x.material && x.material.name == (shared ?? "M_Flash26_" + slot)
                    && (part == null || x.renderer.name.StartsWith(part, StringComparison.Ordinal))).ToArray();
                if (matching.Length == 0) throw new InvalidDataException("No material bindings for " + label);
                var color = matching[0].material.GetColor("_BaseColor");
                channels.Add(new Channel
                {
                    label = label, group = group, color = color, startingColor = color,
                    targets = matching.Select(x => new Binding
                    {
                        renderer = x.renderer, materialSlot = x.slot, property = "_BaseColor", tintAlpha = alpha
                    }).ToArray()
                });
            }
        }

        private static Renderer[] DedicatedPrints(Transform root) => root.GetComponentsInChildren<MeshRenderer>(true)
            .Where(r => r.name.Contains("_SidewallPrint")).Cast<Renderer>().ToArray();

        private static void ConfigurePulseLettering()
        {
            const string Path = Prefabs + "Pulse27_RallyTrimVisual.prefab";
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(Path)) return;
            var visual = PrefabUtility.LoadPrefabContents(Path);
            try
            {
                var customizer = visual.GetComponent<VehicleColorCustomizer>();
                var data = new SerializedObject(customizer);
                if (data.FindProperty("tireLettering").arraySize > 0) return;
                customizer.ConfigureTireLettering(DedicatedPrints(visual.transform));
                if (!PrefabUtility.SaveAsPrefabAsset(visual, Path))
                    throw new IOException("Could not save Pulse 27's shared tire lettering toggle.");
            }
            finally { PrefabUtility.UnloadPrefabContents(visual); }
        }

        private static void BuildPlayground(GameObject prefab, MusafirVehiclePreset tune)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            int ground = LayerMask.NameToLayer("RallyEnvironment");
            var road = Ground("Tarmac", new Vector3(0,-.2f,13), new Vector3(15,.4f,50), ground);
            road.AddComponent<MusafirSurface>().Configure(AssetDatabase.LoadAssetAtPath<MusafirSurfaceProfile>(
                Root + "Physics/SurfaceProfiles/Musafir_Tarmac.asset"));
            var curb = Ground("7 cm test curb", new Vector3(3,.035f,16), new Vector3(2.4f,.07f,1), ground);
            curb.AddComponent<MusafirSurface>().Configure(AssetDatabase.LoadAssetAtPath<MusafirSurfaceProfile>(
                Root + "Physics/SurfaceProfiles/Musafir_Rock.asset"));

            var car = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            car.name = "Flash 26 Rally Coupe";
            car.transform.position = .026f * Vector3.up;
            var driver = new GameObject("Flash 26 Input and Stations").AddComponent<MusafirBumpStopLabDriver>();
            var flat = Child("Tarmac Start", driver.transform, 0);
            flat.position = car.transform.position;
            var rough = Child("Curb Start", driver.transform, 0);
            rough.position = new Vector3(3,.026f,7);
            var camera = new GameObject("Flash 26 Driving Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.42f,.49f,.59f);
            camera.farClipPlane = 280;
            camera.transform.position = new Vector3(-3.3f,1.9f,-4.1f);
            camera.transform.LookAt(car.transform.position+Vector3.up*.70f);
            var view = camera.gameObject.AddComponent<MusafirInspectionCamera>();
            view.Configure(car.transform, 1 << ground);
            var settings = new SerializedObject(view);
            settings.FindProperty("cockpitEye").vector3Value = new Vector3(-.272f,1.195f,-.087f);
            settings.FindProperty("cockpitTilt").floatValue = 6;
            settings.FindProperty("chaseDistance").floatValue = 4.45f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            driver.Configure(car.GetComponent<MusafirBumpStopLabController>(), view,
                new[] {new MusafirMvpDriver.Station{label="Tarmac",spawn=flat},new MusafirMvpDriver.Station{label="Test curb",spawn=rough}},
                new[] {tune}, true);
            var driverData = new SerializedObject(driver);
            driverData.FindProperty("vehicleDisplayName").stringValue = "Flash 26";
            driverData.ApplyModifiedPropertiesWithoutUndo();
            var sun = new GameObject("Daylight").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.65f;
            sun.color = new Color(1,.90f,.79f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(43,-34,0);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.55f,.58f,.65f);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save the Flash 26 playground.");
        }

        private static GameObject Ground(string name, Vector3 point, Vector3 size, int layer)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.layer = layer;
            block.transform.position = point;
            block.transform.localScale = size;
            var floor = AssetDatabase.LoadAssetAtPath<Material>(Root + "Art/Materials/Vehicles/Flash72/M_Flash72_ShowcaseFloor.mat");
            if (floor) block.GetComponent<MeshRenderer>().sharedMaterial = floor;
            return block;
        }

        private static Transform Child(string name, Transform parent, int layer)
        {
            var child = new GameObject(name) { layer = layer };
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        private static void SetReferences<T>(SerializedProperty property, T[] values) where T : Object
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
