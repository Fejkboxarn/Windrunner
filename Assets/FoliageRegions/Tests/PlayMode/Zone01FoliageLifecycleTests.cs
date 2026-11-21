#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Windrunner.Foliage.Tests
{
 public class Zone01FoliageLifecycleTests
 {
  [UnityTest] public IEnumerator ProductionRegionsRestoreAfterToggleAndSceneReload()
  {
   const string scene="Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity";
   for(int load=0;load<2;load++)
   {
    yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene,new LoadSceneParameters(LoadSceneMode.Single));for(int i=0;i<10;i++)yield return null;
    var owner=Object.FindObjectsByType<FoliageEnvironment>().Single();var volumes=Object.FindObjectsByType<FoliageEnvironmentVolume>();Assert.AreEqual(5,volumes.Length);owner.Publish();Assert.AreEqual(5,owner.ActiveCount);Assert.IsNotNull(owner.globalController);
    owner.preview=false;yield return null;Assert.Zero(Shader.GetGlobalInt("WR_FoliageCount"));owner.preview=true;yield return null;Assert.AreEqual(5,Shader.GetGlobalInt("WR_FoliageCount"));
    volumes[0].enabled=false;yield return null;Assert.AreEqual(4,Shader.GetGlobalInt("WR_FoliageCount"));volumes[0].enabled=true;yield return null;Assert.AreEqual(5,Shader.GetGlobalInt("WR_FoliageCount"));
    float original=volumes[0].profile.windStrength;volumes[0].Settings.windStrength=1.7f;Assert.AreEqual(original,volumes[0].profile.windStrength);
    var empty=SceneManager.CreateScene("Disposable empty foliage lifecycle "+load);SceneManager.SetActiveScene(empty);yield return SceneManager.UnloadSceneAsync("World_Zone01");yield return null;Assert.Zero(Shader.GetGlobalInt("WR_FoliageCount"));
   }
  }
 }
}
#endif
