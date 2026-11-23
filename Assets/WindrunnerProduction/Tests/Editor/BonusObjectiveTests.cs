using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Windrunner.Production.Progression;
using Windrunner.Production.Progression.Activities;

namespace Windrunner.Production.Tests
{
    public sealed class BonusObjectiveTests
    {
        [Test] public void BonusLayoutKeepsWayfinderGlyphsOutsideItsText()
        {
            var original = new Vector2(120, 270);
            Assert.AreEqual(original, WayfinderRules.AvoidHud(original, null));
            var moved = WayfinderRules.AvoidHud(original, BonusObjectiveHud.ScreenRect);
            Assert.IsFalse(new Rect(moved.x - 100, moved.y - 18, 200, 74).Overlaps(BonusObjectiveHud.ScreenRect));
            Assert.AreEqual(original.x, moved.x);
        }
        public static ProgressionDefinitions Definitions()
        {
            var d = new ProgressionDefinitions();
            d.rewards.Add(new RewardDefinition { id = "bonus-reward", contentId = "dagger-entitlement" });
            d.quests.Add(new QuestDefinition { id = "bonus", kind = QuestKind.Optional, bonusObjective = true, automaticTurnIn = true,
                rewards = new List<string> { "bonus-reward" }, groups = new List<ObjectiveGroup> { new ObjectiveGroup { id = "first",
                    objectives = new List<ObjectiveDefinition> { new ObjectiveDefinition { id = "kill", kind = FactKind.EnemyDefeated, definitionId = "wolf", count = 2 } } } } });
            return d;
        }
        static GameplayFact Kill(string ticket, string definition = "wolf") => new GameplayFact { playerId = "p", occurrenceId = ticket, targetId = ticket, definitionId = definition, kind = FactKind.EnemyDefeated, verified = true };
        [Test] public void EntryExitReentryPreservesProgressAndDeduplicates()
        {
            using var service = new ProgressionService(Definitions(), "p", new MemoryProgressionStore());
            var region = new object(); service.SetBonusPresence("bonus", region, true);
            Assert.IsTrue(service.Observe(Kill("a"))); Assert.IsFalse(service.Observe(Kill("a")));
            service.SetBonusPresence("bonus", region, false); Assert.IsFalse(service.Observe(Kill("b")));
            service.SetBonusPresence("bonus", region, true); Assert.IsTrue(service.Observe(Kill("b")));
            Assert.AreEqual(QuestStatus.Completed, service.Status("bonus")); Assert.AreEqual(1, service.Snapshot().rewards.Count);
        }
        [Test] public void ReloadCannotRestoreRegionPresenceOrRepeatReward()
        {
            var store = new MemoryProgressionStore(); var d = Definitions();
            using (var s = new ProgressionService(d, "p", store)) { s.SetBonusPresence("bonus", this, true); s.Observe(Kill("a")); }
            using (var s = new ProgressionService(d, "p", store))
            {
                Assert.IsFalse(s.Observe(Kill("b"))); s.SetBonusPresence("bonus", this, true); s.Observe(Kill("b"));
            }
            using var loaded = new ProgressionService(d, "p", store);
            loaded.SetBonusPresence("bonus", this, true); Assert.IsFalse(loaded.Observe(Kill("c")));
            Assert.AreEqual(1, loaded.Snapshot().rewards.Count);
        }
        [Test] public void OverlappingOwnersDoNotHideAnotherRegion()
        {
            using var s = new ProgressionService(Definitions(), "p", new MemoryProgressionStore());
            var second = new object(); s.SetBonusPresence("bonus", this, true); s.SetBonusPresence("bonus", second, true);
            s.SetBonusPresence("bonus", this, false); Assert.IsTrue(s.BonusPresent("bonus")); Assert.IsTrue(s.Observe(Kill("a")));
        }
        [Test] public void ContinueOutsideMustBeExplicit()
        {
            var d = Definitions(); d.quests[0].bonusExitPolicy = BonusExitPolicy.ContinueTracking;
            using var s = new ProgressionService(d, "p", new MemoryProgressionStore()); s.SetBonusPresence("bonus", this, true); s.SetBonusPresence("bonus", this, false);
            Assert.IsTrue(s.Observe(Kill("a")));
        }
        [Test] public void ResetDoesNotReplayOldDeathTickets()
        {
            var d = Definitions(); d.quests[0].bonusExitPolicy = BonusExitPolicy.ResetAttempt;
            using var s = new ProgressionService(d, "p", new MemoryProgressionStore()); s.SetBonusPresence("bonus", this, true); s.Observe(Kill("a"));
            s.SetBonusPresence("bonus", this, false); s.SetBonusPresence("bonus", this, true);
            Assert.AreEqual(0, s.Snapshot().quests[0].objectives[0].count); Assert.IsFalse(s.Observe(Kill("a")));
        }
        [Test] public void StoryAndBonusReceiveSameVerifiedDeath()
        {
            var d = Definitions(); var ordinary = JsonUtility.FromJson<QuestDefinition>(JsonUtility.ToJson(d.quests[0]));
            ordinary.id = "ordinary"; ordinary.bonusObjective = false; ordinary.automaticTurnIn = false; d.quests.Add(ordinary);
            using var s = new ProgressionService(d, "p", new MemoryProgressionStore()); s.Accept("ordinary"); s.Track("ordinary"); s.SetBonusPresence("bonus", this, true); s.Observe(Kill("a"));
            Assert.IsTrue(s.Snapshot().quests.All(q => q.objectives[0].count == 1)); Assert.AreEqual("ordinary", s.Snapshot().trackedQuestId);
        }
        [Test] public void AlternateDefinitionsAndAnyGroupAreExplicit()
        {
            var d = Definitions(); var group = d.quests[0].groups[0]; group.anyObjective = true;
            group.objectives[0].alternativeDefinitionIds.Add("spider");
            group.objectives.Add(new ObjectiveDefinition { id = "item", definitionId = "supply", kind = FactKind.ItemCollected });
            using var s = new ProgressionService(d, "p", new MemoryProgressionStore()); s.SetBonusPresence("bonus", this, true);
            Assert.IsTrue(s.Observe(Kill("a", "spider")));
            s.Observe(new GameplayFact { playerId = "p", occurrenceId = "item", targetId = "supply-1", definitionId = "supply", kind = FactKind.ItemCollected, verified = true });
            Assert.AreEqual(QuestStatus.Completed, s.Status("bonus"));
        }
        [TestCase(FactKind.EnemyDefeated)] [TestCase(FactKind.ItemCollected)]
        public void StoryAndBonusShareQualifiedEventsAndReloadWithoutDuplicateRewards(FactKind kind)
        {
            var d=Definitions();var objective=d.quests[0].groups[0].objectives[0];objective.kind=kind;objective.uniqueTargets=true;
            var story=JsonUtility.FromJson<QuestDefinition>(JsonUtility.ToJson(d.quests[0]));
            story.id="story";story.kind=QuestKind.Story;story.bonusObjective=false;story.automaticTurnIn=false;
            story.characterId="npc";story.chapterId="chapter";d.quests.Add(story);
            d.cutscenes.Add(new CutsceneDefinition{id="film"});
            d.relationships.Add(new RelationshipDefinition{id="npc",ranks=new List<string>{"rank"},chapters=new List<ChapterDefinition>{new ChapterDefinition{id="chapter",questId="story",cutsceneId="film",rank=1}}});
            var store=new MemoryProgressionStore();
            GameplayFact Fact(string ticket,string definition="wolf")=>new GameplayFact{playerId="p",occurrenceId=ticket,targetId=ticket,definitionId=definition,kind=kind,verified=true,persistent=kind==FactKind.ItemCollected};
            using(var s=new ProgressionService(d,"p",store))
            {
                s.Accept("story");s.SetBonusPresence("bonus",this,true);var overlap=new object();s.SetBonusPresence("bonus",overlap,true);
                s.Observe(Fact("wrong","unrelated"));Assert.IsTrue(s.Snapshot().quests.All(q=>q.objectives.All(o=>o.count==0)));
                s.Observe(Fact("a"));Assert.IsFalse(s.Observe(Fact("a")));s.SetBonusPresence("bonus",this,false);
                s.Observe(Fact("b"));Assert.AreEqual(QuestStatus.ReadyToTurnIn,s.Status("story"));Assert.AreEqual(QuestStatus.Completed,s.Status("bonus"));
                Assert.AreEqual(0,s.Snapshot().relationships.SingleOrDefault()?.rank??0,"Bonus completion cannot advance NPC ranks");
                Assert.IsTrue(s.TurnIn("story"));Assert.IsFalse(s.TurnIn("story"));
            }
            using var loaded=new ProgressionService(d,"p",store);loaded.SetBonusPresence("bonus",this,true);
            Assert.IsFalse(loaded.Observe(Fact("b")));Assert.AreEqual(2,loaded.Snapshot().rewards.Count,"One transaction per quest; shared entitlement remains idempotent");
            Assert.IsTrue(loaded.Snapshot().quests.All(q=>q.status==QuestStatus.Completed && q.objectives.Single().count==2));
        }
        [TestCase("xp")] [TestCase("reputation")] public void UnsupportedRewardsAreRejected(string kind)
        {
            var d = Definitions(); d.rewards[0].kind = kind;
            Assert.Throws<ArgumentException>(() => new ProgressionService(d, "p", new MemoryProgressionStore()));
        }
        [Test] public void RealPursuitCaptureCompletesCombinedBonusWithoutStoryRankChanges()
        {
            var d = Definitions(); d.challenges.Add(new ChallengeDefinition { id = "pursuit", resultKind = FactKind.TraversalCompleted });
            d.quests[0].groups[0].objectives.Add(new ObjectiveDefinition { id = "catch", definitionId = "pursuit", kind = FactKind.TraversalCompleted });
            using var s = new ProgressionService(d, "p", new MemoryProgressionStore()); s.SetBonusPresence("bonus", this, true);
            s.Observe(Kill("a")); s.Observe(Kill("b")); Assert.AreEqual(QuestStatus.Active, s.Status("bonus"));
            var binding = new ActivityProgression(s, "pursuit", "test"); Assert.IsTrue(binding.Begin());
            var definition = new PursuitDefinition { challengeId = "pursuit", capture = ActivationMethod.Cast, mode = PursuitMode.Air };
            definition.points.Add(new PursuitWaypoint()); definition.points.Add(new PursuitWaypoint { position = Vector3.forward * 10 });
            var pursuit = new PursuitSession(definition, binding.Complete); pursuit.Begin(Vector3.zero);
            Assert.IsTrue(pursuit.TryCapture(ActivationMethod.Cast, Vector3.zero, true));
            Assert.IsFalse(pursuit.TryCapture(ActivationMethod.Cast, Vector3.zero, true));
            Assert.AreEqual(QuestStatus.Completed, s.Status("bonus")); Assert.IsEmpty(s.Snapshot().relationships); Assert.AreEqual(1, s.Snapshot().rewards.Count);
        }
        sealed class FailingStore : IProgressionStore
        {
            public bool fail; readonly MemoryProgressionStore inner = new MemoryProgressionStore();
            public ProgressionState Load() => inner.Load();
            public void Commit(ProgressionState state) { if (fail) throw new IOException("test"); inner.Commit(state); }
        }
        [Test] public void FailedCompletionCanRetryWithoutRewardOrProgressDuplication()
        {
            var store = new FailingStore(); using var s = new ProgressionService(Definitions(), "p", store);
            s.SetBonusPresence("bonus", this, true); s.Observe(Kill("a")); store.fail = true;
            Assert.Throws<IOException>(() => s.Observe(Kill("b"))); Assert.AreEqual(QuestStatus.Active, s.Status("bonus")); Assert.IsEmpty(s.Snapshot().rewards);
            store.fail = false; Assert.IsTrue(s.Observe(Kill("b"))); Assert.AreEqual(1, s.Snapshot().rewards.Count);
        }
        [TestCase(false)] [TestCase(true)] public void SweptVolumeDetectsFastCrossingAndRotation(bool sphere)
        {
            var go = new GameObject("disposable region");
            try
            {
                var r = go.AddComponent<BonusObjectiveRegion>(); r.sphere = sphere; r.radius = 1; r.size = Vector3.one * 2;
                go.transform.rotation = Quaternion.Euler(0, 43, 0);
                Assert.IsTrue(r.Intersects(Vector3.left * 40, Vector3.right * 40));
                Assert.IsFalse(r.Intersects(new Vector3(-40, 5, 0), new Vector3(40, 5, 0)));
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
