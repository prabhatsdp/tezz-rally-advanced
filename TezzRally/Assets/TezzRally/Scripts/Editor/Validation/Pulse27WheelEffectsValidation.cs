using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TezzRally.Editor
{
    public static class Pulse27WheelEffectsValidation
    {
        private const string Scene = "Assets/TezzRally/Scenes/TestLevels/Pulse27_RallyTrimWheelEffectsPlayground.unity";
        private const string Running = "TezzRally.ValidatePulse27WheelEffects";
        private const float Dt = .02f;

        public static void RunPlayMode()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Run the check in Unity batch mode without -quit.");
            EditorSceneManager.OpenScene(Scene);
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Register() => EditorApplication.playModeStateChanged += Run;

        private static void Run(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false)) return;
            SessionState.EraseBool(Running);
            var previous = Physics.simulationMode;
            int status = 0;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                Validate();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                status = 1;
            }
            finally { Physics.simulationMode = previous; }
            EditorApplication.Exit(status);
        }

        private static void Validate()
        {
            var driver = Object.FindAnyObjectByType<MusafirBumpStopLabDriver>();
            var car = driver ? driver.Vehicle as MusafirBumpStopLabController : null;
            Require(car && driver.Stations.Length == 10, "The copied playground must retain the vehicle and all ten stations.");
            driver.enabled = false;
            var effects = car.GetComponent<WheelSurfaceEffects>();
            var library = effects ? new SerializedObject(effects).FindProperty("surfaceLibrary").objectReferenceValue as WheelSurfaceEffectsLibrary : null;
            Require(effects && library, "The copied vehicle needs its wheel effects component and surface library.");
            var root = GameObject.Find(car.gameObject.name + " Wheel Effects (Runtime)");
            Require(root, "The runtime pool should start when the component is enabled.");
            var visual = car.GetComponent<MusafirBumpStopLabVisuals>();
            var bodies = car.GetComponentsInChildren<Rigidbody>();
            foreach (var part in bodies) part.interpolation = RigidbodyInterpolation.None;
            var camera = Camera.main;
            var args = Environment.GetCommandLineArgs();
            int capture = Array.IndexOf(args, "-tezzWheelEffectsViews");
            string output = capture >= 0 && capture + 1 < args.Length ? args[capture + 1] : null;
            if (output != null) Require(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null, "Evidence capture needs the graphics backend.");
            int requestedQuality = Array.IndexOf(args, "-tezzWheelEffectsQuality");
            if (requestedQuality >= 0 && requestedQuality + 1 < args.Length)
            {
                int quality = Array.IndexOf(QualitySettings.names, args[requestedQuality + 1]);
                Require(quality >= 0, "The requested quality profile was not found.");
                QualitySettings.SetQualityLevel(quality, true);
                Require(QualitySettings.GetQualityLevel() == quality, "Unity did not activate the requested quality profile.");
            }
            Debug.Log("TEZZ Wheel effects quality " + QualitySettings.names[QualitySettings.GetQualityLevel()] + ".");

            const string profiles = "Assets/TezzRally/Settings/WheelEffects/";
            var smoke = AssetDatabase.LoadAssetAtPath<WheelSurfaceEffectProfile>(profiles + "WheelFX_Tarmac.asset").particles[0];
            var dirt = AssetDatabase.LoadAssetAtPath<WheelSurfaceEffectProfile>(profiles + "WheelFX_Dirt.asset");
            float lightSkid = smoke.EmissionRate(2, .25f);
            float heavySkid = smoke.EmissionRate(12, .9f);
            Require(smoke.EmissionRate(9, 0) == 0 && lightSkid > 0 && heavySkid > lightSkid * 4 &&
                dirt.particles[0].EmissionRate(3, 0) > 0 && dirt.particles[0].EmissionRate(12, 0) > dirt.particles[0].EmissionRate(3, 0),
                "Skidding should increase emissions with slip and speed, while loose dirt still emits while rolling.");
            Debug.Log($"TEZZ Tarmac smoke responds from {lightSkid:F1} to {heavySkid:F1} particles/s per wheel between mild and strong skids.");

            Place(0);
            Drive(172, 4);
            Require(effects.ActiveMarkSegments == 0 && Live("WheelParticle_Smoke") == 0,
                "Steady tarmac driving should leave no ordinary roll marks or smoke.");
            car.SetDriverInput(.32f, 0, .8f, true);
            Tick(16);
            Report("Tarmac skid");
            Require(Marks("M_WheelMark_Tarmac") && Live("WheelParticle_Smoke") > 0,
                "A loaded tarmac braking skid must leave dark tread and grey smoke.");
            Capture("01_Tarmac", new Vector3(2.8f, 2.5f, -7.2f));
            Capture("02_Tarmac_Close", new Vector3(2.55f, 1.45f, -4.3f));

            var mudGround = GameObject.Find("Mud straight");
            var mudFilter = mudGround.GetComponent<MeshFilter>();
            var originalMesh = mudFilter.sharedMesh;
            var mudRuts = mudGround.GetComponent<WheelGroundRutReceiver>();
            Require(mudRuts, "The copied mud straight should demonstrate actual rut geometry.");
            Loose(1, "Sand", "M_WheelMark_Sand", "WheelParticle_Dust", "WheelParticle_Sand", "03_Sand");
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null) CheckParticleShapes();
            Loose(9, "Gravel", "M_WheelMark_Gravel", "WheelParticle_Dust", "WheelParticle_Stone", "04_Gravel");
            Loose(7, "Mud", "M_WheelMark_Mud", "WheelParticle_Mud", "WheelParticle_Water", "05_Mud");
            float maximumRut = originalMesh.vertices.Zip(mudFilter.sharedMesh.vertices, (before, after) => before.y - after.y).Max() *
                mudFilter.transform.lossyScale.y;
            Require(mudFilter.sharedMesh != originalMesh && maximumRut > .02f && maximumRut <= .056f,
                "A driving Pulse27 must depress the visible mud mesh within its configured depth cap.");
            Require(mudGround.GetComponent<BoxCollider>(), "The mud mesh receiver must retain the original driving collider.");
            Debug.Log($"TEZZ Mud straight formed a {maximumRut * 100:F1} cm rut in its runtime mesh copy.");
            Capture("08_Mud_Rut_Close", new Vector3(1.8f, .93f, -5.3f));
            mudRuts.ClearGroundRuts();
            Require(mudFilter.sharedMesh == originalMesh, "Clearing geometry ruts must restore the authored mesh.");
            Loose(8, "Wet clay", "M_WheelMark_Mud", "WheelParticle_Water", "WheelParticle_Mud", "06_Wet_Clay");
            CheckTerrainRut();
            CheckSurfaceOverride();

            Place(1, 50);
            var left = ContactProfile(0);
            var right = ContactProfile(1);
            Require(left && right && left.name == "WheelFX_Sand" && right.name == "WheelFX_Tarmac",
                "Opposing tires on split grip must resolve their actual, different profiles.");
            Drive(110);
            car.SetDriverInput(0, 0, .2f, true);
            Tick(16);
            Require(Marks("M_WheelMark_Sand") && Marks("M_WheelMark_Tarmac"),
                "Both mark materials should be visible in the same split-grip pass.");
            Report("Split grip");
            Capture("07_Split_Grip", new Vector3(3, 4.3f, -7.7f));

            int beforeAir = effects.ActiveMarkSegments;
            car.ResetPose(car.Body.position + Vector3.up * 12, car.Body.rotation);
            Physics.SyncTransforms();
            Tick(18);
            Require(car.GroundedWheels == 0 && effects.ActiveMarkSegments == beforeAir,
                "No marks should bridge a reset or appear under airborne wheels.");
            effects.ClearEffects();
            Require(effects.ActiveMarkSegments == 0 && root.GetComponentsInChildren<ParticleSystem>().All(system => system.particleCount == 0),
                "Clear must empty both pools.");
            Require(root.GetComponentsInChildren<MeshRenderer>().Length <= 24, "The pool must respect its configured chunk budget.");

            Place(1, 10);
            var reverseProfile = ContactProfile(0);
            Require(reverseProfile && reverseProfile.name == "WheelFX_Sand", "The reverse run should begin on sand.");
            float lifetime = reverseProfile.marks.lifetime;
            try
            {
                reverseProfile.marks.lifetime = .55f;
                car.SetDriverInput(0, -1, 0);
                Tick(110);
                Require(car.ForwardSpeed < -2 && Marks("M_WheelMark_Sand") && Live("WheelParticle_Dust") > 0,
                    "A reversing wheel must keep its own contact marks and particle layer.");
                car.ResetPose(car.Body.position + Vector3.up * 12, car.Body.rotation);
                Physics.SyncTransforms();
                Tick(35);
                Require(effects.ActiveMarkSegments == 0, "Expired mark chunks must return to the pool.");
            }
            finally { reverseProfile.marks.lifetime = lifetime; }
            Debug.Log("TEZZ Wheel effects passed per-surface emission, split contact, airborne, reverse, reset, lifetime and clearing checks.");

            WheelSurfaceEffectProfile ContactProfile(int index)
            {
                if (!car.TryGetWheelGroundContact(index, out var contact)) return null;
                var local = contact.Ground.GetComponentInParent<WheelSurfaceEffectsOverride>();
                return (local ? local.Profile : null) ?? library.Resolve(contact.Surface);
            }

            int Live(string name) => root.GetComponentsInChildren<ParticleSystem>()
                .Where(system => system.name == name).Sum(system => system.particleCount);

            bool Marks(string name) => root.GetComponentsInChildren<MeshRenderer>()
                .Any(renderer => renderer.enabled && renderer.sharedMaterial && renderer.sharedMaterial.name == name &&
                    renderer.GetComponent<MeshFilter>().sharedMesh.vertexCount > 0);

            void Loose(int station, string label, string material, string primary, string secondary, string shot)
            {
                Place(station);
                Drive(123);
                if (station == 7) mudGround.GetComponent<WheelGroundRutReceiver>().FlushRuts();
                Report(label);
                Require(Marks(material) && Live(primary) > 0 && Live(secondary) > 0, label + " must emit its track and both particle layers.");
                Capture(shot, new Vector3(2.9f, 2.4f, -7.4f));
            }

            void CheckParticleShapes()
            {
                var emitter = root.GetComponentsInChildren<ParticleSystem>()
                    .First(system => system.name == "WheelParticle_Dust" && system.particleCount > 0);
                var particles = new ParticleSystem.Particle[emitter.particleCount];
                int count = emitter.GetParticles(particles);
                Require(particles.Take(count).Select(particle => particle.startColor.a).Distinct().Count() > 2 &&
                    particles.Take(count).Any(particle => Mathf.Abs(particle.startSize3D.x - particle.startSize3D.y) > .01f),
                    "Dust should vary opacity and particle aspect at spawn.");

                var baked = new Mesh();
                try
                {
                    emitter.GetComponent<ParticleSystemRenderer>().BakeMesh(baked, camera, default(ParticleSystemBakeMeshOptions));
                    var frames = new HashSet<Vector2Int>();
                    var uv = baked.uv;
                    for (int i = 0; i + 3 < uv.Length; i += 4)
                    {
                        Vector2 min = Vector2.Min(Vector2.Min(uv[i], uv[i + 1]), Vector2.Min(uv[i + 2], uv[i + 3]));
                        frames.Add(Vector2Int.RoundToInt(min * 2));
                    }
                    Require(frames.Count >= 3, "The sand plume must use multiple silhouettes from its atlas.");
                    Debug.Log($"TEZZ Saw {frames.Count} independent silhouette tiles on emitted dust particles.");
                }
                finally { Object.Destroy(baked); }
            }

            void CheckSurfaceOverride()
            {
                var ground = GameObject.Find("Gravel straight").GetComponent<WheelSurfaceEffectsOverride>();
                var settings = new SerializedObject(ground);
                var property = settings.FindProperty("profile");
                var original = property.objectReferenceValue;
                try
                {
                    property.objectReferenceValue = dirt;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                    Place(9);
                    Require(ContactProfile(0) == dirt, "A local dirt override must take precedence over the shared gravel profile.");
                    Drive(92);
                    var finish = new List<Vector4>();
                    var renderer = root.GetComponentsInChildren<MeshRenderer>().First(item => item.enabled && item.sharedMaterial.name == "M_WheelMark_Gravel");
                    renderer.GetComponent<MeshFilter>().sharedMesh.GetUVs(2, finish);
                    Require(finish.Any(value => value.y >= .025f) && Live("WheelParticle_Dust") > 0,
                        "The local override must produce its selected rut and dust while rolling.");
                    Capture("09_Dirt_Override", new Vector3(2.9f, 2.4f, -7.4f));
                }
                finally
                {
                    property.objectReferenceValue = original;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            void CheckTerrainRut()
            {
                const int resolution = 65;
                var data = new TerrainData { heightmapResolution = resolution, size = new Vector3(6.4f, 4, 6.4f) };
                var heights = new float[resolution, resolution];
                for (int z = 0; z < resolution; z++)
                for (int x = 0; x < resolution; x++) heights[z, x] = .25f;
                data.SetHeights(0, 0, heights);
                var ground = Terrain.CreateTerrainGameObject(data);
                ground.transform.position = new Vector3(-200, 0, 0);
                var terrain = ground.GetComponent<Terrain>();
                var collider = ground.GetComponent<TerrainCollider>();
                var receiver = ground.AddComponent<WheelGroundRutReceiver>();
                try
                {
                    Vector3 offset = ground.transform.position;
                    receiver.StampRut(offset + new Vector3(3.2f, 1, 2), offset + new Vector3(3.2f, 1, 4), .4f, .045f);
                    receiver.FlushRuts();
                    float depression = data.GetHeight(32, 32) - terrain.terrainData.GetHeight(32, 32);
                    Require(terrain.terrainData != data && collider.terrainData == data && Mathf.Abs(depression - .045f) < .002f,
                        "Terrain ruts must use a rendered heightmap copy and preserve the collider heightmap.");
                    receiver.ClearGroundRuts();
                    Require(terrain.terrainData == data, "Clearing terrain ruts must restore authored Terrain Data.");
                    Debug.Log($"TEZZ Terrain receiver depressed the rendered heightmap by {depression * 100:F1} cm.");
                }
                finally
                {
                    Object.Destroy(ground);
                    Object.Destroy(data);
                }
            }

            void Report(string label)
            {
                string live = string.Join(", ", root.GetComponentsInChildren<ParticleSystem>()
                    .Where(system => system.particleCount > 0).Select(system => system.name + "=" + system.particleCount));
                string contacts = string.Join(", ", Enumerable.Range(0, car.WheelCount).Select(i =>
                    car.TryGetWheelGroundContact(i, out var contact)
                        ? $"{ContactProfile(i)?.name ?? contact.Surface?.name}, slip {contact.Slip:F2}, tread {contact.SlipSpeed:F2} m/s"
                        : "air"));
                Debug.Log($"TEZZ {label}: {effects.ActiveMarkSegments} segments, {car.ForwardSpeed:F2} m/s; particles {live}; wheels {contacts}.");
            }

            void Place(int station, float along = 0)
            {
                effects.ClearEffects();
                Transform spawn = driver.Stations[station].spawn;
                car.ResetPose(spawn.position + along * spawn.forward, spawn.rotation);
                Physics.SyncTransforms();
                FrameCamera(new Vector3(2.9f, 2.4f, -7.4f));
                Tick(65);
                Require(car.GroundedWheels == 4, "The vehicle must settle before testing " + driver.Stations[station].label);
            }

            void Drive(int steps, int gear = 3)
            {
                for (int i = 1; i < gear; i++)
                {
                    car.ShiftBy(1);
                    Tick(12);
                }
                car.SetDriverInput(0, 1, 0);
                Tick(steps);
            }

            void Tick(int steps)
            {
                for (int i = 0; i < steps; i++)
                {
                    car.Step(Dt);
                    Physics.Simulate(Dt);
                    foreach (var system in root.GetComponentsInChildren<ParticleSystem>())
                        system.Simulate(Dt, false, false, false);
                }
                car.SendMessage("LateUpdate");
                visual.UpdatePose();
                effects.SendMessage("LateUpdate");
            }

            void FrameCamera(Vector3 offset)
            {
                Vector3 heading = Vector3.ProjectOnPlane(car.transform.forward, Vector3.up).normalized;
                Quaternion frame = Quaternion.LookRotation(heading);
                camera.transform.position = car.Body.position + frame * offset;
                camera.transform.LookAt(car.Body.position + frame * new Vector3(0, .6f, -1.4f));
                camera.focalLength = 32;
            }

            void Capture(string name, Vector3 offset)
            {
                if (output == null) return;
                FrameCamera(offset);
                ShowcaseCapture.Capture(camera, Path.Combine(output, name + ".png"), 1280, 780);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
