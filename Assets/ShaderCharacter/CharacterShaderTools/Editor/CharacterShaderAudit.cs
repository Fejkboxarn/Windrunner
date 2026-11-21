using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Windrunner.CharacterShader.Editor
{
 public static class CharacterShaderAudit
 {
  public const string Source="Assets/ShaderCharacter/TestingCharacter";
  public static void Audit()
  {
   Directory.CreateDirectory("Logs/CharacterShader");using(var w=new StreamWriter("Logs/CharacterShader/audit.txt")){
    foreach(var path in AssetDatabase.FindAssets("t:Model",new[]{Source}).Select(AssetDatabase.GUIDToAssetPath)){
     var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);w.WriteLine("MODEL "+path);foreach(var a in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>())w.WriteLine("AVATAR "+a.name+" valid="+a.isValid+" human="+a.isHuman);
     foreach(var r in model.GetComponentsInChildren<Renderer>(true)){var mesh=r is SkinnedMeshRenderer sk?sk.sharedMesh:r.GetComponent<MeshFilter>()?.sharedMesh;w.WriteLine("RENDERER "+AnimationUtility.CalculateTransformPath(r.transform,model.transform)+" "+r.GetType().Name+" slots="+string.Join("|",r.sharedMaterials.Select(m=>m?m.name+":"+AssetDatabase.GetAssetPath(m):"MISSING")));if(mesh){w.WriteLine("MESH "+mesh.name+" vertices="+mesh.vertexCount+" submeshes="+mesh.subMeshCount+" bounds="+mesh.bounds+" attributes="+string.Join(",",mesh.GetVertexAttributes().Select(a=>a.attribute+":"+a.dimension)));}if(r is SkinnedMeshRenderer skin)w.WriteLine("SKIN bones="+skin.bones.Length+" root="+(skin.rootBone?skin.rootBone.name:"none"));}
    }
    foreach(var path in Directory.GetFiles(Source+"/Textures","*.png").OrderBy(p=>p)){
     var texture=new Texture2D(2,2,TextureFormat.RGBA32,false,true);ImageConversion.LoadImage(texture,File.ReadAllBytes(path));var pixels=texture.GetPixels32();var importer=(TextureImporter)AssetImporter.GetAtPath(path);w.WriteLine("TEXTURE "+path+" size="+texture.width+"x"+texture.height+" srgb="+importer.sRGBTexture+" type="+importer.textureType+" mip="+importer.mipmapEnabled+" max="+importer.maxTextureSize+" compression="+importer.textureCompression+" alpha="+importer.alphaSource+" wrap="+importer.wrapMode);
     for(int c=0;c<4;c++){long sum=0;int min=255,max=0;foreach(var p in pixels){int v=Channel(p,c);sum+=v;min=Math.Min(min,v);max=Math.Max(max,v);}w.WriteLine(" CHANNEL "+c+" min="+min+" max="+max+" mean="+((double)sum/pixels.Length).ToString("F4",System.Globalization.CultureInfo.InvariantCulture));}
     if(path.Contains("MaskMap")){var rough=new Texture2D(2,2,TextureFormat.RGBA32,false,true);ImageConversion.LoadImage(rough,File.ReadAllBytes(path.Replace("MaskMap","Roughness")));var rp=rough.GetPixels32();if(rp.Length==pixels.Length)for(int c=0;c<4;c++){long direct=0,inverse=0;for(int i=0;i<rp.Length;i++){direct+=Math.Abs(Channel(pixels[i],c)-rp[i].r);inverse+=Math.Abs(255-Channel(pixels[i],c)-rp[i].r);}w.WriteLine(" ROUGHNESS_COMPARE channel="+c+" directMAE="+((double)direct/pixels.Length).ToString("F4",System.Globalization.CultureInfo.InvariantCulture)+" invertedMAE="+((double)inverse/pixels.Length).ToString("F4",System.Globalization.CultureInfo.InvariantCulture));}UnityEngine.Object.DestroyImmediate(rough);}
     UnityEngine.Object.DestroyImmediate(texture);
    }
   }
  }
  static int Channel(Color32 c,int i)=>i==0?c.r:i==1?c.g:i==2?c.b:c.a;
 }
}
