using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace Windrunner.Foliage.Editor
{
 public static class BKFoliageAudit
 {
  public static readonly string[] Roots={"Assets/BK/PureNature_Oasis","Assets/BK/PureNature_MesaDesert"};
  [Serializable] public class Report { public List<Row> prefabs=new List<Row>(); }
  [Serializable] public class Row {public string path; public int lods; public string[] scripts; public List<Part> parts=new List<Part>();}
  [Serializable] public class Part {public string renderer,mesh;public int vertices,colors,uvs;public Vector3 bounds;public Color min,max;public float rootRedMin,rootRedMax;public string[] materials,shaders;}
  public static void Run()
  {
   var report=new Report();
   foreach(var id in AssetDatabase.FindAssets("t:Prefab",Roots))
   {
    string path=AssetDatabase.GUIDToAssetPath(id);if(!path.Contains("/Plants/")&&!path.Contains("/Trees/"))continue;
    var go=AssetDatabase.LoadAssetAtPath<GameObject>(path);var row=new Row{path=path,lods=go.GetComponentsInChildren<LODGroup>(true).Sum(l=>l.lodCount),scripts=go.GetComponentsInChildren<MonoBehaviour>(true).Select(b=>b?b.GetType().FullName:"MISSING").ToArray()};
    foreach(var r in go.GetComponentsInChildren<Renderer>(true))
    {
     var m=r.GetComponent<MeshFilter>()?.sharedMesh;if(!m)continue;
     var c=m.colors;var v=m.vertices;var roots=Enumerable.Range(0,v.Length).Where(i=>v[i].y<=m.bounds.min.y+m.bounds.size.y*.05f).ToArray();
     var part=new Part{renderer=r.name,mesh=AssetDatabase.GetAssetPath(m)+"#"+m.name,vertices=m.vertexCount,colors=c.Length,uvs=m.uv.Length,bounds=m.bounds.size,materials=r.sharedMaterials.Select(x=>AssetDatabase.GetAssetPath(x)).ToArray(),shaders=r.sharedMaterials.Select(x=>x&&x.shader?x.shader.name:"MISSING").ToArray()};
     if(c.Length>0){part.min=new Color(c.Min(x=>x.r),c.Min(x=>x.g),c.Min(x=>x.b),c.Min(x=>x.a));part.max=new Color(c.Max(x=>x.r),c.Max(x=>x.g),c.Max(x=>x.b),c.Max(x=>x.a));part.rootRedMin=roots.Min(i=>c[i].r);part.rootRedMax=roots.Max(i=>c[i].r);}
     row.parts.Add(part);
    }
    report.prefabs.Add(row);
   }
   Directory.CreateDirectory("Logs/BKFoliage");File.WriteAllText("Logs/BKFoliage/audit.json",JsonUtility.ToJson(report,true));Debug.Log("BK foliage audit: "+report.prefabs.Count+" prefabs");
  }
  public static void ExportDependencies()
  {
   var paths=AssetDatabase.FindAssets("",new[]{"Assets/FoliageRegions/BK"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();
   var dependencies=new HashSet<string>(AssetDatabase.GetDependencies(paths,true).Where(p=>p.StartsWith("Assets/BK/",StringComparison.Ordinal)&&File.Exists(p)));
   foreach(var path in dependencies.ToArray())
   {
    if(File.Exists(path+".meta"))dependencies.Add(path+".meta");
    var parent=Path.GetDirectoryName(path).Replace('\\','/');
    while(parent.StartsWith("Assets/BK",StringComparison.Ordinal)){if(File.Exists(parent+".meta"))dependencies.Add(parent+".meta");parent=Path.GetDirectoryName(parent)?.Replace('\\','/')??"";}
   }
   Directory.CreateDirectory("Logs/BKFoliage");File.WriteAllLines("Logs/BKFoliage/source-dependencies.txt",dependencies.OrderBy(p=>p));Debug.Log("BK source dependency files including metadata: "+dependencies.Count);
  }
 }
}
