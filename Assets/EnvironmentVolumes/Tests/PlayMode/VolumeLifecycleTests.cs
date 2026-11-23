#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Windrunner.EnvironmentVolumes.Tests
{
 public class VolumeLifecycleTests
 {
  [UnityTest] public IEnumerator ReloadCinematicOwnershipAndNativeStackRecovery()
  {
   int? authoredLocalCount=null;
   for(int repeat=0;repeat<2;repeat++){
    yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity",new LoadSceneParameters(LoadSceneMode.Single));for(int n=0;n<10;n++)yield return null;
    var local=Object.FindObjectsByType<Volume>().Where(v=>!v.isGlobal).ToArray();Assert.IsNotEmpty(local);authoredLocalCount??=local.Length;Assert.AreEqual(authoredLocalCount.Value,local.Length,"Reload preserves authored enabled regions");Assert.AreEqual(5,Shader.GetGlobalInt("WR_FoliageCount"));
    var camera=Object.FindObjectsByType<Camera>().Single(c=>c.name=="Airflow Camera");var cinematic=Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).Single(c=>c.name=="Clearing shot");
    Assert.IsTrue(camera.GetUniversalAdditionalCameraData().renderPostProcessing);Assert.IsTrue(cinematic.GetUniversalAdditionalCameraData().renderPostProcessing);
    var player=Object.FindObjectsByType<MonoBehaviour>().Single(c=>c.GetType().Name=="ProgressionCinematicPlayer");var lease=(IDisposable)player.GetType().GetMethod("Acquire").Invoke(player,null);
    try{yield return null;Assert.IsFalse(camera.enabled);Assert.IsTrue(cinematic.enabled);Assert.AreEqual(1,cinematic.GetUniversalAdditionalCameraData().volumeLayerMask.value);}finally{lease.Dispose();}
    Assert.IsTrue(camera.enabled);Assert.IsFalse(cinematic.enabled);
    var overlays=Object.FindObjectsByType<Canvas>().Where(c=>c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();Assert.Greater(overlays.Length,0);foreach(var canvas in overlays)Assert.IsNull(canvas.worldCamera,"Overlay HUD must remain after camera postprocessing");
    var probe=new GameObject("Disposable camera volume probe");var oldTarget=camera.targetTexture;var initTarget=new RenderTexture(16,16,24);camera.targetTexture=initTarget;camera.Render();camera.targetTexture=oldTarget;initTarget.Release();Object.Destroy(initTarget);var stack=VolumeManager.instance.CreateStack();
    try{
     probe.transform.position=new Vector3(-700,200,-500);VolumeManager.instance.Update(stack,probe.transform,1);float fallback=stack.GetComponent<WhiteBalance>().temperature.value;
     probe.transform.position=new Vector3(555,165,535);VolumeManager.instance.Update(stack,probe.transform,1);float authored=stack.GetComponent<WhiteBalance>().temperature.value;Assert.IsTrue(float.IsFinite(authored));
     foreach(var v in local)v.enabled=false;VolumeManager.instance.Update(stack,probe.transform,1);Assert.That(stack.GetComponent<WhiteBalance>().temperature.value,Is.EqualTo(fallback).Within(.0001));foreach(var v in local)v.enabled=true;VolumeManager.instance.Update(stack,probe.transform,1);Assert.That(stack.GetComponent<WhiteBalance>().temperature.value,Is.EqualTo(authored).Within(.0001),"Restoring regions restores the authored stack");
     var empty=SceneManager.CreateScene("Empty atmosphere reload "+repeat);Object.DontDestroyOnLoad(probe);SceneManager.SetActiveScene(empty);yield return SceneManager.UnloadSceneAsync("World_Zone01");yield return null;VolumeManager.instance.Update(stack,probe.transform,1);Assert.Zero(Object.FindObjectsByType<Volume>().Length);Assert.Zero(Shader.GetGlobalInt("WR_FoliageCount"));
    }finally{VolumeManager.instance.DestroyStack(stack);Object.Destroy(probe);}
   }
  }
 }
}
#endif
