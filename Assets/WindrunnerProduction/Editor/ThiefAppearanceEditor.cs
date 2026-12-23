using UnityEditor;
using UnityEngine;

namespace Windrunner.Production.Editor
{
    [CustomEditor(typeof(ThiefAppearance))]
    public sealed class ThiefAppearanceEditor : UnityEditor.Editor
    {
        [MenuItem("Tools/Windrunner/Character/Select Outfit")]
        static void SelectOutfit()
        {
            var actor = Selection.activeGameObject
                ? Selection.activeGameObject.GetComponentInParent<ThiefAppearance>(true) : null;
            if (!actor || EditorUtility.IsPersistent(actor))
                actor = Object.FindFirstObjectByType<ThiefAppearance>(FindObjectsInactive.Include);
            if (!actor)
            {
                EditorUtility.DisplayDialog("Character outfit",
                    "Open a player scene such as World_Zone01 or open the Thief prefab first.", "OK");
                return;
            }
            Selection.activeGameObject = actor.gameObject;
            EditorGUIUtility.PingObject(actor.gameObject);
        }

        public override void OnInspectorGUI()
        {
            var actor = (ThiefAppearance)target;
            if (EditorUtility.IsPersistent(actor))
            {
                EditorGUILayout.HelpBox("Open the prefab or select a scene instance to change the outfit.", MessageType.Info);
                return;
            }

            var next = (ThiefAppearance.Outfit)EditorGUILayout.EnumPopup("Outfit", actor.Current);
            if (next == actor.Current) return;
            if (Application.IsPlaying(actor))
            {
                actor.SetOutfit(next);
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(actor.gameObject, "Change Thief outfit");
            actor.SetOutfit(next);
            PrefabUtility.RecordPrefabInstancePropertyModifications(actor);
            foreach (var part in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                PrefabUtility.RecordPrefabInstancePropertyModifications(part.gameObject);
        }
    }
}
