using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TezzRally.Editor
{
    internal static class Flash26LiveryCustomizer
    {
        private const string Menu = "Tools/TezzRally/Vehicles/Bind Flash 26 Livery Colors";
        private const string Prefix = "M_Flash26_";

        private static readonly (string Group, string Label, string Slot)[] Zones =
        {
            ("Livery", "Body Paint", "Body"),
            ("Livery", "Bonnet Stripe", "Bonnet_Stripe"),
            ("Livery", "Center Pinstripe", "Pinstripe"),
            ("Livery", "Roof Stripe", "Roof_Stripe"),
            ("Livery", "Rear Deck Stripe", "Rear_Deck_Stripe"),
            ("Livery", "Side Stripe", "Side_Stripe"),
            ("Livery", "Rocker Accent", "Rocker_Paint"),
            ("Livery", "Rear Quarter Accent", "Rear_Panel"),
            ("Livery", "Nose Accent", "Nose_Paint"),
            ("Livery", "Race Roundel", "Roundel"),
            ("Livery", "Roundel Border", "Roundel_Edge"),
            ("Livery", "Race Number", "Numbers"),
            ("Livery", "FLASH Door Mark", "Team_Mark"),
            ("Glass", "Window Tint and Opacity", "Glass"),
            ("Glass", "Window Seals", "Seal"),
            ("Exterior Trim", "Front Bumper", "Front_Bumper"),
            ("Exterior Trim", "Rear Bumper", "Rear_Bumper"),
            ("Exterior Trim", "Grille and Lamp Housings", "Grille"),
            ("Exterior Trim", "Fender Flares", "Flare"),
            ("Exterior Trim", "Spoiler", "Spoiler"),
            ("Exterior Trim", "Door Handles", "Handle"),
            ("Exterior Trim", "Mirror Housings", "Mirror_Housing"),
            ("Exterior Trim", "Wipers", "Wiper"),
            ("Lights", "Headlamps", "Headlamp"),
            ("Lights", "Rally Lamps", "Rally_Lamp"),
            ("Lights", "Markers", "Marker_Lamp"),
            ("Lights", "Tail Lamps", "Tail_Lamp"),
            ("Lights", "Reverse Lamps", "Reverse_Lamp"),
            ("Wheels", "Tire Sidewalls", "Tire"),
            ("Wheels", "Tire Tread", "Tread"),
            ("Wheels", "Rim Centers", "Rim_Center"),
            ("Wheels", "Rim Spokes", "Rim_Spokes"),
            ("Wheels", "Rim Bolts", "Rim_Bolts"),
            ("Wheels", "Rim Lips", "Rim_Lip"),
            ("Wheels", "Brake Calipers", "Brake_Caliper"),
            ("Underside", "Underbody", "Underbody"),
            ("Underside", "Skid Plates", "Skid"),
            ("Underside", "Axles and Driveline", "Axle"),
            ("Underside", "Coilovers", "Suspension"),
            ("Underside", "Suspension Links", "Linkage"),
            ("Underside", "Exhaust", "Exhaust"),
            ("Tire Lettering", "Ivory Tire Lettering", "Ink_Ivory"),
            ("Tire Lettering", "Orange Tire Lettering", "Ink_Orange")
        };

        [MenuItem(Menu, true)]
        private static bool CanBindSelection() =>
            Selection.activeGameObject && !EditorUtility.IsPersistent(Selection.activeGameObject)
            && !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        private static void BindSelection()
        {
            var root = Selection.activeGameObject;
            var visual = root.transform.Find("Visual");
            var rendererRoot = root;
            if (visual)
                root = visual.gameObject;
            else if (root.transform.parent && root.transform.parent.TryGetComponent<MusafirCoupeRunningGear>(out _))
                rendererRoot = root.transform.parent.gameObject;

            if (!TryBind(root, out var count, rendererRoot))
            {
                EditorUtility.DisplayDialog("Flash 26 Livery Colors",
                    "Select the Flash 26 Visual root in a scene or editable prefab. Keep the exported M_Flash26 material names.",
                    "OK");
                return;
            }
            Debug.Log($"Bound {count} Flash 26 color channels on {root.name}.", root);
        }

        internal static bool TryBind(GameObject visual, out int channelCount, GameObject rendererRoot = null)
        {
            channelCount = 0;
            var renderers = (rendererRoot ? rendererRoot : visual).GetComponentsInChildren<MeshRenderer>(true)
                .Where(renderer => renderer.enabled).ToArray();
            var slots = renderers.SelectMany(renderer => renderer.sharedMaterials
                .Select((material, index) => (Renderer: renderer, Material: material, Index: index)))
                .Where(slot => slot.Material && slot.Material.name.StartsWith(Prefix, StringComparison.Ordinal))
                .ToLookup(slot => slot.Material.name.Substring(Prefix.Length), StringComparer.Ordinal);

            if (!slots.Contains("Body") || !slots.Contains("Numbers") || !slots.Contains("Rear_Deck_Stripe"))
                return false;

            var previous = visual.GetComponent<VehicleColorCustomizer>();
            var channels = new List<VehicleColorCustomizer.Channel>();
            foreach (var zone in Zones)
            {
                var bindings = new List<VehicleColorCustomizer.Binding>();
                var startingColor = Color.white;
                foreach (var slot in slots[zone.Slot])
                {
                    var property = slot.Material.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
                    if (!slot.Material.HasProperty(property))
                        continue;
                    if (bindings.Count == 0)
                        startingColor = slot.Material.GetColor(property);
                    bindings.Add(new VehicleColorCustomizer.Binding
                    {
                        renderer = slot.Renderer,
                        materialSlot = slot.Index,
                        property = property,
                        tintAlpha = zone.Slot == "Glass"
                    });
                }

                if (bindings.Count == 0)
                    continue;
                var old = previous ? previous.Channels.FirstOrDefault(channel =>
                    channel.group == zone.Group && channel.label == zone.Label) : null;
                channels.Add(new VehicleColorCustomizer.Channel
                {
                    label = zone.Label,
                    group = zone.Group,
                    startingColor = startingColor,
                    color = old?.color ?? startingColor,
                    targets = bindings.ToArray()
                });
            }

            if (channels.Count == 0)
                return false;

            var customizer = previous ? previous : Undo.AddComponent<VehicleColorCustomizer>(visual);
            Undo.RecordObject(customizer, "Bind Flash 26 livery colors");
            customizer.Configure(channels.ToArray());
            customizer.ConfigureTireLettering(renderers.Where(renderer =>
                renderer.name.Contains("_SidewallPrint_", StringComparison.Ordinal)).Cast<Renderer>().ToArray());
            PrefabUtility.RecordPrefabInstancePropertyModifications(customizer);
            EditorUtility.SetDirty(customizer);
            channelCount = channels.Count;
            return true;
        }
    }
}
