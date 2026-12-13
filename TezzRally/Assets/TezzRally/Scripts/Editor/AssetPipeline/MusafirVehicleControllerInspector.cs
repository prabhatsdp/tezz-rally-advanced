using UnityEditor;
using UnityEngine;

namespace TezzRally.Editor
{
    [CustomEditor(typeof(MusafirVehicleController), true)]
    internal sealed class MusafirVehicleControllerInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));
            var presetProperty = serializedObject.FindProperty("preset");
            EditorGUILayout.PropertyField(presetProperty);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("driveMode"));
            bool manual = target is MusafirManualVehicleController;
            if (manual)
                DrawManualSettings();
            DrawTuning(presetProperty.objectReferenceValue as MusafirVehiclePreset, manual);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Wheel Rig and Surfaces", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("defaultSurface"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("groundLayers"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("detailedTreadSweep"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("steeringLimit"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("wheels"), true);
            serializedObject.ApplyModifiedProperties();
        }

        private void DrawManualSettings()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Gearbox", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("forwardGears"), true);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("shiftDuration"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("engineBrakeForce"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("idleRpm"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("redlineRpm"));
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Steering", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("maximumSteeringAngle"));
            var reduction = serializedObject.FindProperty("reduceSteeringWithSpeed");
            EditorGUILayout.PropertyField(reduction);
            using (new EditorGUI.DisabledScope(!reduction.boolValue))
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("highSpeedSteeringFraction"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("fullReductionAtKph"));
            }
            EditorGUILayout.PropertyField(serializedObject.FindProperty("wheelSteering"), true);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("wheelDeadZone"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("invertWheelSteering"));
        }

        private void DrawTuning(MusafirVehiclePreset preset, bool manual)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Vehicle Tuning", EditorStyles.boldLabel);
            var enabled = serializedObject.FindProperty("useCustomTuning");
            var tuning = serializedObject.FindProperty("customTuning");
            bool hasValues = tuning.FindPropertyRelative("mass").floatValue > 0;

            using (new EditorGUI.DisabledScope(!preset && !hasValues))
            {
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.PropertyField(enabled, new GUIContent("Customize This Vehicle"));
                if (EditorGUI.EndChangeCheck() && enabled.boolValue)
                {
                    if (!hasValues && preset)
                        tuning.boxedValue = preset.ReadTuning();
                    tuning.isExpanded = true;
                }
            }

            if (enabled.boolValue)
            {
                using (new EditorGUI.DisabledScope(!preset))
                    if (GUILayout.Button("Copy Settings from Preset"))
                        tuning.boxedValue = preset.ReadTuning();
                if (manual)
                    DrawManualTuning(tuning);
                else
                    EditorGUILayout.PropertyField(tuning, new GUIContent("Tuning Settings"), true);
            }
            else
            {
                string message = preset ? $"Using {preset.DisplayName}. Enable customization to tune this vehicle independently."
                    : "Assign a preset to use as the starting tune.";
                EditorGUILayout.HelpBox(message, MessageType.None);
            }
        }

        private static void DrawManualTuning(SerializedProperty tuning)
        {
            tuning.isExpanded = EditorGUILayout.Foldout(tuning.isExpanded, "Tuning Settings", true);
            if (!tuning.isExpanded)
                return;

            using (new EditorGUI.IndentLevelScope())
            {
                var field = tuning.Copy();
                var end = field.GetEndProperty();
                for (bool enter = true; field.NextVisible(enter) && !SerializedProperty.EqualContents(field, end); enter = false)
                {
                    if (field.name is "lowSpeedSteer" or "highSpeedSteer" or "fullSteeringReductionSpeed")
                        continue;
                    if (field.name == "steeringResponse")
                        EditorGUILayout.LabelField("Steering Response", EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(field, true);
                }
            }
        }
    }
}
