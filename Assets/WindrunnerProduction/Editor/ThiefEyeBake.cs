using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Windrunner.Production.Editor
{
    public static class ThiefEyeBake
    {
        const string Folder = "Assets/Thief/";
        const string Prefab = Folder + "Thief.prefab";

        [MenuItem("Tools/Windrunner/Character/Rebake Thief Eyes")]
        public static void Bake()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Thief - GERG - FINAL.fbx");
            using var scope = new PrefabUtility.EditPrefabContentsScope(Prefab);
            var root = scope.prefabContentsRoot;
            var parts = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).ToDictionary(r => r.name);
            var actor = root.GetComponent<ThiefAppearance>();
            if (!actor)
            {
                actor = root.AddComponent<ThiefAppearance>();
                var so = new SerializedObject(actor);
                var clothing = so.FindProperty("clothing");
                string[] names = { "Thief_Main", "Thief_Head (NON-NUDE BODY)", "Thief_Cloth1", "Thief_Cloth2", "Thief_Cloth3" };
                clothing.arraySize = names.Length;
                for (int i = 0; i < names.Length; i++)
                    clothing.GetArrayElementAtIndex(i).objectReferenceValue = parts[names[i]].gameObject;
                void Bind(string field, string name) => so.FindProperty(field).objectReferenceValue = parts[name].gameObject;
                Bind("body", "Thief_BodyNude");
                Bind("fullHair", "Thief_Hair");
                Bind("hoodHair", "Thief_HairForCape");
                Bind("hoodDown", "Thief_CapeOFF");
                Bind("hoodUp", "Thief_CapeON");
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            foreach (var name in new[] { "Thief_Head (NON-NUDE BODY)", "Thief_BodyNude" })
            {
                var original = source.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == name).sharedMesh;
                var mesh = UnityEngine.Object.Instantiate(original);
                var uv = mesh.uv;
                var eyes = mesh.uv2;
                // The exported eye surfaces collapse to one black texel on UV0.
                // Limit the repair to the head material, including on the combined body.
                int head = Array.FindIndex(parts[name].sharedMaterials, m => m.name == "Head");
                var indices = mesh.GetTriangles(head).Distinct().Where(i =>
                    Vector2.Distance(uv[i], new Vector2(1.816069f, .4404477f)) < .00001f &&
                    Vector2.Distance(new Vector2(Mathf.Repeat(eyes[i].x, 1), Mathf.Repeat(eyes[i].y, 1)),
                        new Vector2(.115f, .618f)) < .12f).ToArray();
                if (indices.Length == 0) throw new InvalidOperationException("Unexpected eye UVs on " + name);
                foreach (int i in indices) uv[i] = eyes[i];
                Debug.Log($"Thief eyes {name}: {indices.Length} vertices");
                mesh.uv = uv;
                mesh.name = name == "Thief_BodyNude" ? "BodyWithEyes" : "HeadWithEyes";
                string path = Folder + mesh.name + ".asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing)
                {
                    EditorUtility.CopySerialized(mesh, existing);
                    AssetDatabase.SaveAssetIfDirty(existing);
                    UnityEngine.Object.DestroyImmediate(mesh);
                }
                else AssetDatabase.CreateAsset(mesh, path);
                parts[name].sharedMesh = existing ? existing : mesh;
                PrefabUtility.RecordPrefabInstancePropertyModifications(parts[name]);
            }
        }
    }
}
