using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Windrunner.Production.Input;
using Windrunner.Production.Progression;
using Windrunner.Production.Progression.Activities;

namespace Windrunner.Production.Tests
{
    public sealed class BonusObjectiveLifecycleTests
    {
        [UnityTest] public IEnumerator BonusPursuitCancelsOutsideAndRestartsWithoutConsumingCapture()
        {
            var d = new ProgressionDefinitions();
            d.challenges.Add(new ChallengeDefinition { id = "capture", resultKind = FactKind.TraversalCompleted });
            d.quests.Add(new QuestDefinition { id = "bonus", kind = QuestKind.Optional, bonusObjective = true, automaticTurnIn = true,
                groups = new List<ObjectiveGroup> { new ObjectiveGroup { id = "g", objectives = new List<ObjectiveDefinition> { new ObjectiveDefinition { id = "catch", definitionId = "capture", kind = FactKind.TraversalCompleted } } } } });
            var service = new ProgressionService(d, "p", new MemoryProgressionStore());
            var root = new GameObject("disposable pursuit"); root.SetActive(false);
            var player = new GameObject("disposable actor"); var regionObject = new GameObject("disposable area");
            var profile = ScriptableObject.CreateInstance<PursuitProfile>();
            void Set(object o, string field, object value) => o.GetType().GetField(field).SetValue(o, value);
            try
            {
                var actor = player.AddComponent<ProgressionActor>(); actor.Bind(service, null);
                var region = regionObject.AddComponent<BonusObjectiveRegion>(); region.actor = actor; region.questId = "bonus"; region.size = Vector3.one * 4; region.Sample();
                var target = new GameObject("capture target"); target.transform.SetParent(root.transform);
                profile.definition.challengeId = "capture"; profile.definition.mode = PursuitMode.Air; profile.definition.speed = 0; profile.definition.startDelay = 0;
                profile.definition.capture = ActivationMethod.Cast; profile.definition.points.Add(new PursuitWaypoint()); profile.definition.points.Add(new PursuitWaypoint { position = Vector3.forward * 10 });
                var hostType = System.Type.GetType("Windrunner.Activities.PursuitHost, Assembly-CSharp", true);
                var host = root.AddComponent(hostType); Set(host, "actor", actor); Set(host, "profile", profile); Set(host, "target", target.transform);
                Set(host, "requiredActiveQuest", "bonus"); Set(host, "requiredObjectiveId", "catch");
                var binding = root.AddComponent(System.Type.GetType("Windrunner.Activities.BonusPursuitBinding, Assembly-CSharp", true));
                Set(binding, "region", region); Set(binding, "pursuit", host); Set(binding, "retryDelay", 0f); root.SetActive(true);
                yield return null; yield return null;
                Assert.IsNotNull(hostType.GetProperty("Session").GetValue(host));
                player.transform.position = Vector3.right * 30; yield return null; yield return null; yield return null;
                Assert.IsFalse((bool)hostType.GetMethod("Capture").Invoke(host, new object[] { ActivationMethod.Cast, true }));
                Assert.AreEqual(QuestStatus.Active, service.Status("bonus"));
                player.transform.position = Vector3.zero; yield return null; yield return null;
                Assert.IsTrue((bool)hostType.GetMethod("Capture").Invoke(host, new object[] { ActivationMethod.Cast, true }));
                Assert.AreEqual(QuestStatus.Completed, service.Status("bonus"));
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(regionObject); Object.DestroyImmediate(player); Object.DestroyImmediate(profile); service.Dispose(); }
        }
        [UnityTest] public IEnumerator EntryFastCrossingMenusCollectAndReloadPreserveAuthority()
        {
            var catalog = ScriptableObject.CreateInstance<ProgressionCatalog>();
            catalog.definitions.quests.Add(new QuestDefinition { id = "bonus", displayName = "Test", kind = QuestKind.Optional, bonusObjective = true, automaticTurnIn = true,
                groups = new List<ObjectiveGroup> { new ObjectiveGroup { id = "g", objectives = new List<ObjectiveDefinition> { new ObjectiveDefinition { id = "item", definitionId = "item", kind = FactKind.ItemCollected, count = 2, uniqueTargets = true } } } } });
            var store = new MemoryProgressionStore();
            var service = new ProgressionService(catalog.definitions, "p", store);
            var actions = ScriptableObject.CreateInstance<InputActionAsset>();
            actions.AddActionMap("Gameplay").AddAction("Move", InputActionType.Value, "<Gamepad>/leftStick").expectedControlType = "Vector2";
            actions.AddActionMap("System").AddAction("Pause", binding: "<Keyboard>/escape");
            actions.AddActionMap("UI").AddAction("Cancel");
            var input = new WindrunnerInputService(actions);
            var player = new GameObject("disposable player"); var volume = new GameObject("disposable volume"); var item = new GameObject("disposable item");
            try
            {
                var actor = player.AddComponent<ProgressionActor>(); actor.Bind(service, input);
                var region = volume.AddComponent<BonusObjectiveRegion>(); region.actor = actor; region.questId = "bonus"; region.size = Vector3.one * 2;
                var hud = player.AddComponent<BonusObjectiveHud>(); hud.actor = actor; hud.catalog = catalog; hud.regions = new[] { region };
                player.transform.position = Vector3.left * 40; region.Sample(); player.transform.position = Vector3.right * 40; region.Sample();
                Assert.AreEqual(QuestStatus.Active, service.Status("bonus"));
                player.transform.position = Vector3.zero; yield return null;
                Assert.IsTrue(hud.Visible);
                using (input.BlockGameplay())
                {
                    Assert.IsFalse(hud.Visible);
                    using (input.BlockGameplay()) Assert.IsFalse(hud.Visible);
                    Assert.IsFalse(hud.Visible);
                }
                Assert.IsTrue(hud.Visible);
                var pickup = item.AddComponent<BonusObjectiveCollectible>(); pickup.questId = "bonus"; pickup.objectiveId = "item";
                pickup.stableId = "one"; pickup.definitionId = "item"; pickup.factKind = FactKind.ItemCollected; pickup.persistent = true;
                Assert.IsTrue(pickup.TryUse(actor, InteractionChannel.Input)); Assert.IsFalse(pickup.TryUse(actor, InteractionChannel.Input));
                player.transform.position = Vector3.right * 20; yield return null; yield return null;
                Assert.IsFalse(hud.Visible); Assert.AreEqual(1, service.Snapshot().quests[0].objectives[0].count);
                volume.SetActive(false); service.Dispose();
                service = new ProgressionService(catalog.definitions, "p", store); actor.Bind(service, input);
                player.transform.position = Vector3.zero; volume.SetActive(true); yield return null;
                pickup.stableId = "two"; Assert.IsTrue(pickup.TryUse(actor, InteractionChannel.Input));
                Assert.AreEqual(QuestStatus.Completed, service.Status("bonus"));
                yield return null; Assert.IsFalse(hud.Visible);
            }
            finally
            {
                Object.DestroyImmediate(volume); Object.DestroyImmediate(player); Object.DestroyImmediate(item);
                service.Dispose(); input.Dispose(); Object.DestroyImmediate(actions); Object.DestroyImmediate(catalog);
            }
        }
    }
}
