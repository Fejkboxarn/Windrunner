using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace Windrunner.CharacterShader.Editor
{
 public static class CharacterShaderBuild
 {
  public const string Root="Assets/ShaderCharacter/CharacterShaderPackage";
  public const string Source="Assets/ShaderCharacter/TestingCharacter";
  public const string ModelName="Foxgirl {REVAMPED} - GERGLESS - FINAL.fbx";
  static string Prefix=>Root+"/SourceTextures/FoxGirl_low_v2_";
  public static void Build()
  {
   CharacterShaderGenerator.Generate();
   foreach(var folder in new[]{"Model","SourceTextures","DerivedTextures","Materials","Prefabs","Scenes","Presets","Documentation"})Directory.CreateDirectory(Root+"/"+folder);
   AssetDatabase.Refresh();
   foreach(var original in Directory.GetFiles(Source+"/Textures","*.png")){
    var destination=Root+"/SourceTextures/"+Path.GetFileName(original);if(!File.Exists(destination)&&!AssetDatabase.CopyAsset(original.Replace('\\','/'),destination))throw new Exception("Copy failed "+original);
    var importer=(TextureImporter)AssetImporter.GetAtPath(destination);importer.sRGBTexture=destination.Contains("BaseColor")||destination.Contains("Emissive");importer.textureType=destination.Contains("Normal")?TextureImporterType.NormalMap:TextureImporterType.Default;importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.maxTextureSize=2048;importer.mipmapEnabled=true;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
   }
   var black=new Texture2D(1,1);black.SetPixel(0,0,Color.black);black.Apply();File.WriteAllBytes(Root+"/DerivedTextures/Black.png",black.EncodeToPNG());UnityEngine.Object.DestroyImmediate(black);AssetDatabase.ImportAsset(Root+"/DerivedTextures/Black.png");
   using(var report=new StreamWriter("Logs/CharacterShader/channel-analysis.txt"))foreach(var group in new[]{"Body","Hair","Head"})Derive(group,report);
   var body=Material("Body","Body","Opaque");var head=Material("Head","Head","Opaque");var hair=Material("Hair","Hair","Cutout");var lashes=Material("HeadCutout","Head","Cutout");var shade=Material("EyeShade","Head","Transparent");var eyes=Material("Eyes","Head","Opaque");var shine=Material("EyeShine","Head","Transparent");
   eyes.SetFloat("_SpecularStrength",0.5f);shine.SetTexture("_EmissionMap",Tex("Head","Emissive"));shine.SetFloat("_EmissionStrength",0.35f);
   var modelPath=Root+"/Model/"+ModelName;
   if(!File.Exists(modelPath)&&!AssetDatabase.CopyAsset(Source+"/"+ModelName,modelPath))throw new Exception("Model copy failed");
   var importerModel=(ModelImporter)AssetImporter.GetAtPath(modelPath);
   importerModel.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),"FoxGirl_Body_mat"),body);
   importerModel.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),"FoxGirl_Head_mat"),head);
   importerModel.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),"FoxGirl_Hair_mat"),hair);
   importerModel.SaveAndReimport();
   var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));instance.name="TestingCharacter TCP2";
   using(var map=new StreamWriter(Root+"/Documentation/MaterialSlots.tsv")){
    map.WriteLine("Renderer\tSlot\tRecovered original material\tConfigured material\tShader");
    foreach(var r in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
     var materials=r.sharedMaterials;
     for(int i=0;i<materials.Length;i++){
      if(!materials[i])throw new Exception("Missing remap "+r.name+"/"+i);
      var original=materials[i]==body?"FoxGirl_Body_mat":materials[i]==hair?"FoxGirl_Hair_mat":"FoxGirl_Head_mat";
      if(r.name.StartsWith("Eyelashes"))materials[i]=lashes;
      else if(r.name=="Eyeshade")materials[i]=shade;
      else if(r.name=="Eyes")materials[i]=eyes;
      else if(r.name=="Eyeshine")materials[i]=shine;
      map.WriteLine(r.name+"\t"+i+"\t"+original+"\t"+AssetDatabase.GetAssetPath(materials[i])+"\t"+AssetDatabase.GetAssetPath(materials[i].shader));
     }
     r.sharedMaterials=materials;
     if(r.name=="Eyeshade"||r.name=="Eyeshine")r.shadowCastingMode=ShadowCastingMode.Off;
    }
   }
   PrefabUtility.SaveAsPrefabAsset(instance,Root+"/Prefabs/TestingCharacter_TCP2.prefab");
   var camera=new GameObject("Inspection Camera").AddComponent<Camera>();camera.tag="MainCamera";camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.13f,.16f,.2f);camera.fieldOfView=30;camera.nearClipPlane=.02f;camera.farClipPlane=30;camera.gameObject.AddComponent<UniversalAdditionalCameraData>();Place(camera,new Vector3(0,1f,4.1f),new Vector3(0,.9f,0));
   var sun=new GameObject("Key Light - neutral daylight").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.2f;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(35,145,0);
   var fill=new GameObject("Fill Light").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=.3f;fill.color=new Color(.7f,.8f,1);fill.transform.rotation=Quaternion.Euler(20,-35,0);
   RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.45f,.48f,.55f);
   AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene,Root+"/Scenes/CharacterMaterialValidation.unity");
   AssetDatabase.Refresh();Capture();
  }
  static Texture2D Read(string path){var t=new Texture2D(2,2,TextureFormat.RGBA32,false,true);ImageConversion.LoadImage(t,File.ReadAllBytes(path));return t;}
  static Texture2D Tex(string group,string type)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Prefix+group+"_"+type+".png");
  static void Derive(string group,StreamWriter report)
  {
   var b=Read(Prefix+group+"_BaseColor.png");var m=Read(Prefix+group+"_MaskMap.png");var r=Read(Prefix+group+"_Roughness.png");var bp=b.GetPixels32();var mp=m.GetPixels32();var rp=r.GetPixels32();var spec=new Color32[bp.Length];long error=0,count=0;
   for(int i=0;i<bp.Length;i++) {var albedo=((Color)bp[i]).linear;float metallic=mp[i].r/255f;var f0=Color.Lerp(new Color(.04f,.04f,.04f),albedo,metallic);spec[i]=(Color32)f0;if(rp[i].r>0&&mp[i].a>0){error+=Math.Abs(255-rp[i].r-mp[i].a);count++;}}
   var output=new Texture2D(b.width,b.height,TextureFormat.RGBA32,false,true);output.SetPixels32(spec);output.Apply();var path=Root+"/DerivedTextures/"+group+"_SpecularF0.png";File.WriteAllBytes(path,output.EncodeToPNG());AssetDatabase.ImportAsset(path);var ti=(TextureImporter)AssetImporter.GetAtPath(path);ti.sRGBTexture=false;ti.textureCompression=TextureImporterCompression.CompressedHQ;ti.maxTextureSize=2048;ti.SaveAndReimport();
   report.WriteLine(group+" mask A vs 1-roughness (both nonzero pixels) MAE="+(double)error/Math.Max(1,count)+" count="+count);
   var sheet=new Texture2D(1024,512,TextureFormat.RGBA32,false,true);for(int y=0;y<512;y++)for(int x=0;x<1024;x++){int tile=x/256;int px=x%256*8,py=y%256*8;var index=py*b.width+px;Color32 c;if(y>=256){c=tile==0?bp[index]:tile==1?new Color32(mp[index].r,mp[index].r,mp[index].r,255):tile==2?new Color32(mp[index].g,mp[index].g,mp[index].g,255):new Color32(mp[index].a,mp[index].a,mp[index].a,255);}else{c=tile==0?rp[index]:tile==1?spec[index]:bp[index];}sheet.SetPixel(x,y,c);}sheet.Apply();File.WriteAllBytes("Logs/CharacterShader/"+group+"-channels.png",sheet.EncodeToPNG());
   foreach(var t in new[]{b,m,r,output,sheet})UnityEngine.Object.DestroyImmediate(t);
  }
  static Material Material(string name,string group,string kind){var path=Root+"/Materials/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);var shader=Shader.Find("Character Package/TCP2/"+kind);if(!shader)throw new Exception("Missing shader "+kind);if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}mat.shader=shader;mat.SetTexture("_BaseMap",Tex(group,"BaseColor"));mat.SetTexture("_BumpMap",Tex(group,"Normal"));mat.SetTexture("_OcclusionMap",Tex(group,"MaskMap"));mat.SetTexture("_RoughnessMap",Tex(group,"Roughness"));mat.SetTexture("_SpecularMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/DerivedTextures/"+group+"_SpecularF0.png"));mat.SetTexture("_EmissionMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/DerivedTextures/Black.png"));mat.SetFloat("_EmissionStrength",0);mat.SetFloat("_BumpScale",.65f);mat.SetFloat("_OcclusionStrength",.65f);mat.SetFloat("_SpecularStrength",.7f);mat.SetFloat("_RimStrength",.08f);mat.SetColor("_RimColor",new Color(.65f,.75f,.9f,1));mat.SetColor("_HColor",Color.white);mat.SetColor("_SColor",new Color(.62f,.65f,.72f,1));mat.SetFloat("_RampThreshold",.45f);mat.SetFloat("_RampSmoothing",.65f);mat.SetFloat("_faceCulling",kind=="Opaque"?2:0);mat.SetFloat("_depthWrite",kind=="Transparent"?0:1);if(kind!="Opaque"){mat.SetTexture("_OpacityMap",Tex(group,"Opacity2"));if(kind=="Cutout")mat.SetFloat("_Cutoff",.4f);}EditorUtility.SetDirty(mat);return mat;}
  static void InspectChin(Camera camera){using(var report=new StreamWriter("Logs/CharacterShader/chin-hit.txt")){foreach(var r in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)){var mesh=new Mesh();r.BakeMesh(mesh);var go=new GameObject("Disposable ray probe");go.transform.SetPositionAndRotation(r.transform.position,r.transform.rotation);go.transform.localScale=r.transform.lossyScale;var collider=go.AddComponent<MeshCollider>();collider.sharedMesh=mesh;Physics.SyncTransforms();if(collider.Raycast(camera.ScreenPointToRay(new Vector3(492,443,0)),out var hit,10)){report.WriteLine(r.name+" distance="+hit.distance+" uv="+hit.textureCoord+" triangle="+hit.triangleIndex);int offset=0;for(int sub=0;sub<mesh.subMeshCount;sub++){int length=(int)mesh.GetIndexCount(sub)/3;if(hit.triangleIndex>=offset&&hit.triangleIndex<offset+length)report.WriteLine("material="+r.sharedMaterials[sub].name);offset+=length;}}UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(mesh);}}}
  static void Place(Camera camera,Vector3 position,Vector3 target){camera.transform.position=position;camera.transform.LookAt(target);}
  public static void Capture(){EditorSceneManager.OpenScene(Root+"/Scenes/CharacterMaterialValidation.unity");ShaderUtil.allowAsyncCompilation=false;var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var sun=GameObject.Find("Key Light - neutral daylight").GetComponent<Light>();var rt=new RenderTexture(1000,1200,24,RenderTextureFormat.ARGB32);rt.Create();camera.targetTexture=rt;
   try{foreach(var view in new[]{"front","back","side","face","clothes","warm","cool","dark","rim","face-unlit"}){
    Place(camera,view=="back"?new Vector3(0,1,-4.1f):view=="side"?new Vector3(4.1f,1,0):view.StartsWith("face")?new Vector3(0,1.6f,.82f):view=="clothes"?new Vector3(0,1.05f,1.6f):new Vector3(0,1,4.1f),view.StartsWith("face")?new Vector3(0,1.53f,0):view=="clothes"?new Vector3(0,.95f,0):new Vector3(0,.9f,0));
    sun.color=view=="warm"?new Color(1,.76f,.55f):view=="cool"?new Color(.6f,.76f,1):Color.white;sun.intensity=view=="dark"?.15f:1.2f;sun.transform.rotation=view=="rim"?Quaternion.Euler(20,-35,0):Quaternion.Euler(35,145,0);
    SkinnedMeshRenderer diagnostic=null;Material[] originals=null;
    if(view=="face-unlit"){diagnostic=UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None).First(r=>r.name=="Face");originals=diagnostic.sharedMaterials;diagnostic.sharedMaterials=originals.Select(m=>{var unlit=new Material(Shader.Find("Universal Render Pipeline/Unlit"));unlit.SetTexture("_BaseMap",m.GetTexture("_BaseMap"));return unlit;}).ToArray();}
    for(int i=0;i<3;i++)camera.Render();if(view.StartsWith("face"))InspectChin(camera);RenderTexture.active=rt;var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();File.WriteAllBytes("Logs/CharacterShader/"+view+".png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);if(diagnostic){var copies=diagnostic.sharedMaterials;diagnostic.sharedMaterials=originals;foreach(var m in copies)UnityEngine.Object.DestroyImmediate(m);}
   }}finally{camera.targetTexture=null;RenderTexture.active=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);} }
 }
}
