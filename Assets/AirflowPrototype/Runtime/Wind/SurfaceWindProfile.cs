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
        public enum Region { Body, Scarf, Hood, Sash, ArmsOnly, Exposed }
        public Region region;
        [Tooltip("Optional UV0 mask. Exposed skin uses RGB for arms, fingers and neck. Full surface uses RGBA for arms, shoulders, torso and cloth.")]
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
        [Header("Exposed skin only")]
        [Tooltip("Peak outward movement in millimetres at full power. Smaller scales apply at the fingers and neck. Zero keeps the current flush.")]
        [Range(0,25)] public float liftMillimetres;
        [Range(0,1)] public float fingers=1, neck=1;
        [Range(-2,2)] public float alongFingers=.9f, upNeck=.54f;
        public bool SkinOnly=>bindings!=null && bindings.Length>0 && bindings[0]?.region==SurfaceBinding.Region.Exposed;
    }
}
#endif
