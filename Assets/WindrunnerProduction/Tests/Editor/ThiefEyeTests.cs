using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Windrunner.Production.Tests
{
    public sealed class ThiefEyeTests
    {
        [TestCase("Thief_Head (NON-NUDE BODY)")]
        [TestCase("Thief_BodyNude")]
        public void BothEyesUseIrisAtlasWithoutChangingSkinOrRig(string part)
        {
            SkinnedMeshRenderer Find(string file) => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Thief/" + file)
                .GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == part);
            var original = Find("Thief - GERG - FINAL.fbx").sharedMesh;
            var renderer = Find("Thief.prefab");
            var mesh = renderer.sharedMesh;
            CollectionAssert.AreEqual(original.vertices, mesh.vertices);
            CollectionAssert.AreEqual(original.bindposes, mesh.bindposes);
            CollectionAssert.AreEqual(original.boneWeights, mesh.boneWeights);
            CollectionAssert.AreEqual(original.triangles, mesh.triangles);
            Assert.AreEqual(original.blendShapeCount, mesh.blendShapeCount);
            var before = original.uv;
            var after = mesh.uv;
            var second = original.uv2;
            var changed = Enumerable.Range(0, after.Length).Where(i => before[i] != after[i]).ToArray();
            Assert.AreEqual(290, changed.Length);
            var animator = renderer.transform.root.GetComponent<Animator>();
            var left = animator.GetBoneTransform(HumanBodyBones.LeftEye);
            var right = animator.GetBoneTransform(HumanBodyBones.RightEye);
            var weights = mesh.boneWeights;
            var bones = renderer.bones;
            foreach (var eye in new[] { left, right })
            {
                Assert.IsNotNull(eye);
                Assert.IsTrue(changed.Any(i => bones[weights[i].boneIndex0] == eye));
            }
            foreach (int i in changed)
            {
                Assert.AreEqual(second[i], after[i]);
                Assert.Less(Vector2.Distance(before[i], new Vector2(1.816069f, .4404477f)), .00001f);
            }
        }
    }
}
