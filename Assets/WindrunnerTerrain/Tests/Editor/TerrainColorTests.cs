using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Windrunner.TerrainAuthoring.Editor;
using Object=UnityEngine.Object;
namespace Windrunner.TerrainAuthoring.Tests
{
    public sealed class TerrainColorTests
    {
        string folder;Scene scene;TerrainColorBinding a,b;
        [SetUp] public void Setup()
        {
            folder="Assets/WindrunnerTerrain/ColorMaps/__Test_"+Guid.NewGuid().ToString("N");AssetDatabase.CreateFolder("Assets/WindrunnerTerrain/ColorMaps",Path.GetFileName(folder));
            scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            a=TerrainColorDemonstration.MakeTile(folder,"A",Vector3.zero,64);b=TerrainColorDemonstration.MakeTile(folder,"B",Vector3.right*32,64);TerrainColorPainting.Activate(a,true);TerrainColorPainting.Activate(b,true);
        }
        [TearDown] public void Cleanup(){EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);Assert.IsTrue(folder.StartsWith("Assets/WindrunnerTerrain/ColorMaps/__Test_"));AssetDatabase.DeleteAsset(folder);}
        void Dab(TerrainColorMode mode,Vector2 center,float strength=1,float diameter=12)
        {using(var stroke=new TerrainColorPainting.Stroke(new[]{a,b}))stroke.Dab(center,diameter,strength,0,.5f,mode,new Color(.7f,1,.8f),null);}
        [Test] public void DemonstrationHasActualLayerWeights()
        {
            for(int i=0;i<3;i++){var weights=a.map.terrainData.GetAlphamaps(16,5+10*i,1,1);Debug.Log("COLOR_FIXTURE_ALPHA row="+i+" weights="+weights[0,0,0]+","+weights[0,0,1]+","+weights[0,0,2]);Assert.Greater(weights[0,0,i],.99f);}
        }
        [Test] public void ModesUndoRedoAndIndependentTilesPreserveTerrain()
        {
            var d=a.map.terrainData;var heights=d.GetHeights(0,0,33,33);var paint=d.GetAlphamaps(0,0,32,32);var layers=d.terrainLayers;
            Dab(TerrainColorMode.Darken,new Vector2(16,16));Assert.Less(a.map.texture.GetPixel(32,32).r,.3f);Assert.AreEqual(Color.white,b.map.texture.GetPixel(32,32));
            Undo.PerformUndo();Assert.AreEqual(Color.white,a.map.texture.GetPixel(32,32));Undo.PerformRedo();Assert.Less(a.map.texture.GetPixel(32,32).r,.3f);
            Dab(TerrainColorMode.Lighten,new Vector2(16,16));Assert.Greater(a.map.texture.GetPixel(32,32).r,1.9f);
            Dab(TerrainColorMode.Tint,new Vector2(16,16));Assert.Less(a.map.texture.GetPixel(32,32).r,a.map.texture.GetPixel(32,32).g);
            Dab(TerrainColorMode.Erase,new Vector2(16,16));Assert.AreEqual(Color.white,a.map.texture.GetPixel(32,32));
            CollectionAssert.AreEqual(heights,d.GetHeights(0,0,33,33));CollectionAssert.AreEqual(paint,d.GetAlphamaps(0,0,32,32));CollectionAssert.AreEqual(layers,d.terrainLayers);
            TerrainColorPainting.Activate(a,false);Assert.AreSame(a.map.originalMaterial,a.GetComponent<Terrain>().materialTemplate);Undo.PerformUndo();Assert.AreEqual(a.map.paintedMaterial.GetEntityId(),a.GetComponent<Terrain>().materialTemplate.GetEntityId());
        }
        [Test] public void SeamSmoothingAndPersistence()
        {
            Dab(TerrainColorMode.Darken,new Vector2(32,16),.8f,20);Dab(TerrainColorMode.Smooth,new Vector2(32,16),.7f,18);
            for(int y=0;y<64;y++)Assert.AreEqual(a.map.texture.GetPixel(63,y),b.map.texture.GetPixel(0,y),"Shared world edge");
            var expected=a.map.texture.GetRawTextureData<byte>().ToArray();string path=AssetDatabase.GetAssetPath(a.map);AssetDatabase.SaveAssetIfDirty(a.map.texture);
            var saved=SceneManager.GetActiveScene();EditorSceneManager.SaveScene(scene,folder+"/Test.unity");scene=EditorSceneManager.OpenScene(folder+"/Test.unity",OpenSceneMode.Single);
            var map=AssetDatabase.LoadAssetAtPath<TerrainColorMap>(path);CollectionAssert.AreEqual(expected,map.texture.GetRawTextureData<byte>().ToArray());Assert.AreSame(map,scene.GetRootGameObjects().Select(g=>g.GetComponent<TerrainColorBinding>()).First(x=>x&&x.map==map).map);
        }
        [Test] public void NativeTexturePaintingAndStudioRebuildLeaveMapAlone()
        {
            Dab(TerrainColorMode.Darken,new Vector2(16,16));var expected=a.map.texture.GetRawTextureData<byte>().ToArray();var t=a.GetComponent<Terrain>();var d=t.terrainData;var p=d.GetAlphamaps(0,0,32,32);p[5,5,0]=0;p[5,5,1]=1;d.SetAlphamaps(0,0,p);
            var profile=ScriptableObject.CreateInstance<SurfaceProfile>();profile.grass=d.terrainLayers[0];profile.soil=d.terrainLayers[1];profile.rock=d.terrainLayers[2];
            var state=ScriptableObject.CreateInstance<TilePaintState>();state.working=d;state.profile=profile;state.original=TerrainPainter.Capture(d,TerrainPainter.Full(d));state.lastApplied=TerrainPainter.Capture(d,TerrainPainter.Full(d));
            var tile=t.gameObject.AddComponent<StudioTile>();tile.terrain=t;tile.state=state;var ribbons=new GameObject("Test wheel renderer",typeof(MeshFilter),typeof(MeshRenderer));ribbons.transform.SetParent(t.transform,false);tile.ribbons=ribbons.GetComponent<MeshFilter>();tile.ribbons.sharedMesh=new Mesh();
            try{TerrainPainter.Apply(tile,TerrainPainter.Full(d),new List<RoadPath>());CollectionAssert.AreEqual(expected,a.map.texture.GetRawTextureData<byte>().ToArray());Assert.AreEqual(a.map.paintedMaterial.GetEntityId(),t.materialTemplate.GetEntityId());}
            finally{Object.DestroyImmediate(tile.ribbons.sharedMesh);Object.DestroyImmediate(ribbons);Object.DestroyImmediate(tile);Object.DestroyImmediate(state);Object.DestroyImmediate(profile);}
        }
        [Test] public void RejectSharedStaleAndUnownedBindings()
        {
            b.map=a.map;Assert.Throws<InvalidOperationException>(()=>TerrainColorPainting.Validate(a));b.map=null;
            using(var stroke=new TerrainColorPainting.Stroke(new[]{a})){a.GetComponent<Terrain>().transform.position+=Vector3.right;Assert.Throws<InvalidOperationException>(()=>stroke.Dab(Vector2.zero,10,1,0,.5f,TerrainColorMode.Darken,Color.white,null));}
        }
        [Test] public void SavedPrefabSharingIsRejected()
        {
            using(var warm=new TerrainColorPainting.Stroke(new[]{a})){}
            PrefabUtility.SaveAsPrefabAsset(a.gameObject,folder+"/Shared.prefab");
            Assert.Throws<InvalidOperationException>(()=>new TerrainColorPainting.Stroke(new[]{a}));
        }
        [Test] public void DisabledSharingAndNonFiniteBrushAreRejected()
        {
            var original=b.map;b.gameObject.SetActive(false);b.map=a.map;Assert.Throws<InvalidOperationException>(()=>TerrainColorPainting.Validate(a));b.map=original;
            using(var stroke=new TerrainColorPainting.Stroke(new[]{a}))Assert.Throws<ArgumentException>(()=>stroke.Dab(new Vector2(float.NaN,0),10,1,0,.5f,TerrainColorMode.Darken,Color.white,null));
        }
        [Test] public void PreviewSaveAndExitPreserveMaterialOwnership()
        {
            var tool=ScriptableObject.CreateInstance<PaintTerrainColorTool>();var t=a.GetComponent<Terrain>();var original=t.materialTemplate;Material preview=null,manual=null;
            void Preview(){preview=new Material(original){hideFlags=HideFlags.HideAndDontSave};var flags=BindingFlags.NonPublic|BindingFlags.Instance;typeof(PaintTerrainColorTool).GetField("previewTerrain",flags).SetValue(tool,t);typeof(PaintTerrainColorTool).GetField("previewOriginal",flags).SetValue(tool,original);typeof(PaintTerrainColorTool).GetField("previewMaterial",flags).SetValue(tool,preview);t.materialTemplate=preview;}
            try{tool.OnEnterToolMode();Preview();EditorSceneManager.SaveScene(scene,folder+"/Preview.unity");Assert.AreEqual(original.GetEntityId(),t.materialTemplate.GetEntityId());Assert.IsTrue(preview==null);Preview();manual=new Material(original);t.materialTemplate=manual;tool.OnExitToolMode();Assert.AreEqual(manual.GetEntityId(),t.materialTemplate.GetEntityId(),"User's explicit assignment must survive preview cleanup.");Assert.IsTrue(preview==null);}
            finally{t.materialTemplate=original;Object.DestroyImmediate(tool);if(preview)Object.DestroyImmediate(preview);if(manual)Object.DestroyImmediate(manual);}
        }
        sealed class PaintContext : UnityEditor.TerrainTools.IOnPaint
        {
            public Texture brushTexture {get;set;}
            public Vector2 uv=>new Vector2(.5f,.5f);
            public float brushStrength=>1;
            public float brushSize=>16;
            public bool hitValidTerrain=>true;
            public RaycastHit raycastHit=>new RaycastHit{point=new Vector3(16,0,16)};
            public void RepaintAllInspectors(){}
            public void Repaint(UnityEditor.TerrainTools.RepaintFlags flags=UnityEditor.TerrainTools.RepaintFlags.UI){}
        }
        [Test] public void NativePaintCallbackUsesBrushMaskAndRotation()
        {
            var mask=new Texture2D(16,16,TextureFormat.RGBA32,false,true);for(int y=0;y<16;y++)for(int x=0;x<16;x++)mask.SetPixel(x,y,x<8?Color.white:Color.black);mask.Apply();
            var tool=ScriptableObject.CreateInstance<PaintTerrainColorTool>();
            try{tool.OnEnterToolMode();Assert.AreEqual(UnityEditor.TerrainTools.TerrainCategory.CustomBrushes,tool.Category);tool.OnPaint(a.GetComponent<Terrain>(),new PaintContext{brushTexture=mask});typeof(PaintTerrainColorTool).GetMethod("EndStroke",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(tool,null);Assert.Less(a.map.texture.GetPixel(25,32).r,a.map.texture.GetPixel(39,32).r);
                Dab(TerrainColorMode.Erase,new Vector2(16,16),1,20);for(int y=0;y<16;y++)for(int x=0;x<16;x++)mask.SetPixel(x,y,x<8?Color.black:Color.white);mask.Apply();tool.OnPaint(a.GetComponent<Terrain>(),new PaintContext{brushTexture=mask});typeof(PaintTerrainColorTool).GetMethod("EndStroke",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(tool,null);Assert.Greater(a.map.texture.GetPixel(25,32).r,a.map.texture.GetPixel(39,32).r,"In-place native brush changes must be refreshed between strokes.");for(int y=0;y<16;y++)for(int x=0;x<16;x++)mask.SetPixel(x,y,x<8?Color.white:Color.black);mask.Apply();
                Dab(TerrainColorMode.Erase,new Vector2(16,16),1,20);typeof(PaintTerrainColorTool).GetField("rotation",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(tool,90f);tool.OnPaint(a.GetComponent<Terrain>(),new PaintContext{brushTexture=mask});tool.OnExitToolMode();Assert.Less(a.map.texture.GetPixel(32,25).r,a.map.texture.GetPixel(32,39).r);}
            finally{Object.DestroyImmediate(tool);Object.DestroyImmediate(mask);}
        }
        [Test] public void SmallStrokeBenchmarksBoundedMapWork()
        {
            var third=TerrainColorDemonstration.MakeTile(folder,"Large",Vector3.right*100,512);TerrainColorPainting.Activate(third,true);
            var timings=new List<double>();long bytes=GC.GetAllocatedBytesForCurrentThread();var watch=System.Diagnostics.Stopwatch.StartNew();
            var stroke=new TerrainColorPainting.Stroke(new[]{third});double validation=watch.Elapsed.TotalMilliseconds;
            for(int i=0;i<40;i++){watch.Restart();stroke.Dab(new Vector2(116,16),2,.04f,15,.5f,TerrainColorMode.Darken,Color.white,null);timings.Add(watch.Elapsed.TotalMilliseconds);}
            long allocated=GC.GetAllocatedBytesForCurrentThread()-bytes;watch.Restart();stroke.Dispose();double save=watch.Elapsed.TotalMilliseconds;timings.Sort();watch.Restart();using(var cached=new TerrainColorPainting.Stroke(new[]{third})){}double cachedValidation=watch.Elapsed.TotalMilliseconds;
            Assert.Less(stroke.ChangedPixels,512*512,"Small brush must not rewrite full CPU map each dab.");Debug.Log($"COLOR_PERF 512 map, 2m brush, 40 dabs: validation={validation:F3}ms cachedValidation={cachedValidation:F3}ms median={timings[20]:F3}ms p95={timings[38]:F3}ms save={save:F3}ms threadAllocated={allocated} changedPixels={stroke.ChangedPixels}; GPU patch upload/region copy (full-upload fallback on unsupported backends); Undo snapshots once per stroke. Zero allocation-counter results are unsupported, NOT zero allocations.");
        }
        [Test] public void RenderedNearFarNeutralDarkLightAndShaderCompatibility()
        {
            Assert.AreNotEqual(UnityEngine.Rendering.GraphicsDeviceType.Null,SystemInfo.graphicsDeviceType);
            var light=new GameObject("Test sun").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1;light.shadows=LightShadows.Soft;light.transform.rotation=Quaternion.Euler(55,25,0);
            var camera=new GameObject("Test gameplay camera").AddComponent<Camera>();camera.enabled=false;camera.transform.position=new Vector3(16,2,-4);camera.transform.LookAt(new Vector3(16,0,15));camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.gray;
            var rt=new RenderTexture(640,360,24);var image=new Texture2D(640,360,TextureFormat.RGB24,false);camera.targetTexture=rt;var old=RenderTexture.active;Directory.CreateDirectory("Logs/TerrainColor/Captures");
            Color[] Render(string name){camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,640,360),0,0);image.Apply();File.WriteAllBytes("Logs/TerrainColor/Captures/"+name+".png",image.EncodeToPNG());return image.GetPixels();}
            double Difference(Color[] x,Color[] y)=>x.Zip(y,(u,v)=>Math.Abs(u.r-v.r)+Math.Abs(u.g-v.g)+Math.Abs(u.b-v.b)).Average();
            try
            {
                TerrainColorPainting.Activate(a,false);TerrainColorPainting.Activate(b,false);var original=Render("original");TerrainColorPainting.Activate(a,true);TerrainColorPainting.Activate(b,true);var neutral=Render("neutral");Assert.Less(Difference(original,neutral),.005,"Neutral variant must preserve surface rendering.");
                Dab(TerrainColorMode.Darken,new Vector2(16,16),1,60);var dark=Render("dark");Dab(TerrainColorMode.Lighten,new Vector2(16,16),1,60);var bright=Render("light");Assert.Greater(Difference(dark,bright),.015,"Surface paint must change actual rendered pixels.");Undo.PerformUndo();var undone=Render("undo-dark");Assert.Less(Difference(dark,undone),.005,"Undo must restore the rendered GPU texture as well as CPU data.");Undo.PerformRedo();Assert.Less(Difference(bright,Render("redo-light")),.005);
                a.GetComponent<Terrain>().basemapDistance=0;b.GetComponent<Terrain>().basemapDistance=0;var far=Render("basemap-light");Dab(TerrainColorMode.Darken,new Vector2(16,16),1,60);var farDark=Render("basemap-dark");Assert.Greater(Difference(far,farDark),.015,"Distant basemap must retain the live color effect.");
                Dab(TerrainColorMode.Erase,new Vector2(32,16),1,150);Dab(TerrainColorMode.Tint,new Vector2(32,16),.8f,22);camera.transform.position=new Vector3(32,3,-3);camera.transform.LookAt(new Vector3(32,0,14));Render("seam-tint");Dab(TerrainColorMode.Smooth,new Vector2(32,16),1,22);Render("seam-smooth");Dab(TerrainColorMode.Erase,new Vector2(32,16),1,22);Render("seam-erase");camera.transform.position=new Vector3(16,2,-4);camera.transform.LookAt(new Vector3(16,0,15));
                var layers=a.map.terrainData.terrainLayers.ToList();for(int i=0;i<2;i++){var layer=Object.Instantiate(layers[i]);AssetDatabase.CreateAsset(layer,folder+"/Extra"+i+".terrainlayer");layers.Add(layer);}a.map.terrainData.terrainLayers=layers.ToArray();var weights=new float[32,32,5];for(int y=0;y<32;y++)for(int x=0;x<32;x++)weights[y,x,4]=1;a.map.terrainData.SetAlphamaps(0,0,weights);a.GetComponent<Terrain>().basemapDistance=1000;
                Dab(TerrainColorMode.Erase,new Vector2(16,16),1,100);TerrainColorPainting.Activate(a,false);var addOriginal=Render("add-original");TerrainColorPainting.Activate(a,true);var addNeutral=Render("add-neutral");Assert.Less(Difference(addOriginal,addNeutral),.005);Dab(TerrainColorMode.Darken,new Vector2(16,16),1,100);var addDark=Render("add-dark");Assert.Greater(Difference(addNeutral,addDark),.015);
                Debug.Log($"COLOR_RENDER neutral difference={Difference(original,neutral):F6}; near dark/light={Difference(dark,bright):F6}; basemap dark/light={Difference(far,farDark):F6}");
                foreach(var shader in new[]{a.map.originalMaterial.shader,a.map.paintedMaterial.shader,Shader.Find("Hidden/Universal Render Pipeline/Terrain/Lit (Add Pass)"),Shader.Find("Hidden/Windrunner/Terrain/Color Add"),Shader.Find("Hidden/Windrunner/Terrain/Color Base")})
                {Assert.IsFalse(ShaderUtil.GetShaderMessages(shader).Any(m=>m.severity.ToString()=="Error"),shader.name);var flags=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;int code=(int)typeof(ShaderUtil).GetMethod("GetSRPBatcherCompatibilityCode",flags).Invoke(null,new object[]{shader,0});string reason=(string)typeof(ShaderUtil).GetMethod("GetSRPBatcherCompatibilityIssueReason",flags).Invoke(null,new object[]{shader,0,code});Debug.Log("COLOR_SRP "+shader.name+" code="+code+" reason="+reason);}
            }
            finally{RenderTexture.active=old;camera.targetTexture=null;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(image);}
        }
    }
}

