using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;
namespace Windrunner.EnvironmentVolumes.Editor
{
 public static class Zone01Volumes
 {
  public const string Scene="Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity";
  public const string Folder="Assets/EnvironmentVolumes/Profiles";
  public static readonly string[] Names={"Woodland","Grasslands","Highlands","Coastal","ShelteredValley"};
  public static readonly Vector3[] Centers={new Vector3(-60,50,0),new Vector3(170,55,100),new Vector3(555,165,535),new Vector3(680,95,700),new Vector3(-130,45,-95)};
  public static void Audit()
  {
   var scene=EditorSceneManager.OpenScene(Scene);Directory.CreateDirectory("Logs/Zone01Volumes");
   using(var w=new StreamWriter("Logs/Zone01Volumes/baseline.txt"))
   {
    foreach(var r in scene.GetRootGameObjects())w.WriteLine("ROOT "+r.name+" children="+string.Join(",",r.transform.Cast<Transform>().Select(t=>t.name)));
    foreach(var v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include)){w.WriteLine("VOLUME "+v.name+" id="+GlobalObjectId.GetGlobalObjectIdSlow(v)+" active="+v.isActiveAndEnabled+" global="+v.isGlobal+" priority="+v.priority+" weight="+v.weight+" layer="+v.gameObject.layer+" profile="+AssetDatabase.GetAssetPath(v.sharedProfile));if(v.sharedProfile)foreach(var c in v.sharedProfile.components)w.WriteLine(EditorJsonUtility.ToJson(c));}
    foreach(var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)){w.WriteLine("CAMERA "+c.name+" active="+c.isActiveAndEnabled+" id="+GlobalObjectId.GetGlobalObjectIdSlow(c));if(c.TryGetComponent<UniversalAdditionalCameraData>(out var d))w.WriteLine(EditorJsonUtility.ToJson(d));}
    w.WriteLine("PIPELINE "+AssetDatabase.GetAssetPath(GraphicsSettings.currentRenderPipeline));
    w.WriteLine("FOG "+RenderSettings.fog+" "+RenderSettings.fogColor+" sky="+AssetDatabase.GetAssetPath(RenderSettings.skybox));
    foreach(var l in Object.FindObjectsByType<Light>())w.WriteLine("LIGHT "+l.name+" "+l.type+" "+l.intensity);
   }
  }
  static T Add<T>(VolumeProfile profile) where T:VolumeComponent {var c=profile.Add<T>(false);AssetDatabase.AddObjectToAsset(c,profile);return c;}
  static VolumeProfile Create(string name,float temperature,float contrast,float saturation,float exposure,float bloom,bool baseline=false)
  {
   var p=ScriptableObject.CreateInstance<VolumeProfile>();p.name=name;AssetDatabase.CreateAsset(p,Folder+"/"+name+".asset");
   var c=Add<ColorAdjustments>(p);c.postExposure.Override(exposure);c.contrast.Override(contrast);c.saturation.Override(saturation);
   var wb=Add<WhiteBalance>(p);wb.temperature.Override(temperature);wb.tint.Override(0);
   var b=Add<Bloom>(p);b.intensity.Override(bloom);b.threshold.Override(1.2f);b.scatter.Override(.5f);
   if(baseline){Add<Tonemapping>(p).mode.Override(TonemappingMode.ACES);Add<Vignette>(p).intensity.Override(0);Add<MotionBlur>(p).intensity.Override(0);Add<DepthOfField>(p).mode.Override(DepthOfFieldMode.Off);Add<ChromaticAberration>(p).intensity.Override(0);Add<LensDistortion>(p).intensity.Override(0);}
   EditorUtility.SetDirty(p);return p;
  }
  public static void Apply()
  {
   if(AssetDatabase.IsValidFolder(Folder))throw new InvalidOperationException("Profiles already exist; refusing to overwrite authored settings.");
   var scene=EditorSceneManager.OpenScene(Scene);var global=Object.FindObjectsByType<Volume>().Single(v=>v.isGlobal);AssetDatabase.CreateFolder("Assets/EnvironmentVolumes","Profiles");
   global.sharedProfile=Create("Zone01_GlobalFallback",0,0,0,0,.12f,true);global.priority=-100;global.weight=1;PrefabUtility.RecordPrefabInstancePropertyModifications(global);
   var root=scene.GetRootGameObjects().Single(g=>g.name=="WorldRoot");var parent=root.transform.Find("Environment");var group=new GameObject("EnvironmentVolumes");group.transform.SetParent(parent,false);
   float[] temp={4,1,-5,-3,1},contrast={3,7,10,4,-3},saturation={0,1,-4,0,-6},exposure={0,.03f,0,.02f,-.02f},bloom={.16f,.12f,.1f,.12f,.08f};
   Vector3[] sizes={new Vector3(320,180,340),new Vector3(260,180,320),new Vector3(210,220,210),new Vector3(240,200,220),new Vector3(130,160,130)};
   float[] blends={110,110,130,120,90};int[] priorities={10,20,30,35,50};
   for(int i=0;i<Names.Length;i++){var go=new GameObject("Volume_"+Names[i]);go.transform.SetParent(group.transform,false);go.transform.position=Centers[i];var collider=go.AddComponent<BoxCollider>();collider.isTrigger=true;collider.size=sizes[i];var v=go.AddComponent<Volume>();v.isGlobal=false;v.blendDistance=blends[i];v.priority=priorities[i];v.weight=1;v.sharedProfile=Create("Zone01_"+Names[i],temp[i],contrast[i],saturation[i],exposure[i],bloom[i]);}
   var cinematic=Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).Single(c=>c.name=="Clearing shot");var data=cinematic.GetUniversalAdditionalCameraData();data.renderPostProcessing=true;data.volumeLayerMask=1;data.volumeTrigger=null;EditorUtility.SetDirty(data);
   AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);Debug.Log("ZONE01_LOCAL_VOLUMES_APPLIED");
  }
  public static void BuildWindows()
  {
   string[] args=Environment.GetCommandLineArgs();int labelIndex=Array.IndexOf(args,"-atmosphereBuildLabel");string label=labelIndex>=0?args[labelIndex+1]:"Zone01Atmosphere";if(!System.Text.RegularExpressions.Regex.IsMatch(label,@"^[a-zA-Z0-9_-]+$"))throw new ArgumentException("Invalid build label");string output="Builds/"+label;if(Directory.Exists(output))throw new InvalidOperationException("Preserve earlier builds; use a fresh output folder.");
   var report=UnityEditor.BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Scene},locationPathName=output+"/Windrunner.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
   File.WriteAllText("Logs/Zone01Volumes/"+label+"-build-summary.txt",report.summary.result+" errors="+report.summary.totalErrors+" warnings="+report.summary.totalWarnings+" seconds="+report.summary.totalTime.TotalSeconds+" bytes="+report.summary.totalSize);
   if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded||report.summary.totalErrors!=0)throw new InvalidOperationException("Atmosphere player build failed");
  }
 }
}
