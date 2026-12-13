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

namespace TezzRally.Editor
{
    public static class MusafirRallyMvpBuilder
    {
        public const string ScenePath = AssetPipeline.Root + "Scenes/TestLevels/MusafirRallyMVP.unity";
        public const string PrefabPath = AssetPipeline.Root + "Prefabs/Vehicles/Vehicle_Flash72_01_MusafirRally.prefab";
        private const string StockPath = AssetPipeline.Root + "Prefabs/Vehicles/Vehicle_Flash72_01_Default.prefab";
        private const string MeshDir = AssetPipeline.Root + "Art/Models/TestLevels/Musafir/";
        private const string MaterialDir = AssetPipeline.Root + "Art/Materials/TestLevels/Musafir/";
        private const string SurfaceDir = AssetPipeline.Root + "Physics/SurfaceProfiles/";
        private const string PresetDir = AssetPipeline.Root + "Physics/VehiclePresets/";
        internal const float Flash72SteeringLimit = 32f;
        internal const float Flash72FrontCompression = .055f;

        [MenuItem("TezzRally/Vehicles/Build Musafir Rally MVP")]
        public static void Build()
        {
            var args = Environment.GetCommandLineArgs();
            int reference = Array.IndexOf(args, "-tezzMusafirPreview");
            if (!File.Exists(ScenePath))
            {
                foreach (var folder in new[] { MeshDir, MaterialDir, SurfaceDir, PresetDir })
                    Directory.CreateDirectory(folder);
                AssetDatabase.Refresh();
                var tarmac = Surface("Tarmac", 1.08f, 1.04f, .018f);
                var sand = Surface("Sand", .64f, .51f, .135f);
                var rock = Surface("Rock", .99f, .89f, .035f);
                var preset = Asset<MusafirVehiclePreset>(PresetDir + "Musafir_Flash72_Rally.asset");
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (!prefab)
                    prefab = BuildPrefab(preset, tarmac);
                BuildScene(prefab, tarmac, sand, rock, MusafirPresetLibrary.LoadOrCreate(PresetDir));
                AssetDatabase.SaveAssets();
            }
            else
            {
                EditorSceneManager.OpenScene(ScenePath);
                SetUpDrivingControls();
            }

            if (reference >= 0 && reference + 1 < args.Length)
                ShowcaseCapture.Capture(Camera.main, args[reference + 1], 1680, 945);
        }

        private static void SetUpDrivingControls()
        {
            var presets = MusafirPresetLibrary.LoadOrCreate(PresetDir);
            var driver = UnityEngine.Object.FindAnyObjectByType<MusafirMvpDriver>();
            var camera = Camera.main;
            if (!driver || !driver.Vehicle || !camera)
                throw new InvalidOperationException("The Musafir test scene is missing its driver, vehicle, or camera.");

            if (!camera.TryGetComponent<MusafirChaseCamera>(out var chase))
                chase = camera.gameObject.AddComponent<MusafirChaseCamera>();
            chase.Configure(driver.Vehicle.transform);
            driver.ConfigurePresets(chase, presets);
            EditorSceneManager.MarkSceneDirty(driver.gameObject.scene);
            if (!EditorSceneManager.SaveScene(driver.gameObject.scene))
                throw new IOException($"Could not update {ScenePath}.");
            AssetDatabase.SaveAssets();
        }

        private static GameObject BuildPrefab(MusafirVehiclePreset preset, MusafirSurfaceProfile tarmac)
        {
            var stock = AssetDatabase.LoadAssetAtPath<GameObject>(StockPath);
            if (!stock)
                throw new FileNotFoundException("The Flash 72 Default color prefab is required.", StockPath);
            var root = new GameObject("Vehicle_Flash72_01_MusafirRally");
            int layer = LayerMask.NameToLayer("RallyVehicle");
            root.layer = layer;
            try
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(stock, root.transform);
                visual.name = "Visual";
                var pieces = visual.GetComponentsInChildren<Transform>(true);
                var body = root.AddComponent<Rigidbody>();
                body.mass = preset.mass;
                body.centerOfMass = preset.centerOfMass;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                body.angularDamping = .55f;
                body.solverIterations = 8;
                body.solverVelocityIterations = 3;

                var chassis = new GameObject("Collision") { layer = layer };
                chassis.transform.SetParent(root.transform, false);
                const string contactPath = PresetDir + "PM_Musafir_Chassis.physicMaterial";
                var contact = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(contactPath);
                if (!contact)
                {
                    contact = new PhysicsMaterial("PM_Musafir_Chassis")
                    {
                        staticFriction = .24f, dynamicFriction = .19f, bounciness = 0
                    };
                    AssetDatabase.CreateAsset(contact, contactPath);
                }
                Box("Floor and rockers", chassis.transform, layer, new Vector3(0,.71f,.03f),
                    new Vector3(1.24f,.58f,1.92f), contact);
                Box("Front body", chassis.transform, layer, new Vector3(0,.85f,1.57f),
                    new Vector3(1.12f,.43f,.96f), contact);
                Box("Rear body", chassis.transform, layer, new Vector3(0,.91f,-1.57f),
                    new Vector3(1.10f,.47f,.94f), contact);
                Box("Cab and roof", chassis.transform, layer, new Vector3(0,1.31f,.02f),
                    new Vector3(1.08f,.74f,.99f), contact);

                var mounts = new GameObject("Suspension Mounts") { layer = layer };
                mounts.transform.SetParent(root.transform, false);
                var rig = new MusafirVehicleController.Wheel[4];
                int index = 0;
                foreach (var axle in new[] { "Front", "Rear" })
                {
                    foreach (var side in new[] { "L", "R" })
                    {
                        string suffix = $"{axle}_{side}";
                        var wheel = pieces.Single(piece => piece.name == $"Wheel_{suffix}");
                        // Rebase the imported FBX pivot to the controller orientation, preserving the wheel meshes.
                        Quaternion correction = Quaternion.Inverse(root.transform.rotation) * wheel.rotation;
                        wheel.rotation = root.transform.rotation;
                        foreach (Transform child in wheel)
                            child.SetLocalPositionAndRotation(correction * child.localPosition, correction * child.localRotation);
                        var mount = new GameObject($"Mount_{suffix}") { layer = layer };
                        mount.transform.SetParent(mounts.transform, false);
                        mount.transform.position = wheel.position;
                        rig[index++] = new MusafirVehicleController.Wheel
                        {
                            mount = mount.transform, visual = wheel, radius = .455f, width = .33f,
                            compressionLimit = axle == "Front" ? Flash72FrontCompression : 0,
                            steering = axle == "Front", driven = true
                        };
                    }
                }

                var controller = root.AddComponent<MusafirVehicleController>();
                controller.Configure(preset, tarmac, LayerMask.GetMask("RallyEnvironment"), rig, Flash72SteeringLimit);
                FitFlash72SteeringClearance(root.transform);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool success);
                if (!success)
                    throw new IOException($"Could not save {PrefabPath}.");
                return prefab;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        internal static void FitFlash72SteeringClearance(Transform root)
        {
            // These are overrides on the test vehicle's nested visual. The wheel centers and outer panels stay put.
            var parts = root.GetComponentsInChildren<Transform>(true);
            Narrow("Chassis_LadderFrame_and_Floor", .72f);
            Narrow("Axle_Front_Housing", .76f);
            Narrow("Axle_Front_Hubs", .76f);
            Narrow("Front_SteeringLinkage", .76f);
            foreach (string side in new[] { "L", "R" })
            {
                var part = parts.Single(piece => piece.name == $"Suspension_Front_{side}");
                float x = root.InverseTransformPoint(part.GetComponent<Renderer>().bounds.center).x;
                part.position -= root.right * (Mathf.Sign(x) * .20f);
            }

            void Narrow(string name, float factor)
            {
                var part = parts.Single(piece => piece.name == name);
                Vector3 lateral = part.InverseTransformDirection(root.right);
                var scale = part.localScale;
                for (int axis = 0; axis < 3; axis++)
                    if (Mathf.Abs(lateral[axis]) > .99f)
                        scale[axis] *= factor;
                part.localScale = scale;
            }
        }

        private static void Box(string name, Transform parent, int layer, Vector3 center, Vector3 dimensions,
                                PhysicsMaterial contact)
        {
            var child = new GameObject(name) { layer = layer };
            child.transform.SetParent(parent, false);
            child.transform.localPosition = center;
            var collider = child.AddComponent<BoxCollider>();
            collider.size = dimensions;
            collider.sharedMaterial = contact;
        }

        private static void BuildScene(GameObject prefab, MusafirSurfaceProfile tarmac, MusafirSurfaceProfile sand,
                                       MusafirSurfaceProfile rock, MusafirVehiclePreset[] presets)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            int layer = LayerMask.NameToLayer("RallyEnvironment");
            var course = new GameObject("MVP Surface Lanes");
            var asphalt = Material("M_Musafir_Tarmac", "#505969", .19f);
            var dune = Material("M_Musafir_Sand", "#c69b67", .15f);
            var slate = Material("M_Musafir_Rock", "#687477", .23f);
            var gravel = Material("M_Musafir_RockEdge", "#49555c", .24f);

            Lane(course.transform, "Tarmac", -14, 10.6f, layer, new[] { -10f, 8, 30, 55, 78, 94 },
                new float[6,5], asphalt, tarmac);
            TarmacMarkings(course.transform, Material("M_Musafir_TarmacMarking", "#d1c7a9", .32f));
            Lane(course.transform, "Sand", 0, 14.5f, layer, new[] { -10f, 8, 23, 40, 56, 74 },
                new float[,] {
                    { 0,0,0,0,0 }, { 0,0,0,0,0 }, { .11f,.045f,0,.03f,.12f },
                    { .12f,.06f,0,.04f,.11f }, { .06f,.025f,0,.035f,.07f }, { 0,0,0,0,0 }
                }, dune, sand);
            Lane(course.transform, "Rock Climb", 14, 9, layer,
                new[] { -10f, 8, 11.0f, 12.0f, 14.1f, 14.60f, 16f, 18f, 21f, 22f, 24f, 27f, 34f, 42f },
                new float[,] {
                    { 0,0,0,0,0 }, { 0,0,0,0,0 }, { .02f,0,0,0,.025f },
                    { .23f,.17f,.105f,.13f,.19f }, { .27f,.26f,.20f,.25f,.26f },
                    { .37f,.43f,.34f,.29f,.36f }, { .49f,.58f,.47f,.41f,.46f },
                    { .81f,.73f,.64f,.70f,.79f }, { .99f,.95f,1.03f,1.0f,1.09f },
                    { 1.27f,1.18f,1.22f,1.33f,1.28f }, { 1.45f,1.40f,1.36f,1.46f,1.48f },
                    { 1.55f,1.55f,1.55f,1.55f,1.55f }, { 1.55f,1.55f,1.55f,1.55f,1.55f },
                    { 1.55f,1.55f,1.55f,1.55f,1.55f }
                }, slate, rock);
            Stone(course.transform, layer, "Stone_Left", new Vector3(13.14f,.265f,12.9f),
                new Vector3(.68f,.40f,.78f), gravel, rock);
            Stone(course.transform, layer, "Stone_Right", new Vector3(15.38f,.64f,18.1f),
                new Vector3(.66f,.33f,.83f), gravel, rock);
            Stone(course.transform, layer, "Stone_Crest", new Vector3(12.75f,1.36f,26.1f),
                new Vector3(.73f,.37f,.80f), gravel, rock);

            var startGroup = new GameObject("Test Starts").transform;
            var stations = new[]
            {
                StartAt("Tarmac", -14, startGroup), StartAt("Sand", 0, startGroup),
                StartAt("Rock climb", 14, startGroup)
            };
            var car = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            car.transform.SetPositionAndRotation(stations[0].spawn.position, stations[0].spawn.rotation);

            var camera = new GameObject("MVP Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Hex("#303b4e");
            camera.farClipPlane = 160;
            camera.fieldOfView = 60;
            camera.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            // The chase camera switches from this overview when the driver resets in Play Mode.
            camera.transform.position = new Vector3(53, 46, -25);
            camera.transform.LookAt(new Vector3(-1.5f, 0, 39));
            camera.orthographic = true;
            camera.orthographicSize = 34;
            var chase = camera.gameObject.AddComponent<MusafirChaseCamera>();
            chase.Configure(car.transform);
            var driver = new GameObject("MVP Driving Controls").AddComponent<MusafirMvpDriver>();
            driver.Configure(car.GetComponent<MusafirVehicleController>(), chase, stations, presets);

            var key = new GameObject("Test Sun").AddComponent<Light>();
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(54, -32, 0);
            key.color = Hex("#ffe4cc");
            key.intensity = 1.5f;
            key.shadows = LightShadows.Soft;
            RenderSettings.sun = key;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#bbc8dc");
            RenderSettings.ambientEquatorColor = Hex("#909bb0");
            RenderSettings.ambientGroundColor = Hex("#65718a");

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException($"Could not save {ScenePath}.");
        }

        private static MusafirMvpDriver.Station StartAt(string label, float x, Transform group)
        {
            var start = new GameObject(label).transform;
            start.SetParent(group, false);
            start.position = new Vector3(x, .04f, 5.5f);
            return new MusafirMvpDriver.Station { label = label, spawn = start };
        }

        private static void Lane(Transform parent, string name, float x, float width, int layer,
                                 float[] rows, float[,] heights, Material material, MusafirSurfaceProfile surface)
        {
            var vertices = new Vector3[rows.Length * 5];
            var indices = new int[(rows.Length - 1) * 4 * 6];
            int next = 0;
            for (int row = 0; row < rows.Length; row++)
            {
                for (int col = 0; col < 5; col++)
                {
                    int a = row * 5 + col;
                    vertices[a] = new Vector3(width * (col * .25f - .5f), heights[row,col], rows[row]);
                    if (row == rows.Length - 1 || col == 4)
                        continue;
                    indices[next++] = a;
                    indices[next++] = a + 5;
                    indices[next++] = a + 1;
                    indices[next++] = a + 1;
                    indices[next++] = a + 5;
                    indices[next++] = a + 6;
                }
            }
            var mesh = MakeMesh(name.Replace(" ", "") + "Strip", vertices, indices);
            var terrain = MeshObject(name, mesh, parent, layer, material, surface);
            terrain.transform.localPosition = new Vector3(x, 0, 0);
        }

        private static void TarmacMarkings(Transform parent, Material material)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            Stripe(-5.02f, -9, 92, .10f);
            Stripe(5.02f, -9, 92, .10f);
            for (int z = -7; z < 91; z += 9)
                Stripe(0, z, z + 3, .11f);

            var paint = new GameObject("Tarmac Lines");
            paint.transform.SetParent(parent, false);
            paint.transform.localPosition = new Vector3(-14, 0, 0);
            paint.AddComponent<MeshFilter>().sharedMesh = MakeMesh("TarmacMarkings", vertices.ToArray(), triangles.ToArray());
            paint.AddComponent<MeshRenderer>().sharedMaterial = material;

            void Stripe(float x, float start, float end, float width)
            {
                int i = vertices.Count;
                vertices.Add(new Vector3(x - width / 2, .006f, start));
                vertices.Add(new Vector3(x + width / 2, .006f, start));
                vertices.Add(new Vector3(x - width / 2, .006f, end));
                vertices.Add(new Vector3(x + width / 2, .006f, end));
                triangles.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
            }
        }

        private static void Stone(Transform parent, int layer, string name, Vector3 center, Vector3 size,
                                  Material material, MusafirSurfaceProfile surface)
        {
            var vertices = new Vector3[13];
            var indices = new int[54];
            vertices[12] = new Vector3(.05f, .49f, -.06f);
            int index = 0;
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3;
                var foot = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * .5f;
                vertices[i] = foot - Vector3.up * .26f;
                vertices[i+6] = foot * (.61f + i % 2 * .13f) + Vector3.up * (.23f + i % 3 * .042f);
                int j = (i + 1) % 6;
                // The top and beveled sides stay outside-facing for one-sided mesh queries.
                indices[index++] = i;
                indices[index++] = i+6;
                indices[index++] = j;
                indices[index++] = j;
                indices[index++] = i+6;
                indices[index++] = j+6;
                indices[index++] = 12;
                indices[index++] = j+6;
                indices[index++] = i+6;
            }
            for (int v = 0; v < vertices.Length; v++)
                vertices[v] = Vector3.Scale(vertices[v], size);
            var stone = MeshObject(name, MakeMesh(name, vertices, indices), parent, layer, material, surface);
            stone.transform.localPosition = center;
        }

        private static Mesh MakeMesh(string name, Vector3[] vertices, int[] indices)
        {
            string path = MeshDir + name + ".asset";
            var previous = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (previous)
                return previous;
            var mesh = new Mesh { name = name, vertices = vertices, triangles = indices };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static GameObject MeshObject(string name, Mesh mesh, Transform parent, int layer,
                                             Material material, MusafirSurfaceProfile surface)
        {
            var obj = new GameObject(name) { layer = layer };
            obj.transform.SetParent(parent, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
            obj.AddComponent<MeshCollider>().sharedMesh = mesh;
            obj.AddComponent<MusafirSurface>().Configure(surface);
            return obj;
        }

        private static MusafirSurfaceProfile Surface(string name, float forward, float lateral, float drag)
        {
            string path = SurfaceDir + "Musafir_" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<MusafirSurfaceProfile>(path);
            if (existing)
                return existing;
            var asset = Asset<MusafirSurfaceProfile>(path);
            asset.surfaceName = name;
            asset.forwardGrip = forward;
            asset.sidewaysGrip = lateral;
            asset.rollingResistance = drag;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static Material Material(string name, string color, float smoothness)
        {
            string path = MaterialDir + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing)
                return existing;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetColor("_BaseColor", Hex(color));
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static T Asset<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing)
                return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            asset.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Color Hex(string html) =>
            ColorUtility.TryParseHtmlString(html, out Color color) ? color : Color.white;
    }
}
