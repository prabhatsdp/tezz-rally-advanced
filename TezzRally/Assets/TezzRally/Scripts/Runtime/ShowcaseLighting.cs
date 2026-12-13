using UnityEngine;
using UnityEngine.Rendering;

namespace TezzRally
{
    [DisallowMultipleComponent]
    public sealed class ShowcaseLighting : MonoBehaviour
    {
        [SerializeField] private Light sun;
        [SerializeField] private Volume volume;
        [SerializeField] private ShowcaseLightingProfile primary;
        [SerializeField] private ShowcaseLightingProfile neutral;

        public void Configure(Light sceneSun, Volume sceneVolume, ShowcaseLightingProfile defaultProfile,
            ShowcaseLightingProfile neutralProfile)
        {
            sun = sceneSun;
            volume = sceneVolume;
            primary = defaultProfile;
            neutral = neutralProfile;
        }

        [ContextMenu("Apply Primary Lighting")]
        private void ApplyPrimary() => ApplyAndMarkScene(primary);

        [ContextMenu("Apply Neutral Lighting")]
        private void ApplyNeutral() => ApplyAndMarkScene(neutral);

        private void ApplyAndMarkScene(ShowcaseLightingProfile profile)
        {
            Apply(profile);
#if UNITY_EDITOR
            if (!Application.isPlaying && gameObject.scene.IsValid())
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

        public void Apply(ShowcaseLightingProfile profile)
        {
            if (!profile || !sun || !volume)
                return;

            sun.transform.rotation = Quaternion.Euler(profile.sunAngles.x, profile.sunAngles.y, 0);
            sun.color = profile.sunColor;
            sun.intensity = profile.sunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = profile.shadowStrength;
            volume.sharedProfile = profile.volume;
            RenderSettings.sun = sun;
            RenderSettings.skybox = profile.skybox;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Shade(profile.ambientSky, profile.ambientStrength);
            RenderSettings.ambientEquatorColor = Shade(Color.Lerp(profile.ambientGround, profile.ambientSky, 0.55f),
                profile.ambientStrength);
            RenderSettings.ambientGroundColor = Shade(profile.ambientGround, profile.ambientStrength);
            RenderSettings.fog = profile.fogDensity > 0;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = profile.fogColor;
            RenderSettings.fogDensity = profile.fogDensity;
        }

        private static Color Shade(Color color, float strength) =>
            new Color(color.r * strength, color.g * strength, color.b * strength, 1);
    }
}
