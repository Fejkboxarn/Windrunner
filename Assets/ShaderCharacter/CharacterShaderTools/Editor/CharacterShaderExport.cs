using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Windrunner.CharacterShader.Editor
{
 public static class CharacterShaderExport
 {
  public static void Export(){var root=CharacterShaderBuild.Root;AssetDatabase.Refresh();AssetDatabase.SaveAssets();var paths=AssetDatabase.FindAssets("",new[]{root}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>!AssetDatabase.IsValidFolder(p)).ToArray();var deps=AssetDatabase.GetDependencies(paths,true);var forbidden=deps.Where(p=>p.StartsWith("Assets/")&&!p.StartsWith(root+"/")).ToArray();if(forbidden.Length>0)throw new Exception("External asset dependency: "+string.Join(",",forbidden));
   using(var w=new StreamWriter(root+"/Documentation/MaterialInputs.tsv")){w.WriteLine("Material\tShader\tProperty\tTexture");foreach(var path in paths.Where(p=>p.EndsWith(".mat"))){var m=AssetDatabase.LoadAssetAtPath<Material>(path);foreach(var property in m.GetTexturePropertyNames())w.WriteLine(path+"\t"+AssetDatabase.GetAssetPath(m.shader)+"\t"+property+"\t"+AssetDatabase.GetAssetPath(m.GetTexture(property)));}}
   AssetDatabase.Refresh();paths=AssetDatabase.FindAssets("",new[]{root}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>!AssetDatabase.IsValidFolder(p)).ToArray();Directory.CreateDirectory("Logs/CharacterShader/Export");File.WriteAllLines("Logs/CharacterShader/export-manifest.txt",AssetDatabase.GetDependencies(paths,true));AssetDatabase.ExportPackage(AssetDatabase.GetDependencies(paths,true).Where(p=>p.StartsWith(root+"/")).ToArray(),"Logs/CharacterShader/Export/TestingCharacter_TCP2_ShaderPackage.unitypackage",ExportPackageOptions.Default);Debug.Log("Character package exported with verified dependency closure");}
 }
}
