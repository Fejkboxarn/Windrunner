using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Windrunner.Foliage.Editor
{
    public static class FoliageDemo
    {
        public const string Folder="Assets/FoliageRegions/Demo";
        public const string ScenePath=Folder+"/FoliageRegions.unity";
        public static string Find(string name)=>AssetDatabase.FindAssets(name+" t:Prefab",new[]{"Assets/TriForge Assets"}).Select(AssetDatabase.GUIDToAssetPath).First(p=>Path.GetFileNameWithoutExtension(p)==name);
        [MenuItem("Tools/Windrunner/Environment/Create Disposable Foliage Demonstration")]
        public static void Build()
        {
            if(AssetDatabase.IsValidFolder(Folder))throw new InvalidOperationException("Demonstration already exists; it is never overwritten. Open it instead.");
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            AssetDatabase.CreateFolder("Assets/FoliageRegions","Demo");FoliageAssets.CreatePresets();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var globalScript=AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/TriForge Assets/Fantasy Worlds - Common Files/Scripts/TFFWFoliageController.cs");
            var defaults=(MonoBehaviour)new GameObject("Original global defaults").AddComponent(globalScript.GetClass());
            var environment=new GameObject("Regional evaluator").AddComponent<FoliageEnvironment>();environment.globalController=defaults;environment.RefreshControllers();
            var shared=new Dictionary<Material,Material>();
            var tree=FoliageAssets.CopyPrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Find("P_FW01_Tree_B_01_Autumn")),Folder,shared);
            var bush=FoliageAssets.CopyPrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Find("P_FW01_Bush_01")),Folder,shared);
            var grass=FoliageAssets.CopyPrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Find("P_fwOF_Grass_S_01_Autumn")),Folder,shared);
            foreach(var m in shared.Values){m.enableInstancing=true;if(m.HasProperty("_EnableWind")){m.SetFloat("_EnableWind",1);m.EnableKeyword("_ENABLEWIND_ON");}}
            for(int i=0;i<3;i++)
            {
                var t=(GameObject)PrefabUtility.InstantiatePrefab(tree);t.name="Placed tree "+i;t.transform.position=new Vector3(10+i*20,0,30);
                var b=(GameObject)PrefabUtility.InstantiatePrefab(bush);b.name="Placed bush "+i;b.transform.position=new Vector3(10+i*20,0,15);
                var g=(GameObject)PrefabUtility.InstantiatePrefab(grass);g.name="Placed grass "+i;g.transform.position=new Vector3(10+i*20,0,10);
            }
            // A mesh-detail prefab: the actual source mesh/material, with no GameObject-per-detail conversion.
            var source=grass.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.GetComponent<MeshFilter>());
            var proto=new GameObject("Instanced grass prototype");proto.AddComponent<MeshFilter>().sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;proto.AddComponent<MeshRenderer>().sharedMaterials=source.sharedMaterials;
            var detail=PrefabUtility.SaveAsPrefabAsset(proto,Folder+"/Instanced grass.prefab");UnityEngine.Object.DestroyImmediate(proto);
            var data=new TerrainData{heightmapResolution=33,size=new Vector3(64,10,64)};data.SetDetailResolution(64,16);data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            var texture=new Texture2D(2,2);texture.SetPixels(Enumerable.Repeat(new Color(.24f,.27f,.18f),4).ToArray());texture.Apply();AssetDatabase.CreateAsset(texture,Folder+"/Ground.asset");
            var layer=new TerrainLayer{diffuseTexture=texture,tileSize=new Vector2(8,8)};AssetDatabase.CreateAsset(layer,Folder+"/Ground.terrainlayer");data.terrainLayers=new[]{layer};
            data.treePrototypes=new[]{new TreePrototype{prefab=tree}};
            data.treeInstances=Enumerable.Range(0,12).Select(i=>new TreeInstance{position=new Vector3((5+(i%6)*10)/64f,0,(42+(i/6)*12)/64f),prototypeIndex=0,widthScale=.7f,heightScale=.7f,color=Color.white,lightmapColor=Color.white}).ToArray();
            data.detailPrototypes=new[]{new DetailPrototype{prototype=detail,usePrototypeMesh=true,useInstancing=true,renderMode=DetailRenderMode.VertexLit,minWidth=3,maxWidth=5,minHeight=3,maxHeight=5,healthyColor=Color.white,dryColor=Color.white}};
            var density=new int[64,64];for(int y=5;y<25;y++)for(int x=3;x<61;x++)density[y,x]=(x+y)%3==0?1:0;data.SetDetailLayer(0,0,0,density);AssetDatabase.CreateAsset(data,Folder+"/Disposable Terrain.asset");
            var terrain=Terrain.CreateTerrainGameObject(data).GetComponent<Terrain>();terrain.name="Painted tree and instanced-detail terrain";terrain.treeBillboardDistance=1000;terrain.detailObjectDistance=150;terrain.drawInstanced=true;
            for(int i=0;i<3;i++)
            {
                var p=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<FoliageEnvironmentProfile>(FoliageAssets.Folder+"/"+FoliageAssets.Names[i*2]+".asset"));
                p.overrides|=FoliageOverrides.Tint|FoliageOverrides.AnimationSpeed;p.tint=i==0?new Color(.5f,1,.5f):i==1?new Color(1,.45f,.3f):new Color(.45f,.6f,1);p.tintStrength=.65f;p.animationSpeed=1+i*.3f;
                AssetDatabase.CreateAsset(p,Folder+"/Region "+i+".asset");
                var v=new GameObject("Region "+i).AddComponent<FoliageEnvironmentVolume>();v.profile=p;v.transform.position=new Vector3(10+i*18,5,28);v.shape=i==1?FoliageVolumeShape.Sphere:FoliageVolumeShape.Box;v.size=new Vector3(18,30,56);v.radius=18;v.blendDistance=6;v.priority=i;v.windYaw=i*90;
            }
            var camera=new GameObject("Demonstration camera").AddComponent<Camera>();camera.transform.position=new Vector3(32,30,-20);camera.transform.LookAt(new Vector3(32,3,28));camera.farClipPlane=250;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.18f,.23f,.3f);camera.gameObject.tag="MainCamera";
            var light=new GameObject("Sun").AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;light.transform.rotation=Quaternion.Euler(45,-35,0);
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=Color.gray;
            AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),ScenePath);Debug.Log("FOLIAGE_DEMONSTRATION_CREATED "+ScenePath);
        }
        public static void RepairDisposableScatterMode() { var data=AssetDatabase.LoadAssetAtPath<TerrainData>(Folder+"/Disposable Terrain.asset");data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);var density=new int[64,64];for(int y=5;y<25;y++)for(int x=3;x<61;x++)density[y,x]=(x+y)%3==0?1:0;data.SetDetailLayer(0,0,0,density);var prototypes=data.detailPrototypes;prototypes[0].minWidth=3;prototypes[0].maxWidth=5;prototypes[0].minHeight=3;prototypes[0].maxHeight=5;data.detailPrototypes=prototypes;EditorUtility.SetDirty(data);AssetDatabase.SaveAssets(); }
        [MenuItem("Tools/Windrunner/Environment/Open Foliage Demonstration")]
        public static void Open(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);}
    }
}
