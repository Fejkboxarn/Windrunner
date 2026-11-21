#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Windrunner.Foliage
{
 // Command-line-only smoke capture; never attaches to normal gameplay or a serialized scene.
 public sealed class FoliageDemoCapture : MonoBehaviour
 {
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void StartCapture()
  {
   if(!Debug.isDebugBuild)return;
   bool demo=SceneManager.GetActiveScene().name=="FoliageRegions"&&Array.IndexOf(Environment.GetCommandLineArgs(),"-foliageSnapshot")>=0;
   bool zone=SceneManager.GetActiveScene().name=="World_Zone01"&&Array.IndexOf(Environment.GetCommandLineArgs(),"-zone01FoliageSnapshot")>=0;
   if(!demo&&!zone)return;
   new GameObject("Disposable foliage smoke capture").AddComponent<FoliageDemoCapture>();
  }
  IEnumerator Start()
  {
   for(int i=0;i<90;i++)yield return null;
   yield return new WaitForEndOfFrame();
   string path=Path.GetFullPath(Path.Combine(Application.dataPath,"..","FoliageSnapshot.png"));var camera=Camera.main;
   bool zone=SceneManager.GetActiveScene().name=="World_Zone01";
   if(zone){camera=new GameObject("Disposable Zone01 capture camera").AddComponent<Camera>();camera.enabled=false;camera.farClipPlane=2500;camera.transform.position=new Vector3(574,141,520);camera.transform.LookAt(new Vector3(560,136,540));}
   var previous=camera.targetTexture;var active=RenderTexture.active;
   var target=new RenderTexture(960,720,24);target.Create();var pixels=new Texture2D(960,720,TextureFormat.RGB24,false);
   try{camera.targetTexture=target;camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,960,720),0,0);pixels.Apply();File.WriteAllBytes(path,pixels.EncodeToPNG());}
   finally{camera.targetTexture=previous;RenderTexture.active=active;target.Release();Destroy(target);Destroy(pixels);}
   if(zone)Destroy(camera.gameObject);
   for(int i=0;i<15;i++)yield return null;
   Debug.Log("FOLIAGE_SMOKE_CAPTURE "+path);Application.Quit();
  }
 }
}
#endif
