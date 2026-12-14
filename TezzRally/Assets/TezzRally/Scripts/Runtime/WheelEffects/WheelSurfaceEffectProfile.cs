using System;
using UnityEngine;

namespace TezzRally
{
    [CreateAssetMenu(menuName = "TezzRally/Wheel Effects/Surface Effects")]
    public sealed class WheelSurfaceEffectProfile : ScriptableObject
    {
        public enum MarkFinish { TintedOverlay, DarkenSurface, ShadedRut }

        [Serializable]
        public sealed class TireMarks
        {
            public bool enabled = true;
            [Tooltip("Use a TezzRally/Tire Mark material. The texture controls tread and edge detail.")]
            public Material material;
            [Tooltip("Tinted Overlay paints the selected color. Darken Surface and Shaded Rut blend with the existing ground color and texture.")]
            public MarkFinish finish;
            public Color color = Color.white;
            [Range(0, 1), Tooltip("Amount of darkening in the surface-blended finishes. A value of zero preserves the original tone.")]
            public float surfaceDarkening = .28f;
            [Min(0), Tooltip("Apparent rut depth in metres when Finish is Shaded Rut.")]
            public float reliefDepth = .028f;
            [Range(.25f, .92f), Tooltip("Share of the tread width occupied by the depressed interior.")]
            public float rutWidth = .72f;
            [Range(0, 1), Tooltip("Strength of the light-catching shoulders of a shaded rut.")]
            public float rimHighlight = .35f;
            [Min(0), Tooltip("Actual depression in metres on a surface with a Wheel Ground Rut Receiver. Zero leaves its geometry alone.")]
            public float groundDisplacement;
            [Range(0, 1), Tooltip("Fraction of ground displacement applied by a rolling tire. Full slip reaches the configured depth.")]
            public float rollingDisplacement = .55f;
            [Range(0, 1)] public float rollingOpacity;
            [Range(0, 1)] public float skidOpacity = .8f;
            [Min(0), Tooltip("Minimum ground speed in m/s for a continuous track.")] public float minimumSpeed = 1.2f;
            [Tooltip("Slip at onset (X) and at full intensity (Y), relative to peak tire grip.")]
            public Vector2 skidSlip = new(1f, 2.5f);
            [Min(.05f)] public float widthMultiplier = 1;
            [Min(.05f)] public float segmentSpacing = .17f;
            [Min(.05f)] public float textureRepeatMetres = .6f;
            [Min(0)] public float groundOffset = .008f;
            [Tooltip("Fit the strip edges to the contacted collider on uneven ground.")]
            public bool projectEdges = true;
            [Min(.1f)] public float lifetime = 45;
            [Min(0)] public float fadeTime = 12;
            [Min(0), Tooltip("Camera distance in metres where the tread becomes fully transparent. Zero disables distance fading.")]
            public float vanishDistance = 75;
            [Min(0), Tooltip("Stamp a short scuff once during stationary wheelspin above this tread slip speed in m/s. Zero disables scuffs.")]
            public float stationaryScuffSlipSpeed = 2;
            [Min(.05f)] public float stationaryScuffLength = .27f;
        }

        [Serializable]
        public sealed class ParticleLayer
        {
            public string name;
            public bool enabled = true;
            [Tooltip("Select a smoke, dust, sand, stone, mud or spray prefab, or assign your own Particle System.")]
            public ParticleSystem prefab;
            public Color color = Color.white;
            [Range(0, 1)] public float colorVariation = .12f;
            [Min(0)] public float rollingParticlesPerMetre;
            [Min(0)] public float skidParticlesPerSecond = 18;
            [Min(.1f), Tooltip("Ground speed in m/s at the right edge of both emission speed curves.")]
            public float speedAtFullEmission = 14;
            [Tooltip("Multiplier on rolling particles per metre as ground speed increases from zero to full emission speed.")]
            public AnimationCurve rollingRateBySpeed = AnimationCurve.Linear(0, .56f, 1, 1);
            [Tooltip("Multiplier on skid particles per second as ground speed increases. Raise the start value for stationary wheelspin.")]
            public AnimationCurve skidRateBySpeed = AnimationCurve.Linear(0, .36f, 1, 1);
            [Tooltip("Multiplier on skid particles per second from skid onset to full skid.")]
            public AnimationCurve skidRateByIntensity = AnimationCurve.EaseInOut(0, 0, 1, 1);
            [Tooltip("Slip at onset (X) and at full intensity (Y), relative to peak tire grip.")]
            public Vector2 skidSlip = new(1f, 2.4f);
            [Min(0)] public float minimumRollingSpeed = 1;
            [Min(0), Tooltip("Suppress slip effects caused by small tire movements at low speed, in m/s.")]
            public float minimumSlipSpeed = .5f;
            [Min(.1f), Tooltip("Ground or tread speed in m/s that produces the full throw speed.")]
            public float speedAtFullThrow = 17;
            [Tooltip("Slow and fast throw speeds in m/s.")] public Vector2 throwSpeed = new(.6f, 3.6f);
            [Tooltip("Minimum and maximum upward launch speed in m/s.")] public Vector2 liftSpeed = new(.25f, .7f);
            [Range(0, 85)] public float spreadAngle = 22;
            [Tooltip("Minimum and maximum particle lifetime in seconds.")] public Vector2 lifetime = new(.35f, .9f);
            [Min(0), Tooltip("Caps lifetime using this travel length in metres at launch velocity. Zero uses the lifetime alone. Gravity and drag still shape the path.")]
            public float travelLength;
            [Tooltip("Minimum and maximum initial particle size in metres.")] public Vector2 size = new(.12f, .3f);
            [Tooltip("Size multipliers at low and high effect intensity.")] public Vector2 sizeByIntensity = new(.78f, 1.16f);
            [Tooltip("Random alpha multiplier at spawn, before the prefab's lifetime fade.")] public Vector2 opacity = new(.72f, 1);
            [Tooltip("Random width-to-height ratio for each particle.")] public Vector2 aspect = new(.8f, 1.22f);
            [Tooltip("Random initial rotation in degrees. Velocity-aligned render modes can also orient the card.")]
            public Vector2 rotation = new(-180, 180);
            [Min(0), Tooltip("Number of eligible frames on a grid texture sheet, or meshes in a mesh particle prefab. Zero uses the prefab's selection.")]
            public int shapeVariants;
            [Tooltip("Enable a surface-specific opacity curve. Otherwise the particle prefab supplies the lifetime fade.")]
            public bool overrideOpacityOverLifetime;
            public AnimationCurve opacityOverLifetime = AnimationCurve.EaseInOut(0, 1, 1, 0);
            [Range(0, 1)] public float vehicleVelocityInherit = .15f;
            [Min(0)] public float groundOffset = .04f;
            [Min(0), Tooltip("Camera distance in metres where new particles stop spawning. Zero disables distance fading.")]
            public float vanishDistance = 65;

            public float EmissionRate(float speed, float skid)
            {
                float normalizedSpeed = Mathf.Clamp01(speed / Mathf.Max(.1f, speedAtFullEmission));
                float rolling = speed >= minimumRollingSpeed
                    ? rollingParticlesPerMetre * speed * Evaluate(rollingRateBySpeed, normalizedSpeed, 1) : 0;
                float sliding = skid > 0 ? skidParticlesPerSecond * Evaluate(skidRateByIntensity, skid, skid) *
                    Evaluate(skidRateBySpeed, normalizedSpeed, 1) : 0;
                return rolling + sliding;
            }

            private static float Evaluate(AnimationCurve curve, float value, float fallback) =>
                Mathf.Max(0, curve != null && curve.length > 0 ? curve.Evaluate(value) : fallback);
        }

        public TireMarks marks = new();
        public ParticleLayer[] particles = Array.Empty<ParticleLayer>();
    }
}
