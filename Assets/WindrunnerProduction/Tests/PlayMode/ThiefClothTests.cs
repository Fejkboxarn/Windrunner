using System.Collections;
using System.Linq;
using MagicaCloth2;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Windrunner.Production.Tests
{
    public sealed class ThiefClothTests
    {
        [UnityTest]
        public IEnumerator LiveClothFollowsOutfitsAndRecoversAfterMotion()
        {
            yield return SceneManager.LoadSceneAsync("Assets/AirflowPrototype/Generated/Batch1_Playground.unity");
            yield return null;
            var actor = Object.FindAnyObjectByType<ThiefAppearance>();
            var all = actor.GetComponentsInChildren<MagicaCloth>(true);
            Assert.AreEqual(7, all.Length);
            var chains = all.SelectMany(c => c.SerializeData.rootBones).ToArray();
            Assert.AreEqual(31, chains.Length);
            Assert.AreEqual(chains.Length, chains.Distinct().Count());
            Assert.AreEqual(10, actor.GetComponentsInChildren<ColliderComponent>(true).Length);
            foreach (var cloth in all)
            {
                var collision = cloth.SerializeData.colliderCollisionConstraint;
                Assert.AreEqual(ColliderCollisionConstraint.Mode.Edge, collision.mode);
                Assert.IsTrue(collision.colliderList.Count >= 2 && collision.colliderList.All(x => x && x.transform.IsChildOf(actor.transform)));
            }
            foreach (var outfit in new[] { ThiefAppearance.Outfit.HoodDown, ThiefAppearance.Outfit.HoodUp,
                         ThiefAppearance.Outfit.Unclothed, ThiefAppearance.Outfit.HoodDown })
            {
                actor.SetOutfit(outfit);
                var active = actor.GetComponentsInChildren<MagicaCloth>();
                Assert.AreEqual(outfit == ThiefAppearance.Outfit.Unclothed ? 1 : 6, active.Length);
                float deadline = Time.realtimeSinceStartup + 20;
                while (active.Any(c => !c.IsValid() || !c.Process.IsRunning()) && Time.realtimeSinceStartup < deadline)
                    yield return null;
                foreach (var c in active)
                {
                    Assert.IsTrue(c.IsValid() && c.Process.IsRunning(), c.name);
                    Assert.IsTrue(c.SerializeData.colliderCollisionConstraint.colliderList.All(x => x.UseTeamCount > 0), c.name);
                }
                // Allow a fixed interval for the asynchronous build and first animated pose to settle.
                for (float elapsed = 0; elapsed < .5f; elapsed += Time.unscaledDeltaTime) yield return null;
                var rest = active.SelectMany(c => c.SerializeData.rootBones).ToDictionary(b => b, b => b.localRotation);
                var peak = active.ToDictionary(c => c, c => 0f);
                bool sampled = false;
                void Measure()
                {
                    foreach (var c in active)
                        foreach (var bone in c.SerializeData.rootBones)
                            if (!sampled) rest[bone] = bone.localRotation;
                            else peak[c] = Mathf.Max(peak[c], Quaternion.Angle(rest[bone], bone.localRotation));
                    sampled = true;
                }
                MagicaManager.OnPostSimulation += Measure;
                try
                {
                    yield return null;
                    Assert.IsTrue(sampled);
                    for (int i = 0; i < 45; i++)
                    {
                        if (i == 0 || i == 12)
                            foreach (var c in active) c.AddForce(i == 0 ? Vector3.back : Vector3.forward, 1.4f);
                        yield return null;
                    }
                }
                finally { MagicaManager.OnPostSimulation -= Measure; }
                foreach (var entry in peak)
                {
                    Debug.Log($"Cloth probe {outfit} {entry.Key.name} {entry.Value:F3} degrees");
                    Assert.That(entry.Value, Is.InRange(.01f, 90f), entry.Key.name);
                }
            }
        }
    }
}
