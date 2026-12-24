using UnityEngine;
namespace Windrunner.Daggers
{
    public enum DaggerHand { LeftHand, RightHand }
    public enum NodeAbility { AirCast = 0, AirSling = 1 }

    [CreateAssetMenu(menuName="Windrunner/Daggers/Pair")]
    public sealed class DaggerPair : ScriptableObject
    {
        public string id, displayName;
        public NodeAbility nodeAbility;
        [Tooltip("Include this starter in the one-time migration from pair-only inventory.")]
        public bool grantOnHandMigration;
        public string AbilityName => nodeAbility == NodeAbility.AirSling ? "Air Sling" : "Air Cast";
        [TextArea] public string description;
        public Sprite icon;
        public GameObject leftModel, rightModel;
        public Vector3 leftOffset, rightOffset, leftEuler, rightEuler;
        public Vector3 leftScale = Vector3.one, rightScale = Vector3.one;

        [Header("Back sockets in Humanoid Chest space")]
        public Vector3 leftBackOffset = new Vector3(-.205f, .355f, -.21f);
        public Vector3 rightBackOffset = new Vector3(.205f, .355f, -.274f);
        public Vector3 leftBackEuler = new Vector3(0, 0, -146);
        public Vector3 rightBackEuler = new Vector3(10, 0, 146);
        public Vector3 leftBackScale = Vector3.one, rightBackScale = Vector3.one;

        [Header("Portable action transfer point")]
        [Range(0,1)] public float drawAt = .35f;
        [Range(0,1)] public float sheatheAt = .6f;
        [Tooltip("Keep weapons in hand through the active SlingImpact pose after launch, up to this many seconds.")]
        [Range(0,1)] public float impactRecovery = .22f;
        public Color accent=Color.white;
        public ParticleSystem activationVfx;
        public string unlockContentId;
        public DaggerActiveEffect active;
        public DaggerPassiveEffect[] passives=System.Array.Empty<DaggerPassiveEffect>();
    }
}
