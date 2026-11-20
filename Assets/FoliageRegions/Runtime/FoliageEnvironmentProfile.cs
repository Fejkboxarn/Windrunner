using System;
using UnityEngine;
namespace Windrunner.Foliage
{
    [Flags] public enum FoliageOverrides { None=0, Direction=1, Strength=2, AnimationSpeed=4, Gust=8, Tint=16, Turbulence=32, NativeColorVariance=64 }
    [CreateAssetMenu(menuName="Windrunner/Environment/Foliage region profile")]
    public sealed class FoliageEnvironmentProfile : ScriptableObject
    {
        public FoliageOverrides overrides=FoliageOverrides.Strength;
        [Range(0,2)] public float windStrength=.3f;
        [Range(0,4)] public float animationSpeed=1;
        [Range(0,1)] public float gustStrength;
        [Range(0,3)] public float gustFrequency=.2f;
        [Range(0,4)] public float gustVariation=1;
        [Range(0,1)] public float turbulence=.6f;
        public Color tint=Color.white;
        [Range(0,1)] public float tintStrength;
        [Range(-1,1)] public float hueBias=.1f;
        [Range(0,1)] public float colorIntensity=.1f,brightness;
    }
}
