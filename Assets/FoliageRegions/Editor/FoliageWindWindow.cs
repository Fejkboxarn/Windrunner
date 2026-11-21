using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Windrunner.Foliage.Editor
{
    public static class FoliageAssets
    {
        public const string Folder="Assets/FoliageRegions/Presets";
        public static readonly string[] Names={"Calm Forest","Gentle Woodland","Open Grassland","Windy Highlands","Coastal Breeze","Sheltered Valley"};
        public static void CreatePresets()
        {
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/FoliageRegions","Presets");
            float[] strengths={.12f,.25f,.5f,.9f,.65f,.025f};
            for(int i=0;i<Names.Length;i++)
            {
                string path=Folder+"/"+Names[i]+".asset";if(AssetDatabase.LoadAssetAtPath<FoliageEnvironmentProfile>(path))continue;
                var p=ScriptableObject.CreateInstance<FoliageEnvironmentProfile>();p.windStrength=strengths[i];p.overrides=FoliageOverrides.Strength|FoliageOverrides.Direction|FoliageOverrides.Gust;
                p.gustStrength=i==3?.5f:i==4?.25f:.1f;p.gustFrequency=i==3?.35f:.15f;AssetDatabase.CreateAsset(p,path);
            }
            AssetDatabase.SaveAssets();
        }
        public static Shader Regional(Shader shader)
        {
            string sourcePath=AssetDatabase.GetAssetPath(shader);
            if(!sourcePath.StartsWith("Assets/TriForge Assets/Fantasy Worlds - Common Files/Shaders/")&&!sourcePath.StartsWith("Assets/WindrunnerCompatibility/TriForge/Shaders/")&&!sourcePath.StartsWith("Assets/FoliageRegions/Shaders/"))return null;
            string file=Path.GetFileName(sourcePath);
            if(file!="TF_TreeBark.shader"&&file!="TF_TreeLeaf.shader"&&file!="TF_FWGrass.shader")return null;
            return AssetDatabase.LoadAssetAtPath<Shader>("Assets/FoliageRegions/Shaders/"+file);
        }
        public static GameObject CopyPrefab(GameObject source,string directory,Dictionary<Material,Material> shared)
        {
            var go=(GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                foreach(var renderer in go.GetComponentsInChildren<Renderer>(true))
                {
                    var materials=renderer.sharedMaterials;
                    for(int i=0;i<materials.Length;i++)
                    {
                        var old=materials[i];if(!old||!Regional(old.shader))continue;
                        if(!shared.TryGetValue(old,out var copy))
                        {
                            copy=new Material(old){shader=Regional(old.shader),name=old.name+" Regional",enableInstancing=old.enableInstancing};
                            AssetDatabase.CreateAsset(copy,AssetDatabase.GenerateUniqueAssetPath(directory+"/"+copy.name+".mat"));shared.Add(old,copy);
                        }
                        materials[i]=copy;
                    }
                    renderer.sharedMaterials=materials;
                }
                return PrefabUtility.SaveAsPrefabAsset(go,AssetDatabase.GenerateUniqueAssetPath(directory+"/"+source.name+" Regional.prefab"));
            }
            finally{UnityEngine.Object.DestroyImmediate(go);}
        }
    }
    [CustomEditor(typeof(FoliageEnvironmentVolume))]
    public sealed class FoliageVolumeInspector : UnityEditor.Editor
    {
        readonly BoxBoundsHandle box=new BoxBoundsHandle();
        readonly SphereBoundsHandle sphere=new SphereBoundsHandle();
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();var v=(FoliageEnvironmentVolume)target;
            if(v.Settings)
            {
                EditorGUILayout.HelpBox(Application.isPlaying?"Temporary live settings: discarded on exit/disable. Source profile is unchanged.":"Editing the shared profile below is an explicit authored asset edit. Duplicate a preset first for independent settings.",MessageType.Info);
                using(var settings=new SerializedObject(v.Settings))
                {
                    var it=settings.GetIterator();it.NextVisible(true);while(it.NextVisible(false))EditorGUILayout.PropertyField(it,true);settings.ApplyModifiedProperties();
                }
                if(!Application.isPlaying&&GUILayout.Button("Duplicate profile for this region"))
                {
                    string path=EditorUtility.SaveFilePanelInProject("Independent foliage profile",v.profile.name+" Copy","asset","Choose a project-owned location");
                    if(!string.IsNullOrEmpty(path)){var copy=Instantiate(v.profile);AssetDatabase.CreateAsset(copy,path);Undo.RecordObject(v,"Assign independent foliage profile");v.profile=copy;EditorUtility.SetDirty(v);}
                }
            }
        }
        void OnSceneGUI()
        {
            var v=(FoliageEnvironmentVolume)target;
            using(new Handles.DrawingScope(v.displayColor,Matrix4x4.TRS(v.transform.position,v.transform.rotation,Vector3.one)))
            {
                EditorGUI.BeginChangeCheck();box.center=Vector3.zero;box.size=v.Extents*2;sphere.center=Vector3.zero;sphere.radius=v.WorldRadius;
                if(v.shape==FoliageVolumeShape.Box)box.DrawHandle();else sphere.DrawHandle();
                if(EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(v,"Resize foliage region");var scale=v.transform.lossyScale;
                    if(v.shape==FoliageVolumeShape.Box)v.size=new Vector3(box.size.x/Mathf.Max(.001f,Mathf.Abs(scale.x)),box.size.y/Mathf.Max(.001f,Mathf.Abs(scale.y)),box.size.z/Mathf.Max(.001f,Mathf.Abs(scale.z)));
                    else v.radius=sphere.radius/Mathf.Max(.001f,Mathf.Max(Mathf.Abs(scale.x),Mathf.Max(Mathf.Abs(scale.y),Mathf.Abs(scale.z))));EditorUtility.SetDirty(v);
                }
            }
            var orientation=Quaternion.Euler(0,v.windYaw,0);Handles.color=v.displayColor;Handles.ArrowHandleCap(0,v.transform.position,orientation,5,EventType.Repaint);
            EditorGUI.BeginChangeCheck();var rotation=Handles.Disc(orientation,v.transform.position,Vector3.up,4,false,0);
            if(EditorGUI.EndChangeCheck()){Undo.RecordObject(v,"Rotate foliage wind");v.windYaw=Mathf.DeltaAngle(0,rotation.eulerAngles.y);EditorUtility.SetDirty(v);}
        }
    }
    public sealed class FoliageWindWindow : EditorWindow
    {
        FoliageEnvironment environment;FoliageEnvironmentProfile preset;FoliageVolumeShape shape;
        Vector2 scroll;Vector3 probe;FoliageEnvironmentVolume[] sceneVolumes=Array.Empty<FoliageEnvironmentVolume>();
        void OnEnable(){RefreshSceneVolumes();EditorApplication.hierarchyChanged+=RefreshSceneVolumes;}
        void OnDisable(){EditorApplication.hierarchyChanged-=RefreshSceneVolumes;}
        void RefreshSceneVolumes(){sceneVolumes=FindObjectsByType<FoliageEnvironmentVolume>(FindObjectsInactive.Include).Where(v=>!EditorSceneManager.IsPreviewSceneObject(v)).OrderBy(v=>v.priority).ThenBy(v=>v.order).ToArray();if(!environment)environment=FindAnyObjectByType<FoliageEnvironment>();}
        public static FoliageEnvironmentVolume[] Influences(Vector3 point)=>FindObjectsByType<FoliageEnvironmentVolume>().Where(v=>v.profile&&v.Weight(point)>0&&!EditorSceneManager.IsPreviewSceneObject(v)).OrderBy(v=>v.priority).ThenBy(v=>v.order).ToArray();
        void DrawSceneRegions()
        {
            EditorGUILayout.Space();EditorGUILayout.LabelField("Scene regions",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(Application.isPlaying?"Profile edits below are temporary Play Mode drafts.":"Profile edits below explicitly edit the assigned asset. Zone 01 has a separate profile for each region.",MessageType.None);
            foreach(var v in sceneVolumes)
            {
                if(!v)continue;
                using(new EditorGUILayout.HorizontalScope())
                {
                    bool enabled=EditorGUILayout.Toggle(v.enabled,GUILayout.Width(18));if(enabled!=v.enabled){Undo.RecordObject(v,"Toggle foliage region");v.enabled=enabled;EditorUtility.SetDirty(v);}
                    if(GUILayout.Button(v.name))Selection.activeGameObject=v.gameObject;
                    if(GUILayout.Button("Frame",GUILayout.Width(50))){Selection.activeGameObject=v.gameObject;if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.Frame(new Bounds(v.transform.position,Vector3.one*(Mathf.Max(v.Extents.x,Mathf.Max(v.Extents.y,v.Extents.z))+v.blendDistance)*2),false);}
                }
                if(!v.profile)continue;
                EditorGUI.BeginChangeCheck();var strength=EditorGUILayout.Slider("Wind strength",v.Settings.windStrength,0,2);var direction=EditorGUILayout.Slider("Direction",v.windYaw,-180,180);
                if(EditorGUI.EndChangeCheck()){Undo.RecordObjects(new UnityEngine.Object[]{v,v.Settings},"Tune foliage region");v.Settings.windStrength=strength;v.windYaw=direction;EditorUtility.SetDirty(v);EditorUtility.SetDirty(v.Settings);}
            }
            EditorGUILayout.Space();EditorGUILayout.LabelField("Read-only spatial diagnostic",EditorStyles.boldLabel);probe=EditorGUILayout.Vector3Field("World position",probe);
            if(GUILayout.Button("Use selected object's position")&&Selection.activeTransform)probe=Selection.activeTransform.position;
            bool affected=false;foreach(var v in sceneVolumes.Where(v=>v&&v.isActiveAndEnabled&&v.profile).OrderBy(v=>v.priority).ThenBy(v=>v.order))
            {float w=v.Weight(probe);if(w<=0)continue;affected=true;EditorGUILayout.LabelField(v.name+" · priority "+v.priority,"weight "+w.ToString("F3")+" · "+v.Settings.overrides);}
            if(!affected)EditorGUILayout.LabelField("Global fallback at this point");
            EditorGUILayout.HelpBox("Weights show spatial influence in low-to-high priority order. Final shader values also depend on override groups, material settings and continuously changing gust phase. Global preview can disable all regional influence.",MessageType.None);
        }
        [MenuItem("Tools/Windrunner/Environment/Foliage Wind Volumes")]
        public static void Open()=>GetWindow<FoliageWindWindow>("Foliage Wind Volumes");
        void OnGUI()
        {
            scroll=EditorGUILayout.BeginScrollView(scroll);try
            {
            EditorGUILayout.HelpBox("Spatial visual wind only. Original materials remain global-only. Create shared regional-compatible prefab copies, then explicitly assign/paint them using existing authoring tools. No automatic Zone 01 migration.",MessageType.Info);
            environment=(FoliageEnvironment)EditorGUILayout.ObjectField("Global environment",environment,typeof(FoliageEnvironment),true);
            if(!environment&&GUILayout.Button("Create global environment in current scene"))
            {
                var go=new GameObject("Global Foliage Environment");Undo.RegisterCreatedObjectUndo(go,"Create foliage environment");environment=Undo.AddComponent<FoliageEnvironment>(go);
                environment.globalController=FindObjectsByType<MonoBehaviour>().FirstOrDefault(m=>m&&m.GetType().FullName=="TriForge.TFFWFoliageController");Selection.activeGameObject=go;
            }
            if(environment)
            {
                using(var serialized=new SerializedObject(environment)){EditorGUILayout.PropertyField(serialized.FindProperty("globalController"));EditorGUILayout.PropertyField(serialized.FindProperty("preview"));serialized.ApplyModifiedProperties();}
                if(GUILayout.Button("Select global controller"))Selection.activeObject=environment.globalController;
                if(GUILayout.Button("Refresh controller ownership"))environment.RefreshControllers();
                EditorGUILayout.HelpBox(environment.Diagnostic,MessageType.Info);
                EditorGUILayout.LabelField("Active volumes",environment.ActiveCount+" / "+FoliageEnvironment.MaximumVolumes);
            }
            DrawSceneRegions();
            shape=(FoliageVolumeShape)EditorGUILayout.EnumPopup("New region shape",shape);
            preset=(FoliageEnvironmentProfile)EditorGUILayout.ObjectField("Region profile",preset,typeof(FoliageEnvironmentProfile),false);
            if(GUILayout.Button("Create editable presets (never overwrite)"))FoliageAssets.CreatePresets();
            using(new EditorGUI.DisabledScope(!preset))if(GUILayout.Button("Create region"))
            {
                var go=new GameObject("Foliage "+preset.name);Undo.RegisterCreatedObjectUndo(go,"Create foliage region");var volume=Undo.AddComponent<FoliageEnvironmentVolume>(go);volume.profile=preset;volume.shape=shape;
                volume.order=FindObjectsByType<FoliageEnvironmentVolume>().Select(v=>v.order).DefaultIfEmpty(0).Max()+1;
                if(SceneView.lastActiveSceneView)go.transform.position=SceneView.lastActiveSceneView.pivot;Selection.activeGameObject=go;
            }
            using(new EditorGUI.DisabledScope(Application.isPlaying||!Selection.activeObject||!AssetDatabase.Contains(Selection.activeObject)))
                if(GUILayout.Button("Create regional copy of selected prefab asset"))
                {
                    var source=Selection.activeObject as GameObject;if(!source)return;
                    string path=EditorUtility.SaveFilePanelInProject("Regional prefab folder","Regional foliage","asset","Choose a new project-owned folder name (no extension will be used)");
                    if(string.IsNullOrEmpty(path))return;string directory=Path.ChangeExtension(path,null);
                    if(AssetDatabase.IsValidFolder(directory)){Debug.LogError("Choose a new folder; existing assets are never overwritten.");return;}
                    AssetDatabase.CreateFolder(Path.GetDirectoryName(directory).Replace('\\','/'),Path.GetFileName(directory));
                    Selection.activeObject=FoliageAssets.CopyPrefab(source,directory,new Dictionary<Material,Material>());AssetDatabase.SaveAssets();
                }
            EditorGUILayout.HelpBox("Priority: low to high; higher blends last. Priority/order pairs must be unique. Box blend shells use max-axis distance; spheres use radial distance. Use root-level transforms (avoid sheared parents). Terrain instanced mesh details and mesh tree LODs require compatible shaders. Built-in billboard details are unchanged, not regional.",MessageType.None);
            } finally {EditorGUILayout.EndScrollView();}
        }
        void OnInspectorUpdate(){Repaint();if(environment&&environment.preview&&!Application.isPlaying){EditorApplication.QueuePlayerLoopUpdate();SceneView.RepaintAll();}}
    }
}
