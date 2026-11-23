using System;
using UnityEngine;

namespace Windrunner.Production.Progression
{
    /// <summary>Explicit player binding and swept volume entry; quest state stays in ProgressionService.</summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class BonusObjectiveRegion : MonoBehaviour
    {
        public ProgressionActor actor;
        public string questId;
        public bool sphere;
        public Vector3 center;
        public Vector3 size = new Vector3(20, 10, 20);
        [Min(.1f)] public float radius = 10;
        public int displayPriority;
        public bool Inside { get; private set; }
        public string Error { get; private set; }
        ProgressionService owner;
        Vector3 previous;
        bool sampled;

        public bool Contains(Vector3 world) => Intersects(world, world);
        public bool Intersects(Vector3 from, Vector3 to)
        {
            var a = transform.InverseTransformPoint(from) - center;
            var b = transform.InverseTransformPoint(to) - center;
            if (sphere)
            {
                var delta = b - a;
                float t = delta.sqrMagnitude > 1e-10f ? Mathf.Clamp01(-Vector3.Dot(a, delta) / delta.sqrMagnitude) : 0;
                return (a + delta * t).sqrMagnitude <= radius * radius;
            }
            float enter = 0, exit = 1;
            var half = size * .5f;
            for (int i = 0; i < 3; i++)
            {
                float delta = b[i] - a[i];
                if (Mathf.Abs(delta) < 1e-7f) { if (Mathf.Abs(a[i]) > half[i]) return false; continue; }
                float first = (-half[i] - a[i]) / delta, last = (half[i] - a[i]) / delta;
                if (first > last) (first, last) = (last, first);
                enter = Mathf.Max(enter, first); exit = Mathf.Min(exit, last);
                if (enter > exit) return false;
            }
            return true;
        }
        public void Sample()
        {
            var service = actor ? actor.Service : null;
            if (service != owner) { Release(); owner = service; }
            if (owner == null || owner.IsDisposed || !actor) return;
            var position = actor.Position;
            bool crossed = sampled && Intersects(previous, position);
            bool inside = Contains(position);
            previous = position; sampled = true;
            try
            {
                // One-frame presence for a complete fast crossing guarantees discovery without a collider callback.
                owner.SetBonusPresence(questId, this, inside || crossed);
                Inside = inside; Error = null;
            }
            catch (Exception e) { if (Error != e.Message) Debug.LogException(e, this); Error = e.Message; }
        }
        void Update() => Sample();
        void OnValidate() { radius = Mathf.Max(.1f, radius); size = Vector3.Max(Vector3.one * .1f, size); }
        void Release()
        {
            if (owner != null && !owner.IsDisposed)
                try { owner.SetBonusPresence(questId, this, false); }
                catch (Exception e) { Debug.LogException(e, this); }
            owner = null; sampled = false; Inside = false;
        }
        void OnDisable() => Release();
        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Inside ? Color.yellow : new Color(.3f, .8f, 1, .7f);
            if (sphere) Gizmos.DrawWireSphere(center, radius); else Gizmos.DrawWireCube(center, size);
        }
    }
}
