using MagicaCloth2;
using UnityEditor;
using UnityEngine;

namespace Windrunner.Production
{
    [CustomEditor(typeof(ThiefFoliageWind))]
    public sealed class ThiefFoliageWindEditor : UnityEditor.Editor
    {
        SerializedObject[] parts;
        bool showAirflow;

        void OnEnable()
        {
            // Bind the actual Magica settings, including the inactive outfit, without a runtime copy.
            var cloth = ((ThiefFoliageWind)target).GetComponentsInChildren<MagicaCloth>(true);
            parts = new SerializedObject[cloth.Length];
            for (int i = 0; i < cloth.Length; i++)
                parts[i] = new SerializedObject(cloth[i]);
        }

        void OnDisable()
        {
            if (parts == null) return;
            foreach (var part in parts) part?.Dispose();
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Wind strength by piece", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("0 ignores wind, 1 is normal, 20 applies twenty times the force. Travel limits and collisions still apply. Both hood variants are editable.", MessageType.None);
            DrawParts("serializeData.wind.influence");

            showAirflow = EditorGUILayout.Foldout(showAirflow, "Airflow from movement", true);
            if (showAirflow)
            {
                EditorGUILayout.HelpBox("Adds headwind proportional to travel speed. Start near 0.1. Wind strength above scales both sources.", MessageType.None);
                DrawParts("serializeData.wind.movingWind");
            }
        }

        void DrawParts(string path)
        {
            foreach (var part in parts)
            {
                if (!part.targetObject) continue;
                part.Update();
                var field = part.FindProperty(path);
                var name = part.targetObject.name;
                if (field == null)
                {
                    EditorGUILayout.HelpBox("Missing Magica wind setting on " + name, MessageType.Warning);
                    continue;
                }
                // Native Range drawer, prefab overrides, Undo and MagicaCloth.OnValidate.
                EditorGUILayout.PropertyField(field, new GUIContent(name.StartsWith("MC ") ? name.Substring(3) : name));
                part.ApplyModifiedProperties();
            }
        }
    }
}
