#if UNITY_EDITOR
using UnityEngine;

namespace AirflowPrototype
{
    public enum WindDirectionStudy { WhisperingCurrents, StormThreads, TempestEnergy }

    // Only the Editor can opt a particular WindFlow into a study. No Resources entry or scene binding.
    public sealed class WindStudyProfile : ScriptableObject
    {
        public WindDirectionStudy direction;
        public Material material;
        [ColorUsage(true, true)] public Color air, edge;
        [Range(0, 2)] public float intensity = 1;
        [Range(.2f, 2)] public float width = 1;
        [Range(.2f, 2)] public float tempo = 1;
        [Range(0, 2)] public float lift = 1;
        [Range(0, 2)] public float trailing = 1;
        [Range(0, 2)] public float turbulence = 1;
        [Range(0, 20)] public float detachPerSecond = 6;
        public AnimationCurve strength = AnimationCurve.Linear(0, 0, 1, 1);
    }
}
#endif
