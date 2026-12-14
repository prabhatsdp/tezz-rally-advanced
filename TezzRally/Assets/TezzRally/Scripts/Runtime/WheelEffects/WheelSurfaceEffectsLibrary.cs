using System;
using System.Collections.Generic;
using UnityEngine;

namespace TezzRally
{
    [CreateAssetMenu(menuName = "TezzRally/Wheel Effects/Surface Library")]
    public sealed class WheelSurfaceEffectsLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Binding
        {
            [Tooltip("The Musafir Surface Profile or Musafir Terrain Profile assigned to the ground collider.")]
            public ScriptableObject surface;
            public WheelSurfaceEffectProfile effects;
        }

        [SerializeField] private Binding[] surfaces = Array.Empty<Binding>();
        [SerializeField, Tooltip("Optional effects for unlisted surfaces. Leave empty to ignore them.")]
        private WheelSurfaceEffectProfile fallback;
        private Dictionary<ScriptableObject, WheelSurfaceEffectProfile> lookup;

        public WheelSurfaceEffectProfile Resolve(ScriptableObject surface)
        {
            if (lookup == null)
            {
                lookup = new Dictionary<ScriptableObject, WheelSurfaceEffectProfile>();
                foreach (var entry in surfaces)
                    if (entry != null && entry.surface) lookup[entry.surface] = entry.effects;
            }

            return surface && lookup.TryGetValue(surface, out var effects) ? effects : fallback;
        }

        private void OnValidate() => lookup = null;
    }
}
