using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Windrunner.Production.Tests
{
    public sealed class ThiefWindInspectorTests
    {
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
