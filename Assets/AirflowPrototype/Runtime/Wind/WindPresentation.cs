using UnityEngine;

namespace AirflowPrototype
{
    public enum WindHands { Animation, Left, Right, Both }
    public enum WindDetail { Low, Medium, High }

    [CreateAssetMenu(menuName="Windrunner/Wind Presentation")]
    public sealed class WindPresentation : ScriptableObject
    {
        public bool effectsEnabled = true;
        public WindDetail quality = WindDetail.High;
        public Material material;
        [Tooltip("Character surface driven by main AirPower. Empty uses the original aura.")]
        public SurfaceWindProfile defaultSurface;
        [Tooltip("Default hand trails on Sling impact and airborne Air Node rewards.")]
        public Material handTrail;
        [ColorUsage(true,true)] public Color air = new Color(.30f,.84f,1f);
        [ColorUsage(true,true)] public Color highlight = new Color(.94f,1f,1f);
        [Header("Main AirPower only")]
        public AnimationCurve emission = AnimationCurve.EaseInOut(0,0,1,1);
        public AnimationCurve coverage = new AnimationCurve(new Keyframe(0,0),new Keyframe(.25f,.31f),new Keyframe(1,1));
        public AnimationCurve length = AnimationCurve.Linear(0,.35f,1,1);
        public AnimationCurve opacity = AnimationCurve.Linear(0,0,1,.84f);
        public AnimationCurve brightness = AnimationCurve.Linear(0,.65f,1,1.35f);
        public AnimationCurve speed = AnimationCurve.Linear(0,.45f,1,1);
        public AnimationCurve turbulence = AnimationCurve.EaseInOut(0,.2f,1,1);
        public AnimationCurve lifetime = AnimationCurve.Linear(0,.19f,1,.52f);
        public AnimationCurve motionTrail = AnimationCurve.Linear(0,0,1,1);
        [Min(.01f)] public float riseSeconds=.19f, fallSeconds=.13f;
        [Header("Flow")]
        [Range(0,2)] public float torso=1, shoulders=1, forearms=1, hands=1, legs=.85f;
        [Range(0,3)] public float ribbonStrength=1, movementResponse=1, animationSpeed=1, flutter=1;
        [Range(0,80)] public float wispsPerSecond=18;
        [Range(.005f,.1f)] public float particleSize=.03f;
        [Range(0,96)] public int maxParticles=40;
        [Header("Air Cast - Animation follows the alternating clip")]
        public WindHands castingHands;
        public Vector3 leftOffset, rightOffset, leftRotation, rightRotation;
        [Range(.05f,.4f)] public float chargeRadius=.18f;
        [Range(.1f,3)] public float chargeStrength=1, releaseStrength=1, projectileStrength=1, impactStrength=1;
        [Range(.05f,.32f)] public float projectileRadius=.15f;
        [Range(.4f,6)] public float trailLength=2.7f;
        [Range(.02f,.12f)] public float convergeSeconds=.065f;
        [Range(.1f,1)] public float releaseSeconds=.23f, impactSeconds=.39f;
        [Range(.2f,3)] public float impactRadius=1.16f;
        [Range(1,2)] public float perfectAccent=1.43f;
        [HideInInspector] public Mesh source;
        [HideInInspector] public WindSample[] surface;
    }

    [System.Serializable]
    public struct WindSample
    {
        public int first, second;
        public Vector3 a,b;
        public float share;
    }
}
