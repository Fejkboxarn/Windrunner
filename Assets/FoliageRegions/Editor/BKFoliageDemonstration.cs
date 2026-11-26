using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Windrunner.Foliage.Editor
{
    public static class BKFoliageDemonstration
    {
        public const string ScenePath = "Assets/FoliageRegions/BK/BK Foliage Comparison.unity";
        public static readonly string[] Examples = {
            "Assets/BK/PureNature_Oasis/Prefabs/Plants/Reeds1.prefab",
            "Assets/BK/PureNature_Oasis/Prefabs/Plants/Malcomia_grass.prefab",
            "Assets/BK/PureNature_MesaDesert/Prefabs/Plants/DryGrass1.prefab",
            "Assets/BK/PureNature_MesaDesert/Prefabs/Plants/Brittlebush_1.prefab",
            "Assets/BK/PureNature_Oasis/Prefabs/Trees/Olivebush1.prefab",
            "Assets/BK/PureNature_Oasis/Prefabs/Trees/Palm1.prefab",
            "Assets/BK/PureNature_Oasis/Prefabs/Trees/Olivetree1.prefab",
            "Assets/BK/PureNature_MesaDesert/Prefabs/Trees/Saguaro1.prefab"
        };
        public static GameObject Converted(string original)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(original);
            return AssetDatabase.FindAssets(source.name + " t:Prefab", new[] { BKFoliageConversion.Root }).Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>).First(p => PrefabUtility.GetCorrespondingObjectFromSource(p) == source);
        }
        public static void PrepareAuditedLibrary()
        {
            Directory.CreateDirectory("Logs/BKFoliage");
            var sources=AssetDatabase.FindAssets("t:Prefab",BKFoliageAudit.Roots).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p=>p.Contains("/Plants/")||p.Contains("/Trees/")).Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();
            var approved=new System.Collections.Generic.List<GameObject>();var dry=new System.Collections.Generic.List<string>();
            foreach(var source in sources)
                try{dry.Add(BKFoliageConversion.Preview(source));approved.Add(source);}catch(Exception e){dry.Add("EXCLUDED "+AssetDatabase.GetAssetPath(source)+": "+e.Message);}
            File.WriteAllLines("Logs/BKFoliage/library-dry-run.txt",dry);
            foreach(var source in approved)
            {
                var existing=AssetDatabase.FindAssets(source.name+" t:Prefab",new[]{BKFoliageConversion.Root}).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<GameObject>)
                    .Any(p=>PrefabUtility.GetCorrespondingObjectFromSource(p)==source);
                if(!existing)BKFoliageConversion.Convert(source);
            }
            Debug.Log("BK library: "+approved.Count+" compatible prefabs; "+(sources.Length-approved.Count)+" excluded. Existing outputs preserved.");
        }
        [MenuItem("Tools/Windrunner/Environment/Create BK Foliage Comparison")]
        public static void Build()
        {
            if (File.Exists(ScenePath)) throw new InvalidOperationException("Comparison already exists. Open it; never overwrite it.");
            if (!Application.isBatchMode && (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() || !EditorUtility.DisplayDialog("Create BK comparison", "Create project-owned variants for eight audited examples and a disposable comparison scene? Production scenes and original assets are untouched.", "Create", "Cancel"))) return;
            Directory.CreateDirectory("Logs/BKFoliage");
            // Dry run all selections before making any assets.
            File.WriteAllText("Logs/BKFoliage/dry-run.txt", string.Join("\n\n", Examples.Select(p => BKFoliageConversion.Preview(AssetDatabase.LoadAssetAtPath<GameObject>(p)))));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (var path in Examples) BKFoliageConversion.Convert(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/TriForge Assets/Fantasy Worlds - Common Files/Scripts/TFFWFoliageController.cs");
            var global = (MonoBehaviour)new GameObject("TriForge global fallback (only TF owner)").AddComponent(script.GetClass());
            var env = new GameObject("Existing regional evaluator").AddComponent<FoliageEnvironment>(); env.globalController = global; env.RefreshControllers();
            // Original BK samples are controlled only by their original uniforms for comparison.
            // Do not instantiate BK's environment manager: it also changes lighting/clouds.
            for (int i=0;i<Examples.Length;i++)
            {
                var original = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Examples[i]));
                original.name = "ORIGINAL " + original.name; original.transform.position = new Vector3(i * 12, 0, 0);
                var compatible = (GameObject)PrefabUtility.InstantiatePrefab(Converted(Examples[i]));
                compatible.name = "REGIONAL " + compatible.name; compatible.transform.position = new Vector3(i * 12, 0, 12);
            }
            var grass = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/FoliageRegions/Demo" }).Select(AssetDatabase.GUIDToAssetPath).First(p => p.EndsWith("Instanced grass.prefab"));
            var tf = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(grass)); tf.name = "TRIFORGE regional grass"; tf.transform.position = new Vector3(-3,0,12);
            var light = new GameObject("Comparison sunlight").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.2f; light.transform.rotation = Quaternion.Euler(45,-30,0); light.shadows = LightShadows.Soft;
            var camera = new GameObject("Comparison camera").AddComponent<Camera>(); camera.transform.position = new Vector3(25,15,-25); camera.transform.LookAt(new Vector3(25,3,8)); camera.farClipPlane = 300;
            new GameObject("READ ME - original row Z0, regional row Z12. Select an example and Frame Selected. Use existing Foliage Wind Volumes to test profiles. No BK manager is installed.");
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        }
    }
}
