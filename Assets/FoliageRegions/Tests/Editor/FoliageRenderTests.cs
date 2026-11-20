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
 public class FoliageRenderTests
 {
  const string Output="Logs/FoliageRegions";
  internal static Color32[] Capture(Camera c,string name)
  {
   c.Render();var old=RenderTexture.active;RenderTexture.active=c.targetTexture;var t=new Texture2D(960,720,TextureFormat.RGB24,false);
   try{t.ReadPixels(new Rect(0,0,960,720),0,0);t.Apply();File.WriteAllBytes(Output+"/"+name+".png",t.EncodeToPNG());return t.GetPixels32();}
   finally{RenderTexture.active=old;Object.DestroyImmediate(t);}
  }
  internal static double Delta(Color32[] a,Color32[] b)=>a.Zip(b,(x,y)=>(Math.Abs(x.r-y.r)+Math.Abs(x.g-y.g)+Math.Abs(x.b-y.b))/765d).Average();
  [UnityTest] public IEnumerator RegionalShadersRenderTerrainAndPrefabs()
  {
   var setup=EditorSceneManager.GetSceneManagerSetup();var old=QualitySettings.renderPipeline;var async=ShaderUtil.allowAsyncCompilation;
   var pipe=Object.Instantiate((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline);pipe.hideFlags=HideFlags.HideAndDontSave;RenderTexture rt=null;
   try
   {
    EditorSceneManager.OpenScene(FoliageDemo.ScenePath);Directory.CreateDirectory(Output);ShaderUtil.allowAsyncCompilation=false;
    pipe.hideFlags=HideFlags.HideAndDontSave;pipe.useSRPBatcher=true;pipe.gpuResidentDrawerMode=GPUResidentDrawerMode.Disabled;QualitySettings.renderPipeline=pipe;
    var camera=Object.FindFirstObjectByType<Camera>();rt=new RenderTexture(960,720,24);rt.Create();camera.targetTexture=rt;
    var env=Object.FindFirstObjectByType<FoliageEnvironment>();env.RefreshControllers();
    var volumes=Object.FindObjectsByType<FoliageEnvironmentVolume>();
    var terrain=Object.FindFirstObjectByType<Terrain>();var placed=Object.FindObjectsByType<MeshRenderer>();
    var records=new List<string>();
    Debug.Log("DETAIL_AUDIT "+JsonUtility.ToJson(terrain.terrainData.detailPrototypes[0])+" mode="+terrain.terrainData.detailScatterMode+" mapSum="+terrain.terrainData.GetDetailLayer(0,0,64,64,0).Cast<int>().Sum());
    var instances=terrain.terrainData.ComputeDetailInstanceTransforms(0,0,0,1,out var detailBounds);Debug.Log("DETAIL_TRANSFORMS "+instances.Length+" "+detailBounds);
    foreach(var mode in new[]{GPUResidentDrawerMode.Disabled,GPUResidentDrawerMode.InstancedDrawing})
    {
     pipe.gpuResidentDrawerMode=mode;typeof(GPUResidentDrawer).GetMethod("Reinitialize",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
     for(int i=0;i<8;i++){EditorApplication.QueuePlayerLoopUpdate();camera.Render();yield return null;}
     Assert.That(GraphicsSettings.currentRenderPipeline,Is.SameAs(pipe));
     Assert.That((bool)typeof(GPUResidentDrawer).GetMethod("IsInitialized",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null),Is.EqualTo(mode==GPUResidentDrawerMode.InstancedDrawing));
     foreach(var category in new[]{"prefabs","terrain-trees","terrain-details","combined"})
     {
      camera.transform.position=category=="terrain-details"?new Vector3(32,8,-2):new Vector3(32,30,-20);camera.transform.LookAt(category=="terrain-details"?new Vector3(32,0,18):new Vector3(32,3,28));
      foreach(var r in placed)r.enabled=category=="prefabs"||category=="combined";
      terrain.treeDistance=category=="terrain-trees"||category=="combined"?200:0;
      terrain.detailObjectDensity=category=="terrain-details"||category=="combined"?1:0;
      for(int warm=0;warm<8;warm++){EditorApplication.QueuePlayerLoopUpdate();camera.Render();yield return null;}
      env.preview=false;env.Publish();camera.Render();var baseline=Capture(camera,category+"-"+mode+"-global");
      env.preview=true;env.Publish();Assert.That(env.ActiveCount,Is.EqualTo(3));camera.Render();var regional=Capture(camera,category+"-"+mode+"-regional");
      var delta=Delta(baseline,regional);records.Add(category+" "+mode+" image difference="+delta.ToString("R",System.Globalization.CultureInfo.InvariantCulture));
      File.WriteAllLines(Output+"/render-findings.txt",records);
      Assert.That(regional.Count(c=>c.r>220&&c.b>220&&c.g<40),Is.Zero,"Pink pixels");Assert.That(delta,Is.GreaterThan(.00001),category+" did not respond to regional settings");
     }
    }
    foreach(var path in new[]{"TF_TreeBark.shader","TF_TreeLeaf.shader","TF_FWGrass.shader"})
    {
     var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/FoliageRegions/Shaders/"+path);
     Assert.That(ShaderUtil.GetShaderMessages(shader).Any(m=>m.severity.ToString()=="Error"),Is.False,path);
     var method=typeof(ShaderUtil).GetMethod("GetSRPBatcherCompatibilityCode",BindingFlags.Static|BindingFlags.NonPublic);
     Assert.That((int)method.Invoke(null,new object[]{shader,0}),Is.Zero,path);
    }
    // No saved terrain, scene, profile or renderer modifications: restore from disk below.
   }
   finally
   {
    QualitySettings.renderPipeline=old;ShaderUtil.allowAsyncCompilation=async;
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    if(rt){rt.Release();Object.DestroyImmediate(rt);}Object.DestroyImmediate(pipe);
    if(setup.Any(s=>s.isLoaded&&s.isActive))EditorSceneManager.RestoreSceneManagerSetup(setup);
   }
  }
 }
}
