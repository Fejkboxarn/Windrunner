using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Windrunner.TerrainAuthoring.Editor
{
    sealed class TerrainColorOwnershipChanges : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] imported,string[] deleted,string[] moved,string[] previous)
        {
            if(deleted.Length>0||moved.Length>0||previous.Length>0||imported.Any(p=>!TerrainColorPainting.SavingPixels.Contains(p)))TerrainColorPainting.InvalidateOwnership();
        }
    }
    public enum TerrainColorMode { Darken, Lighten, Tint, Smooth, Erase }

    // No TerrainData writes: only the independently owned texture asset is painted.
    public static class TerrainColorPainting
    {
        static readonly Dictionary<string,HashSet<string>> sceneDependencies=new();
        // Keep recursive dependency validation. Only our synchronous pixel-only save is exempt.
        internal static readonly HashSet<string> SavingPixels=new();
        public static void InvalidateOwnership()=>sceneDependencies.Clear();
        static void SaveTexture(Texture2D texture)
        {
            string path=AssetDatabase.GetAssetPath(texture);SavingPixels.Add(path);
            try{AssetDatabase.SaveAssetIfDirty(texture);}finally{SavingPixels.Remove(path);}
        }
        static void ValidateOtherSceneOwners(TerrainColorBinding b)
        {
            string scene=b.gameObject.scene.path;
            if(!sceneDependencies.TryGetValue(scene,out var dependencies))
            {
                var candidates=AssetDatabase.FindAssets("t:Scene t:Prefab").Select(AssetDatabase.GUIDToAssetPath).Where(p=>p!=scene&&p.StartsWith("Assets/",StringComparison.Ordinal)).ToArray();
                dependencies=new HashSet<string>(AssetDatabase.GetDependencies(candidates,true));sceneDependencies[scene]=dependencies;
            }
            if(dependencies.Contains(AssetDatabase.GetAssetPath(b.map)))throw new InvalidOperationException("Color map is referenced by another saved scene or prefab. Use an independent color map before painting.");
        }
        public const string ShaderName="Windrunner/Terrain/Color Lit";
        public static void ValidateTerrain(Terrain t)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Color painting is Edit Mode only.");
            if(!t||!t.terrainData||!t.gameObject.scene.IsValid()||EditorUtility.IsPersistent(t)||PrefabUtility.IsPartOfPrefabAsset(t)||PrefabStageUtility.GetPrefabStage(t.gameObject)!=null)throw new InvalidOperationException("Select a scene Terrain.");
            string path=AssetDatabase.GetAssetPath(t.terrainData);
            if(!(path.StartsWith("Assets/WindrunnerProduction/World/Terrain/",StringComparison.Ordinal)||path.StartsWith("Assets/WindrunnerTerrain/",StringComparison.Ordinal))||!AssetDatabase.IsOpenForEdit(t.terrainData))throw new InvalidOperationException("Use a project-owned editable working TerrainData under WindrunnerProduction/World/Terrain or WindrunnerTerrain. Imported terrain sources are not eligible.");
            if(Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include,FindObjectsSortMode.None).Any(other=>other!=t&&other.terrainData==t.terrainData))throw new InvalidOperationException("TerrainData is shared by loaded terrain tiles; use independent working copies.");
            var studio=t.GetComponentInChildren<StudioTile>(true);if(studio&&(!studio.state||studio.state.working!=t.terrainData))throw new InvalidOperationException("Terrain Studio must reference its independent working data.");
            if(t.transform.rotation!=Quaternion.identity||t.transform.lossyScale!=Vector3.one)throw new InvalidOperationException("Terrain requires identity rotation and unit scale.");
        }
        public static TerrainColorBinding Create(Terrain t,string path,int resolution)
        {
            ValidateTerrain(t);
            if(t.GetComponent<TerrainColorBinding>())throw new InvalidOperationException("This tile already has color data; reuse it.");
            if(!path.StartsWith("Assets/WindrunnerTerrain/ColorMaps/",StringComparison.Ordinal)||AssetDatabase.LoadMainAssetAtPath(path)||System.IO.File.Exists(path))throw new InvalidOperationException("Choose an unused asset path under Assets/WindrunnerTerrain/ColorMaps.");
            if(!Mathf.IsPowerOfTwo(resolution)||resolution<64||resolution>2048)throw new ArgumentOutOfRangeException(nameof(resolution));
            var original=t.materialTemplate;
            if(original&&original.shader.name!="Universal Render Pipeline/Terrain/Lit")throw new InvalidOperationException("Only standard URP Terrain Lit can be copied losslessly. This custom material needs a separate compatibility audit.");
            var shader=Shader.Find(ShaderName);if(!shader)throw new InvalidOperationException("Color Terrain Lit shader is unavailable.");
            var map=ScriptableObject.CreateInstance<TerrainColorMap>();map.name=t.name+" Color";map.terrainData=t.terrainData;map.originalMaterial=original;
            map.texture=new Texture2D(resolution,resolution,TextureFormat.RGBAHalf,false,true){name="Linear color multiplier",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var neutral=new Color[resolution*resolution];Array.Fill(neutral,Color.white);map.texture.SetPixels(neutral);map.texture.Apply(false,false);
            map.paintedMaterial=original?new Material(original):new Material(shader);map.paintedMaterial.shader=shader;map.paintedMaterial.name=t.name+" Color Terrain";map.paintedMaterial.SetTexture("_WindrunnerColorMap",map.texture);
            AssetDatabase.CreateAsset(map,path);AssetDatabase.AddObjectToAsset(map.texture,map);AssetDatabase.AddObjectToAsset(map.paintedMaterial,map);AssetDatabase.SaveAssetIfDirty(map);
            var binding=Undo.AddComponent<TerrainColorBinding>(t.gameObject);binding.map=map;EditorUtility.SetDirty(binding);EditorSceneManager.MarkSceneDirty(t.gameObject.scene);
            return binding;
        }
        public static void Activate(TerrainColorBinding b,bool enabled)
        {
            Validate(b,false);var t=b.GetComponent<Terrain>();Undo.RecordObject(t,enabled?"Enable terrain color":"Restore original terrain material");t.materialTemplate=enabled?b.map.paintedMaterial:b.map.originalMaterial;EditorSceneManager.MarkSceneDirty(t.gameObject.scene);
        }
        public static void Validate(TerrainColorBinding b,bool requireActive=true)
        {
            if(!b||!b.map)throw new InvalidOperationException("Create independent color data for this terrain first.");
            var t=b.GetComponent<Terrain>();ValidateTerrain(t);var map=b.map;
            if(map.terrainData!=t.terrainData||!map.texture||!map.paintedMaterial||!map.texture.isReadable||map.texture.format!=TextureFormat.RGBAHalf)throw new InvalidOperationException("Stale or incompatible color map binding.");
            var path=AssetDatabase.GetAssetPath(map);
            if(!path.StartsWith("Assets/WindrunnerTerrain/ColorMaps/",StringComparison.Ordinal)||!AssetDatabase.IsOpenForEdit(map)||AssetDatabase.GetAssetPath(map.texture)!=path||AssetDatabase.GetAssetPath(map.paintedMaterial)!=path)throw new InvalidOperationException("Color map, texture and material must belong to one editable project asset.");
            if(Object.FindObjectsByType<TerrainColorBinding>(FindObjectsInactive.Include,FindObjectsSortMode.None).Any(other=>other!=b&&(other.map==map||other.map&&other.map.texture==map.texture)))throw new InvalidOperationException("Color map is shared by loaded tiles.");
            if(map.paintedMaterial.shader.name!=ShaderName||map.paintedMaterial.GetTexture("_WindrunnerColorMap")!=map.texture)throw new InvalidOperationException("Color material no longer references this map.");
            if(requireActive&&t.materialTemplate!=map.paintedMaterial)throw new InvalidOperationException("Enable the color material explicitly before painting.");
        }

        public sealed class Stroke : IDisposable
        {
            readonly TerrainColorBinding[] tiles;
            readonly HashSet<Texture2D> recorded=new();
            readonly int group;
            Texture2D upload;
            readonly Dictionary<TerrainColorBinding,(TerrainData,Vector3,Material,TerrainColorMap,Texture2D)> identity=new();
            public int ChangedPixels {get;private set;}
            public Stroke(TerrainColorBinding[] bindings)
            {
                tiles=bindings;foreach(var b in tiles){Validate(b);ValidateOtherSceneOwners(b);var t=b.GetComponent<Terrain>();identity[b]=(t.terrainData,t.transform.position,t.materialTemplate,b.map,b.map.texture);}
                Undo.IncrementCurrentGroup();group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Paint terrain color");
            }
            public void Dab(Vector2 world,float diameter,float strength,float rotation,float falloff,TerrainColorMode mode,Color tint,Texture2D mask)
            {
                if(!float.IsFinite(world.x)||!float.IsFinite(world.y)||!float.IsFinite(tint.r)||!float.IsFinite(tint.g)||!float.IsFinite(tint.b)||!float.IsFinite(diameter)||diameter<=0||!float.IsFinite(strength)||strength<0||strength>1||!float.IsFinite(rotation)||!float.IsFinite(falloff)||falloff<0||falloff>1)throw new ArgumentException("Brush values must be finite and size positive.");
                foreach(var b in tiles){var t=b.GetComponent<Terrain>();var key=identity[b];if(!b||t.terrainData!=key.Item1||t.transform.position!=key.Item2||t.materialTemplate!=key.Item3||b.map!=key.Item4||b.map.texture!=key.Item5)throw new InvalidOperationException("Terrain configuration changed during stroke; start a new stroke.");}
                var patches=new List<(Texture2D,int,int,int,int,Color[])>();
                float radians=rotation*Mathf.Deg2Rad,c=Mathf.Cos(radians),s=Mathf.Sin(radians),radius=diameter*.5f;
                // All outputs are calculated before any writes so smoothing is tile/order independent.
                foreach(var b in tiles)
                {
                    var t=b.GetComponent<Terrain>();var tex=b.map.texture;var o=t.GetPosition();var size=t.terrainData.size;int n=tex.width;
                    int x0=Mathf.Max(0,Mathf.FloorToInt((world.x-radius-o.x)/size.x*(n-1))),x1=Mathf.Min(n-1,Mathf.CeilToInt((world.x+radius-o.x)/size.x*(n-1)));
                    int y0=Mathf.Max(0,Mathf.FloorToInt((world.y-radius-o.z)/size.z*(n-1))),y1=Mathf.Min(n-1,Mathf.CeilToInt((world.y+radius-o.z)/size.z*(n-1)));
                    if(x1<x0||y1<y0)continue;int w=x1-x0+1,h=y1-y0+1;var pixels=tex.GetPixels(x0,y0,w,h);bool changed=false;
                    for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                    {
                        var p=new Vector2(o.x+(x+x0)*size.x/(n-1),o.z+(y+y0)*size.z/(n-1));var d=(p-world)/radius;float distance=d.magnitude;if(distance>=1)continue;
                        var uv=new Vector2(c*d.x+s*d.y,-s*d.x+c*d.y)*.5f+Vector2.one*.5f;
                        float weight=Mathf.Clamp01(strength)*(mask?mask.GetPixelBilinear(uv.x,uv.y).r:1)*(falloff<=0?1:Mathf.SmoothStep(0,1,Mathf.Clamp01((1-distance)/falloff)));
                        if(weight<=0)continue;var old=pixels[y*w+x];Color goal;
                        switch(mode){case TerrainColorMode.Darken:goal=new Color(.25f,.25f,.25f,1);break;case TerrainColorMode.Lighten:goal=new Color(2,2,2,1);break;case TerrainColorMode.Tint:goal=tint.linear;goal.a=1;break;case TerrainColorMode.Smooth:goal=Color.clear;float step=diameter/32;for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)goal+=Sample(p+new Vector2(i,j)*step,old)/9;break;default:goal=Color.white;break;}
                        var next=Color.Lerp(old,goal,weight);next.a=1;if(next==old)continue;pixels[y*w+x]=next;changed=true;ChangedPixels++;
                    }
                    if(changed)patches.Add((tex,x0,y0,w,h,pixels));
                }
                foreach(var patch in patches){var tex=patch.Item1;if(recorded.Add(tex))Undo.RegisterCompleteObjectUndo(tex,"Paint terrain color");tex.SetPixels(patch.Item2,patch.Item3,patch.Item4,patch.Item5,patch.Item6);
                    if((SystemInfo.copyTextureSupport & UnityEngine.Rendering.CopyTextureSupport.Basic)!=0)
                    {
                        if(!upload||upload.width!=patch.Item4||upload.height!=patch.Item5){if(upload)Object.DestroyImmediate(upload);upload=new Texture2D(patch.Item4,patch.Item5,TextureFormat.RGBAHalf,false,true){hideFlags=HideFlags.HideAndDontSave};}
                        upload.SetPixels(patch.Item6);upload.Apply(false,false);
                        // Matching readable half-float textures retain CPU save data and update only this GPU region.
                        Graphics.CopyTexture(upload,0,0,0,0,patch.Item4,patch.Item5,tex,0,0,patch.Item2,patch.Item3);
                    }
                    else tex.Apply(false,false);
                    EditorUtility.SetDirty(tex);}
                SceneView.RepaintAll();
            }
            Color Sample(Vector2 p,Color fallback)
            {
                foreach(var b in tiles){var t=b.GetComponent<Terrain>();var o=t.GetPosition();var size=t.terrainData.size;float u=(p.x-o.x)/size.x,v=(p.y-o.z)/size.z;if(u>=0&&u<=1&&v>=0&&v<=1)return b.map.texture.GetPixelBilinear(u,v);}return fallback;
            }
            public void Dispose(){try{Undo.CollapseUndoOperations(group);foreach(var tex in recorded)SaveTexture(tex);}finally{if(upload)Object.DestroyImmediate(upload);}}
        }
    }
}
