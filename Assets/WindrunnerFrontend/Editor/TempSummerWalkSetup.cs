using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Windrunner.Frontend;
public static class TempSummerWalkSetup
{
 public const string Path="Assets/TempSummerWalk/Summer_Playable.unity";
 [MenuItem("Tools/Windrunner/Temporary/Open Summer Walkaround")]
 public static void Open(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Path);}
 public static void Build()
 {
  
  if(!AssetDatabase.IsValidFolder("Assets/TempSummerWalk"))AssetDatabase.CreateFolder("Assets","TempSummerWalk");
  if(!System.IO.File.Exists(Path)&&!AssetDatabase.CopyAsset("Assets/TriForge Assets/Fantasy Worlds - Forest/Scenes/S_FW01_Demo_Summer.unity",Path))throw new Exception("Copy failed");
  var summer=EditorSceneManager.OpenScene(Path);
  var demoCamera=UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).FirstOrDefault();var desired=demoCamera?demoCamera.transform.position:Vector3.zero;
  foreach(var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))c.gameObject.SetActive(false);
  foreach(var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))c.gameObject.SetActive(false);
  var terrains=UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None);if(terrains.Length==0)throw new Exception("No terrain");
  var terrain=terrains.OrderBy(t=>(t.transform.position+t.terrainData.size*.5f-desired).sqrMagnitude).First();var origin=terrain.transform.position;var size=terrain.terrainData.size;
  desired.x=Mathf.Clamp(desired.x,origin.x+size.x*.15f,origin.x+size.x*.85f);desired.z=Mathf.Clamp(desired.z,origin.z+size.z*.15f,origin.z+size.z*.85f);
  Physics.SyncTransforms();var spawn=Vector3.zero;float best=float.PositiveInfinity;
  for(int x=-10;x<=10;x++)for(int z=-10;z<=10;z++){var p=new Vector3(desired.x+x*2,0,desired.z+z*2);p.y=terrain.SampleHeight(p)+origin.y+.2f;float slope=terrain.terrainData.GetSteepness((p.x-origin.x)/size.x,(p.z-origin.z)/size.z);if(slope>25||Physics.CheckCapsule(p+Vector3.up*.4f,p+Vector3.up*1.6f,.35f,~0,QueryTriggerInteraction.Ignore))continue;float score=x*x+z*z+slope;if(score<best){best=score;spawn=p;}}
  if(float.IsInfinity(best))throw new Exception("No safe spawn found");
  var source=EditorSceneManager.OpenScene(PlayerSession.WorldScene,OpenSceneMode.Additive);
  var session=source.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PlayerSession>(true)).Single();
  var keep=source.GetRootGameObjects().Where(g=>g==session.gameObject||g==session.character.transform.root.gameObject||g==session.orbit.transform.root.gameObject||g==session.arrival.root.gameObject||g.GetComponent<Canvas>()||g.GetComponent<UnityEngine.EventSystems.EventSystem>()).ToArray();
  foreach(var go in keep)SceneManager.MoveGameObjectToScene(go,summer);
  EditorSceneManager.CloseScene(source,true);SceneManager.SetActiveScene(summer);
  session.arrival.position=spawn;session.character.transform.position=spawn;
  session.orbit.transform.position=spawn+new Vector3(0,3,-6);
  if(!session.project||!session.input||!session.catalog||!session.character||!session.orbit)throw new Exception("Player wiring lost");
  foreach(var c in summer.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>(true)))c.enabled=c==session.orbit.GetComponent<Camera>();
  session.orbit.gameObject.SetActive(true);
  EditorSceneManager.SaveScene(summer);
  EditorSceneManager.OpenScene(Path);
  Debug.Log("SUMMER READY: "+Path+" spawn="+spawn+"; production player, camera and services copied; original scene unchanged.");
 }
}
