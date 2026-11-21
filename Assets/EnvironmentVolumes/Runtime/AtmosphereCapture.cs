#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
namespace Windrunner.EnvironmentVolumes
{
 // Explicit development-player flag only; no component is serialized or created in ordinary gameplay.
 public sealed class AtmosphereCapture:MonoBehaviour
 {
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin(){if(Debug.isDebugBuild&&SceneManager.GetActiveScene().name=="World_Zone01"&&Array.IndexOf(Environment.GetCommandLineArgs(),"-atmosphereCapture")>=0)new GameObject("Disposable atmosphere validation").AddComponent<AtmosphereCapture>();}
  Color32[] Shot(Camera c,string path){c.Render();var previous=RenderTexture.active;RenderTexture.active=c.targetTexture;var t=new Texture2D(960,720,TextureFormat.RGB24,false);try{t.ReadPixels(new Rect(0,0,960,720),0,0);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());return t.GetPixels32();}finally{RenderTexture.active=previous;Destroy(t);}}
  IEnumerator Start(){for(int i=0;i<90;i++)yield return null;string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","AtmosphereCaptures"));Directory.CreateDirectory(folder);var c=new GameObject("Disposable capture camera").AddComponent<Camera>();c.enabled=false;c.farClipPlane=2500;c.fieldOfView=55;var data=c.GetUniversalAdditionalCameraData();data.renderPostProcessing=true;data.volumeLayerMask=1;var target=new RenderTexture(960,720,24);target.Create();c.targetTexture=target;bool passed=true;
   try{var points=new[]{new Vector3(-60,0,0),new Vector3(170,0,100),new Vector3(560,0,540),new Vector3(680,0,700),new Vector3(-130,0,-95),new Vector3(-700,0,-500)};var labels=new[]{"Woodland","Grasslands","Highlands","Coastal","ShelteredValley","Outside"};var terrain=FindAnyObjectByType<Terrain>();var local=FindObjectsByType<Volume>().Where(v=>!v.isGlobal).ToArray();
    for(int i=0;i<points.Length;i++){var p=points[i];p.y=terrain.SampleHeight(p)+terrain.transform.position.y;c.transform.position=p+new Vector3(14,9,-20);c.transform.LookAt(p+Vector3.up*3);for(int warm=0;warm<3;warm++){c.Render();yield return null;}
     foreach(var v in local)v.enabled=false;var a=Shot(c,folder+"/"+labels[i]+"-fallback.png");foreach(var v in local)v.enabled=true;var b=Shot(c,folder+"/"+labels[i]+"-regional.png");data.renderPostProcessing=false;var off=Shot(c,folder+"/"+labels[i]+"-off.png");data.renderPostProcessing=true;
     double diff=a.Zip(b,(x,y)=>(Math.Abs(x.r-y.r)+Math.Abs(x.g-y.g)+Math.Abs(x.b-y.b))/765d).Average();double pp=off.Zip(b,(x,y)=>(Math.Abs(x.r-y.r)+Math.Abs(x.g-y.g)+Math.Abs(x.b-y.b))/765d).Average();passed&=pp>.001&&(i==5?diff<.00001:diff>.00001);Debug.Log("ATMOSPHERE_RESULT "+labels[i]+" regionalDelta="+diff+" postprocessDelta="+pp);
    }
    var stack=VolumeManager.instance.CreateStack();try{foreach(float speed in new[]{7.5f,40f,80f}){float previousExposure=0,previousTemperature=0,maxExposureStep=0,maxTemperatureStep=0;for(int frame=0;frame<=60;frame++){var point=new Vector3(-334+speed*frame/60,0,85);point.y=terrain.SampleHeight(point)+terrain.transform.position.y+9;c.transform.position=point;c.transform.LookAt(point+Vector3.forward*100);VolumeManager.instance.Update(stack,c.transform,1);float ev=stack.GetComponent<ColorAdjustments>().postExposure.value,temp=stack.GetComponent<WhiteBalance>().temperature.value;if(frame>0){maxExposureStep=Mathf.Max(maxExposureStep,Mathf.Abs(ev-previousExposure));maxTemperatureStep=Mathf.Max(maxTemperatureStep,Mathf.Abs(temp-previousTemperature));}previousExposure=ev;previousTemperature=temp;c.Render();if(frame%30==0)Shot(c,folder+"/Sweep-"+speed+"-"+frame+".png");yield return null;}passed&=maxExposureStep<.004f&&maxTemperatureStep<.3f;Debug.Log("ATMOSPHERE_SWEEP simulated60HzSpeed="+speed+" maxExposureStep="+maxExposureStep+" maxTemperatureStep="+maxTemperatureStep);}}finally{VolumeManager.instance.DestroyStack(stack);}
   }finally{c.targetTexture=null;target.Release();Destroy(target);Destroy(c.gameObject);}Debug.Log("ATMOSPHERE_CAPTURE_PASSED="+passed);Application.Quit(passed?0:2);
  }
 }
}
#endif
