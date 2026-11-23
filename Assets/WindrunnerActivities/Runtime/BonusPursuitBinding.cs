using UnityEngine;
using Windrunner.Production.Progression;
using Windrunner.Production.Progression.Activities;

namespace Windrunner.Activities
{
    /// <summary>Optional area lifecycle adapter. PursuitHost retains all movement and capture authority.</summary>
    public sealed class BonusPursuitBinding : MonoBehaviour
    {
        public BonusObjectiveRegion region;
        public PursuitHost pursuit;
        [Min(0)] public float retryDelay = 2;
        public bool restartAfterCapture;
        float retryAt;
        PursuitState? observed;
        void Update()
        {
            if (!region || !pursuit || !region.actor || region.actor.Service == null) return;
            // Explicit identity/binding errors must not hijack another (e.g. story) pursuit.
            if (pursuit.actor != region.actor || pursuit.requiredActiveQuest != region.questId) return;
            if (!region.isActiveAndEnabled || !region.actor.Service.CanCreditQuest(region.questId))
            { pursuit.Cancel(); observed = null; retryAt = 0; return; }
            var state = pursuit.Session?.State;
            if (state != observed) { observed = state; retryAt = Time.time + retryDelay; }
            if (state == PursuitState.Pursuing || state == PursuitState.Waiting || state == PursuitState.Reacting) return;
            if (state == PursuitState.Captured && !restartAfterCapture) return;
            if (Time.time >= retryAt) { pursuit.Begin(); retryAt = Time.time + retryDelay; }
        }
        void OnDisable()
        {
            if (region && pursuit && pursuit.actor == region.actor && pursuit.requiredActiveQuest == region.questId) pursuit.Cancel();
            observed = null; retryAt = 0;
        }
    }
}
