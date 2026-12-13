using UnityEditor;
using UnityEngine;

namespace TezzRally.Editor
{
    [CustomEditor(typeof(MusafirAdjustableSuspensionController), true)]
    internal sealed class MusafirSuspensionLabInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, "useCustomTuning", "customTuning");
            var use = serializedObject.FindProperty("useCustomTuning");
            var tune = serializedObject.FindProperty("customTuning");
            var preset = serializedObject.FindProperty("preset").objectReferenceValue as MusafirVehiclePreset;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Vehicle Tuning", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!preset))
            {
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.PropertyField(use, new GUIContent("Customize This Vehicle"));
                if (EditorGUI.EndChangeCheck() && use.boolValue && tune.FindPropertyRelative("mass").floatValue <= 0)
                {
                    tune.boxedValue = preset.ReadTuning();
                    tune.isExpanded = true;
                }
                if (use.boolValue && GUILayout.Button("Copy Settings from Preset"))
                    tune.boxedValue = preset.ReadTuning();
            }
            if (use.boolValue)
            {
                tune.isExpanded = EditorGUILayout.Foldout(tune.isExpanded, "Tuning Settings", true);
                if (tune.isExpanded)
                {
                    using (new EditorGUI.IndentLevelScope())
                    {
                        var field = tune.Copy();
                        var end = field.GetEndProperty();
                        for (bool enter = true; field.NextVisible(enter) && !SerializedProperty.EqualContents(field, end); enter = false)
                        {
                            if (field.name is "airborneExtensionSpeed" or "bumpTravel" or "droopTravel" or "lowSpeedSteer" or "highSpeedSteer" or
                                "fullSteeringReductionSpeed" or "lateralStiffness") continue;
                            EditorGUILayout.PropertyField(field, true);
                        }
                    }
                }
            }
            var car = (MusafirAdjustableSuspensionController)target;
            serializedObject.ApplyModifiedProperties();
            EditorGUILayout.LabelField("Travel after reset",
                $"{car.CompressionTravel * 100:F1} cm up · {car.DroopTravel * 100:F1} cm down · {(car.CompressionTravel + car.DroopTravel) * 100:F1} cm total");
            if (car.WheelCount == 4)
                EditorGUILayout.LabelField("Wheelbase and track", $"{car.Wheelbase:F2} m · {car.TrackWidth(true):F2} m front · {car.TrackWidth(false):F2} m rear");
        }
    }
}
