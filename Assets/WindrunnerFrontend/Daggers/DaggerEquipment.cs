using System;
using Windrunner.Production.Diagnostics;
using AirflowPrototype;
using Windrunner.Production.Progression;
namespace Windrunner.Daggers
{
    // The slot owns intent. A committed attack wins over a cosmetic transfer,
    // which in turn waits only while its exact authored action is still playing.
    internal sealed class DaggerPlacement
    {
        string transfer;
        float recoveryUntil;
        float? drawnUntil;
        public bool SlingDrawn => drawnUntil.HasValue;
        public bool TransferPending => transfer != null;
        public bool DueToSheathe(float now) => now >= drawnUntil;
        public void Launched(float now, float seconds)
        {
            transfer = null;
            drawnUntil = seconds > 0 ? now + seconds : (float?)null;
        }
        public void Begin(string action) { drawnUntil = null; transfer = action; }
        // Cancelling a later charge must not discard the previous launch's deadline.
        public void CancelSling() { transfer = null; recoveryUntil = 0; }
        public void Reset() { CancelSling(); drawnUntil = null; }
        public bool Resolve(bool preference, bool attack, bool impact, float now, float recovery,
            string action, float progress, float switchAt, bool current)
        {
            if (attack)
            {
                transfer = null;
                recoveryUntil = impact ? now + recovery : 0;
                return false;
            }
            if (SlingDrawn || (action == "SlingImpact" && now < recoveryUntil)) return false;
            recoveryUntil = 0;
            if (transfer != null && action == transfer && progress < switchAt) return current;
            transfer = null;
            return preference;
        }
    }

    public sealed class DaggerEquipment
    {
        readonly ProgressionService progression;
        public readonly DaggerCatalog Catalog;
        readonly AirPower power;
        int lastActivation=-1;
        public DaggerPair LeftHand => Catalog.Find(progression.LeftDagger);
        public DaggerPair RightHand => Catalog.Find(progression.RightDagger);
        public DaggerPair InHand(DaggerHand hand) => hand == DaggerHand.LeftHand ? LeftHand : RightHand;
        public bool Supports(NodeAbility ability) =>
            (LeftHand && LeftHand.nodeAbility == ability) || (RightHand && RightHand.nodeAbility == ability);
        // Existing activation, reserve and HUD use a single pair-wide active effect.
        public DaggerPair Equipped
        {
            get
            {
                var left = LeftHand;
                if (left && left.active) return left;
                var right = RightHand;
                return right && right.active ? right : left ? left : right;
            }
        }
        public event Action<DaggerPair> EquippedChanged, Activated;
        public event Action<float> ReserveChanged;
        #if UNITY_EDITOR
        public bool DeveloperUnlimitedReserve { get; set; }
#else
        private bool DeveloperUnlimitedReserve => false;
#endif
        public float Stored(DaggerPair pair) => pair && DeveloperUnlimitedReserve && pair.active is SecondWind wind ? wind.capacity : pair ? progression.StoredDaggerReserve(pair.id) : 0;
        public void Listen(bool enabled)
        {
            if (!power) return;
            power.RewardOverflow -= Collect;
            power.ReturnBlocked = enabled ? DeliveryBlocked : null;
            if (enabled) power.RewardOverflow += Collect;
        }
        bool DeliveryBlocked() => progression.IsDisposed || progression.ReserveWriteError != null;
        void Collect(AirPowerRewardSource source, float excess)
        {
            if(DeveloperUnlimitedReserve)return;
            RewardProbe.Begin(RewardProbe.Phase.OverflowRules);
            var pair = Equipped;
            if (!pair || !(pair.active is SecondWind wind) || (wind.eligibleSources & source) == 0) return;
            float old = Stored(pair);
            float next = UnityEngine.Mathf.Min(wind.capacity, old + excess * wind.storageRatio);
            if (next == old) return;
            RewardProbe.End(RewardProbe.Phase.OverflowRules);
            progression.CollectReserve(pair.id, next, UnityEngine.Time.frameCount);
            RewardProbe.Begin(RewardProbe.Phase.ReserveHud);
            ReserveChanged?.Invoke(next - old);
            RewardProbe.End(RewardProbe.Phase.ReserveHud);
        }
        public bool Owns(DaggerPair pair)=>pair && progression.OwnsDagger(pair.id);
        public DaggerEquipment(DaggerCatalog catalog,ProgressionService service,AirPower resource)
        {
            Catalog=catalog;progression=service;power=resource;
            Synchronize();
        }
        public void Synchronize()
        {
            var state=progression.ReadDaggers();bool changed=false;
            if(!state.initialized)
            {
                state=new DaggerLoadout();
                foreach(var p in Catalog.startingPairs)if(p && Catalog.Find(p.id)==p && !state.owned.Contains(p.id))state.owned.Add(p.id);
                state.equipped=Catalog.initialPair?Catalog.initialPair.id:"";state.initialized=true;changed=true;
            }
            foreach(var pair in Catalog.pairs)
                if(pair && !string.IsNullOrEmpty(pair.unlockContentId) && !state.owned.Contains(pair.id) && progression.HasUnlock(pair.unlockContentId))
                {state.owned.Add(pair.id);changed=true;}
            if (!state.handsInitialized)
            {
                foreach (var pair in Catalog.startingPairs)
                    if (pair && pair.grantOnHandMigration && Catalog.Find(pair.id) == pair && !state.owned.Contains(pair.id))
                        state.owned.Add(pair.id);
                state.SetHands(state.equipped, state.equipped);
                changed = true;
            }
            string Valid(string id) => !string.IsNullOrEmpty(id) && Catalog.Find(id) && state.owned.Contains(id) ? id : "";
            var left = Valid(state.Left);
            var right = Valid(state.Right);
            if (left != state.Left || right != state.Right)
            {
                state.SetHands(left, right);
                changed = true;
            }
            foreach (var pair in Catalog.pairs)
            {
                if (!pair || !(pair.active is SecondWind wind)) continue;
                if (state.cooldowns.RemoveAll(c => c.effectId == wind.id) > 0) changed = true;
                if (state.Stored(pair.id) > wind.capacity)
                {
                    state.SetStored(pair.id, wind.capacity);
                    changed = true;
                }
            }
            if(changed)progression.SaveDaggers(state);
        }
        public bool PrefersSheathed => progression.DaggersSheathed;
        public void ToggleSheathe()
        {
            if (!Equipped) return;
            var state = progression.ReadDaggers();
            state.sheathed = !state.sheathed;
            progression.SaveDaggers(state);
        }

        public bool Equip(DaggerPair pair) => SetHands(pair, pair);

        public bool EquipHand(DaggerHand hand, DaggerPair pair)
        {
            if (hand == DaggerHand.LeftHand) return SetHands(pair, RightHand);
            return hand == DaggerHand.RightHand && SetHands(LeftHand, pair);
        }

        bool SetHands(DaggerPair left, DaggerPair right)
        {
            bool Valid(DaggerPair pair) => !pair || (Catalog.Find(pair.id) == pair && Owns(pair));
            if (!Valid(left) || !Valid(right) || (left == LeftHand && right == RightHand)) return false;
            var state = progression.ReadDaggers();
            state.SetHands(left ? left.id : "", right ? right.id : "");
            progression.SaveDaggers(state);
            EquippedChanged?.Invoke(Equipped);
            return true;
        }

        public void ReconcileEquippedCapacity()
        {
            var pair = Equipped;
            if (!DeveloperUnlimitedReserve && pair && pair.active is SecondWind wind && Stored(pair) > wind.capacity)
            {
                Synchronize();
                ReserveChanged?.Invoke(0);
            }
        }
        public string Status(DaggerPair pair, bool includeBalance=true)
        {
            if (!pair || !pair.active) return "No active ability";
            float stored = Stored(pair);
            string status = pair.active.Unavailable(power, stored) ?? "Ready";
            return includeBalance && pair.active is SecondWind wind ? $"{stored:0.#}/{wind.capacity:0.#} \u00b7 {status}" : status;
        }
        public bool TryActivate(bool permitted, int pressFrame)
        {
            var pair = Equipped;
            if (!permitted || pressFrame == lastActivation || !pair || !pair.active) return false;
            float stored = Stored(pair);
            if (pair.active is SecondWind wind) stored = UnityEngine.Mathf.Min(stored, wind.capacity);
            if (pair.active.Unavailable(power, stored) != null) return false;
            if(!DeveloperUnlimitedReserve)progression.SetDaggerReserve(pair.id, 0);
            lastActivation = pressFrame;
            pair.active.Execute(power, stored);
            ReserveChanged?.Invoke(-stored);
            Activated?.Invoke(pair);
            return true;
        }
    }
}
