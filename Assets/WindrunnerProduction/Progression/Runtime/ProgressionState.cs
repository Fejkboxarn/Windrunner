using System;
using System.Collections.Generic;

namespace Windrunner.Production.Progression
{
    [Serializable] public sealed class GameplayFact
    {
        public string occurrenceId, playerId, definitionId, targetId, regionId, attemptId;
        public FactKind kind;
        public bool verified, persistent;
        public float seconds;
    }
    [Serializable] public sealed class ObjectiveRecord
    {
        public string id;
        public int count;
        public List<string> occurrences = new List<string>();
        public List<string> targets = new List<string>();
    }
    [Serializable] public sealed class QuestRecord
    {
        public string id;
        public QuestStatus status;
        public List<string> receivedOccurrences = new List<string>();
        public List<ObjectiveRecord> objectives = new List<ObjectiveRecord>();
    }
    [Serializable] public sealed class RelationshipRecord
    {
        public string id;
        public int rank;
        public List<string> chapters = new List<string>();
    }
    [Serializable] public sealed class RewardClaim
    {
        public string id, rewardId, kind, contentId;
        public int amount;
    }
    [Serializable] public sealed class CutsceneRecord { public string id; public CinematicStatus status; }
    [Serializable] public sealed class ChallengeRecord
    {
        public string id;
        public bool discovered, completed;
        public float personalBest;
        public List<string> successfulAttempts = new List<string>();
    }
    [Serializable] public sealed class PuzzleRecord
    {
        public string id;
        public bool solved;
        public List<string> mechanisms = new List<string>();
    }
    [Serializable] public sealed class DaggerCooldown
    {
        public string effectId;
        public float remaining;
    }
    [Serializable] public sealed class DaggerReserve
    {
        public string pairId;
        public float amount;
    }
    [Serializable] public sealed class DaggerLoadout
    {
        public bool initialized;
        public string equipped; // Legacy pair mirror, empty for mixed equipment.
        public bool handsInitialized;
        public string leftHand, rightHand;
        public string Left => handsInitialized ? leftHand : equipped;
        public string Right => handsInitialized ? rightHand : equipped;
        public void SetHands(string left, string right)
        {
            leftHand = left ?? "";
            rightHand = right ?? "";
            equipped = leftHand == rightHand ? leftHand : "";
            handsInitialized = true;
        }
        public bool sheathed;
        public List<string> owned = new List<string>();
        public List<DaggerCooldown> cooldowns = new List<DaggerCooldown>();
        public List<DaggerReserve> reserves = new List<DaggerReserve>();
        public float Stored(string pairId)
        {
            if (reserves != null)
                foreach (var entry in reserves) if (entry.pairId == pairId) return entry.amount;
            return 0;
        }
        public void SetStored(string pairId, float amount)
        {
            reserves ??= new List<DaggerReserve>();
            reserves.RemoveAll(entry => entry.pairId == pairId);
            if (amount > 0) reserves.Add(new DaggerReserve { pairId = pairId, amount = amount });
        }
        public float Remaining(string id) => cooldowns.Find(c=>c.effectId==id)?.remaining ?? 0f;
        public void Advance(float seconds)
        {
            if(seconds<=0)return;
            for(int i=cooldowns.Count-1;i>=0;i--)
            {
                cooldowns[i].remaining-=seconds;
                if(cooldowns[i].remaining<=0)cooldowns.RemoveAt(i);
            }
        }
    }
    [Serializable] public sealed class ProgressionState
    {
        public DaggerLoadout daggers;
        public int schemaVersion = 1;
        public string playerId, trackedQuestId;
        public List<QuestRecord> quests = new List<QuestRecord>();
        public List<RelationshipRecord> relationships = new List<RelationshipRecord>();
        public List<RewardClaim> rewards = new List<RewardClaim>();
        public List<CutsceneRecord> cutscenes = new List<CutsceneRecord>();
        public List<GameplayFact> persistentFacts = new List<GameplayFact>();
        public List<ChallengeRecord> challenges = new List<ChallengeRecord>();
        public List<PuzzleRecord> puzzles = new List<PuzzleRecord>();
        public List<string> equipmentReferences = new List<string>();
    }
    public interface IObjectiveEvaluator { bool Matches(ObjectiveDefinition objective, GameplayFact fact); }
    public sealed class FactObjectiveEvaluator : IObjectiveEvaluator
    {
        public bool Matches(ObjectiveDefinition o, GameplayFact f) => f.verified && o.kind == f.kind &&
            ((string.IsNullOrEmpty(o.definitionId) && (o.alternativeDefinitionIds == null || o.alternativeDefinitionIds.Count == 0)) || o.definitionId == f.definitionId || o.alternativeDefinitionIds?.Contains(f.definitionId) == true) &&
            (string.IsNullOrEmpty(o.regionId) || o.regionId == f.regionId) &&
            (o.maximumSeconds <= 0 || f.seconds <= o.maximumSeconds);
    }
}
