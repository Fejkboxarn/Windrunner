using System.Collections.Generic;
using UnityEngine;

namespace AirflowPrototype
{
    public class AirNode : MonoBehaviour
    {
        private static readonly List<AirNode> ActiveNodes =
            new List<AirNode>();

        [SerializeField] private Transform targetPoint;
        [SerializeField, Min(0.05f)] private float gizmoRadius = 0.45f;

        [Header("Route Reward")]
        [Tooltip("Scales Air Power, planar boost and aerial lift from this node. 1 = normal reward.")]
        [SerializeField, Min(0.1f)] private float rewardMultiplier = 1f;

        [Header("Landing")]
        [Tooltip(
            "Where the CharacterController's feet should land. " +
            "If empty, the node root plus Fallback Top Offset is used.")]
        [SerializeField] private Transform landingPoint;

        [Min(0f)]
        [SerializeField] private float fallbackTopOffset = 1.0f;

        [Header("Impact VFX")]
        [SerializeField]
        private AirSlingImpactVFX impactVFX;

        [Header("Enemy / Visual")]
        [SerializeField]
        private AirSlingNodeHealth health;

        [SerializeField]
        private AirSlingNodeVisualAnimator visualAnimator;

        [Header("Impact Audio")]
        [Tooltip(
            "0 = only the shared blood splash sound. " +
            "1+ = also play the matching sound from the Sling Impact Audio Library.")]
        [Min(0)]
        [SerializeField]
        private int impactAudioId;

        private bool _interactionActive, _slingSelected;
        public bool InteractionActive => _interactionActive;
        public void SetSlingSelected(bool selected) => _slingSelected = selected && IsAvailable;

        public Vector3 LandingPosition =>
            landingPoint != null
                ? landingPoint.position
                : transform.position +
                  Vector3.up *
                  fallbackTopOffset;

        public int ImpactAudioId =>
            impactAudioId;

        public AirSlingNodeHealth Health =>
            health;

        public void SetHealth(
            AirSlingNodeHealth newHealth)
        {
            health =
                newHealth;
        }

        public void SetVisualAnimator(
            AirSlingNodeVisualAnimator newVisualAnimator)
        {
            visualAnimator =
                newVisualAnimator;
        }

        public void PlayEngagedAnimation()
        {
            ResolveEnemyReferences();

            if (visualAnimator != null &&
                IsAvailable)
            {
                visualAnimator.PlayWalk();
            }
        }

        public void PlayIdleAnimation()
        {
            ResolveEnemyReferences();

            if (visualAnimator != null &&
                IsLive)
            {
                visualAnimator.PlayIdle();
            }
        }

        public bool ApplyImpactDamage(
            int damage)
        {
            ResolveEnemyReferences();

            return
                health != null &&
                health.TakeDamage(
                    damage);
        }

        public void SetLandingPoint(
            Transform newLandingPoint)
        {
            landingPoint =
                newLandingPoint;
        }

        public void SetImpactVFX(
            AirSlingImpactVFX newImpactVFX)
        {
            impactVFX =
                newImpactVFX;
        }

        public void SetImpactAudioId(
            int newImpactAudioId)
        {
            impactAudioId =
                Mathf.Max(
                    0,
                    newImpactAudioId);
        }

        public void PlayImpactAudio(
            AirSlingImpactAudioLibrary audioLibrary)
        {
            if (audioLibrary == null)
                return;

            audioLibrary.PlayImpact(
                LandingPosition,
                impactAudioId);
        }

        public void PlayImpactVFX()
        {
            if (impactVFX == null)
            {
                impactVFX =
                    GetComponentInChildren<AirSlingImpactVFX>(
                        true);
            }

            if (impactVFX != null)
            {
                impactVFX.transform.position =
                    LandingPosition;

                impactVFX.PlayImpact();
            }
        }

        public void SetInteractionActive(
            bool active)
        {
            _interactionActive =
                active &&
                IsAvailable;
        }

        private void ResolveEnemyReferences()
        {
            if (health == null)
            {
                health =
                    GetComponent<AirSlingNodeHealth>();
            }

            if (visualAnimator == null)
            {
                visualAnimator =
                    GetComponent<AirSlingNodeVisualAnimator>();
            }
        }

        private bool _selected;
        private float _cooldownRemaining;
        private float _cooldownDuration;

        public static IReadOnlyList<AirNode> All => ActiveNodes;

        public Vector3 TargetPosition =>
            targetPoint != null
                ? targetPoint.position
                : transform.position;

        public bool IsSelected => _selected || _slingSelected || _interactionActive;
        public bool IsCoolingDown => _cooldownRemaining > 0f;

        public float RewardMultiplier =>
            rewardMultiplier > 0f
                ? rewardMultiplier
                : 1f;

        public float CooldownRemaining =>
            Mathf.Max(0f, _cooldownRemaining);

        public float Cooldown01 =>
            _cooldownDuration > 0f
                ? Mathf.Clamp01(
                    _cooldownRemaining /
                    _cooldownDuration)
                : 0f;

        private bool IsLive => isActiveAndEnabled && gameObject.activeInHierarchy &&
            (health == null || health.IsAlive);

        public bool IsAvailable => IsLive && !IsCoolingDown;

        // A Cast hit blocks new acquisitions, not a Sling that already owns this node.
        internal bool CanContinueSling => IsLive && (_interactionActive || !IsCoolingDown);

        public void SetSelected(bool selected)
        {
            _selected =
                selected &&
                IsAvailable;
        }

        public void SetRewardMultiplier(float multiplier)
        {
            rewardMultiplier =
                Mathf.Max(
                    0.1f,
                    multiplier);
        }

        public void BeginCooldown(float duration)
        {
            float safeDuration =
                Mathf.Max(
                    0f,
                    duration);

            _cooldownDuration =
                Mathf.Max(
                    _cooldownDuration,
                    safeDuration);

            _cooldownRemaining =
                Mathf.Max(
                    _cooldownRemaining,
                    safeDuration);

            _selected = _slingSelected = false;
        }

        protected void Update()
        {
            if (_cooldownRemaining <= 0f)
                return;

            _cooldownRemaining =
                Mathf.Max(
                    0f,
                    _cooldownRemaining -
                    Time.deltaTime);

            if (_cooldownRemaining <= 0f)
                _cooldownDuration = 0f;
        }

        protected void OnEnable()
        {
            ResolveEnemyReferences();
            if (!ActiveNodes.Contains(this))
                ActiveNodes.Add(this);
        }

        protected void OnDisable()
        {
            ActiveNodes.Remove(this);

            _selected = _slingSelected = false;
            _interactionActive = false;
            _cooldownRemaining = 0f;
            _cooldownDuration = 0f;
        }

        protected void OnDestroy()
        {
            ActiveNodes.Remove(this);
        }

        protected void OnValidate()
        {
            rewardMultiplier =
                Mathf.Max(
                    0.1f,
                    rewardMultiplier);
        }

        protected void OnDrawGizmos()
        {
            if (IsCoolingDown)
            {
                Gizmos.color =
                    new Color(
                        0.28f,
                        0.34f,
                        0.38f,
                        0.45f);
            }
            else if (IsSelected)
            {
                Gizmos.color =
                    new Color(
                        1f,
                        1f,
                        1f,
                        0.95f);
            }
            else
            {
                float reward01 =
                    Mathf.InverseLerp(
                        0.75f,
                        1.5f,
                        RewardMultiplier);

                Gizmos.color =
                    Color.Lerp(
                        new Color(
                            0.45f,
                            0.8f,
                            1f,
                            0.55f),
                        new Color(
                            1f,
                            0.78f,
                            0.35f,
                            0.75f),
                        reward01);
            }

            Gizmos.DrawWireSphere(
                TargetPosition,
                gizmoRadius);
        }
    }
}
