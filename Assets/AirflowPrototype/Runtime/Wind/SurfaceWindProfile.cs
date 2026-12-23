#if UNITY_EDITOR
using System;
using UnityEngine;

namespace AirflowPrototype
{
    [Serializable]
    public sealed class SurfaceBinding
    {
        public Mesh source;
        public Texture2D coordinates;
        public enum Region { Body, Scarf, Hood, Sash, ArmsOnly }
        public Region region;
        [Tooltip("Optional UV0 mask. R arms, G shoulders, B leather torso, A scarf or cloth. White allows the anatomical weights.")]
        public Texture2D paint;
    }

    // Only selected on the disposable preview or an explicit Play Mode override.
    public sealed class SurfaceWindProfile : ScriptableObject
    {
        public Material material;
        [Header("Main AirPower")]
        public AnimationCurve coverage, opacity, speed, brightness;
        [Header("Regional masks")]
        [Range(0,1)] public float arms=1, shoulders=.91f, chest=.49f, scarf=.88f, hood=.48f, sash=.44f;
        [Header("Travel along the surface")]
        [Tooltip("Negative values reverse travel. One unit is one stroke tile per second.")]
        [Range(-2,2)] public float wristToShoulder=.84f, aroundScarf=.72f, acrossLeather=.55f, downCloth=.87f;
        [Range(0,1)] public float deflection=.65f;
        [Range(.5f,2)] public float scale=1;
        public SurfaceBinding[] bindings;
    }
}
#endif
