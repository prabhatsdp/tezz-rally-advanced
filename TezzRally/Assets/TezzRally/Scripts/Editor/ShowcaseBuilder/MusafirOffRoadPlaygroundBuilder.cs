using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Kind = TezzRally.MusafirTerrainProfile.SurfaceKind;

namespace TezzRally.Editor
{
    public static class MusafirOffRoadPlaygroundBuilder
    {
        public const string ScenePath = AssetPipeline.Root + "Scenes/TestLevels/MusafirOffRoadPlayground.unity";
        public const string PrefabPath = AssetPipeline.Root + "Prefabs/Vehicles/Vehicle_Flash72_01_MusafirOffRoad.prefab";
        public const string PhysicsDir = AssetPipeline.Root + "Physics/OffRoad/";
        public const string TireDir = PhysicsDir + "Tires/";
        private const string TerrainDir = PhysicsDir + "Surfaces/";
        private const string Materials = AssetPipeline.Root + "Art/Materials/TestLevels/MusafirOffRoad/";
        private const float ChassisLift = .16f;
        private const float BedLinerLift = .065f;

        [MenuItem("TezzRally/Vehicles/Build Musafir Off-road Playground")]
        public static void Build()
        {
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }
            foreach (var folder in new[] { TerrainDir, TireDir, Materials }) Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            var sand = Surface("Sand", Kind.Sand, .70f, .54f, .24f, .25f, .72f, .10f, .12f);
            var mud = Surface("Mud", Kind.Mud, .51f, .36f, .25f, .23f, .53f, .085f, .16f);
            var clay = Surface("Wet Clay", Kind.WetClay, .35f, .27f, .16f, .17f, .46f, .055f, .085f);
            var gravel = Surface("Gravel", Kind.Gravel, .79f, .66f, .18f, .22f, .68f, .037f, .045f);
            var allTerrain = Tire("All-Terrain", .455f, .33f, .91f, 1, 1, 1, 1, 1, 1);
            Tire("Road", .446f, .299f, .95f, 1.09f, .84f, .80f, .72f, .80f, 1.14f);
            Tire("Sand Flotation", .45f, .36f, .93f, .96f, .96f, 1.20f, .89f, .88f, .77f);
            Tire("Mud Terrain", .454f, .331f, .88f, .94f, 1.04f, .92f, 1.23f, 1.13f, .88f);
            var skidMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(PhysicsDir + "LowFrictionSkid.physicMaterial");
            if (!skidMaterial)
            {
                skidMaterial = new PhysicsMaterial("Low Friction Skid")
                {
                    staticFriction = .12f, dynamicFriction = .09f, bounciness = 0,
                    frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Minimum
                };
                AssetDatabase.CreateAsset(skidMaterial, PhysicsDir + "LowFrictionSkid.physicMaterial");
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab) prefab = CopyVehicle(allTerrain, skidMaterial);
            if (!AssetDatabase.CopyAsset(MusafirArticulatedPlaygroundBuilder.ScenePath, ScenePath))
                throw new IOException($"Could not copy {ScenePath}.");
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var previous = Object.FindAnyObjectByType<MusafirMvpDriver>();
            var previousCamera = Object.FindAnyObjectByType<MusafirChaseCamera>();
            var stations = previous.Stations.ToList();
            var presets = previous.Presets.ToArray();
            var originalTruck = previous.Vehicle.gameObject;
            var truck = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            truck.transform.SetPositionAndRotation(originalTruck.transform.position, originalTruck.transform.rotation);
            var vehicle = truck.GetComponent<MusafirOffRoadManualController>();
            presets[0] = vehicle.Preset;
            var chase = previousCamera.gameObject.AddComponent<MusafirInspectionCamera>();
            chase.Configure(truck.transform, LayerMask.GetMask("RallyEnvironment"));
            Object.DestroyImmediate(previousCamera);
            Object.DestroyImmediate(originalTruck);
            var controls = previous.gameObject;
            Object.DestroyImmediate(previous);
            var course = new GameObject("Soft Surface Test Lanes").transform;

            foreach (var old in Object.FindObjectsByType<MusafirSurface>())
                if (old.Profile && old.Profile.surfaceName == "Sand") old.gameObject.AddComponent<MusafirTerrainSurface>().Configure(sand);

            AddLane("Mud", 112, mud, "#765943");
            AddLane("Wet Clay", 128, clay, "#794839");
            AddLane("Gravel", 144, gravel, "#827E73");
            var driver = controls.AddComponent<MusafirOffRoadDriver>();
            driver.Configure(vehicle, chase, stations.ToArray(), presets, true);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException($"Could not save {ScenePath}.");
            AssetDatabase.SaveAssets();
            Debug.Log($"Saved off-road Playground with {stations.Count} stations.");

            void AddLane(string name, float x, MusafirTerrainProfile surface, string color)
            {
                var group = new GameObject(name).transform;
                group.SetParent(course, false);
                group.localPosition = new Vector3(x, 0, 0);
                var spawn = new GameObject(name + " Start").transform;
                spawn.SetParent(group, false);
                spawn.localPosition = new Vector3(0, .045f, 0);
                stations.Add(new MusafirMvpDriver.Station { label = name, spawn = spawn });
                var ground = Material(name, color, surface.kind == Kind.WetClay ? .68f : .25f);
                var road = AssetDatabase.LoadAssetAtPath<Material>(AssetPipeline.Root + "Art/Materials/TestLevels/Musafir/M_Musafir_Tarmac.mat");
                var straight = Block(group, name + " straight", new Vector3(0, -.40f, 9), new Vector3(11.6f,.8f,36), ground);
                straight.AddComponent<MusafirTerrainSurface>().Configure(surface);
                var left = Block(group, name + " split grip left", new Vector3(-2.9f,-.4f,42), new Vector3(5.8f,.8f,30), ground);
                left.AddComponent<MusafirTerrainSurface>().Configure(surface);
                Block(group, name + " split grip tarmac right", new Vector3(2.9f,-.4f,42), new Vector3(5.8f,.8f,30), road);
                var finish = Block(group, name + " finish", new Vector3(0,-.4f,64), new Vector3(11.6f,.8f,14), ground);
                finish.AddComponent<MusafirTerrainSurface>().Configure(surface);
                if (surface.kind == Kind.Gravel)
                {
                    var ridge = Block(group, "Skid Test Crest", new Vector3(0,.275f,63), new Vector3(.64f,.55f,1.02f), ground);
                    ridge.AddComponent<MusafirTerrainSurface>().Configure(surface);
                    foreach (int sign in new[] { -1, 1 })
                    {
                        var approach = Block(group, "Skid Test Approach", new Vector3(0,.345f,63 + sign * 1.29f),
                            new Vector3(.64f,.08f,1.62f), ground);
                        approach.transform.localRotation = Quaternion.Euler(sign * 12, 0, 0);
                        approach.AddComponent<MusafirTerrainSurface>().Configure(surface);
                    }
                }
                var lineMat = AssetDatabase.LoadAssetAtPath<Material>(AssetPipeline.Root + "Art/Materials/TestLevels/Musafir/M_Musafir_TarmacMarking.mat");
                foreach (int side in new[] {-1,1})
                {
                    var stripe = Block(group, "Lane edge", new Vector3(side * 5.55f,.008f,31), new Vector3(.105f,.016f,80), lineMat);
                    Object.DestroyImmediate(stripe.GetComponent<Collider>());
                    stripe.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        private static GameObject CopyVehicle(MusafirOffRoadTire tire, PhysicsMaterial skid)
        {
            if (!AssetDatabase.CopyAsset(MusafirArticulatedPlaygroundBuilder.PrefabPath, PrefabPath))
                throw new IOException($"Could not copy {PrefabPath}.");
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var buffer = new GameObject("Off-road Serialization Buffer");
            try
            {
                root.name = Path.GetFileNameWithoutExtension(PrefabPath);
                var previous = root.GetComponent<MusafirArticulatedManualController>();
                var baseline = new SerializedObject(previous);
                var oldWheels = baseline.FindProperty("wheels");
                var rig = new MusafirTerrainVehicleController.Wheel[4];
                for (int i = 0; i < 4; i++)
                {
                    var wheel = oldWheels.GetArrayElementAtIndex(i);
                    rig[i] = new MusafirTerrainVehicleController.Wheel
                    {
                        mount = (Transform)wheel.FindPropertyRelative("mount").objectReferenceValue,
                        visual = (Transform)wheel.FindPropertyRelative("visual").objectReferenceValue,
                        front = i < 2, driven = wheel.FindPropertyRelative("driven").boolValue
                    };
                }
                var drive = (MusafirTerrainVehicleController.DriveMode)baseline.FindProperty("driveMode").enumValueIndex;
                int ground = baseline.FindProperty("groundLayers").intValue;
                string tunePath = PhysicsDir + "Musafir_Flash72_OffRoad.asset";
                var tune = AssetDatabase.LoadAssetAtPath<MusafirVehiclePreset>(tunePath);
                if (!tune)
                {
                    if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(previous.Preset), tunePath))
                        throw new IOException($"Could not copy {tunePath}.");
                    tune = AssetDatabase.LoadAssetAtPath<MusafirVehiclePreset>(tunePath);
                    tune.SetDisplayName("Flash 72 Off-road");
                    tune.mass = 1260;
                    tune.centerOfMass = new Vector3(0, .49f, .035f);
                    tune.frontWeight = .52f;
                    tune.springRate = 31500;
                    tune.compressionDamping = 3500;
                    tune.reboundDamping = 4500;
                    tune.driveForce = 11600;
                    EditorUtility.SetDirty(tune);
                }
                var prototype = buffer.AddComponent<MusafirOffRoadManualController>();
                EditorUtility.CopySerializedManagedFieldsOnly(previous, prototype);
                Object.DestroyImmediate(previous);
                var vehicle = root.AddComponent<MusafirOffRoadManualController>();
                EditorUtility.CopySerializedManagedFieldsOnly(prototype, vehicle);
                var body = root.GetComponent<Rigidbody>();
                body.solverIterations = 14;
                body.solverVelocityIterations = 6;
                body.mass = tune.mass - 110;
                body.centerOfMass = tune.centerOfMass;
                var visual = root.transform.Find("Visual");
                visual.localPosition += Vector3.up * ChassisLift;
                var collision = root.transform.Find("Collision");
                collision.localPosition += Vector3.up * ChassisLift;
                var names = root.GetComponentsInChildren<Transform>(true).ToLookup(t => t.name);
                foreach (var name in new[] { "Bed_InnerLiner_L", "Bed_InnerLiner_R" })
                    names[name].Single().position += root.transform.up * BedLinerLift;
                names["Transfer Case"].Single().localPosition += Vector3.up * ChassisLift;
                var oldVisuals = root.GetComponent<MusafirSuspensionVisuals>();
                var newVisuals = root.AddComponent<MusafirTerrainSuspensionVisuals>();
                EditorUtility.CopySerializedManagedFieldsOnly(oldVisuals, newVisuals);
                Object.DestroyImmediate(oldVisuals);
                var visuals = new SerializedObject(newVisuals);
                visuals.FindProperty("vehicle").objectReferenceValue = vehicle;
                visuals.FindProperty("chassisLift").floatValue = ChassisLift;
                visuals.ApplyModifiedPropertiesWithoutUndo();

                AddAxle(0, "Front Physical Axle");
                AddAxle(2, "Rear Physical Axle");
                vehicle.Configure(tune, ground, rig, tire, drive, 30);
                MusafirOffRoadAxleRigBuilder.Fit(root);
                Flash72DefaultTrimSetup.BindArticulatedSuspension(root);
                AddSkid("Center Belly Skid", new Vector3(0, .404f, .04f), new Vector3(1.04f,.08f,1.26f), 0);
                AddSkid("Front Approach Skid", new Vector3(0, .47f, 1.13f), new Vector3(.88f,.075f,.67f), -18);
                AddSkid("Rear Departure Skid", new Vector3(0, .48f,-1.21f), new Vector3(.83f,.075f,.61f), 19);
                Debug.Log($"Off-road rig built, wheelbase {Vector3.Distance(rig[0].mount.position, rig[2].mount.position):F2} m, " +
                    $"track {Vector3.Distance(rig[0].mount.position, rig[1].mount.position):F2} m.");
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) ?? throw new IOException($"Could not save {PrefabPath}.");

                void AddAxle(int index, string name)
                {
                    var item = new GameObject(name) { layer = root.layer };
                    item.transform.SetParent(root.transform, false);
                    Vector3 axleRest = root.transform.InverseTransformPoint((rig[index].mount.position + rig[index + 1].mount.position) * .5f);
                    item.transform.localPosition = axleRest;
                    var axle = item.AddComponent<Rigidbody>();
                    axle.mass = 55;
                    axle.centerOfMass = Vector3.zero;
                    axle.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                    axle.interpolation = RigidbodyInterpolation.Interpolate;
                    axle.linearDamping = .025f;
                    axle.angularDamping = .55f;
                    axle.solverIterations = 14;
                    axle.solverVelocityIterations = 6;
                    var joint = item.AddComponent<ConfigurableJoint>();
                    joint.connectedBody = body;
                    joint.autoConfigureConnectedAnchor = false;
                    joint.connectedAnchor = axleRest - Vector3.up * .055f;
                    joint.xMotion = joint.zMotion = ConfigurableJointMotion.Locked;
                    joint.yMotion = ConfigurableJointMotion.Limited;
                    joint.angularXMotion = joint.angularYMotion = ConfigurableJointMotion.Locked;
                    joint.angularZMotion = ConfigurableJointMotion.Limited;
                    joint.linearLimit = new SoftJointLimit { limit = .16f, contactDistance = .003f };
                    joint.angularZLimit = new SoftJointLimit { limit = 10, contactDistance = .5f };
                    joint.enableCollision = false;
                    rig[index].axle = rig[index + 1].axle = axle;
                    AddCornerLimit(index);
                    AddCornerLimit(index + 1);

                    void AddCornerLimit(int wheel)
                    {
                        // Single-axis stops keep the combined axle heave and roll inside the body envelope.
                        const float bump = .125f;
                        const float droop = .235f;
                        Vector3 mount = root.transform.InverseTransformPoint(rig[wheel].mount.position);
                        var stop = item.AddComponent<ConfigurableJoint>();
                        stop.connectedBody = body;
                        stop.autoConfigureConnectedAnchor = false;
                        stop.anchor = mount - axleRest;
                        stop.connectedAnchor = mount + Vector3.up * ((bump - droop) * .5f);
                        stop.yMotion = ConfigurableJointMotion.Limited;
                        stop.xMotion = stop.zMotion = ConfigurableJointMotion.Free;
                        stop.angularXMotion = stop.angularYMotion = stop.angularZMotion = ConfigurableJointMotion.Free;
                        stop.linearLimit = new SoftJointLimit { limit = (bump + droop) * .5f, contactDistance = .006f };
                        stop.enableCollision = false;
                    }
                }

                void AddSkid(string name, Vector3 position, Vector3 size, float pitch)
                {
                    var obj = new GameObject(name) { layer = root.layer };
                    obj.transform.SetParent(collision, false);
                    obj.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(pitch,0,0));
                    var plate = obj.AddComponent<BoxCollider>();
                    plate.size = size;
                    plate.sharedMaterial = skid;
                }
            }
            finally
            {
                Object.DestroyImmediate(buffer);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameObject Block(Transform owner, string name, Vector3 position, Vector3 scale, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.layer = LayerMask.NameToLayer("RallyEnvironment");
            obj.transform.SetParent(owner, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj;
        }

        private static Material Material(string name, string color, float smoothness)
        {
            string path = Materials + "M_OffRoad_" + name.Replace(' ', '_') + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) return existing;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            ColorUtility.TryParseHtmlString(color, out var tint);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static MusafirTerrainProfile Surface(string name, Kind type, float front, float side, float slip,
            float lateral, float sliding, float drag, float spinDrag)
        {
            string path = TerrainDir + "Musafir_" + name.Replace(' ', '_') + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<MusafirTerrainProfile>(path);
            if (existing) return existing;
            var surface = ScriptableObject.CreateInstance<MusafirTerrainProfile>();
            surface.displayName = name;
            surface.kind = type;
            surface.forwardGrip = front;
            surface.sidewaysGrip = side;
            surface.peakSlip = slip;
            surface.peakSideSlip = lateral;
            surface.slidingGrip = sliding;
            surface.rollingResistance = drag;
            surface.spinDrag = spinDrag;
            AssetDatabase.CreateAsset(surface, path);
            return surface;
        }

        private static MusafirOffRoadTire Tire(string name, float radius, float width, float shoulder,
            float hard, float gravel, float sand, float mud, float clay, float drag)
        {
            string path = TireDir + "Musafir_" + name.Replace(' ', '_').Replace('-', '_') + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<MusafirOffRoadTire>(path);
            if (existing) return existing;
            var tire = ScriptableObject.CreateInstance<MusafirOffRoadTire>();
            tire.radius = radius;
            tire.width = width;
            tire.shoulderRadius = shoulder;
            tire.hardGrip = hard;
            tire.gravelGrip = gravel;
            tire.sandGrip = sand;
            tire.mudGrip = mud;
            tire.clayGrip = clay;
            tire.softGroundDrag = drag;
            AssetDatabase.CreateAsset(tire, path);
            return tire;
        }
    }
}
