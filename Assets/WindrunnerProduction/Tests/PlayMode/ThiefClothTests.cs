using System.Collections;
using System.Linq;
using MagicaCloth2;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Windrunner.Foliage;

namespace Windrunner.Production.Tests
{
    public sealed class ThiefClothTests
    {
#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator RaisedHoodRespondsToRegionalWindWithoutCharacterMotion()
        {
            var actor = Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Thief/Thief.prefab"));
            var fixture = new GameObject("Disposable wind");
            var profile = ScriptableObject.CreateInstance<FoliageEnvironmentProfile>();
            var baked = new Mesh();
            float previous = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f / 60;
                actor.GetComponent<ThiefAppearance>().ShowHoodUp();
                var hood = actor.GetComponentsInChildren<MagicaCloth>().Single(c => c.name == "MC Raised hood");
                var type = UnityEditor.TypeCache.GetTypesDerivedFrom<MonoBehaviour>().Single(t => t.FullName == "TriForge.TFFWFoliageController");
                var controller = (MonoBehaviour)fixture.AddComponent(type);
                var env = fixture.AddComponent<FoliageEnvironment>();
                env.globalController = controller;
                var volume = fixture.AddComponent<FoliageEnvironmentVolume>();
                profile.overrides = FoliageOverrides.Direction | FoliageOverrides.Strength | FoliageOverrides.Turbulence;
                profile.windStrength = 1.091f;
                profile.turbulence = 0;
                volume.profile = profile;
                volume.windYaw = 90;
                float deadline = Time.realtimeSinceStartup + 20;
                while (!hood.IsValid() && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.IsTrue(hood.IsValid());
                for (int i = 0; i < 90; i++) yield return null;
                Assert.AreEqual(1, env.ActiveCount, env.Diagnostic);
                var wind = actor.GetComponentInChildren<MagicaWindZone>();
                Assert.IsNotNull(wind);
                Assert.AreEqual(7.5f * profile.windStrength, wind.main, .001f);
                Assert.Greater(Vector3.Dot(wind.GetWindDirection(), Vector3.right), .999f);
                var bones = hood.SerializeData.rootBones;
                var fabric = actor.GetComponentsInChildren<SkinnedMeshRenderer>().Single(x => x.name == "Thief_CapeON");
                Vector3[] Points()
                {
                    fabric.BakeMesh(baked);
                    return baked.vertices.Select(v => actor.transform.InverseTransformPoint(fabric.transform.TransformPoint(v))).ToArray();
                }
                Vector3[] initial = null, reversed = null;
                CollectionAssert.AreEquivalent(new[] { "Hood_Back", "Hood_L", "Hood_R", "Hood_R.001" }, bones.Select(b => b.name));
                var before = bones.ToDictionary(b => b, b => b.localRotation);
                var peak = bones.ToDictionary(b => b, b => 0f);
                int frame = 0;
                void Measure()
                {
                    // Magica restores transforms before the next Update.
                    if (initial == null) initial = Points();
                    if (frame == 88 && reversed == null) reversed = Points();
                    foreach (var bone in bones)
                    {
                        if (frame == 0) before[bone] = bone.localRotation;
                        peak[bone] = Mathf.Max(peak[bone], Quaternion.Angle(before[bone], bone.localRotation));
                    }
                    frame++;
                }
                MagicaManager.OnPostSimulation += Measure;
                try
                {
                    yield return null;
                    volume.windYaw = -90;
                    for (int i = 0; i < 90; i++) yield return null;
                }
                finally { MagicaManager.OnPostSimulation -= Measure; }
                Assert.Greater(Vector3.Dot(wind.GetWindDirection(), Vector3.left), .999f);
                foreach (var entry in peak) Debug.Log($"Wind motion {entry.Key.name} {entry.Value:F2} degrees");
                foreach (var entry in peak) Assert.That(entry.Value, Is.InRange(2f, 35f), entry.Key.name);
                Assert.NotNull(reversed);
                float Displacement(int side)
                {
                    // The unanimated FBX faces local -Z. Exclude the front and collar.
                    var peakMm = 0f;
                    for (int i = 0; i < initial.Length; i++)
                    {
                        var v = initial[i];
                        if (v.z < .02f || v.y < 1.46f) continue;
                        if (side == 0 ? Mathf.Abs(v.x) > .04f : side*v.x < .065f) continue;
                        peakMm = Mathf.Max(peakMm, 1000*Vector3.Distance(v, reversed[i]));
                    }
                    return peakMm;
                }
                Debug.Log($"FABRIC reversal mm {Displacement(-1):F2} {Displacement(0):F2} {Displacement(1):F2}");
                foreach (int side in new[]{-1,0,1})
                    Assert.That(Displacement(side), Is.InRange(16f, 60f), "Rear hood mesh motion in a sustained crosswind reversal");
                volume.Settings.windStrength = .035f;
                yield return null;
                Assert.AreEqual(7.5f * .035f, wind.main, .001f);
                var overlay = new GameObject("Gust overlap");
                overlay.transform.SetParent(fixture.transform);
                var gust = overlay.AddComponent<FoliageEnvironmentVolume>();
                gust.priority = 1;
                gust.profile = profile;
                gust.windYaw = 0;
                gust.shape = FoliageVolumeShape.Sphere;
                gust.radius = 1;
                gust.blendDistance = 2;
                gust.transform.position = Vector3.right * 2;
                gust.Settings.overrides |= FoliageOverrides.Gust;
                gust.Settings.gustStrength = .5f;
                gust.Settings.gustFrequency = .5f;
                gust.Settings.turbulence = .8f;
                for (int i = 0; i < 30; i++) yield return null;
                float expected = (.035f + profile.windStrength) * .5f * (1 + .25f * Mathf.Sin((float)gust.GustPhase));
                Assert.AreEqual(expected * 7.5f, wind.main, .001f);
                Assert.AreEqual(.4f, wind.turbulence, .001f);
                Assert.Greater(Vector3.Dot(wind.GetWindDirection(), (Vector3.left + Vector3.forward).normalized), .999f);
                gust.enabled = false;
                volume.profile = UnityEditor.AssetDatabase.LoadAssetAtPath<FoliageEnvironmentProfile>(
                    "Assets/FoliageRegions/Zone01/Profiles/Wind_WindyHighlands_01.asset");
                Assert.IsNotNull(volume.profile);
                volume.windYaw = -120;
                for (int i = 0; i < 60; i++) yield return null;
                frame = 0;
                foreach (var bone in bones) peak[bone] = 0;
                MagicaManager.OnPostSimulation += Measure;
                try
                {
                    for (int i = 0; i < 240; i++) yield return null;
                }
                finally { MagicaManager.OnPostSimulation -= Measure; }
                foreach (var entry in peak) Debug.Log($"Highlands motion {entry.Key.name} {entry.Value:F2} degrees");
                foreach (var entry in peak) Assert.That(entry.Value, Is.InRange(.1f, 35f), entry.Key.name);
                // Edit the same native fields as the root inspector on this disposable instance.
                var parts = actor.GetComponentsInChildren<MagicaCloth>(true);
                var original = parts.ToDictionary(c => c, c => c.SerializeData.wind.influence);
                var cape = parts.Single(c => c.name == "MC Lower cape");
                var folded = parts.Single(c => c.name == "MC Folded hood");
                foreach (var part in parts)
                {
                    using var settings = new UnityEditor.SerializedObject(part);
                    Assert.IsNotNull(settings.FindProperty("serializeData.wind.movingWind"));
                    var influence = settings.FindProperty("serializeData.wind.influence");
                    Assert.IsNotNull(influence);
                    if (part != hood && part != folded) continue;
                    influence.floatValue = part == hood ? 0f : 20f;
                    settings.ApplyModifiedProperties();
                }
                folded.SerializeData.wind.DataValidate();
                Assert.AreEqual(20f, folded.SerializeData.wind.influence);
                Assert.AreEqual(0, hood.SerializeData.wind.influence);
                foreach (var part in parts.Where(c => c != hood && c != folded))
                    Assert.AreEqual(original[part], part.SerializeData.wind.influence, part.name);
                for (int i = 0; i < 90; i++) yield return null;
                frame = 0;
                foreach (var bone in bones) peak[bone] = 0;
                var capeRest = cape.SerializeData.rootBones.ToDictionary(b => b, b => b.localRotation);
                float capePeak = 0;
                void MeasureCape()
                {
                    foreach (var bone in cape.SerializeData.rootBones)
                        if (frame == 1) capeRest[bone] = bone.localRotation;
                        else capePeak = Mathf.Max(capePeak, Quaternion.Angle(capeRest[bone], bone.localRotation));
                }
                MagicaManager.OnPostSimulation += Measure;
                MagicaManager.OnPostSimulation += MeasureCape;
                try
                {
                    yield return null;
                    volume.windYaw = 60;
                    for (int i = 0; i < 90; i++) yield return null;
                }
                finally
                {
                    MagicaManager.OnPostSimulation -= Measure;
                    MagicaManager.OnPostSimulation -= MeasureCape;
                }
                Debug.Log($"Independent wind: hood {peak.Values.Max():F2}, cape {capePeak:F2} degrees");
                Assert.Less(peak.Values.Max(), .5f);
                Assert.Greater(capePeak, 1f);
                actor.GetComponent<ThiefAppearance>().ShowHoodDown();
                yield return null;
                Assert.AreEqual(20f, folded.SerializeData.wind.influence);
                hood.SerializeData.wind.influence = 21f;
                hood.SerializeData.wind.DataValidate();
                Assert.AreEqual(20f, hood.SerializeData.wind.influence);
                env.preview = false;
                yield return null;
                Assert.AreEqual(Shader.GetGlobalFloat("TF_WIND_STRENGTH") * 7.5f, wind.main, .001f);
                Assert.Greater(Vector3.Dot(wind.GetWindDirection(), Vector3.right), .999f);
                env.enabled = false;
                yield return null;
                Assert.IsFalse(wind.enabled);
            }
            finally
            {
                Time.captureDeltaTime = previous;
                Object.Destroy(baked);
                Object.Destroy(actor);
                Object.Destroy(fixture);
                Object.Destroy(profile);
            }
            yield return null;
        }
#endif
        [UnityTest]
        public IEnumerator LiveClothFollowsOutfitsAndRecoversAfterMotion()
        {
            // Give each gust a fixed duration even in uncapped batch mode.
            float previous = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f / 60;
                yield return CheckOutfitMotion();
            }
            finally { Time.captureDeltaTime = previous; }
        }

        static IEnumerator CheckOutfitMotion()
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
                        // Magica integrates AddForce over a simulation step. Exercise both
                        // directions for 0.2 s each, then allow 0.35 s of recovery.
                        if (i < 24)
                            foreach (var c in active) c.AddForce(i < 12 ? Vector3.back : Vector3.forward, 5f);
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
