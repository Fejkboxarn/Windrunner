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
 public class FoliageParityTests
 {
  [UnityTest] public IEnumerator OriginalFallbackAndSustainedRegionalMotion()
  {
   var setup=EditorSceneManager.GetSceneManagerSetup();var originalShaders=new Dictionary<Material,Shader>();RenderTexture rt=null;FoliageEnvironmentProfile profile=null;
   try
   {
    EditorSceneManager.OpenScene(FoliageDemo.ScenePath);var env=Object.FindFirstObjectByType<FoliageEnvironment>();env.RefreshControllers();env.globalController.GetType().GetField("WindStrength").SetValue(env.globalController,0f);
    var camera=Object.FindFirstObjectByType<Camera>();rt=new RenderTexture(960,720,24);rt.Create();camera.targetTexture=rt;camera.transform.position=new Vector3(30,6,3);camera.transform.LookAt(new Vector3(30,4,30));
    env.preview=false;env.Publish();
    for(int i=0;i<8;i++){EditorApplication.QueuePlayerLoopUpdate();camera.Render();yield return null;}
    var regional=FoliageRenderTests.Capture(camera,"fallback-regional");
    foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{FoliageDemo.Folder}))
    {
     var material=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));if(!material.shader.name.StartsWith("Windrunner/Environment/Regional"))continue;
     originalShaders.Add(material,material.shader);var name=Path.GetFileName(AssetDatabase.GetAssetPath(material.shader));material.shader=AssetDatabase.LoadAssetAtPath<Shader>((name=="TF_TreeBark.shader"?"Assets/WindrunnerCompatibility/TriForge/Shaders/":"Assets/TriForge Assets/Fantasy Worlds - Common Files/Shaders/")+name);
    }
    camera.Render();var original=FoliageRenderTests.Capture(camera,"fallback-original");var difference=FoliageRenderTests.Delta(original,regional);File.WriteAllText("Logs/FoliageRegions/parity.txt","Static original/global fallback RGB difference="+difference);Assert.Less(difference,.001);
    foreach(var kv in originalShaders)kv.Key.shader=kv.Value;
    var volumes=Object.FindObjectsByType<FoliageEnvironmentVolume>();foreach(var v in volumes)v.enabled=false;
    var selected=volumes[0];profile=ScriptableObject.CreateInstance<FoliageEnvironmentProfile>();profile.overrides=FoliageOverrides.Strength|FoliageOverrides.Direction;profile.windStrength=1.2f;
    selected.profile=profile;selected.transform.position=new Vector3(32,0,32);selected.size=new Vector3(150,100,150);selected.shape=FoliageVolumeShape.Box;selected.enabled=true;env.preview=true;env.Publish();
    var start=FoliageRenderTests.Capture(camera,"wind-start");double until=UnityEditor.EditorApplication.timeSinceStartup+3;
    while(UnityEditor.EditorApplication.timeSinceStartup<until){EditorApplication.QueuePlayerLoopUpdate();env.Publish();camera.Render();yield return null;}
    var end=FoliageRenderTests.Capture(camera,"wind-after-three-seconds");difference=FoliageRenderTests.Delta(start,end);File.AppendAllText("Logs/FoliageRegions/parity.txt","\nSustained wind image difference="+difference);Assert.Greater(difference,.0001);
    selected.enabled=false;env.Publish();Assert.Zero(env.ActiveCount);var disabled=FoliageRenderTests.Capture(camera,"wind-disabled");Assert.Less(FoliageRenderTests.Delta(disabled,regional),.001);
    selected.enabled=true;selected.transform.position=Vector3.one*10000;env.Publish();var outside=FoliageRenderTests.Capture(camera,"wind-moved-away");Assert.Less(FoliageRenderTests.Delta(outside,regional),.001);
   }
   finally
   {
    foreach(var kv in originalShaders)if(kv.Key)kv.Key.shader=kv.Value;
    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);if(profile)Object.DestroyImmediate(profile);if(rt){rt.Release();Object.DestroyImmediate(rt);}
    if(setup.Any(s=>s.isLoaded&&s.isActive))EditorSceneManager.RestoreSceneManagerSetup(setup);
   }
  }
 }
}
