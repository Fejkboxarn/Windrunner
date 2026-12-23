#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using MagicaCloth2;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Windrunner.Foliage.Tests
{
 public class Zone01FoliageLifecycleTests
 {
        static IEnumerator VerifyClothWind()
        {
            var actor = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Thief/Thief.prefab"));
            try
            {
                var terrain = Terrain.activeTerrains.Single(t => t.transform.position.x < 0 && t.transform.position.z < 0);
                var regions = Object.FindObjectsByType<FoliageEnvironmentVolume>();
                Assert.AreEqual(5, regions.Length);
                foreach (var region in regions)
                {
                    var center = region.transform.position;
                    var ground = center;
                    var local = center - terrain.transform.position;
                    bool inside = local.x >= 0 && local.z >= 0 && local.x <= terrain.terrainData.size.x && local.z <= terrain.terrainData.size.z;
                    Assert.IsTrue(inside, region.name);
                    ground.y = terrain.SampleHeight(center) + terrain.transform.position.y;
                    Debug.Log($"Wind coverage {region.name} inside={inside} center={center.y:F1} ground={ground.y:F1} weight={region.Weight(ground):F3}");
                    foreach (var point in new[] { center, ground })
                    {
                        actor.transform.position = point;
                        actor.transform.rotation = Quaternion.Euler(0, 76, 0);
                        yield return null;
                        Assert.IsTrue(FoliageEnvironment.TrySampleWind(point, out var direction, out var strength, out var turbulence));
                        var zone = actor.GetComponentInChildren<MagicaWindZone>();
                        Assert.IsTrue(zone && zone.enabled);
                        Assert.AreEqual(strength * 7.5f, zone.main, .001f);
                        Assert.AreEqual(turbulence, zone.turbulence, .001f);
                        Assert.Greater(Vector3.Dot(zone.GetWindDirection(), direction), .999f);
                    }
                }
            }
            finally { Object.Destroy(actor); }
            yield return null;
        }

  [UnityTest] public IEnumerator ProductionRegionsRestoreAfterToggleAndSceneReload()
  {
   const string scene="Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity";
   for(int load=0;load<2;load++)
   {
    yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene,new LoadSceneParameters(LoadSceneMode.Single));for(int i=0;i<10;i++)yield return null;
    var owner=Object.FindObjectsByType<FoliageEnvironment>().Single();var volumes=Object.FindObjectsByType<FoliageEnvironmentVolume>();Assert.AreEqual(5,volumes.Length);owner.Publish();Assert.AreEqual(5,owner.ActiveCount);Assert.IsNotNull(owner.globalController);
    if(load==0)yield return VerifyClothWind();
    owner.preview=false;yield return null;Assert.Zero(Shader.GetGlobalInt("WR_FoliageCount"));owner.preview=true;yield return null;Assert.AreEqual(5,Shader.GetGlobalInt("WR_FoliageCount"));
    volumes[0].enabled=false;yield return null;Assert.AreEqual(4,Shader.GetGlobalInt("WR_FoliageCount"));volumes[0].enabled=true;yield return null;Assert.AreEqual(5,Shader.GetGlobalInt("WR_FoliageCount"));
    float original=volumes[0].profile.windStrength;volumes[0].Settings.windStrength=1.7f;Assert.AreEqual(original,volumes[0].profile.windStrength);
    var empty=SceneManager.CreateScene("Disposable empty foliage lifecycle "+load);SceneManager.SetActiveScene(empty);yield return SceneManager.UnloadSceneAsync("World_Zone01");yield return null;Assert.Zero(Shader.GetGlobalInt("WR_FoliageCount"));
   }
  }
 }
}
#endif
