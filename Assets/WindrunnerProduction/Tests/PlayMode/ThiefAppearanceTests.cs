using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Windrunner.Production.Tests
{
    public sealed class ThiefAppearanceTests
    {
        [UnityTest]
        public IEnumerator AppearanceSwitchesKeepProductionRigAndSockets()
        {
            yield return SceneManager.LoadSceneAsync("Assets/AirflowPrototype/Generated/Batch1_Playground.unity");
            yield return null;
            var actor = Object.FindAnyObjectByType<ThiefAppearance>();
            Assert.IsNotNull(actor);
            var animator = actor.GetComponent<Animator>();
            var hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var socket = hand.Find("Left Throw Origin");
            Assert.IsNotNull(socket);
            var pieces = actor.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Where(r => r.name.StartsWith("Thief_")).ToArray();
            Assert.AreEqual(10, pieces.Length);
            Assert.AreEqual(ThiefAppearance.Outfit.HoodDown, actor.Current);
            string[] dressed = { "Thief_Main", "Thief_Head (NON-NUDE BODY)", "Thief_Cloth1", "Thief_Cloth2", "Thief_Cloth3" };
            void Check(params string[] expected)
            {
                CollectionAssert.AreEquivalent(expected, pieces.Where(r => r.enabled && r.gameObject.activeInHierarchy).Select(r => r.name));
                Assert.IsTrue(animator.isActiveAndEnabled && animator.isHuman && animator.hasBoundPlayables);
                Assert.AreSame(hand, animator.GetBoneTransform(HumanBodyBones.LeftHand));
                Assert.AreSame(socket, hand.Find("Left Throw Origin"));
            }
            for (int i = 0; i < 4; i++)
            {
                actor.ShowHoodUp();
                yield return null;
                Check(dressed.Concat(new[] { "Thief_CapeON", "Thief_HairForCape" }).ToArray());
                actor.ShowUnclothed();
                yield return null;
                Check("Thief_BodyNude", "Thief_Hair");
                actor.ShowHoodDown();
                yield return null;
                Check(dressed.Concat(new[] { "Thief_CapeOFF", "Thief_Hair" }).ToArray());
            }
        }
    }
}
