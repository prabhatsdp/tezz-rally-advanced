using UnityEditor;
using UnityEngine;

namespace TezzRally.Editor
{
    [CustomEditor(typeof(VehicleColorCustomizer))]
    public sealed class VehicleColorCustomizerInspector : UnityEditor.Editor
    {
        private bool editBindings;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var channels = serializedObject.FindProperty("channels");
            var tireLettering = serializedObject.FindProperty("tireLettering");
            string previousGroup = null;
            for (int i = 0; i < channels.arraySize; i++)
            {
                var channel = channels.GetArrayElementAtIndex(i);
                var group = channel.FindPropertyRelative("group").stringValue;
                if (group != previousGroup && !string.IsNullOrEmpty(group))
                {
                    EditorGUILayout.LabelField(group, EditorStyles.boldLabel);
                    if (group == "Tire Lettering" && tireLettering.arraySize > 0)
                        EditorGUILayout.PropertyField(serializedObject.FindProperty("showTireLettering"));
                }
                previousGroup = group;
                var color = channel.FindPropertyRelative("color");
                var label = channel.FindPropertyRelative("label").stringValue;
                bool showAlpha = false;
                var targetsForChannel = channel.FindPropertyRelative("targets");
                for (int binding = 0; binding < targetsForChannel.arraySize; binding++)
                    showAlpha |= targetsForChannel.GetArrayElementAtIndex(binding).FindPropertyRelative("tintAlpha").boolValue;
                var next = EditorGUILayout.ColorField(new GUIContent(label), color.colorValue, true, showAlpha, false);
                if (next != color.colorValue)
                    color.colorValue = next;
            }
            if (channels.arraySize > 0 && GUILayout.Button("Reset to Starting Colors"))
            {
                for (int i = 0; i < channels.arraySize; i++)
                {
                    var channel = channels.GetArrayElementAtIndex(i);
                    channel.FindPropertyRelative("color").colorValue =
                        channel.FindPropertyRelative("startingColor").colorValue;
                }
            }
            EditorGUILayout.Space();
            editBindings = EditorGUILayout.Foldout(editBindings, "Setup and Renderer Bindings", true);
            if (editBindings)
            {
                EditorGUILayout.PropertyField(channels, true);
                EditorGUILayout.PropertyField(tireLettering, true);
            }
            if (serializedObject.ApplyModifiedProperties())
                ((VehicleColorCustomizer)target).Apply();
        }
    }
}
