using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TezzRally.Editor
{
    public static class Flash72ShowcaseValidation
    {
        private const string Running = "TezzRally.Flash72.PlayModeCheck";

        public static void RunPlayMode()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Run this check in Unity batch mode without -quit.");
            EditorSceneManager.OpenScene(Flash72Showcase.ScenePath);
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void RestoreCallback() => EditorApplication.playModeStateChanged += OnState;

        private static void OnState(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Running, false))
                return;
            SessionState.EraseBool(Running);
            int exit = 0;
            try
            {
                var cars = UnityEngine.Object.FindObjectsByType<VehicleColorCustomizer>(FindObjectsSortMode.None);
                if (cars.Length != 5)
                    throw new InvalidOperationException("Play mode did not load the five showcase colors.");
                foreach (var car in cars)
                {
                    foreach (string axle in new[] { "Front", "Rear" })
                        foreach (string side in new[] { "L", "R" })
                        {
                            var wheel = car.GetComponentsInChildren<Transform>(true)
                                .Single(t => t.name == $"Wheel_{axle}_{side}");
                            Vector3 p = car.transform.InverseTransformPoint(wheel.position);
                            if (Mathf.Abs(Mathf.Abs(p.x) - .79f) > .002f || Mathf.Abs(p.y - .455f) > .002f ||
                                Mathf.Abs(p.z - (axle == "Front" ? 1.36f : -1.33f)) > .002f)
                                throw new InvalidOperationException($"Unexpected wheel pivot {wheel.name}: {p}");
                        }

                    int channel = car.Channels.ToList().FindIndex(c => c.label == "Window Tint and Opacity");
                    var glass = car.Channels[channel].targets[0];
                    Color start = car.Channels[channel].startingColor;
                    var block = new MaterialPropertyBlock();
                    glass.renderer.GetPropertyBlock(block, glass.materialSlot);
                    if (Mathf.Abs(block.GetColor(glass.property).a - start.a) > .01f)
                        throw new InvalidOperationException("The prefab's glass defaults did not apply in Play mode.");
                    car.SetColor(channel, new Color(.1f, .7f, .5f, .24f));
                    glass.renderer.GetPropertyBlock(block, glass.materialSlot);
                    if (Mathf.Abs(block.GetColor(glass.property).a - .24f) > .01f ||
                        glass.renderer.sharedMaterials[glass.materialSlot].GetColor(glass.property).a == .24f)
                        throw new InvalidOperationException("Changing a glass instance also changed its shared material.");
                    car.ResetColors();
                    glass.renderer.GetPropertyBlock(block, glass.materialSlot);
                    if (Mathf.Abs(block.GetColor(glass.property).a - start.a) > .01f)
                        throw new InvalidOperationException("Reset did not restore the starting tint.");
                }
                Debug.Log("TEZZ Flash72 Play Mode passed: signed axle positions, five live customizers, glass opacity and reset.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                exit = 1;
            }
            EditorApplication.Exit(exit);
        }
    }
}
