using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Windrunner.Foliage.Editor
{
 public static class Zone01FoliageIntegration
 {
  public const string ScenePath="Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity";
  public const string Folder="Assets/FoliageRegions/Zone01";
  static string PathOf(Transform t)=>t.parent?PathOf(t.parent)+"/"+t.name:t.name;
  [Serializable] public class MaterialRow {public string name,path,shader;}
  [Serializable] public class RendererRow {public string hierarchy,prefab;public Vector3 position;public MaterialRow[] materials;}
  [Serializable] public class PrototypeRow {public int index,count;public Vector3 paintedMin,paintedMax;public string prefab,objectName,rootName,objectId;public bool isRoot;public MaterialRow[] materials;}
  [Serializable] public class TerrainRow {public string hierarchy,data;public Vector3 position,size;public int trees,detailResolution;public PrototypeRow[] treePrototypes,details;public List<Vector3> heights=new List<Vector3>();public List<Vector3> treePositions=new List<Vector3>();}
  [Serializable] public class AuditReport {public List<string> roots=new List<string>();public List<string> landmarks=new List<string>();public List<RendererRow> renderers=new List<RendererRow>();public List<TerrainRow> terrains=new List<TerrainRow>();public List<string> globals=new List<string>();}
  static MaterialRow MaterialInfo(Material m)=>m?new MaterialRow{name=m.name,path=AssetDatabase.GetAssetPath(m),shader=m.shader?m.shader.name:"MISSING"}:new MaterialRow{name="MISSING"};
  static MaterialRow[] PrefabMaterials(GameObject p)=>p?p.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Distinct().Select(MaterialInfo).ToArray():Array.Empty<MaterialRow>();
  public static void Audit()
  {
   var scene=EditorSceneManager.OpenScene(ScenePath);var report=new AuditReport();
   foreach(var root in scene.GetRootGameObjects())
   {
    report.roots.Add(root.name+" "+root.transform.position);
    foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t.parent==root.transform||t.name.IndexOf("spawn",StringComparison.OrdinalIgnoreCase)>=0||t.name.IndexOf("water",StringComparison.OrdinalIgnoreCase)>=0||t.name.IndexOf("valley",StringComparison.OrdinalIgnoreCase)>=0||t.name.IndexOf("ridge",StringComparison.OrdinalIgnoreCase)>=0)report.landmarks.Add(PathOf(t)+" "+t.position);
    foreach(var r in root.GetComponentsInChildren<Renderer>(true))report.renderers.Add(new RendererRow{hierarchy=PathOf(r.transform),prefab=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r),position=r.transform.position,materials=r.sharedMaterials.Select(MaterialInfo).ToArray()});
    foreach(var c in root.GetComponentsInChildren<MonoBehaviour>(true))if(c&&(c.GetType().FullName=="TriForge.TFFWFoliageController"||c is FoliageEnvironment||c is FoliageEnvironmentVolume))report.globals.Add(PathOf(c.transform)+" enabled="+c.isActiveAndEnabled+" "+EditorJsonUtility.ToJson(c));
   }
   foreach(var t in UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include))
   {
    var d=t.terrainData;var row=new TerrainRow{hierarchy=PathOf(t.transform),data=AssetDatabase.GetAssetPath(d),position=t.transform.position,size=d.size,trees=d.treeInstanceCount,detailResolution=d.detailResolution};
    row.treePrototypes=d.treePrototypes.Select((p,i)=>new PrototypeRow{index=i,count=d.treeInstances.Count(x=>x.prototypeIndex==i),prefab=AssetDatabase.GetAssetPath(p.prefab),objectName=p.prefab?p.prefab.name:"",rootName=p.prefab?AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(p.prefab)).name:"",isRoot=p.prefab==AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(p.prefab)),objectId=p.prefab?GlobalObjectId.GetGlobalObjectIdSlow(p.prefab).ToString():"",materials=PrefabMaterials(p.prefab)}).ToArray();
    row.details=d.detailPrototypes.Select((p,i)=>new PrototypeRow{index=i,count=d.GetDetailLayer(0,0,d.detailWidth,d.detailHeight,i).Cast<int>().Sum(),prefab=AssetDatabase.GetAssetPath(p.prototype),objectName=p.prototype?p.prototype.name:"",rootName=p.prototype?AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(p.prototype)).name:"",isRoot=p.prototype==AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(p.prototype)),objectId=p.prototype?GlobalObjectId.GetGlobalObjectIdSlow(p.prototype).ToString():"",materials=PrefabMaterials(p.prototype)}).ToArray();
    foreach(var tree in d.treeInstances)row.treePositions.Add(t.transform.position+Vector3.Scale(tree.position,d.size));
    for(int i=0;i<row.details.Length;i++)if(row.details[i].count>0){var map=d.GetDetailLayer(0,0,d.detailWidth,d.detailHeight,i);int minX=d.detailWidth,minZ=d.detailHeight,maxX=0,maxZ=0;for(int z=0;z<d.detailHeight;z++)for(int x=0;x<d.detailWidth;x++)if(map[z,x]>0){minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minZ=Math.Min(minZ,z);maxZ=Math.Max(maxZ,z);}row.details[i].paintedMin=t.transform.position+new Vector3(d.size.x*minX/d.detailWidth,0,d.size.z*minZ/d.detailHeight);row.details[i].paintedMax=t.transform.position+new Vector3(d.size.x*maxX/d.detailWidth,0,d.size.z*maxZ/d.detailHeight);}
    for(int z=0;z<=10;z++)for(int x=0;x<=10;x++){var point=t.transform.position+new Vector3(d.size.x*x/10,0,d.size.z*z/10);point.y=t.SampleHeight(point)+t.transform.position.y;row.heights.Add(point);}report.terrains.Add(row);
   }
   Directory.CreateDirectory("Logs/Zone01Foliage");File.WriteAllText("Logs/Zone01Foliage/baseline-audit.json",JsonUtility.ToJson(report,true));Debug.Log("ZONE01_FOLIAGE_AUDIT_COMPLETE");
  }
 }
}
