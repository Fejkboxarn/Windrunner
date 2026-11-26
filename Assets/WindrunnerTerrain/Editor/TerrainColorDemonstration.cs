using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Windrunner.TerrainAuthoring.Editor
{
    public static class TerrainColorDemonstration
    {
        public const string Folder="Assets/WindrunnerTerrain/ColorMaps/Demonstration";
        public static TerrainColorBinding MakeTile(string folder,string name,Vector3 position,int resolution=128)
        {
            var d=new TerrainData{name=name,heightmapResolution=33,alphamapResolution=32,baseMapResolution=32,size=new Vector3(32,8,32)};
            d.terrainLayers=new[]{Layer("Meadow"),Layer("Earth"),Layer("Broken stone")};
            AssetDatabase.CreateAsset(d,folder+"/"+name+" Terrain.asset");var t=Terrain.CreateTerrainGameObject(d).GetComponent<Terrain>();t.name=name;t.transform.position=position;t.materialTemplate=AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat");t.basemapDistance=1000;
            // Creating a native TerrainData asset initializes its control textures. Paint after creation.
            WriteBands(d);
            return TerrainColorPainting.Create(t,folder+"/"+name+" Color.asset",resolution);
        }
        static void WriteBands(TerrainData data)
        {
            int n=data.alphamapResolution;var weights=new float[n,n,3];for(int y=0;y<n;y++)for(int x=0;x<n;x++)weights[y,x,y<10?0:y<21?1:2]=1;
            data.SetAlphamaps(0,0,weights);EditorUtility.SetDirty(data);foreach(var texture in data.alphamapTextures)EditorUtility.SetDirty(texture);AssetDatabase.SaveAssetIfDirty(data);foreach(var texture in data.alphamapTextures)AssetDatabase.SaveAssetIfDirty(texture);
        }
        public static void VerifyRestart()
        {
            var scene=EditorSceneManager.OpenScene(Folder+"/Terrain Color Demonstration.unity",OpenSceneMode.Single);
            var tiles=UnityEngine.Object.FindObjectsByType<TerrainColorBinding>();if(tiles.Length!=2)throw new InvalidOperationException("Demo requires two independently saved maps.");
            foreach(var tile in tiles)
            {
                TerrainColorPainting.Validate(tile);var value=tile.map.texture.GetPixel(tile.name=="West"?48:64,32).r;
                if(tile.name=="West"?value>=.5f:value<=1.5f)throw new InvalidOperationException("Saved painted multiplier was lost.");
                for(int i=0;i<3;i++){var weights=tile.map.terrainData.GetAlphamaps(16,5+10*i,1,1);Debug.Log("COLOR_ALPHA "+tile.name+" row="+i+" weights="+weights[0,0,0]+","+weights[0,0,1]+","+weights[0,0,2]);if(weights[0,0,i]<.99f)throw new InvalidOperationException("Demo TerrainLayer stripes were lost.");}
                Debug.Log("COLOR_RESTART "+tile.name+" multiplier="+value+" path="+AssetDatabase.GetAssetPath(tile.map));
            }
            var camera=UnityEngine.Object.FindAnyObjectByType<Camera>();var rt=new RenderTexture(1024,576,24);var image=new Texture2D(1024,576,TextureFormat.RGB24,false);var old=RenderTexture.active;
            try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1024,576),0,0);image.Apply();Directory.CreateDirectory("Logs/TerrainColor/Captures");File.WriteAllBytes("Logs/TerrainColor/Captures/demonstration-restarted.png",image.EncodeToPNG());
                foreach(var point in new[]{new Vector3(12,2,1),new Vector3(48,2,1),new Vector3(32,2,14)})
                {camera.transform.position=point;camera.transform.LookAt(point+new Vector3(0,-2,7));camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1024,576),0,0);image.Apply();File.WriteAllBytes("Logs/TerrainColor/Captures/demonstration-"+point.x+".png",image.EncodeToPNG());}}
            finally{RenderTexture.active=old;camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);}
            // Inspect production TerrainData without opening a scene or invoking its edit-time behaviours.
            string text=File.ReadAllText("Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity");var seen=new System.Collections.Generic.HashSet<string>();
            foreach(System.Text.RegularExpressions.Match match in System.Text.RegularExpressions.Regex.Matches(text,@"m_TerrainData: \{fileID: 15600000, guid: ([a-f0-9]{32})"))
            {string guid=match.Groups[1].Value;if(!seen.Add(guid))continue;string path=AssetDatabase.GUIDToAssetPath(guid);var data=AssetDatabase.LoadAssetAtPath<TerrainData>(path);Debug.Log("COLOR_ZONE_READONLY "+path+" size="+data.size+" heightResolution="+data.heightmapResolution+" paintResolution="+data.alphamapResolution+" layers="+data.terrainLayers.Length);}
            Debug.Log("COLOR_RESTART_VERIFIED");
        }
        static TerrainLayer Layer(string name)=>AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/WindrunnerTerrain/Presets/"+name+".terrainlayer");
        [MenuItem("Tools/Windrunner/Validation/Create Terrain Color Demonstration")]
        public static void Create()
        {
            if(AssetDatabase.IsValidFolder(Folder))throw new InvalidOperationException("Demonstration already exists. Open it; creation never overwrites it.");
            if(!Application.isBatchMode&&string.IsNullOrEmpty(SceneManager.GetActiveScene().path))throw new InvalidOperationException("Save the untitled scene before creating the demonstration.");
            AssetDatabase.CreateFolder("Assets/WindrunnerTerrain/ColorMaps","Demonstration");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,Application.isBatchMode?NewSceneMode.Single:NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var a=MakeTile(Folder,"West",Vector3.zero);var b=MakeTile(Folder,"East",Vector3.right*32);
            a.GetComponent<Terrain>().SetNeighbors(null,null,b.GetComponent<Terrain>(),null);b.GetComponent<Terrain>().SetNeighbors(a.GetComponent<Terrain>(),null,null,null);
            TerrainColorPainting.Activate(a,true);TerrainColorPainting.Activate(b,true);
            using(var stroke=new TerrainColorPainting.Stroke(new[]{a,b}))
            {
                stroke.Dab(new Vector2(12,8),15,.85f,0,.7f,TerrainColorMode.Darken,Color.white,null);
                stroke.Dab(new Vector2(48,8),15,.85f,0,.7f,TerrainColorMode.Lighten,Color.white,null);
                stroke.Dab(new Vector2(32,22),19,.55f,0,.7f,TerrainColorMode.Tint,new Color(.72f,.9f,1),null);
                stroke.Dab(new Vector2(32,22),18,.4f,0,.7f,TerrainColorMode.Smooth,Color.white,null);
                stroke.Dab(new Vector2(32,22),5,1,0,.5f,TerrainColorMode.Erase,Color.white,null);
            }
            var sun=new GameObject("Demonstration sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.4f;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(45,-25,0);
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.3f,.3f,.3f);
            var camera=new GameObject("Ground-height demonstration camera").AddComponent<Camera>();camera.transform.position=new Vector3(28,2,-6);camera.transform.LookAt(new Vector3(32,0,18));camera.farClipPlane=300;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.25f,.4f,.6f);
            var note=new GameObject("README - Select West or East Terrain; native Paint Terrain Color; Undo strokes; normal Paint Texture remains available");
            string scenePath=Folder+"/Terrain Color Demonstration.unity";EditorSceneManager.SaveScene(scene,scenePath);foreach(string guid in AssetDatabase.FindAssets("",new[]{Folder})){var asset=AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid));if(asset)AssetDatabase.SaveAssetIfDirty(asset);}Debug.Log("Terrain color demonstration: "+scenePath);
        }
    }
}
