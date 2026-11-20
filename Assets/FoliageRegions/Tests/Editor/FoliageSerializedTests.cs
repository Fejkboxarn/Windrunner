using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Windrunner.Foliage.Editor;
namespace Windrunner.Foliage.Tests
{
 public class FoliageSerializedTests
 {
  [Test] public void DisposableSceneAndPrefabReferencesSurviveReload()
  {
   var setup=EditorSceneManager.GetSceneManagerSetup();
   try
   {
    for(int round=0;round<2;round++)
    {
     var scene=EditorSceneManager.OpenScene(FoliageDemo.ScenePath);
     foreach(var component in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)))
     {
      Assert.IsNotNull(component,"Missing script");using(var serialized=new SerializedObject(component))
      {var p=serialized.GetIterator();while(p.Next(true))if(p.propertyType==SerializedPropertyType.ObjectReference&&p.objectReferenceEntityIdValue!=default)Assert.IsNotNull(p.objectReferenceValue,component.name+" "+p.propertyPath);}
     }
     var env=Object.FindFirstObjectByType<FoliageEnvironment>();env.RefreshControllers();env.Publish();Assert.AreEqual(3,env.ActiveCount);
     var terrain=Object.FindFirstObjectByType<Terrain>();Assert.AreEqual(12,terrain.terrainData.treeInstanceCount);Assert.AreEqual(387,terrain.terrainData.GetDetailLayer(0,0,64,64,0).Cast<int>().Sum());Assert.IsTrue(terrain.terrainData.detailPrototypes[0].useInstancing);
     foreach(var p in terrain.terrainData.treePrototypes)Assert.IsNotNull(p.prefab);
     foreach(var p in terrain.terrainData.detailPrototypes)Assert.IsNotNull(p.prototype);
     foreach(var name in FoliageAssets.Names)Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<FoliageEnvironmentProfile>(FoliageAssets.Folder+"/"+name+".asset"));
     EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    }
   }
   finally{if(setup.Any(s=>s.isLoaded&&s.isActive))EditorSceneManager.RestoreSceneManagerSetup(setup);}
  }
 }
}
