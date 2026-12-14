using System;
using System.Collections.Generic;
using UnityEngine;

namespace TezzRally
{
    [ExecuteAlways, DisallowMultipleComponent]
    [AddComponentMenu("TezzRally/Vehicle Color Customizer")]
    public sealed class VehicleColorCustomizer : MonoBehaviour
    {
        [Serializable]
        public sealed class Binding
        {
            public Renderer renderer;
            [Min(0)] public int materialSlot;
            public string property = "_BaseColor";
            [Tooltip("Writes a linear RGB difference to a masked paint shader.")]
            public bool maskDelta;
            [Tooltip("Applies the alpha picked for this group, for example for glass.")]
            public bool tintAlpha;
        }

        [Serializable]
        public sealed class Channel
        {
            public string label;
            public string group;
            public Color startingColor = Color.white;
            public Color color = Color.white;
            public Binding[] targets = Array.Empty<Binding>();
        }

        [SerializeField] private Channel[] channels = Array.Empty<Channel>();
        [SerializeField] private Renderer[] tireLettering = Array.Empty<Renderer>();
        [SerializeField] private bool showTireLettering = true;
        private MaterialPropertyBlock block;
        private bool needsApply;

        public IReadOnlyList<Channel> Channels => channels;

        public void Configure(Channel[] setup)
        {
            if (isActiveAndEnabled)
                Apply(true);
            channels = setup ?? Array.Empty<Channel>();
            if (isActiveAndEnabled)
                Apply();
        }

        public void SetColor(int index, Color color)
        {
            channels[index].color = color;
            if (isActiveAndEnabled)
                Apply();
        }

        public void ConfigureTireLettering(Renderer[] renderers)
        {
            tireLettering = renderers ?? Array.Empty<Renderer>();
            ApplyTireLettering();
        }

        public void SetTireLetteringVisible(bool visible)
        {
            showTireLettering = visible;
            ApplyTireLettering();
        }

        public void ResetColors()
        {
            foreach (var channel in channels)
                channel.color = channel.startingColor;
            if (isActiveAndEnabled)
                Apply();
        }

        private void OnEnable() => Apply();
        private void OnDisable() => Apply(true);
        private void OnValidate() => needsApply = true;

        private void Update()
        {
            if (needsApply)
                Apply();
        }

        public void Apply() => Apply(false);

        private void Apply(bool useDefaults)
        {
            needsApply = false;
            ApplyTireLettering();
            block ??= new MaterialPropertyBlock();
            foreach (var channel in channels)
            {
                var chosen = useDefaults ? channel.startingColor : channel.color;
                // Colors picked in the inspector are sRGB. The atlas shader works in render space.
                bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
                Color delta = linear ? chosen.linear - channel.startingColor.linear : chosen - channel.startingColor;
                foreach (var binding in channel.targets)
                {
                    var renderer = binding.renderer;
                    if (!renderer || string.IsNullOrEmpty(binding.property))
                        continue;
                    var materials = renderer.sharedMaterials;
                    if (binding.materialSlot < 0 || binding.materialSlot >= materials.Length)
                        continue;
                    var material = materials[binding.materialSlot];
                    int property = Shader.PropertyToID(binding.property);
                    if (!material || !material.HasProperty(property))
                        continue;

                    renderer.GetPropertyBlock(block, binding.materialSlot);
                    if (binding.maskDelta)
                    {
                        block.SetVector(property, new Vector4(delta.r, delta.g, delta.b, 0));
                    }
                    else
                    {
                        Color original = material.GetColor(property);
                        Color tint = linear ? (original.linear + delta).gamma : original + delta;
                        tint.r = Mathf.Clamp01(tint.r);
                        tint.g = Mathf.Clamp01(tint.g);
                        tint.b = Mathf.Clamp01(tint.b);
                        tint.a = binding.tintAlpha ? chosen.a : original.a;
                        block.SetColor(property, tint);
                    }
                    renderer.SetPropertyBlock(block, binding.materialSlot);
                }
            }
        }

        private void ApplyTireLettering()
        {
            foreach (var renderer in tireLettering)
                if (renderer)
                    renderer.forceRenderingOff = !showTireLettering;
        }
    }
}
