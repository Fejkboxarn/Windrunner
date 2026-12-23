using UnityEditor;
using UnityEngine;

namespace Windrunner.Production.Editor
{
    [CustomEditor(typeof(ThiefAppearance))]
    public sealed class ThiefAppearanceEditor : UnityEditor.Editor
    {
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
