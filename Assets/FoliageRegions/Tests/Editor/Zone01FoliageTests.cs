using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using Windrunner.Foliage.Editor;
using Object=UnityEngine.Object;
namespace Windrunner.Foliage.Tests
{
 public class Zone01FoliageTests
 {
  [Test] public void ProductionTerrainContentAndMappingsSurviveReload()
  {
   var record=JsonUtility.FromJson<Zone01FoliageMigration.Record>(File.ReadAllText(Zone01FoliageMigration.ManifestPath));Assert.IsTrue(record.productionReloadPassed);var setup=EditorSceneManager.GetSceneManagerSetup();
   // The migration manifest is historical; subsequent legitimate sculpting/painting
   // must survive reload, rather than match the terrain from the original migration.
   var current=record.terrain.Select(p=>Zone01FoliageMigration.Snapshot(AssetDatabase.LoadAssetAtPath<TerrainData>(p.path))).ToArray();
   try
   {
    var scene=EditorSceneManager.OpenScene(Zone01FoliageIntegration.ScenePath);var volumes=Object.FindObjectsByType<FoliageEnvironmentVolume>();Assert.AreEqual(5,volumes.Length);CollectionAssert.AreEquivalent(Zone01FoliageMigration.Names,volumes.Select(v=>v.name));Assert.AreEqual(5,volumes.Select(v=>v.profile).Distinct().Count());
    foreach(var v in volumes){Assert.IsTrue(v.isActiveAndEnabled);Assert.IsNotNull(v.profile);Assert.AreEqual("FoliageWind",v.transform.parent.name);Assert.AreEqual("Environment",v.transform.parent.parent.name);Assert.AreEqual(0,v.profile.tintStrength);}
    var owner=Object.FindObjectsByType<FoliageEnvironment>().Single();Assert.IsNotNull(owner.globalController);owner.RefreshControllers();owner.Publish();Assert.AreEqual(5,owner.ActiveCount);
    Assert.AreEqual(0,FoliageWindWindow.Influences(new Vector3(-700,250,-500)).Length);Assert.AreEqual("Wind_ShelteredValley_01",FoliageWindWindow.Influences(new Vector3(-130,30,-95)).Last().name);
    foreach(var proof in current)Zone01FoliageMigration.AssertPreserved(proof,Zone01FoliageMigration.Snapshot(AssetDatabase.LoadAssetAtPath<TerrainData>(proof.path)));
    foreach(var link in record.prefabs)
    {
     var source=AssetDatabase.LoadAssetAtPath<GameObject>(link.source);var target=AssetDatabase.LoadAssetAtPath<GameObject>(link.target);Assert.IsNotNull(target);
     var a=source.GetComponentsInChildren<MeshFilter>(true);var b=target.GetComponentsInChildren<MeshFilter>(true);Assert.AreEqual(a.Length,b.Length);for(int i=0;i<a.Length;i++){Assert.AreSame(a[i].sharedMesh,b[i].sharedMesh);Assert.AreEqual(a[i].transform.localPosition,b[i].transform.localPosition);Assert.AreEqual(a[i].transform.localScale,b[i].transform.localScale);Assert.AreEqual(a[i].transform.localRotation,b[i].transform.localRotation);}
    }
    scene=EditorSceneManager.OpenScene(Zone01FoliageIntegration.ScenePath);
    foreach(var proof in current)Zone01FoliageMigration.AssertPreserved(proof,Zone01FoliageMigration.Snapshot(AssetDatabase.LoadAssetAtPath<TerrainData>(proof.path)));
    foreach(var root in scene.GetRootGameObjects())foreach(var component in root.GetComponentsInChildren<Component>(true))
    {Assert.IsNotNull(component);using(var serialized=new SerializedObject(component)){var p=serialized.GetIterator();while(p.Next(true))if(p.propertyType==SerializedPropertyType.ObjectReference&&p.objectReferenceEntityIdValue!=default)Assert.IsNotNull(p.objectReferenceValue,component.name+" "+p.propertyPath);}}
   }
   finally{if(setup.Any(s=>s.isLoaded&&s.isActive))EditorSceneManager.RestoreSceneManagerSetup(setup);else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
  }
  static Color32[] Capture(Camera camera,string file)
  {
   camera.Render();var old=RenderTexture.active;RenderTexture.active=camera.targetTexture;var texture=new Texture2D(960,720,TextureFormat.RGB24,false);
   try{texture.ReadPixels(new Rect(0,0,960,720),0,0);texture.Apply();File.WriteAllBytes(file,texture.EncodeToPNG());return texture.GetPixels32();}
   finally{RenderTexture.active=old;Object.DestroyImmediate(texture);}
  }
  static double Delta(Color32[] a,Color32[] b)=>a.Zip(b,(x,y)=>(Math.Abs(x.r-y.r)+Math.Abs(x.g-y.g)+Math.Abs(x.b-y.b))/765d).Average();
  [UnityTest] public IEnumerator RenderSevenLocationsAndSustainedMotionWithDrawer()
  {
   string output="Logs/Zone01Foliage/Rendered";Directory.CreateDirectory(output);var setup=EditorSceneManager.GetSceneManagerSetup();var original=QualitySettings.renderPipeline;var async=ShaderUtil.allowAsyncCompilation;var pipe=Object.Instantiate((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline);pipe.hideFlags=HideFlags.HideAndDontSave;RenderTexture rt=null;var samples=new List<GameObject>();
   try
   {
    EditorSceneManager.OpenScene(Zone01FoliageIntegration.ScenePath);pipe.useSRPBatcher=true;pipe.gpuResidentDrawerMode=GPUResidentDrawerMode.InstancedDrawing;QualitySettings.renderPipeline=pipe;ShaderUtil.allowAsyncCompilation=false;
    var terrain=Terrain.activeTerrains.Single(t=>t.transform.position.x<0 && t.transform.position.z<0);var owner=Object.FindAnyObjectByType<FoliageEnvironment>();owner.RefreshControllers();var camera=new GameObject("Disposable regional capture camera").AddComponent<Camera>();camera.nearClipPlane=.1f;camera.farClipPlane=2500;camera.fieldOfView=55;camera.clearFlags=CameraClearFlags.Skybox;rt=new RenderTexture(960,720,24);rt.Create();camera.targetTexture=rt;camera.enabled=false;
    typeof(GPUResidentDrawer).GetMethod("Reinitialize",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
    var labels=new[]{"CalmWoodland","OpenGrassland","WindyHighlands","CoastalBreeze","ShelteredValley","OverlapBoundary","GlobalFallback"};
    var points=new[]{new Vector3(-40,0,20),new Vector3(140,0,100),new Vector3(560,0,540),new Vector3(720,0,740),new Vector3(-130,0,-95),new Vector3(80,0,85),new Vector3(-700,0,-500)};
    // Disposable probes must not depend on the artist's current terrain palette or slot order.
    GameObject Regional(string name)
    {
     var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FoliageRegions/Zone01/Prefabs/P_fwOF_"+name+" Regional.prefab");
     Assert.IsNotNull(prefab,name);
     return prefab;
    }
    var trees=new[]{Regional("Tree_L_1"),Regional("Tree_M_2")};
    var grassPrefab=Regional("Grass_M_1");
    var results=new List<string>();
    for(int shot=0;shot<points.Length;shot++)
    {
     foreach(var go in samples)Object.DestroyImmediate(go);samples.Clear();var point=points[shot];point.y=terrain.SampleHeight(point)+terrain.transform.position.y;
     // Disposable real-asset samples, kept out of the saved scene and TerrainData. Existing foliage remains visible.
     if(shot!=2)
     {
      for(int i=0;i<trees.Length;i++){var go=(GameObject)PrefabUtility.InstantiatePrefab(trees[i]);go.name="Disposable preview "+i;go.hideFlags=HideFlags.DontSave;go.transform.position=point+new Vector3(i*7-3,0,0);go.transform.position=new Vector3(go.transform.position.x,terrain.SampleHeight(go.transform.position)+terrain.transform.position.y,go.transform.position.z);samples.Add(go);}
      var grass=(GameObject)PrefabUtility.InstantiatePrefab(grassPrefab);grass.hideFlags=HideFlags.DontSave;grass.transform.position=point+Vector3.back*3;grass.transform.localScale*=4;samples.Add(grass);
     }
     camera.transform.position=point+new Vector3(14,9,-20);camera.transform.position=new Vector3(camera.transform.position.x,Mathf.Max(camera.transform.position.y,terrain.SampleHeight(camera.transform.position)+terrain.transform.position.y+3),camera.transform.position.z);camera.transform.LookAt(point+Vector3.up*5);
     owner.preview=false;owner.Publish();for(int frame=0;frame<6;frame++){camera.Render();yield return null;}
     Capture(camera,output+"/"+labels[shot]+"-global.png");owner.preview=true;owner.Publish();Assert.AreEqual(5,owner.ActiveCount);
     Color32[] first=null,last=null;
     for(int frame=0;frame<3;frame++)
     {double until=EditorApplication.timeSinceStartup+.75;while(EditorApplication.timeSinceStartup<until){EditorApplication.QueuePlayerLoopUpdate();owner.Publish();camera.Render();yield return null;}last=Capture(camera,output+"/"+labels[shot]+"-regional-"+frame+".png");if(first==null)first=last;Assert.Less(last.Count(c=>c.r>220&&c.b>220&&c.g<40),20,"Magenta pixels: "+labels[shot]);}
     // Isolate a real converted tree against a solid background: sky/water motion cannot satisfy this check.
     var probe=(GameObject)PrefabUtility.InstantiatePrefab(trees[0]);probe.hideFlags=HideFlags.DontSave;probe.transform.position=point;
     foreach(var child in probe.GetComponentsInChildren<Transform>(true))child.gameObject.layer=31;
     var savedMask=camera.cullingMask;var savedClear=camera.clearFlags;camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.15f,.18f);
     Color32[] isolatedStart=Capture(camera,output+"/"+labels[shot]+"-isolated-start.png");double windUntil=EditorApplication.timeSinceStartup+1.5;
     while(EditorApplication.timeSinceStartup<windUntil){EditorApplication.QueuePlayerLoopUpdate();owner.Publish();camera.Render();yield return null;}
     var isolatedEnd=Capture(camera,output+"/"+labels[shot]+"-isolated-end.png");double foliageDelta=Delta(isolatedStart,isolatedEnd);Assert.Greater(foliageDelta,.000001,"Isolated foliage did not move: "+labels[shot]);
     camera.cullingMask=savedMask;camera.clearFlags=savedClear;Object.DestroyImmediate(probe);
     var names=string.Join(",",FoliageWindWindow.Influences(point+Vector3.up*5).Select(v=>v.name));double delta=Delta(first,last);results.Add(labels[shot]+" point="+point+" influences="+names+" motionDelta="+delta.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+" isolatedFoliageDelta="+foliageDelta.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+" disposableSamples="+samples.Count);
     File.WriteAllLines(output+"/results.txt",results);Assert.Greater(delta,.000001,"No visible movement: "+labels[shot]);
     if(shot==2)
     {
      foreach(bool enabled in new[]{false,true}){owner.preview=enabled;var timings=new double[60];for(int n=0;n<70;n++){long start=System.Diagnostics.Stopwatch.GetTimestamp();owner.Publish();camera.Render();double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000d/System.Diagnostics.Stopwatch.Frequency;if(n>=10)timings[n-10]=ms;yield return null;}Array.Sort(timings);File.AppendAllText(output+"/cpu-submission.txt",(enabled?"five-regions":"global-only")+" medianMs="+timings[30]+" p95Ms="+timings[57]+"\n");}owner.preview=true;
     }
    }
    Assert.IsTrue((bool)typeof(GPUResidentDrawer).GetMethod("IsInitialized",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null));
    foreach(var shader in new[]{"TF_TreeBark","TF_TreeLeaf","TF_FWGrass"}.Select(n=>AssetDatabase.LoadAssetAtPath<Shader>("Assets/FoliageRegions/Shaders/"+n+".shader")))
    {Assert.IsFalse(ShaderUtil.GetShaderMessages(shader).Any(m=>m.severity.ToString()=="Error"),shader.name);Assert.AreEqual(0,(int)typeof(ShaderUtil).GetMethod("GetSRPBatcherCompatibilityCode",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{shader,0}));}
   }
   finally{QualitySettings.renderPipeline=original;ShaderUtil.allowAsyncCompilation=async;EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);if(rt){rt.Release();Object.DestroyImmediate(rt);}Object.DestroyImmediate(pipe);if(setup.Any(s=>s.isLoaded&&s.isActive))EditorSceneManager.RestoreSceneManagerSetup(setup);}
  }
 }
}
