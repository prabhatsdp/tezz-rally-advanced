using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TezzRally
{
    [DisallowMultipleComponent]
    [AddComponentMenu("TezzRally/Wheel Surface Effects")]
    public sealed class WheelSurfaceEffects : MonoBehaviour
    {
        [SerializeField] private WheelSurfaceEffectsLibrary surfaceLibrary;
        [SerializeField, Tooltip("Optional wheel contact provider. Uses a provider on this object when left empty.")]
        private MonoBehaviour contactSource;
        [SerializeField, Tooltip("Optional camera for particle distance fading. Defaults to the Main Camera.")]
        private Camera effectCamera;
        [Header("Emissions")]
        [SerializeField] private bool tireMarks = true;
        [SerializeField] private bool particles = true;
        [SerializeField, Min(0)] private float particleDensity = 1;
        [SerializeField, Min(0)] private float minimumWheelLoad = 35;
        [SerializeField, Min(0), Tooltip("Seconds used to smooth skid intensity. Contact and surface changes still take effect immediately.")]
        private float slipSmoothing = .045f;
        [Header("Budgets and resets")]
        [SerializeField, Range(1, 64)] private int markChunks = 24;
        [SerializeField, Range(8, 256)] private int segmentsPerChunk = 64;
        [SerializeField, Range(1, 32)] private int maxParticlesPerLayerPerStep = 8;
        [SerializeField, Min(1)] private int maxLiveParticles = 440;
        [SerializeField, Min(.25f)] private float teleportDistance = 3;
        [SerializeField] private bool clearEffectsOnReset;

        private sealed class WheelTrack
        {
            internal Collider ground;
            internal WheelSurfaceEffectProfile profile;
            internal WheelSurfaceEffectsOverride effectOverride;
            internal WheelGroundRutReceiver rutReceiver;
            internal float slip, phase;
            internal float[] emissionRemainders = Array.Empty<float>();
            internal Vector3 lastContact, lastPoint, direction;
            internal TireMarkMeshPool.Edge edge;
            internal bool marking, stationaryScuff;

            internal void Reset()
            {
                ground = null;
                profile = null;
                effectOverride = null;
                rutReceiver = null;
                slip = phase = 0;
                marking = stationaryScuff = false;
                Array.Clear(emissionRemainders, 0, emissionRemainders.Length);
            }
        }

        private readonly Dictionary<WheelSurfaceEffectProfile.ParticleLayer, ParticleSystem> emitters = new();
        private readonly System.Random variation = new();
        private IWheelGroundContactSource source;
        private WheelTrack[] tracks;
        private GameObject effectRoot;
        private TireMarkMeshPool markPool;
        private Camera mainCamera;
        private float time;

        public int ActiveMarkSegments => markPool?.SegmentCount ?? 0;

        private void OnEnable()
        {
            source = contactSource ? contactSource as IWheelGroundContactSource : GetComponent<IWheelGroundContactSource>();
            if (source == null)
            {
                Debug.LogWarning("Wheel Surface Effects needs an IWheelGroundContactSource on the vehicle.", this);
                return;
            }

            tracks = new WheelTrack[source.WheelCount];
            for (int i = 0; i < tracks.Length; i++) tracks[i] = new WheelTrack();
            effectRoot = new GameObject(gameObject.name + " Wheel Effects (Runtime)");
            if (effectRoot.scene != gameObject.scene) SceneManager.MoveGameObjectToScene(effectRoot, gameObject.scene);
            markPool = new TireMarkMeshPool(effectRoot.transform, Mathf.Max(1, markChunks), Mathf.Max(8, segmentsPerChunk));
            time = 0;
            source.Stepped += UpdateEffects;
            source.PoseReset += ResetTracks;
        }

        private void OnDisable()
        {
            if (source != null)
            {
                source.Stepped -= UpdateEffects;
                source.PoseReset -= ResetTracks;
            }

            source = null;
            markPool?.Release();
            markPool = null;
            emitters.Clear();
            if (effectRoot) Destroy(effectRoot);
            effectRoot = null;
        }

        private void LateUpdate() => markPool?.Draw(time);

        private void ResetTracks()
        {
            foreach (var track in tracks) track.Reset();
            if (clearEffectsOnReset) ClearEffects();
        }

        [ContextMenu("Clear Wheel Effects")]
        public void ClearEffects()
        {
            if (tracks != null)
                foreach (var track in tracks) track.Reset();
            markPool?.Clear();
            foreach (var emitter in emitters.Values) emitter.Clear(true);
        }

        private void UpdateEffects(float dt)
        {
            time += dt;
            if (!effectCamera && !mainCamera) mainCamera = Camera.main;
            var camera = effectCamera ? effectCamera : mainCamera;
            float response = slipSmoothing > 0 ? 1 - Mathf.Exp(-dt / slipSmoothing) : 1;
            int remaining = maxLiveParticles;
            if (particles)
                foreach (var emitter in emitters.Values) remaining -= emitter.particleCount;
            for (int i = 0; i < tracks.Length; i++)
            {
                var track = tracks[i];
                if (!source.TryGetWheelGroundContact(i, out var contact) || contact.Load < minimumWheelLoad)
                {
                    if (track.ground) track.Reset();
                    continue;
                }

                bool changedGround = track.ground != contact.Ground;
                var effectOverride = changedGround ? contact.Ground.GetComponentInParent<WheelSurfaceEffectsOverride>() : track.effectOverride;
                var profile = effectOverride ? effectOverride.Profile : null;
                if (!profile && surfaceLibrary) profile = surfaceLibrary.Resolve(contact.Surface);
                if (changedGround || track.profile != profile ||
                    (track.lastContact - contact.Point).sqrMagnitude > teleportDistance * teleportDistance)
                {
                    var receiver = changedGround ? contact.Ground.GetComponentInParent<WheelGroundRutReceiver>() : track.rutReceiver;
                    track.Reset();
                    track.ground = contact.Ground;
                    track.profile = profile;
                    track.effectOverride = effectOverride;
                    track.rutReceiver = receiver;
                }

                track.lastContact = contact.Point;
                if (!profile) continue;
                track.slip = Mathf.Lerp(track.slip, contact.Slip, response);
                float speed = contact.Velocity.magnitude;
                if (tireMarks && profile.marks != null && profile.marks.enabled && !contact.Ground.attachedRigidbody &&
                    (profile.marks.material || (track.rutReceiver && profile.marks.groundDisplacement > 0)))
                    UpdateMarks(track, contact, profile.marks, speed);
                else
                    track.marking = false;
                if (particles && particleDensity > 0 && remaining > 0)
                {
                    float cameraDistance = camera ? Vector3.Distance(camera.transform.position, contact.Point) : 0;
                    remaining -= Emit(track, contact, profile.particles, speed, cameraDistance, dt, remaining);
                }
            }
        }

        private void UpdateMarks(WheelTrack track, WheelGroundContact contact, WheelSurfaceEffectProfile.TireMarks settings, float speed)
        {
            float skid = RangeWeight(track.slip, settings.skidSlip);
            float opacity = Mathf.Lerp(settings.rollingOpacity, settings.skidOpacity, skid);
            if (speed < settings.minimumSpeed || opacity <= .015f)
            {
                if (track.marking)
                {
                    float tail = Vector3.Dot(contact.Point - track.lastPoint, track.direction);
                    if (tail > .025f && tail < teleportDistance)
                    {
                        tail = Mathf.Min(tail, settings.segmentSpacing * 1.5f);
                        var end = EdgeAt(contact, settings, track.lastPoint + track.direction * tail, track.direction,
                            track.phase + tail / Mathf.Max(.05f, settings.textureRepeatMetres), 0);
                        if (settings.material) markPool.Add(track.edge, end, settings, time);
                    }
                }
                track.marking = false;
                if (!track.stationaryScuff && settings.stationaryScuffSlipSpeed > 0 &&
                    speed < settings.minimumSpeed && contact.SlipSpeed >= settings.stationaryScuffSlipSpeed && skid > .08f)
                {
                    track.stationaryScuff = true;
                    Vector3 halfLength = contact.Heading * (settings.stationaryScuffLength * .5f);
                    float repeat = Mathf.Max(.05f, settings.textureRepeatMetres);
                    var start = EdgeAt(contact, settings, contact.Point - halfLength, contact.Heading, 0, 0);
                    var center = EdgeAt(contact, settings, contact.Point, contact.Heading, halfLength.magnitude / repeat, opacity);
                    var end = EdgeAt(contact, settings, contact.Point + halfLength, contact.Heading, halfLength.magnitude * 2 / repeat, 0);
                    if (settings.material)
                    {
                        markPool.Add(start, center, settings, time);
                        markPool.Add(center, end, settings, time);
                    }
                    StampRut(track, contact, settings, contact.Point - halfLength, contact.Point + halfLength, skid);
                }
                return;
            }

            track.stationaryScuff = false;
            if (!track.marking)
            {
                track.marking = true;
                track.lastPoint = contact.Point;
                track.direction = contact.Velocity.normalized;
                track.phase = 0;
                track.edge = EdgeAt(contact, settings, track.lastPoint, track.direction, 0, 0);
                return;
            }

            Vector3 delta = contact.Point - track.lastPoint;
            float distance = delta.magnitude;
            float spacing = Mathf.Max(.05f, settings.segmentSpacing);
            if (distance < spacing) return;
            Vector3 direction = Vector3.ProjectOnPlane(delta, contact.Normal).normalized;
            if (distance > teleportDistance || direction == Vector3.zero || Vector3.Dot(track.direction, direction) < 0)
            {
                track.marking = false;
                return;
            }

            int segments = Mathf.Clamp(Mathf.FloorToInt(distance / spacing), 1, 12);
            float step = distance > 12 * spacing ? distance / segments : spacing;
            Vector3 startPoint = track.lastPoint;
            float textureStep = step / Mathf.Max(.05f, settings.textureRepeatMetres);
            for (int i = 1; i <= segments; i++)
            {
                Vector3 previous = track.lastPoint;
                track.lastPoint = startPoint + delta * Mathf.Min(1, i * step / distance);
                track.phase += textureStep;
                var next = EdgeAt(contact, settings, track.lastPoint, direction, track.phase, opacity);
                if (settings.material) markPool.Add(track.edge, next, settings, time);
                StampRut(track, contact, settings, previous, track.lastPoint, skid);
                track.edge = next;
            }
            track.direction = direction;
        }

        private static void StampRut(WheelTrack track, WheelGroundContact contact, WheelSurfaceEffectProfile.TireMarks settings,
            Vector3 from, Vector3 to, float skid)
        {
            if (!track.rutReceiver || settings.groundDisplacement <= 0) return;
            float depth = settings.groundDisplacement * Mathf.Lerp(settings.rollingDisplacement, 1, skid);
            track.rutReceiver.StampRut(from, to, contact.Width * settings.widthMultiplier * settings.rutWidth, depth);
        }

        private static TireMarkMeshPool.Edge EdgeAt(WheelGroundContact contact, WheelSurfaceEffectProfile.TireMarks settings,
            Vector3 center, Vector3 direction, float phase, float opacity)
        {
            Vector3 across = Vector3.Cross(contact.Normal, direction).normalized * (contact.Width * settings.widthMultiplier * .5f);
            return new TireMarkMeshPool.Edge(Project(center - across), Project(center + across), phase, opacity);

            Vector3 Project(Vector3 edge)
            {
                if (!settings.projectEdges) return edge + contact.Normal * settings.groundOffset;
                const float projectionRange = .22f;
                var ray = new Ray(edge + contact.Normal * projectionRange, -contact.Normal);
                if (contact.Ground.Raycast(ray, out var hit, projectionRange * 2) && Vector3.Dot(hit.normal, contact.Normal) > .5f)
                    return hit.point + hit.normal * settings.groundOffset;
                return center + contact.Normal * settings.groundOffset;
            }
        }

        private int Emit(WheelTrack track, WheelGroundContact contact, WheelSurfaceEffectProfile.ParticleLayer[] layers,
            float speed, float cameraDistance, float dt, int budget)
        {
            if (track.emissionRemainders.Length != layers.Length) track.emissionRemainders = new float[layers.Length];
            float sidewaysSpeed = Mathf.Abs(Vector3.Dot(contact.Velocity, Vector3.Cross(contact.Normal, contact.Heading)));
            float slipSpeed = Mathf.Max(contact.SlipSpeed, sidewaysSpeed);
            Vector3 travel = speed > .5f ? contact.Velocity / speed : contact.Heading * Mathf.Sign(contact.TreadSpeed);
            int emitted = 0;
            for (int i = 0; i < layers.Length && emitted < budget; i++)
            {
                var layer = layers[i];
                if (layer == null || !layer.enabled || !layer.prefab)
                {
                    track.emissionRemainders[i] = 0;
                    continue;
                }

                float distanceWeight = layer.vanishDistance <= 0 ? 1 :
                    1 - Mathf.InverseLerp(layer.vanishDistance * .75f, layer.vanishDistance, cameraDistance);
                float skid = slipSpeed >= layer.minimumSlipSpeed ? RangeWeight(track.slip, layer.skidSlip) : 0;
                float demand = layer.EmissionRate(speed, skid) * distanceWeight * particleDensity * dt;
                if (demand <= 0) continue;
                float total = track.emissionRemainders[i] + demand;
                int whole = Mathf.FloorToInt(total);
                track.emissionRemainders[i] = total - whole;
                if (whole == 0) continue;

                ParticleSystem emitter = GetEmitter(layer);
                int count = Mathf.Min(Mathf.Min(whole, maxParticlesPerLayerPerStep), budget - emitted);
                count = Mathf.Min(count, Mathf.Max(0, emitter.main.maxParticles - emitter.particleCount));
                if (count == 0) continue;
                var renderer = emitter.GetComponent<ParticleSystemRenderer>();
                int meshVariants = renderer.renderMode == ParticleSystemRenderMode.Mesh
                    ? Mathf.Min(layer.shapeVariants, renderer.meshCount) : 0;
                float throwSpeed = Mathf.Lerp(layer.throwSpeed.x, layer.throwSpeed.y,
                    Mathf.Clamp01(Mathf.Max(speed, slipSpeed) / Mathf.Max(.1f, layer.speedAtFullThrow)));
                float intensity = Mathf.Max(skid, Mathf.Clamp01(speed / Mathf.Max(.1f, layer.speedAtFullEmission)));
                float sizeMultiplier = Mathf.Lerp(layer.sizeByIntensity.x, layer.sizeByIntensity.y, intensity);
                Vector3 across = Vector3.Cross(contact.Normal, contact.Heading);
                for (int particle = 0; particle < count; particle++)
                {
                    Vector3 scatter = Quaternion.AngleAxis(RandomBetween(-layer.spreadAngle, layer.spreadAngle), contact.Normal) * -travel;
                    Color tint = layer.color;
                    float shade = RandomBetween(1 - layer.colorVariation, 1 + layer.colorVariation);
                    tint.r *= shade;
                    tint.g *= shade;
                    tint.b *= shade;
                    tint.a *= Mathf.Clamp01(RandomBetween(layer.opacity.x, layer.opacity.y));
                    Vector3 velocity = scatter * (throwSpeed * RandomBetween(.65f, 1.25f)) + contact.Velocity * layer.vehicleVelocityInherit +
                        contact.Normal * RandomBetween(layer.liftSpeed.x, layer.liftSpeed.y);
                    float lifetime = RandomBetween(layer.lifetime.x, layer.lifetime.y);
                    if (layer.travelLength > 0) lifetime = Mathf.Min(lifetime, layer.travelLength / Mathf.Max(.05f, velocity.magnitude));
                    float size = Mathf.Max(.01f, RandomBetween(layer.size.x, layer.size.y) * sizeMultiplier);
                    float aspect = Mathf.Max(.05f, RandomBetween(layer.aspect.x, layer.aspect.y));
                    var emit = new ParticleSystem.EmitParams
                    {
                        position = contact.Point + contact.Normal * layer.groundOffset + across * RandomBetween(-.42f, .42f) * contact.Width,
                        velocity = velocity,
                        startLifetime = Mathf.Max(.03f, lifetime),
                        startSize3D = new Vector3(size * aspect, size, size),
                        rotation = RandomBetween(layer.rotation.x, layer.rotation.y),
                        startColor = tint
                    };
                    if (meshVariants > 0) emit.meshIndex = variation.Next(meshVariants);
                    emitter.Emit(emit, 1);
                }
                emitted += count;
            }
            return emitted;
        }

        private ParticleSystem GetEmitter(WheelSurfaceEffectProfile.ParticleLayer layer)
        {
            if (emitters.TryGetValue(layer, out var emitter)) return emitter;
            emitter = Instantiate(layer.prefab, effectRoot.transform);
            emitter.name = layer.prefab.name;
            var main = emitter.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.startSize3D = true;
            var emission = emitter.emission;
            emission.enabled = false;
            var sheet = emitter.textureSheetAnimation;
            if (layer.shapeVariants > 0 && sheet.enabled && sheet.mode == ParticleSystemAnimationMode.Grid)
            {
                sheet.animation = ParticleSystemAnimationType.WholeSheet;
                sheet.frameOverTime = 0;
                int frames = Mathf.Min(layer.shapeVariants, sheet.numTilesX * sheet.numTilesY);
                sheet.startFrame = new ParticleSystem.MinMaxCurve(0, (frames - .001f) / (sheet.numTilesX * sheet.numTilesY));
            }
            if (layer.overrideOpacityOverLifetime && layer.opacityOverLifetime != null)
            {
                var keys = new GradientAlphaKey[8];
                for (int i = 0; i < keys.Length; i++)
                {
                    float t = i / (float)(keys.Length - 1);
                    keys[i] = new GradientAlphaKey(Mathf.Clamp01(layer.opacityOverLifetime.Evaluate(t)), t);
                }
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, keys);
                var fade = emitter.colorOverLifetime;
                fade.enabled = true;
                fade.color = gradient;
            }
            emitter.Play();
            emitters.Add(layer, emitter);
            return emitter;
        }

        private float RandomBetween(float min, float max) => Mathf.LerpUnclamped(min, max, (float)variation.NextDouble());

        private static float RangeWeight(float value, Vector2 range) =>
            Mathf.InverseLerp(range.x, Mathf.Max(range.x + .01f, range.y), value);
    }
}
