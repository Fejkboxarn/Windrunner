using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Windrunner.Foliage.Editor;
using Object=UnityEngine.Object;
namespace Windrunner.Foliage.Tests
{
 public class FoliagePerformanceTests
 {
  [UnityTest] public IEnumerator CompareOriginalAndRegionalSubmissionCost()
  {
   var setup=EditorSceneManager.GetSceneManagerSetup();var originals=new Dictionary<Material,Shader>();TerrainData data=null;RenderTexture rt=null;
   try
   {
    EditorSceneManager.OpenScene(FoliageDemo.ScenePath);
    var camera=Object.FindFirstObjectByType<Camera>();rt=new RenderTexture(960,720,24);rt.Create();camera.targetTexture=rt;camera.transform.position=new Vector3(32,12,-6);camera.transform.LookAt(new Vector3(32,0,30));
    var terrain=Object.FindFirstObjectByType<Terrain>();data=Object.Instantiate(terrain.terrainData);terrain.terrainData=data;
    var trees=data.treeInstances;data.treeInstances=Enumerable.Range(0,240).Select(i=>{var t=trees[i%trees.Length];t.position=new Vector3(((i%20)*3+2)/64f,0,((i/20)*3+25)/64f);return t;}).ToArray();
    var density=data.GetDetailLayer(0,0,64,64,0);for(int y=0;y<64;y++)for(int x=0;x<64;x++)density[y,x]*=8;data.SetDetailLayer(0,0,0,density);
    var env=Object.FindFirstObjectByType<FoliageEnvironment>();env.RefreshControllers();
    foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{FoliageDemo.Folder}))
    {var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));if(m.shader.name.StartsWith("Windrunner/Environment/Regional"))originals.Add(m,m.shader);}
    var results=new List<string>{"Editor main-thread Camera.Render + Publish, 960x720; 240 terrain trees, 3096 painted detail instances, 9 placed prefabs. No ReadPixels in timings; not a GPU/frame-time measurement."};
    long calibration=GC.GetAllocatedBytesForCurrentThread();var allocationProbe=new byte[8192];GC.KeepAlive(allocationProbe);bool allocationsSupported=GC.GetAllocatedBytesForCurrentThread()-calibration>=8192;results.Add("Allocation counter calibrated="+allocationsSupported+"; unsupported counters are not reported as zero allocation.");
    foreach(var mode in new[]{"original-global","regional-zero","regional-three","regional-eight"})
    {
     foreach(var kv in originals)
     {
      string name=Path.GetFileName(AssetDatabase.GetAssetPath(kv.Value));string root=name=="TF_TreeBark.shader"?"Assets/WindrunnerCompatibility/TriForge/Shaders/":"Assets/TriForge Assets/Fantasy Worlds - Common Files/Shaders/";
      kv.Key.shader=mode=="original-global"?AssetDatabase.LoadAssetAtPath<Shader>(root+name):kv.Value;
     }
     env.preview=mode=="regional-three"||mode=="regional-eight";
     if(mode=="regional-eight")for(int i=0;i<5;i++){var v=new GameObject("Benchmark extra region").AddComponent<FoliageEnvironmentVolume>();v.profile=Object.FindFirstObjectByType<FoliageEnvironmentVolume>().profile;v.order=100+i;v.priority=100+i;v.transform.position=new Vector3(i*10,0,35);}
     terrain.terrainData.RefreshPrototypes();
     for(int i=0;i<20;i++){env.Publish();camera.Render();yield return null;}
     var times=new double[90];var allocations=new long[90];
     for(int i=0;i<90;i++)
     {
      long bytes=GC.GetAllocatedBytesForCurrentThread(),start=System.Diagnostics.Stopwatch.GetTimestamp();env.Publish();camera.Render();
      times[i]=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000d/System.Diagnostics.Stopwatch.Frequency;allocations[i]=GC.GetAllocatedBytesForCurrentThread()-bytes;yield return null;
     }
     Array.Sort(times);Array.Sort(allocations);results.Add(mode+" medianMs="+times[45].ToString("F4",System.Globalization.CultureInfo.InvariantCulture)+" p95Ms="+times[85].ToString("F4",System.Globalization.CultureInfo.InvariantCulture)+" medianMainThreadBytes="+(allocationsSupported?allocations[45].ToString():"unsupported"));File.WriteAllLines("Logs/FoliageRegions/performance.txt",results);
    }
   }
   finally
   {
    foreach(var kv in originals)if(kv.Key)kv.Key.shader=kv.Value;
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);if(data)Object.DestroyImmediate(data);if(rt){rt.Release();Object.DestroyImmediate(rt);}
    if(setup.Any(s=>s.isLoaded&&s.isActive))EditorSceneManager.RestoreSceneManagerSetup(setup);
   }
  }
 }
}
