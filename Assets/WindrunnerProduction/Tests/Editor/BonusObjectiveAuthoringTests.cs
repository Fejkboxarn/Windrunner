using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Windrunner.Production.Editor;
using Windrunner.Production.Progression;

namespace Windrunner.Production.Tests
{
    public sealed class BonusObjectiveAuthoringTests
    {
        [Test] public void TemplatesHaveIndependentIdsAndRequireRealContentAssignments()
        {
            var ids = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 5; i++)
            {
                var q = BonusObjectiveStudio.CreateTemplate(i); Assert.IsTrue(ids.Add(q.id));
                Assert.IsTrue(q.bonusObjective); Assert.IsTrue(q.automaticTurnIn); Assert.AreEqual(QuestKind.Optional, q.kind);
                var definitions = new ProgressionDefinitions(); definitions.quests.Add(q);
                Assert.IsNotEmpty(ProgressionValidation.Validate(definitions), "A placeholder target must not silently validate as usable content.");
            }
        }
        [Test] public void PlacedCollectibleUsesExistingContractsAndUndoRemovesItsWholeHierarchy()
        {
            var player = new GameObject("disposable authoring actor"); GameObject item = null;
            try
            {
                var actor = player.AddComponent<ProgressionActor>();
                var objective = new ObjectiveDefinition { id = "item", kind = FactKind.ItemCollected, definitionId = "supplies" };
                Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
                item = BonusObjectiveStudio.PlaceCollectible(actor, "bonus", objective, null);
                var pickup = item.GetComponentInChildren<BonusObjectiveCollectible>();
                Assert.AreEqual("bonus", pickup.questId); Assert.AreEqual("supplies", pickup.definitionId);
                Assert.AreSame(actor, item.GetComponent<ProgressionFactView>().actor);
                Assert.IsFalse(string.IsNullOrEmpty(pickup.stableId));
                Undo.CollapseUndoOperations(group); Undo.PerformUndo(); Assert.IsTrue(item == null);
                Undo.PerformRedo();
                item = GameObject.Find("Bonus pickup — ");
                Assert.IsNotNull(item); Assert.IsNotNull(item.GetComponentInChildren<BonusObjectiveCollectible>());
            }
            finally { if (item) UnityEngine.Object.DestroyImmediate(item); UnityEngine.Object.DestroyImmediate(player); Undo.ClearAll(); }
        }
        [Test] public void BonusFieldsSaveAndReloadThroughNativeCatalogSerialization()
        {
            string path = "Assets/BonusObjectiveDisposable-" + Guid.NewGuid().ToString("N") + ".asset";
            var catalog = ScriptableObject.CreateInstance<ProgressionCatalog>();
            try
            {
                var q = BonusObjectiveStudio.CreateTemplate(0); q.bonusExitPolicy = BonusExitPolicy.ContinueTracking;
                q.groups[0].anyObjective = true; q.groups[0].objectives[0].alternativeDefinitionIds.Add("second-species"); catalog.definitions.quests.Add(q);
                AssetDatabase.CreateAsset(catalog, path); AssetDatabase.SaveAssetIfDirty(catalog);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var loaded = AssetDatabase.LoadAssetAtPath<ProgressionCatalog>(path).definitions.quests[0];
                Assert.IsTrue(loaded.bonusObjective); Assert.IsTrue(loaded.groups[0].anyObjective);
                Assert.AreEqual(BonusExitPolicy.ContinueTracking, loaded.bonusExitPolicy);
                CollectionAssert.Contains(loaded.groups[0].objectives[0].alternativeDefinitionIds, "second-species");
            }
            finally { AssetDatabase.DeleteAsset(path); }
        }
    }
}
