#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Windrunner.Foliage.Tests
{
    public class BKFoliageLifecycleTests
    {
        [UnityTest] public IEnumerator ConvertedAssetsSurviveRepeatedSceneAndRegionLifecycle()
        {
            var prefab=AssetDatabase.FindAssets("DryGrass1 t:Prefab",new[]{"Assets/FoliageRegions/BK/Library/Prefabs"}).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<GameObject>).Single();
            var sourceMaterial=prefab.GetComponent<MeshRenderer>().sharedMaterial;var sourceMesh=prefab.GetComponent<MeshFilter>().sharedMesh;
            for(int cycle=0;cycle<3;cycle++)
            {
                var scene=SceneManager.CreateScene("Disposable BK lifecycle "+cycle);var root=new GameObject("fixture");SceneManager.MoveGameObjectToScene(root,scene);
                var instance=Object.Instantiate(prefab,root.transform);var region=root.AddComponent<FoliageEnvironmentVolume>();var profile=ScriptableObject.CreateInstance<FoliageEnvironmentProfile>();region.profile=profile;
                yield return null;
                Assert.That(instance.GetComponent<MeshRenderer>().sharedMaterial,Is.SameAs(sourceMaterial));Assert.That(instance.GetComponent<MeshFilter>().sharedMesh,Is.SameAs(sourceMesh));Assert.That(instance.GetComponentsInChildren<MonoBehaviour>(),Is.Empty);
                var live=region.Settings;live.windStrength=1.4f;Assert.That(profile.windStrength,Is.EqualTo(.3f));region.enabled=false;yield return null;region.enabled=true;
                Assert.That(region.Settings,Is.Not.SameAs(live));Assert.That(region.Settings.windStrength,Is.EqualTo(.3f));
                yield return SceneManager.UnloadSceneAsync(scene);Object.Destroy(profile);yield return null;
                Assert.That(sourceMaterial,Is.Not.Null);Assert.That(sourceMesh,Is.Not.Null);
            }
        }
    }
}
#endif
