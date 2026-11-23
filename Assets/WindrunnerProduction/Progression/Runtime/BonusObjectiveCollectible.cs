namespace Windrunner.Production.Progression
{
    /// <summary>Existing interaction/fact contract with availability gating; no second inventory.</summary>
    public sealed class BonusObjectiveCollectible : ProgressionInteraction
    {
        public string questId, objectiveId;
        public override string RejectionReason(ProgressionActor actor, InteractionChannel channel)
        {
            var reason = base.RejectionReason(actor, channel);
            if (reason != null) return reason;
            if (!actor.Service.BonusPresent(questId) || !actor.Service.ObjectiveOpen(questId, objectiveId)) return "Enter the active bonus activity first.";
            if (persistent && actor.Service.HasPersistentFact(factKind, stableId)) return "Already collected.";
            return null;
        }
    }
}
