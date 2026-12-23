using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Windrunner.Production.Tests
{
    public sealed class ThiefWindInspectorTests
    {
        [Test]
        public void RaisedHoodRetainsSourceGeometryAndSkinBindings()
        {
            SkinnedMeshRenderer Hood(string path) => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Thief/" + path)
                .GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "Thief_CapeON");
            var source = Hood("Thief - GERG - FINAL.fbx");
            var equipped = Hood("Thief.prefab");
            var mesh = equipped.sharedMesh;
            CollectionAssert.AreEqual(source.sharedMesh.vertices, mesh.vertices);
            CollectionAssert.AreEqual(source.sharedMesh.triangles, mesh.triangles);
            CollectionAssert.AreEqual(source.sharedMesh.uv, mesh.uv);
            CollectionAssert.AreEqual(source.sharedMesh.bindposes, mesh.bindposes);
            CollectionAssert.AreEqual(source.bones.Select(b => b.name), equipped.bones.Select(b => b.name));
            Assert.IsTrue(equipped.sharedMaterials.All(m => m && m.shader));
            var count = equipped.bones.Length;
            var weights = mesh.boneWeights;
            Assert.AreEqual(mesh.vertexCount, weights.Length);
            Assert.IsTrue(weights.All(w => Mathf.Abs(w.weight0+w.weight1+w.weight2+w.weight3-1) < .001f &&
                w.boneIndex0 < count && w.boneIndex1 < count && w.boneIndex2 < count && w.boneIndex3 < count));
        }

        [Test]
        public void RootInspectorResolvesAndClothEditsUndoIndependently()
        {
            var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Thief/Thief.prefab"));
            UnityEditor.Editor inspector = null;
            try
            {
                var bridge = actor.GetComponents<MonoBehaviour>().Single(c => c.GetType().Name == "ThiefFoliageWind");
                inspector = UnityEditor.Editor.CreateEditor(bridge);
                Assert.AreEqual("ThiefFoliageWindEditor", inspector.GetType().Name);
                var parts = actor.GetComponentsInChildren<MonoBehaviour>(true)
                    .Where(c => c.GetType().Name == "MagicaCloth").ToArray();
                Assert.AreEqual(7, parts.Length);
                foreach (var part in parts)
                {
                    using var data = new SerializedObject(part);
                    var wind = data.FindProperty("serializeData.wind.influence");
                    var airflow = data.FindProperty("serializeData.wind.movingWind");
                    float oldWind = wind.floatValue, oldAirflow = airflow.floatValue;
                    Undo.IncrementCurrentGroup();
                    wind.floatValue = .27f;
                    airflow.floatValue = .37f;
                    Assert.IsTrue(data.ApplyModifiedProperties());
                    Undo.FlushUndoRecordObjects();
                    Undo.PerformUndo();
                    data.Update();
                    Assert.AreEqual(oldWind, wind.floatValue, part.name);
                    Assert.AreEqual(oldAirflow, airflow.floatValue, part.name);
                }
            }
            finally
            {
                if (inspector) Object.DestroyImmediate(inspector);
                Object.DestroyImmediate(actor);
            }
        }
    }
}
