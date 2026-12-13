using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TezzRally.Editor
{
    public static class MusafirPlaygroundBuilder
    {
        public const string ScenePath = AssetPipeline.Root + "Scenes/TestLevels/MusafirRealScalePlayground.unity";
        public const string PrefabPath = AssetPipeline.Root + "Prefabs/Vehicles/Vehicle_Flash72_01_MusafirPlayground.prefab";
        private const string MeshDir = AssetPipeline.Root + "Art/Models/TestLevels/MusafirPlayground/";
        private const string MatDir = AssetPipeline.Root + "Art/Materials/TestLevels/MusafirPlayground/";
        private const string MvpMaterials = AssetPipeline.Root + "Art/Materials/TestLevels/Musafir/";
        private const string PresetDir = AssetPipeline.Root + "Physics/VehiclePresets/";
        private const string PlaygroundPreset = PresetDir + "Musafir_Flash72_Playground.asset";
        private const string Surfaces = AssetPipeline.Root + "Physics/SurfaceProfiles/";

        [MenuItem("TezzRally/Vehicles/Build Musafir Real-Scale Playground")]
        public static void Build()
        {
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            Directory.CreateDirectory(MatDir);
            AssetDatabase.Refresh();
            var prefab = CopyVehicle();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var course = new GameObject("Real-Scale Test Courses").transform;
            var starts = new GameObject("Test Starts").transform;
            var road = Load<Material>(MvpMaterials + "M_Musafir_Tarmac.mat");
            var sand = Load<Material>(MvpMaterials + "M_Musafir_Sand.mat");
            var rock = Load<Material>(MvpMaterials + "M_Musafir_Rock.mat");
            var line = Load<Material>(MvpMaterials + "M_Musafir_TarmacMarking.mat");
            var brick = Material("M_Playground_Brick", "#99604A");
            var timber = Material("M_Playground_Timber", "#AA8053");
            var shoulder = Material("M_Playground_Shoulder", "#485C55");
            var tarmacProfile = Load<MusafirSurfaceProfile>(Surfaces + "Musafir_Tarmac.asset");
            var sandProfile = Load<MusafirSurfaceProfile>(Surfaces + "Musafir_Sand.asset");
            var rockProfile = Load<MusafirSurfaceProfile>(Surfaces + "Musafir_Rock.asset");
            var stations = new MusafirMvpDriver.Station[7];
            Block(course, "Gravel test grounds", new Vector3(48, -1.14f, 74),
                new Vector3(120,.44f,184), shoulder, rockProfile);

            var braking = Lane(0, "Braking", 158);
            for (int z = 20; z <= 140; z += 10)
                Block(braking, $"{z} m timing line", new Vector3(0, .007f, z), new Vector3(11.8f, .014f, z == 60 ? .6f : .16f), line);

            var sandLane = Lane(1, "Sand and Split Grip", 109, false);
            Block(sandLane, "Sand approach", new Vector3(0, -.3f, 13), new Vector3(12, .6f, 50), sand, sandProfile);
            Block(sandLane, "Split grip sand half", new Vector3(-3, -.3f, 73.5f), new Vector3(6, .6f, 71), sand, sandProfile);
            Block(sandLane, "Split grip tarmac half", new Vector3(3, -.3f, 73.5f), new Vector3(6, .6f, 71), road, tarmacProfile);
            for (int i = 0; i < 6; i++)
            {
                float z = 16 + i * 3f;
                float height = .085f + i * .014f;
                Ribbon(sandLane, $"Sand whoop {i + 1}", 6, new[] { new Vector3(0, 0, z),
                    new Vector3(height, height, z + 1.2f), new Vector3(0, 0, z + 2.4f) }, sand, sandProfile);
            }

            var steps = Lane(2, "Steps and Brick", 76);
            Step("12 cm practice curb", 12, .12f, 2.4f);
            Step("22 cm square step", 24, .22f, 2.4f);
            Step("35 cm ledge", 38, .35f, 2.6f);
            Step("70 cm hard stop", 62, .70f, 2.6f);
            Prop(steps, "Offset Backyard brick", "Construction_Solid_Red_Brick_01", new Vector3(-.82f, 0, 49),
                new Vector3(1.15f,.38f,1.2f), 18, brick, rockProfile);

            var rocks = Lane(3, "Rock Garden", 94);
            for (int i = 0; i < 8; i++)
            {
                float z = 13 + i * 6.6f;
                bool tall = i % 3 == 1;
                string file = tall ? "Rock_Small_Irregular_Stone_01" : "Rock_Small_Flat_Stone_01";
                float x = (i % 2 == 0 ? -.85f : .85f) + (i > 4 ? .18f : 0);
                Prop(rocks, $"Backyard rock {i + 1}", file, new Vector3(x, 0, z),
                    new Vector3(1.7f, (tall ? .46f : .16f) + i * .024f, 1.35f), i * 31 + 9, rock, rockProfile);
            }
            Prop(rocks, "Backyard timber crossing", "Wood_Thick_Wooden_Plank_01", new Vector3(0, 0, 69),
                new Vector3(4,.25f,1.3f), 9, timber, rockProfile);

            var grade = Lane(4, "28 Degree Hill", 103);
            float gradeRise = Mathf.Tan(28 * Mathf.Deg2Rad) * 11;
            Ribbon(grade, "28 degree approach and descent", 8, new[] { new Vector3(0, 0, 14),
                new Vector3(gradeRise, gradeRise, 25), new Vector3(gradeRise, gradeRise, 36), new Vector3(0, 0, 47) }, rock, rockProfile);

            var articulation = Lane(5, "Cross Axle", 92);
            for (int i = 0; i < 6; i++)
            {
                float z = 12 + i * 6;
                float height = .26f + i * .05f;
                var track = new GameObject(i % 2 == 0 ? "Left wheel ramp" : "Right wheel ramp").transform;
                track.SetParent(articulation, false);
                track.localPosition = new Vector3(i % 2 == 0 ? -.81f : .81f, 0, 0);
                Ribbon(track, $"Cross axle ramp {i + 1}", .87f, new[] { new Vector3(0, 0, z),
                    new Vector3(height, height, z + 1.5f), new Vector3(height, height, z + 3),
                    new Vector3(0, 0, z + 4.5f) }, rock, rockProfile);
            }
            Block(articulation, "High-centering block", new Vector3(0,.23f,55), new Vector3(.9f,.46f,2), rock, rockProfile);

            var bank = Lane(6, "Side Slope", 94);
            Bank("24 degree cross slope", 13, 24);
            Bank("44 degree rollover slope", 42, 44);

            for (int i = 0; i < stations.Length; i++)
            {
                float x = i * 16;
                Block(course, $"Station {i + 1} run-in", new Vector3(x, -.4f, -13.5f), new Vector3(12,.8f,3), shoulder, rockProfile);
            }

            var truck = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            truck.transform.SetPositionAndRotation(stations[0].spawn.position, stations[0].spawn.rotation);
            var car = truck.GetComponent<MusafirVehicleController>();
            var camera = new GameObject("Playground Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.farClipPlane = 400;
            camera.fieldOfView = 58;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = ColorValue("#708591");
            camera.transform.position = new Vector3(143, 133, -62);
            camera.transform.LookAt(new Vector3(48, 0, 68));
            var chase = camera.gameObject.AddComponent<MusafirChaseCamera>();
            chase.Configure(truck.transform);

            var driver = new GameObject("Playground Controls").AddComponent<MusafirMvpDriver>();
            driver.Configure(car, chase, stations,
                MusafirPresetLibrary.LoadOrCreate(PresetDir).Select((preset, index) => index == 0 ? car.Preset : preset).ToArray(), true);
            var sun = new GameObject("Playground Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(52, -32, 0);
            sun.shadows = LightShadows.Soft;
            sun.intensity = 1.25f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ColorValue("#C5D3DE");
            RenderSettings.ambientEquatorColor = ColorValue("#A9AAA0");
            RenderSettings.ambientGroundColor = ColorValue("#707169");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException($"Could not save {ScenePath}.");
            AssetDatabase.SaveAssets();
            string[] args = Environment.GetCommandLineArgs();
            int preview = Array.IndexOf(args, "-tezzPlaygroundOverview");
            if (preview >= 0 && preview + 1 < args.Length)
                ShowcaseCapture.Capture(camera, args[preview + 1], 1680, 945);
            Debug.Log($"Musafir playground saved with {stations.Length} stations.");

            Transform Lane(int index, string title, float end, bool pave = true)
            {
                var container = new GameObject($"{index + 1:00} {title}").transform;
                container.SetParent(course, false);
                container.localPosition = new Vector3(index * 16, 0, 0);
                var spawn = new GameObject(title).transform;
                spawn.SetParent(starts, false);
                spawn.position = new Vector3(index * 16, .045f, 0);
                stations[index] = new MusafirMvpDriver.Station { label = title, spawn = spawn };
                if (pave)
                    Block(container, "Tarmac apron", new Vector3(0, -.45f, (end - 12) * .5f),
                        new Vector3(12,.9f,end + 12), road, tarmacProfile);
                foreach (int side in new[] { -1, 1 })
                    Block(container, "Lane edge marking", new Vector3(side * 5.7f, .006f, (end - 8) * .5f),
                        new Vector3(.13f,.012f,end + 8), line);
                return container;
            }

            void Step(string name, float edge, float height, float length) => Block(steps, name,
                new Vector3(0, height * .5f, edge + length * .5f), new Vector3(5.0f, height, length), rock, rockProfile);

            void Bank(string name, float z, float degrees)
            {
                const float width = 3.2f;
                float height = width * Mathf.Tan(degrees * Mathf.Deg2Rad);
                Ribbon(bank, name, width, new[] { new Vector3(0, 0, z), new Vector3(0, height, z + 8),
                    new Vector3(0, height, z + 18), new Vector3(0, 0, z + 26) }, rock, rockProfile);
            }
        }

        private static GameObject CopyVehicle()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing)
                return existing;
            var source = Load<GameObject>(MusafirRallyMvpBuilder.PrefabPath).GetComponent<MusafirVehicleController>();
            if (!AssetDatabase.LoadAssetAtPath<MusafirVehiclePreset>(PlaygroundPreset) &&
                !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source.Preset), PlaygroundPreset))
                throw new IOException("Could not copy the Flash 72 tune.");
            var tune = Load<MusafirVehiclePreset>(PlaygroundPreset);
            tune.SetDisplayName("Playground Rally");
            EditorUtility.SetDirty(tune);
            if (!AssetDatabase.CopyAsset(MusafirRallyMvpBuilder.PrefabPath, PrefabPath))
                throw new IOException("Could not copy the Flash 72 prefab.");
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                root.name = Path.GetFileNameWithoutExtension(PrefabPath);
                var car = root.GetComponent<MusafirVehicleController>();
                car.ApplyPreset(tune);
                var serialized = new SerializedObject(car);
                serialized.FindProperty("detailedTreadSweep").boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool saved);
                if (!saved) throw new IOException($"Could not save {PrefabPath}.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            return Load<GameObject>(PrefabPath);
        }

        private static void Block(Transform parent, string name, Vector3 position, Vector3 scale,
                                  Material material, MusafirSurfaceProfile surface = null)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            if (surface)
                SetSurface(obj, surface);
            else
            {
                UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());
                obj.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // Each row stores the left height, right height and longitudinal position of the test surface.
        private static void Ribbon(Transform parent, string name, float width, Vector3[] rows,
                                   Material material, MusafirSurfaceProfile surface)
        {
            string file = Path.Combine(MeshDir, name.Replace(' ', '_') + ".asset");
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(file);
            if (!mesh)
            {
                var points = new Vector3[rows.Length * 4];
                var triangles = new int[(rows.Length - 1) * 18];
                for (int i = 0; i < rows.Length; i++)
                {
                    int v = i * 4;
                    points[v] = new Vector3(-width * .5f, rows[i].x, rows[i].z);
                    points[v + 1] = new Vector3(width * .5f, rows[i].y, rows[i].z);
                    points[v + 2] = new Vector3(-width * .5f, -.015f, rows[i].z);
                    points[v + 3] = new Vector3(width * .5f, -.015f, rows[i].z);
                    if (i == rows.Length - 1) break;
                    int t = i * 18;
                    Quad(t, v, v + 4, v + 1, v + 5);
                    Quad(t + 6, v, v + 2, v + 4, v + 6);
                    Quad(t + 12, v + 1, v + 5, v + 3, v + 7);
                }
                mesh = new Mesh { name = name, vertices = points, triangles = triangles };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, file);

                void Quad(int t, int a, int b, int c, int d)
                {
                    triangles[t] = a;
                    triangles[t + 1] = b;
                    triangles[t + 2] = c;
                    triangles[t + 3] = c;
                    triangles[t + 4] = b;
                    triangles[t + 5] = d;
                }
            }
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
            obj.AddComponent<MeshCollider>().sharedMesh = mesh;
            SetSurface(obj, surface);
        }

        private static void Prop(Transform parent, string name, string file, Vector3 position, Vector3 size,
                                 float yaw, Material material, MusafirSurfaceProfile surface)
        {
            var model = Load<GameObject>(MeshDir + "Backyard/" + file + ".fbx");
            var fixture = new GameObject(name).transform;
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, fixture);
            var renders = visual.GetComponentsInChildren<MeshRenderer>();
            var bounds = renders[0].bounds;
            foreach (var renderer in renders)
                bounds.Encapsulate(renderer.bounds);
            visual.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            fixture.localScale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
            fixture.SetParent(parent, false);
            fixture.SetLocalPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            foreach (var renderer in renders)
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
                var collider = renderer.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                SetSurface(renderer.gameObject, surface);
            }
        }

        private static void SetSurface(GameObject obj, MusafirSurfaceProfile surface)
        {
            obj.layer = LayerMask.NameToLayer("RallyEnvironment");
            obj.AddComponent<MusafirSurface>().Configure(surface);
        }

        private static Material Material(string name, string color)
        {
            string path = MatDir + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing)
                return existing;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetColor("_BaseColor", ColorValue(color));
            material.SetFloat("_Smoothness", .18f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Color ColorValue(string html) => ColorUtility.TryParseHtmlString(html, out var color) ? color : Color.white;
        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException($"Missing Unity asset {path}.");
    }
}
