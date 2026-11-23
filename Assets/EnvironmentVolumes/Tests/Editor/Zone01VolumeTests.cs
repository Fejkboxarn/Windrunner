using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using Windrunner.EnvironmentVolumes.Editor;
using Object=UnityEngine.Object;
namespace Windrunner.EnvironmentVolumes.Tests
{
 public class Zone01VolumeTests
 {
  [Test] public void NativeRegionsProfilesAndCameraBindings()
  {
   var scene=EditorSceneManager.OpenScene(Zone01Volumes.Scene);
   try {
    // Artists may disable regions and substitute compatible profiles. Validate the
    // retained authored objects and bindings, not the installer's original palette/counts.
    var vs=Object.FindObjectsByType<Volume>(FindObjectsInactive.Include);Assert.IsNotEmpty(vs);
    var local=vs.Where(v=>!v.isGlobal).ToArray();Assert.IsNotEmpty(local);Assert.IsTrue(vs.Any(v=>v.isGlobal&&v.isActiveAndEnabled));
    foreach(var v in vs){Assert.IsNotNull(v.sharedProfile,v.name);Assert.That(v.weight,Is.InRange(0f,1f));Assert.GreaterOrEqual(v.blendDistance,0);Assert.IsTrue(float.IsFinite(v.priority));Assert.IsTrue(v.sharedProfile.components.All(c=>c));}
    foreach(var v in local){Assert.AreEqual(0,v.gameObject.layer);Assert.IsTrue(v.GetComponent<BoxCollider>().isTrigger);Assert.AreEqual("EnvironmentVolumes",v.transform.parent.name);}
    Debug.Log("AUTHORED_VOLUMES: "+string.Join("; ",vs.Select(v=>v.name+" active="+v.isActiveAndEnabled+" profile="+AssetDatabase.GetAssetPath(v.sharedProfile))));
    foreach(var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)){var d=c.GetUniversalAdditionalCameraData();Assert.IsTrue(d.renderPostProcessing,c.name);Assert.AreEqual(1,d.volumeLayerMask.value);Assert.IsNull(d.volumeTrigger);}
    foreach(var root in scene.GetRootGameObjects())foreach(var c in root.GetComponentsInChildren<Component>(true)){Assert.IsNotNull(c);using(var so=new SerializedObject(c)){var p=so.GetIterator();while(p.Next(true))if(p.propertyType==SerializedPropertyType.ObjectReference&&p.objectReferenceEntityIdValue!=default)Assert.IsNotNull(p.objectReferenceValue,c.name+" "+p.propertyPath);}}
   } finally{EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
  }
  [Test] public void NativeBlendingCameraOffsetsAndFastTraversal()
  {
   // Native blending is tested with disposable deterministic profiles, independently
   // of the user's authored Summer/Glacier profiles and enabled/disabled regions.
   EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   var fallback=ScriptableObject.CreateInstance<VolumeProfile>();var authored=ScriptableObject.CreateInstance<VolumeProfile>();
   fallback.Add<ColorAdjustments>(true);fallback.Add<WhiteBalance>(true);
   var colors=authored.Add<ColorAdjustments>(true);colors.postExposure.value=-.15f;colors.saturation.value=-6;
   authored.Add<WhiteBalance>(true).temperature.value=-6;
   var global=new GameObject("Disposable fallback").AddComponent<Volume>();global.isGlobal=true;global.priority=-100;global.sharedProfile=fallback;
   var regionalObject=new GameObject("Volume_ShelteredValley");regionalObject.SetActive(false);
   var bounds=regionalObject.AddComponent<BoxCollider>();bounds.isTrigger=true;bounds.size=Vector3.one*100;
   var regional=regionalObject.AddComponent<Volume>();regional.isGlobal=false;regional.priority=10;regional.blendDistance=140;regional.sharedProfile=authored;regionalObject.SetActive(true);Physics.SyncTransforms();
   var centers=new[]{Vector3.zero};
   var probe=new GameObject("Disposable volume probe");var init=probe.AddComponent<Camera>();init.enabled=false;var initTarget=new RenderTexture(16,16,0);init.targetTexture=initTarget;init.Render();init.targetTexture=null;initTarget.Release();Object.DestroyImmediate(initTarget);Object.DestroyImmediate(init);var stack=VolumeManager.instance.CreateStack();
   try {
    Action<Vector3> sample=p=>{probe.transform.position=p;VolumeManager.instance.Update(stack,probe.transform,1);};
    sample(new Vector3(-700,200,-500));Assert.That(stack.GetComponent<ColorAdjustments>().postExposure.value,Is.EqualTo(0).Within(.0001));Assert.That(stack.GetComponent<WhiteBalance>().temperature.value,Is.EqualTo(0).Within(.0001));
    foreach(var p in centers){sample(p);Assert.IsFalse(stack.GetComponent<DepthOfField>().IsActive());Assert.IsFalse(stack.GetComponent<MotionBlur>().IsActive());Assert.IsFalse(stack.GetComponent<ChromaticAberration>().IsActive());}
    foreach(float speed in new[]{7.5f,15f,40f,80f}){
     float previous=0,previousTemp=0;bool first=true;for(float x=-360;x<=400;x+=speed/60){sample(new Vector3(x,35,85));float exposure=stack.GetComponent<ColorAdjustments>().postExposure.value,temp=stack.GetComponent<WhiteBalance>().temperature.value;if(!first){Assert.Less(Mathf.Abs(exposure-previous),.004,"Exposure step at "+speed);Assert.Less(Mathf.Abs(temp-previousTemp),.3,"Temperature step at "+speed);}previous=exposure;previousTemp=temp;first=false;}
    }
    // Third-person orbit, leading/trailing camera, and vertical cliff separation use native camera position.
    foreach(var p in centers)for(int angle=0;angle<360;angle+=30){sample(p+Quaternion.Euler(0,angle,0)*new Vector3(0,12,20));float a=stack.GetComponent<ColorAdjustments>().postExposure.value;sample(p);Assert.Less(Mathf.Abs(a-stack.GetComponent<ColorAdjustments>().postExposure.value),.02);}
    foreach(var volume in Object.FindObjectsByType<Volume>().Where(v=>!v.isGlobal)){var box=volume.GetComponent<BoxCollider>();foreach(float sign in new[]{-1f,1f})foreach(float offset in new[]{-20f,0f,20f}){var boundary=volume.transform.position+Vector3.right*sign*(box.size.x*.5f+volume.blendDistance);sample(boundary);float t=stack.GetComponent<WhiteBalance>().temperature.value;sample(boundary+Vector3.right*offset+Vector3.up*12);Assert.Less(Mathf.Abs(t-stack.GetComponent<WhiteBalance>().temperature.value),2.1f,"Leading/trailing camera at "+volume.name);}}
    var valley=Object.FindObjectsByType<Volume>().Single(v=>v.name=="Volume_ShelteredValley");sample(valley.transform.position);Assert.That(stack.GetComponent<ColorAdjustments>().saturation.value,Is.EqualTo(-6).Within(.001));valley.enabled=false;sample(valley.transform.position);Assert.Greater(stack.GetComponent<ColorAdjustments>().saturation.value,-6);valley.enabled=true;
   } finally{VolumeManager.instance.DestroyStack(stack);Object.DestroyImmediate(probe);Object.DestroyImmediate(fallback);Object.DestroyImmediate(authored);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
  }
  static Color32[] Shot(Camera c,string path){c.Render();var old=RenderTexture.active;RenderTexture.active=c.targetTexture;var t=new Texture2D(960,720,TextureFormat.RGB24,false);try{t.ReadPixels(new Rect(0,0,960,720),0,0);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());return t.GetPixels32();}finally{RenderTexture.active=old;Object.DestroyImmediate(t);}}
  static double Delta(Color32[] a,Color32[] b)=>a.Zip(b,(x,y)=>(Math.Abs(x.r-y.r)+Math.Abs(x.g-y.g)+Math.Abs(x.b-y.b))/765d).Average();
  [UnityTest] public IEnumerator RenderRegionalFallbackAndDisabledComparisons()
  {
   EditorSceneManager.OpenScene(Zone01Volumes.Scene);Directory.CreateDirectory("Logs/Zone01Volumes/Rendered");var camera=new GameObject("Disposable atmosphere capture").AddComponent<Camera>();camera.enabled=false;camera.farClipPlane=2500;camera.fieldOfView=55;var d=camera.GetUniversalAdditionalCameraData();d.renderPostProcessing=true;d.volumeLayerMask=1;var rt=new RenderTexture(960,720,24);rt.Create();camera.targetTexture=rt;
   try {
    var terrain=Object.FindAnyObjectByType<Terrain>();var local=Object.FindObjectsByType<Volume>().Where(v=>!v.isGlobal).ToArray();var points=Zone01Volumes.Centers.Concat(new[]{new Vector3(40,35,85),new Vector3(100,35,85),new Vector3(-700,200,-500)}).ToArray();var results=new System.Collections.Generic.List<string>();
    for(int i=0;i<points.Length;i++){
     var p=i==2?new Vector3(560,0,540):points[i];p.y=terrain.SampleHeight(p)+terrain.transform.position.y;camera.transform.position=p+new Vector3(14,9,-20);camera.transform.LookAt(p+Vector3.up*3);var label=i<5?Zone01Volumes.Names[i]:"TransitionOrFallback"+i;
     for(int warm=0;warm<4;warm++){camera.Render();yield return null;}
     d.renderPostProcessing=false;var off=Shot(camera,"Logs/Zone01Volumes/Rendered/"+label+"-off.png");d.renderPostProcessing=true;
     foreach(var v in local)v.enabled=false;var baseline=Shot(camera,"Logs/Zone01Volumes/Rendered/"+label+"-fallback.png");foreach(var v in local)v.enabled=true;var regional=Shot(camera,"Logs/Zone01Volumes/Rendered/"+label+"-regional.png");
     double effect=Delta(off,regional),region=Delta(baseline,regional);Assert.Greater(effect,.001,"Postprocessing inactive "+label);if(i<5)Assert.Greater(region,.00001,"Local profile inactive "+label);Assert.Less(regional.Count(c=>c.r>220&&c.b>220&&c.g<40),20);results.Add(label+" postprocessDelta="+effect+" regionalDelta="+region);
    } File.WriteAllLines("Logs/Zone01Volumes/Rendered/results.txt",results);
   }finally{camera.targetTexture=null;rt.Release();Object.DestroyImmediate(rt);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
  }
 }
}
