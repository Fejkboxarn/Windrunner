using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Windrunner.Foliage.Editor
{
 public static class Zone01FoliageMigration
 {
  public const string ManifestPath="Documentation/Zone01FoliageMigration.json";
  const string Folder=Zone01FoliageIntegration.Folder;
  [Serializable] public class Link {public string source,target;}
  [Serializable] public class TerrainProof {public string path,heights,paint,holes,trees,details,layers;public int treeSlots,detailSlots;}
  [Serializable] public class Record {public string baseline="2bfbf638";public List<Link> materials=new List<Link>(),prefabs=new List<Link>();public List<TerrainProof> terrain=new List<TerrainProof>();public int replacedTreeSlots,replacedDetailSlots,sceneMaterialSlots;public bool disposableReloadPassed,productionReloadPassed;}
  public static readonly string[] Names={"Wind_CalmWoodland_01","Wind_OpenGrassland_01","Wind_WindyHighlands_01","Wind_CoastalBreeze_01","Wind_ShelteredValley_01"};
  public static readonly Vector3[] Centers={new Vector3(-60,50,0),new Vector3(170,55,100),new Vector3(555,165,535),new Vector3(680,95,700),new Vector3(-130,45,-95)};
  static void EnsureFolder(string path){if(AssetDatabase.IsValidFolder(path))return;var parent=Path.GetDirectoryName(path).Replace('\\','/');EnsureFolder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(path));}
  static string HashBytes(byte[] b){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(b)).Replace("-","");}
  static byte[] Bytes(Array a){var b=new byte[Buffer.ByteLength(a)];Buffer.BlockCopy(a,0,b,0,b.Length);return b;}
  public static TerrainProof Snapshot(TerrainData d)
  {
   var p=new TerrainProof{path=AssetDatabase.GetAssetPath(d),treeSlots=d.treePrototypes.Length,detailSlots=d.detailPrototypes.Length};
   p.heights=HashBytes(Bytes(d.GetHeights(0,0,d.heightmapResolution,d.heightmapResolution)));p.paint=HashBytes(Bytes(d.GetAlphamaps(0,0,d.alphamapWidth,d.alphamapHeight)));p.holes=HashBytes(Bytes(d.GetHoles(0,0,d.holesResolution,d.holesResolution)));
   using(var stream=new MemoryStream())using(var w=new BinaryWriter(stream))
   {w.Write(d.size.x);w.Write(d.size.y);w.Write(d.size.z);foreach(var t in d.treeInstances){w.Write(t.position.x);w.Write(t.position.y);w.Write(t.position.z);w.Write(t.rotation);w.Write(t.widthScale);w.Write(t.heightScale);w.Write(t.prototypeIndex);w.Write(t.color.r);w.Write(t.color.g);w.Write(t.color.b);w.Write(t.color.a);w.Write(t.lightmapColor.r);w.Write(t.lightmapColor.g);w.Write(t.lightmapColor.b);w.Write(t.lightmapColor.a);}w.Flush();p.trees=HashBytes(stream.ToArray());}
   using(var sha=SHA256.Create()){for(int i=0;i<d.detailPrototypes.Length;i++){var bytes=Bytes(d.GetDetailLayer(0,0,d.detailWidth,d.detailHeight,i));sha.TransformBlock(bytes,0,bytes.Length,null,0);}sha.TransformFinalBlock(Array.Empty<byte>(),0,0);p.details=BitConverter.ToString(sha.Hash).Replace("-","");}
   p.layers=string.Join("|",d.terrainLayers.Select(l=>AssetDatabase.GetAssetPath(l)));return p;
  }
  public static void AssertPreserved(TerrainProof a,TerrainProof b)
  {
   if(a.heights!=b.heights||a.paint!=b.paint||a.holes!=b.holes||a.trees!=b.trees||a.details!=b.details||a.layers!=b.layers||a.treeSlots!=b.treeSlots||a.detailSlots!=b.detailSlots)throw new InvalidOperationException("Terrain content changed beyond allowed prototype references: "+a.path);
  }
  static bool Supported(GameObject go)=>go&&go.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Any(m=>m&&FoliageAssets.Regional(m.shader));
  static GameObject ResolveTarget(GameObject source,GameObject targetRoot)
  {
   var root=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(source));
   string relative=AnimationUtility.CalculateTransformPath(source.transform,root.transform);
   var target=string.IsNullOrEmpty(relative)?targetRoot:targetRoot.transform.Find(relative)?.gameObject;
   if(!target||target.transform.localPosition!=source.transform.localPosition||target.transform.localRotation!=source.transform.localRotation||target.transform.localScale!=source.transform.localScale)throw new InvalidOperationException("Prototype child transform mismatch: "+relative);
   var a=source.GetComponent<MeshFilter>();var b=target.GetComponent<MeshFilter>();if(a&&(!b||a.sharedMesh!=b.sharedMesh))throw new InvalidOperationException("Prototype mesh changed: "+relative);
   return target;
  }
  static void ReplacePrototypes(TerrainData d,Dictionary<string,GameObject> prefabs,Record record,bool count)
  {
   var trees=d.treePrototypes;foreach(var p in trees)if(p.prefab&&prefabs.TryGetValue(AssetDatabase.GetAssetPath(p.prefab),out var target)){p.prefab=ResolveTarget(p.prefab,target);if(count)record.replacedTreeSlots++;}d.treePrototypes=trees;
   var details=d.detailPrototypes;foreach(var p in details)if(p.prototype&&prefabs.TryGetValue(AssetDatabase.GetAssetPath(p.prototype),out var target)){p.prototype=ResolveTarget(p.prototype,target);if(count)record.replacedDetailSlots++;}d.detailPrototypes=details;
  }
  public static void Prepare()
  {
   if(File.Exists(ManifestPath)||AssetDatabase.IsValidFolder(Folder))throw new InvalidOperationException("Integration already prepared. Refusing to overwrite existing authoring assets.");
   EditorSceneManager.OpenScene(Zone01FoliageIntegration.ScenePath);var record=new Record();EnsureFolder(Folder+"/Prefabs");EnsureFolder(Folder+"/Materials");EnsureFolder(Folder+"/Profiles");
   var terrains=Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include);var shared=new Dictionary<Material,Material>();var prefabs=new Dictionary<string,GameObject>();
   foreach(var terrain in terrains)
   {
    var data=terrain.terrainData;record.terrain.Add(Snapshot(data));
    foreach(var source in data.treePrototypes.Select(p=>p.prefab).Concat(data.detailPrototypes.Select(p=>p.prototype)).Where(Supported).Select(p=>AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(p))).Distinct())
    {
     var path=AssetDatabase.GetAssetPath(source);if(prefabs.ContainsKey(path))continue;
     var copy=FoliageAssets.CopyPrefab(source,Folder+"/Prefabs",shared);prefabs.Add(path,copy);record.prefabs.Add(new Link{source=path,target=AssetDatabase.GetAssetPath(copy)});
    }
   }
   // Move newly created shared materials into their dedicated folder, retaining each new GUID.
   foreach(var kv in shared){var from=AssetDatabase.GetAssetPath(kv.Value);var to=Folder+"/Materials/"+Path.GetFileName(from);var error=AssetDatabase.MoveAsset(from,to);if(!string.IsNullOrEmpty(error))throw new InvalidOperationException(error);record.materials.Add(new Link{source=AssetDatabase.GetAssetPath(kv.Key),target=to});}
   float[] strength={.12f,.4f,.85f,.5f,.035f},speed={.7f,1,1.2f,.95f,.55f},gust={.03f,.12f,.28f,.16f,.01f},frequency={.12f,.2f,.3f,.18f,.08f};
   for(int i=0;i<5;i++){var p=ScriptableObject.CreateInstance<FoliageEnvironmentProfile>();p.overrides=FoliageOverrides.Direction|FoliageOverrides.Strength|FoliageOverrides.AnimationSpeed|FoliageOverrides.Gust;p.windStrength=strength[i];p.animationSpeed=speed[i];p.gustStrength=gust[i];p.gustFrequency=frequency[i];p.tintStrength=0;AssetDatabase.CreateAsset(p,Folder+"/Profiles/"+Names[i]+".asset");}
   AssetDatabase.SaveAssets();
   // Verified backups remain outside Assets. Only this disposable AssetDatabase copy is changed first.
   EnsureFolder("Assets/FoliageRegions/ValidationTemporary");
   foreach(var proof in record.terrain)
   {
    string temp="Assets/FoliageRegions/ValidationTemporary/PrototypeReplacement.asset";if(!AssetDatabase.CopyAsset(proof.path,temp))throw new InvalidOperationException("Cannot create disposable TerrainData");
    var d=AssetDatabase.LoadAssetAtPath<TerrainData>(temp);ReplacePrototypes(d,prefabs,record,false);AssertPreserved(proof,Snapshot(d));EditorUtility.SetDirty(d);AssetDatabase.SaveAssets();Resources.UnloadAsset(d);AssetDatabase.ImportAsset(temp,ImportAssetOptions.ForceUpdate);d=AssetDatabase.LoadAssetAtPath<TerrainData>(temp);AssertPreserved(proof,Snapshot(d));AssetDatabase.DeleteAsset(temp);
   }
   AssetDatabase.DeleteAsset("Assets/FoliageRegions/ValidationTemporary");record.disposableReloadPassed=true;File.WriteAllText(ManifestPath,JsonUtility.ToJson(record,true));Debug.Log("ZONE01_PROTOTYPE_REPLACEMENT_DISPOSABLE_PARITY_PASSED");
  }
  public static void Apply()
  {
   var record=JsonUtility.FromJson<Record>(File.ReadAllText(ManifestPath));if(!record.disposableReloadPassed||record.productionReloadPassed)throw new InvalidOperationException("Missing disposable verification or migration already applied");
   var scene=EditorSceneManager.OpenScene(Zone01FoliageIntegration.ScenePath);var prefabs=record.prefabs.ToDictionary(p=>p.source,p=>AssetDatabase.LoadAssetAtPath<GameObject>(p.target));
   foreach(var proof in record.terrain){var d=AssetDatabase.LoadAssetAtPath<TerrainData>(proof.path);AssertPreserved(proof,Snapshot(d));ReplacePrototypes(d,prefabs,record,true);AssertPreserved(proof,Snapshot(d));EditorUtility.SetDirty(d);}
   var materials=record.materials.ToDictionary(p=>p.source,p=>AssetDatabase.LoadAssetAtPath<Material>(p.target));
   foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
   {var slots=r.sharedMaterials;bool changed=false;for(int i=0;i<slots.Length;i++)if(slots[i]&&materials.TryGetValue(AssetDatabase.GetAssetPath(slots[i]),out var m)){slots[i]=m;changed=true;record.sceneMaterialSlots++;}if(changed){r.sharedMaterials=slots;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}}
   var root=scene.GetRootGameObjects().Single(g=>g.name=="WorldRoot");var environment=root.transform.Find("Environment");if(!environment)throw new InvalidOperationException("Expected existing Environment group");
   var group=new GameObject("FoliageWind");group.transform.SetParent(environment,false);
   var globals=Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include).Where(m=>m&&m.GetType().FullName=="TriForge.TFFWFoliageController"&&m.isActiveAndEnabled).ToArray();if(globals.Length!=1)throw new InvalidOperationException("Expected one enabled global fallback");
   var evaluator=Object.FindObjectsByType<FoliageEnvironment>().Single();evaluator.globalController=globals[0];evaluator.transform.SetParent(group.transform,true);evaluator.preview=true;evaluator.RefreshControllers();
   var existing=Object.FindObjectsByType<FoliageEnvironmentVolume>();if(existing.Length!=1)throw new InvalidOperationException("Expected preserved user test volume to reuse");
   Vector3[] sizes={new Vector3(320,120,340),new Vector3(260,140,320),new Vector3(190,160,190),new Vector3(220,140,200),new Vector3(130,100,130)};float[] blends={45,50,60,50,30};int[] priorities={10,20,30,35,50};
   var dir=globals[0].transform.right;float yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
   for(int i=0;i<5;i++)
   {
    var v=i==2?existing[0]:new GameObject(Names[i]).AddComponent<FoliageEnvironmentVolume>();v.name=Names[i];v.transform.SetParent(group.transform,false);v.transform.SetPositionAndRotation(Centers[i],Quaternion.identity);v.transform.localScale=Vector3.one;v.shape=FoliageVolumeShape.Box;v.size=sizes[i];v.priority=priorities[i];v.order=i;v.blendDistance=blends[i];v.blendStrength=1;v.falloff=1;v.windYaw=i==3?-135:i==2?Mathf.DeltaAngle(0,yaw+20):yaw;v.profile=AssetDatabase.LoadAssetAtPath<FoliageEnvironmentProfile>(Folder+"/Profiles/"+Names[i]+".asset");v.displayColor=Color.HSVToRGB(i*.18f,.65f,.9f);v.enabled=true;
   }
   evaluator.Publish();if(evaluator.ActiveCount!=5)throw new InvalidOperationException(evaluator.Diagnostic);
   AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   foreach(var proof in record.terrain){var d=AssetDatabase.LoadAssetAtPath<TerrainData>(proof.path);Resources.UnloadAsset(d);AssetDatabase.ImportAsset(proof.path,ImportAssetOptions.ForceUpdate);AssertPreserved(proof,Snapshot(AssetDatabase.LoadAssetAtPath<TerrainData>(proof.path)));}
   EditorSceneManager.OpenScene(Zone01FoliageIntegration.ScenePath);var final=Object.FindAnyObjectByType<FoliageEnvironment>();final.RefreshControllers();final.Publish();if(final.ActiveCount!=5)throw new InvalidOperationException("Reloaded evaluator invalid: "+final.Diagnostic);
   record.productionReloadPassed=true;File.WriteAllText(ManifestPath,JsonUtility.ToJson(record,true));Debug.Log("ZONE01_FIVE_REGIONS_INTEGRATED_AND_RELOAD_VERIFIED");
  }
 }
}
