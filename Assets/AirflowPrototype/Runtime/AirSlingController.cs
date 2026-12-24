using System;
using Windrunner.Daggers;
using UnityEngine;

namespace AirflowPrototype
{
    [DefaultExecutionOrder(300)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class AirSlingController : MonoBehaviour
    {
        public Camera ViewCamera => targetCamera;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private CharacterController controller;
        [SerializeField] private AirSlingTargeter slingTargeter;
        [SerializeField] private AirPower airPower;
        [SerializeField] private AirFlowHitSettings regularNodeRewardSettings;
        [SerializeField] private AirSlingImpactAudioLibrary impactAudioLibrary;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private AirPerfectTimingFeedback perfectTimingFeedback;
        [SerializeField] private PlayerMovementVisuals movementVisuals;
        [SerializeField] private PlayerSpeedFeedback speedFeedback;
        [SerializeField] private PlayerOrbitCamera orbitCamera;
        [SerializeField] private AirSlingSettings settings;

        private AirSlingPresentation presentation;
        private AirSlingPresentation Presentation
        {
            get
            {
                if (presentation == null) presentation = new AirSlingPresentation();
                presentation.Configure(settings, movementVisuals, speedFeedback,
                    orbitCamera, perfectTimingFeedback, impactAudioLibrary);
                return presentation;
            }
        }

        private AirNode _trackedTarget;
        private PlayerInputReader playerInput;
        internal DaggerPlayer Blades { get; set; }
        private DaggerCast pending;
        private bool fromLeft;
        public bool IsThrowing => FlowState.Phase == AirSlingPhase.Throwing;
        private bool Held => fromLeft ? playerInput.CastHeld : playerInput.SlingHeld;
        private readonly Collider[] landingHits = new Collider[16];
        private bool wasPaused;
        private int chargeInputVersion;

        // Batch 5I: all phase and numerical substate are owned by one regular
        // C# object. This component remains the Unity/physics/event adapter.
        private AirSlingFlowState _flowState;
        private AirSlingFlowState FlowState =>
            _flowState ?? (_flowState = new AirSlingFlowState());

        private AirSlingChargeState ChargeState => FlowState.Charge;
        private AirSlingDashProgression DashProgression => FlowState.Dash;

        private Vector3 _dashStartRootPosition;
        private Vector3 _dashLandingRootPosition;

        // The path is a regular C# object; no additional Unity component is needed.
        private AirSlingBezierPath _bezierPath;
        private AirSlingBezierPath BezierPath =>
            _bezierPath ?? (_bezierPath = new AirSlingBezierPath());

        private Vector3 _previousPosition;
        private bool _hasPreviousPosition;

        // Direction from the player INTO the node. The final launch continues
        // forward through the node instead of bouncing backward.
        private Vector3 _incomingForwardDirection;

        public bool RequiresAttackWeapons => isActiveAndEnabled && FlowState.OffensiveCommit;
        public AirSlingPhase PresentationPhase => FlowState.Phase;
        public bool IsCharging => FlowState.IsCharging;

        public bool IsSlinging => FlowState.IsSlinging;

        public bool IsDashingToNode => FlowState.IsDashingToNode;

        public AirNode CurrentTarget =>
            FlowState.IsSlinging &&
            IsTrackedTargetAvailable()
                ? _trackedTarget
                : slingTargeter != null
                    ? slingTargeter.CurrentTarget
                    : null;

        public AirNode DisplayTarget =>
            FlowState.IsSlinging
                ? _trackedTarget
                : slingTargeter != null
                    ? slingTargeter.CurrentTarget
                    : null;

        public float TimingProgress01
        {
            get
            {
                if (!FlowState.IsCharging)
                {
                    return 0f;
                }

                float fullTime =
                    GetFullTimingTime();

                return ChargeState.Progress01(fullTime);
            }
        }

        public float PerfectCenter01
        {
            get
            {
                float fullTime =
                    GetFullTimingTime();

                return AirSlingChargeState.PerfectCenter01(fullTime, GetPerfectTime());
            }
        }

        public float PerfectHalfWidth01
        {
            get
            {
                float fullTime =
                    GetFullTimingTime();

                return AirSlingChargeState.PerfectHalfWidth01(fullTime, GetPerfectLeeway());
            }
        }

        public bool IsPerfectWindow => EvaluatePerfectQuality() > 0f;

        public AirSlingSettings Settings =>
            settings;

        public event Action<AirNode> SlingStarted;
        public event Action<AirNode, float, bool> SlingCommitted;
        public event Action<AirNode, float> InitialBoostDelivered;
        public event Action<AirNode> NodeDashStarted;
        public event Action<AirNode> NodeImpact;
        public event Action<AirNode> EnemyDefeated;
        public event Action<AirNode, float, bool> SlingLaunched;
        public event Action<AirNode, float> PerfectSlingLaunched;
        public event Action SlingCanceled;

        public void Configure(
            PlayerMotor newMotor,
            CharacterController newController,
            AirSlingTargeter newSlingTargeter,
            AirPower newAirPower,
            Camera newCamera,
            AirPerfectTimingFeedback newPerfectTimingFeedback,
            AirSlingSettings newSettings,
            AirFlowHitSettings newRegularNodeRewardSettings = null,
            PlayerMovementVisuals newMovementVisuals = null,
            PlayerOrbitCamera newOrbitCamera = null,
            AirSlingImpactAudioLibrary newImpactAudioLibrary = null,
            PlayerSpeedFeedback newSpeedFeedback = null)
        {
            motor = newMotor;
            controller = newController;
            slingTargeter = newSlingTargeter;
            airPower = newAirPower;
            targetCamera = newCamera;
            perfectTimingFeedback =
                newPerfectTimingFeedback;
            settings = newSettings;

            if (newRegularNodeRewardSettings != null)
            {
                regularNodeRewardSettings =
                    newRegularNodeRewardSettings;
            }

            if (newMovementVisuals != null)
            {
                movementVisuals =
                    newMovementVisuals;
            }

            if (newOrbitCamera != null)
            {
                orbitCamera =
                    newOrbitCamera;
            }

            if (newSpeedFeedback != null)
            {
                speedFeedback =
                    newSpeedFeedback;
            }

            if (newImpactAudioLibrary != null)
            {
                impactAudioLibrary =
                    newImpactAudioLibrary;
            }

            playerInput = motor != null ? motor.Input : null;
            ResolveOptionalReferences();
            ForceIdleState();

            _previousPosition =
                transform.position;

            _hasPreviousPosition = true;
        }

        private void Awake()
        {
            if (motor == null)
                motor = GetComponent<PlayerMotor>();

            if (controller == null)
                controller = GetComponent<CharacterController>();

            if (slingTargeter == null)
                slingTargeter = GetComponent<AirSlingTargeter>();

            if (airPower == null)
                airPower = GetComponent<AirPower>();

            playerInput = motor != null ? motor.Input : null;
            ResolveOptionalReferences();
            ForceIdleState();

            _previousPosition =
                transform.position;

            _hasPreviousPosition = true;
        }

        private void ResolveOptionalReferences()
        {
            if (targetCamera == null)
                targetCamera = motor != null ? motor.ViewCamera : Camera.main;

            if (perfectTimingFeedback == null)
            {
                perfectTimingFeedback =
                    GetComponentInChildren<AirPerfectTimingFeedback>(true);
            }

            if (movementVisuals == null)
            {
                movementVisuals =
                    GetComponent<PlayerMovementVisuals>();
            }

            if (speedFeedback == null)
            {
                speedFeedback =
                    GetComponent<PlayerSpeedFeedback>();
            }

            if (orbitCamera == null && targetCamera != null)
            {
                orbitCamera =
                    targetCamera.GetComponent<PlayerOrbitCamera>();
            }
        }

        private void OnEnable()
        {
            ForceIdleState();

            _previousPosition =
                transform.position;

            _hasPreviousPosition = true;
        }

        private void Update()
        {
            if (Windrunner.Production.Unity.UnityTimeAuthority.IsPaused)
            {
                wasPaused = true;
                FinishFrame();
                return;
            }
            if (targetCamera == null)
                targetCamera = motor != null ? motor.ViewCamera : Camera.main;

            if (motor == null ||
                controller == null ||
                slingTargeter == null ||
                settings == null)
            {
                FinishFrame();
                return;
            }

            if (playerInput == null && motor != null)
                playerInput = motor.Input;
            if (FlowState.IsCharging && playerInput != null && chargeInputVersion != playerInput.InterruptionVersion)
            {
                CancelSling();
                FinishFrame();
                return;
            }
            if (wasPaused)
            {
                wasPaused = false;
                if (FlowState.IsCharging && (playerInput == null || !Held)) CancelSling();
            }

            switch (FlowState.Phase)
            {
                case AirSlingPhase.Idle:
                    UpdateIdle();
                    break;

                case AirSlingPhase.Charging:
                    UpdateCharging();
                    break;

                case AirSlingPhase.Throwing:
                    if (!IsTrackedTargetAvailable() || pending == null || pending.Done) CancelSling();
                    break;

                case AirSlingPhase.DelayBeforeDash:
                    UpdateDelayBeforeDash();
                    break;

                case AirSlingPhase.DashingToNode:
                    UpdateDashToNode();
                    break;

                case AirSlingPhase.ImpactHold:
                    UpdateImpactHold();
                    break;
            }

            FinishFrame();
        }

        private void UpdateIdle()
        {
            if (playerInput == null) return;
            fromLeft = false;
            if (Blades ? !Blades.Requested(playerInput, NodeAbility.AirSling, out fromLeft)
                       : !playerInput.SlingPressedThisFrame)
            {
                return;
            }

            AirNode target =
                slingTargeter.CurrentTarget;

            if (target == null ||
                !target.IsAvailable)
            {
                return;
            }

            if (Blades && (!CanPay() || !SafeLanding(target) || !Blades.PrepareThrow(fromLeft))) return;
            BeginCharge(target);
        }

        private void BeginCharge(
            AirNode target)
        {
            _trackedTarget = target;
            FlowState.BeginCharge();
            chargeInputVersion = playerInput != null ? playerInput.InterruptionVersion : 0;

            _trackedTarget.SetSlingSelected(
                true);

            _trackedTarget.SetInteractionActive(
                true);

            _trackedTarget
                .PlayEngagedAnimation();

            SlingStarted?.Invoke(
                _trackedTarget);
        }

        private void UpdateCharging()
        {
            AirSlingChargeCommand command = FlowState.DecideCharging(
                IsTrackedTargetAvailable(),
                playerInput != null && (fromLeft || playerInput.SlingInputAvailable),
                playerInput != null && Held,
                playerInput != null && (fromLeft ? playerInput.CastReleasedThisFrame : playerInput.SlingReleasedThisFrame));

            switch (command)
            {
                case AirSlingChargeCommand.Cancel:
                    CancelSling();
                    return;

                case AirSlingChargeCommand.Accumulate:
                    ChargeState.AdvanceCharge(Time.deltaTime);
                    return;

                case AirSlingChargeCommand.Release:
                    ReleaseCharge();
                    return;
            }
        }

        private void ReleaseCharge()
        {
            float perfectQuality =
                EvaluatePerfectQuality();

            bool perfect =
                perfectQuality > 0f;

            if (settings.requirePerfectReleaseForSequence &&
                !perfect)
            {
                CancelSling();
                return;
            }

            if (Blades)
            {
                var caster = Blades.Caster;
                if (!caster || !caster.Settings || !CanPay() || !ValidContact(_trackedTarget))
                {
                    CancelSling();
                    return;
                }
                var direction = (_trackedTarget.TargetPosition - caster.WindEmission).normalized;
                pending = Blades.CommitThrow(direction);
                Blades.EndCharge();
                if (pending == null || pending.Ability != NodeAbility.AirSling)
                {
                    CancelSling();
                    return;
                }
                ChargeState.CapturePerfectQuality(perfectQuality);
                FlowState.BeginThrow();
                AirPulseProjectile.ThrowSling(caster, this, pending, _trackedTarget);
                return;
            }
            // Unarmed prototype fixtures have no equipment presenter.
            CommitSling(perfectQuality);
        }

        bool CanPay() => !settings.useAirPower || !settings.requireEnoughAirPower ||
            settings.airPowerCost <= 0 || (airPower && airPower.Current >= settings.airPowerCost);

        internal bool OwnsFlight(DaggerCast blade) => IsThrowing && pending == blade && blade != null;

        internal void ResolveFlight(DaggerCast blade, AirNode contact)
        {
            if (!OwnsFlight(blade)) return;
            pending = null;
            if (contact != _trackedTarget || !ValidContact(contact))
            {
                CancelSling();
                return;
            }
            CommitSling(ChargeState.CapturedPerfectQuality);
        }

        bool ValidContact(AirNode node) => node && node.IsAvailable && controller && controller.enabled &&
            motor && motor.isActiveAndEnabled && slingTargeter && slingTargeter.CanReach(node) && SafeLanding(node);

        internal bool SafeLanding(AirNode node)
        {
            if (!controller || !controller.enabled || !node) return false;
            var feet = node.LandingPosition;
            if (!float.IsFinite(feet.x) || !float.IsFinite(feet.y) || !float.IsFinite(feet.z) ||
                !settings || (feet - transform.position).sqrMagnitude > settings.maxTargetDistance * settings.maxTargetDistance)
                return false;
            var bounds = controller.bounds;
            float radius = Mathf.Max(bounds.extents.x, bounds.extents.z);
            if (radius <= 0) return false;
            var root = transform.position;
            var center = feet + new Vector3(bounds.center.x-root.x, bounds.extents.y, bounds.center.z-root.z);
            var half = Vector3.up * Mathf.Max(0, bounds.extents.y-radius);
            int count = Physics.OverlapCapsuleNonAlloc(center-half,center+half,
                Mathf.Max(radius*.5f, radius-controller.skinWidth),landingHits,Physics.AllLayers,QueryTriggerInteraction.Ignore);
            if (count == landingHits.Length) return false;
            for (int i=0;i<count;i++)
            {
                var hit=landingHits[i];
                if (!hit || hit.transform.IsChildOf(transform) ||
                    Physics.GetIgnoreLayerCollision(controller.gameObject.layer,hit.gameObject.layer) ||
                    Physics.GetIgnoreCollision(controller,hit)) continue;
                return false;
            }
            return true;
        }

        void CommitSling(float perfectQuality)
        {
            bool perfect = perfectQuality > 0;
            if (!TrySpendAirPower())
            {
                CancelSling();
                return;
            }

            ChargeState.CapturePerfectQuality(perfect ? perfectQuality : 0f);

            FlowState.CommitPresentation(_trackedTarget && _trackedTarget.Health && _trackedTarget.Health.IsAlive);
            SlingCommitted?.Invoke(
                _trackedTarget,
                perfect
                    ? perfectQuality
                    : 0f,
                perfect);

            Presentation.Release();

            if (perfect)
            {
                // Exact normal Air Node perfect movement reward, but the
                // aerial part is forced even if the player is grounded.
                ApplyExactRegularPerfectReward(
                    settings.initialPerfectRewardMultiplier);

                InitialBoostDelivered?.Invoke(
                    _trackedTarget,
                    perfectQuality);

            Presentation.PerfectRelease(perfectQuality);

            }

            FlowState.BeginDelayBeforeDash(settings.delayBeforeNodeDash);

            if (ChargeState.DelayRemaining <= 0f)
                BeginDashToNode();
        }

        private void ApplyExactRegularPerfectReward(
            float multiplier)
        {
            multiplier =
                Mathf.Max(
                    0f,
                    multiplier);

            AirFlowHitSettings nodeSettings =
                regularNodeRewardSettings;

            if (nodeSettings != null)
            {
                Vector3 direction =
                    GetRegularRewardDirection(
                        nodeSettings
                            .minimumTravelSpeedForDirection);

                motor.AddRewardPlanarBoost(
                    direction *
                    nodeSettings.planarBoostImpulse *
                    multiplier,
                    nodeSettings.maxBoostedSpeed,
                    nodeSettings.boostHoldDuration,
                    nodeSettings
                        .boostSpeedDecayPerSecond);

                motor.ApplyForcedAerialFlowReward(
                    nodeSettings.risingLift *
                    multiplier,
                    nodeSettings.fallingLift *
                    multiplier,
                    nodeSettings
                        .fallingVelocityCancelFraction,
                    nodeSettings
                        .maxRewardUpwardSpeed,
                    nodeSettings
                        .aerialFlowGravityScale,
                    nodeSettings
                        .aerialFlowGravityDuration,
                    nodeSettings
                        .aerialFlowSteeringMultiplier,
                    nodeSettings
                        .aerialFlowSteeringDuration);

                return;
            }

            Vector3 fallbackDirection =
                GetRegularRewardDirection(
                    0.75f);

            motor.AddRewardPlanarBoost(
                fallbackDirection *
                settings.initialPlanarBoostImpulse *
                multiplier,
                settings.initialMaxBoostedSpeed,
                settings.initialBoostHoldDuration,
                settings.initialBoostDecayPerSecond);

            motor.ApplyForcedAerialFlowReward(
                settings.initialRisingLift *
                multiplier,
                settings.initialFallingLift *
                multiplier,
                settings.initialFallingCancelFraction,
                settings.initialMaxUpwardSpeed,
                settings.initialGravityScale,
                settings.initialGravityDuration,
                settings.initialSteeringMultiplier,
                settings.initialSteeringDuration);
        }

        private void UpdateDelayBeforeDash()
        {
            if (!IsTrackedTargetAvailable())
            {
                CancelSling();
                return;
            }

            UpdateTrackedNodeFacing();

            ChargeState.AdvanceDelay(Time.deltaTime);

            if (ChargeState.DelayRemaining <= 0f)
                BeginDashToNode();
        }

        private void BeginDashToNode()
        {
            if (!IsTrackedTargetAvailable())
            {
                CancelSling();
                return;
            }

            if (Blades && !SafeLanding(_trackedTarget)) { CancelSling(); return; }
            _dashStartRootPosition =
                transform.position;

            _dashLandingRootPosition =
                GetLandingRootPosition();

            BuildBezierPath();

            DashProgression.SetPathDistance(
                EstimateBezierLength(
                    Mathf.Clamp(
                        settings.bezierLengthSamples,
                        8,
                        64)));

            Vector3 finalTangent =
                EvaluateBezierTangent(
                    1f);

            if (finalTangent.sqrMagnitude >
                0.0001f)
            {
                _incomingForwardDirection =
                    finalTangent.normalized;
            }
            else
            {
                Vector3 fallback =
                    _dashLandingRootPosition -
                    _dashStartRootPosition;

                _incomingForwardDirection =
                    fallback.sqrMagnitude > 0.0001f
                        ? fallback.normalized
                        : transform.forward;
            }

            FlowState.BeginDash(settings);

            Presentation.DashStart(_trackedTarget);

            NodeDashStarted?.Invoke(
                _trackedTarget);
        }

        private void UpdateDashToNode()
        {
            if (!IsTrackedTargetAvailable())
            {
                CancelSling();
                return;
            }

            float dt =
                Time.deltaTime;

            if (dt <= 0f)
                return;

            DashProgression.AdvanceElapsed(dt);

            if (DashProgression.HasTimedOut(settings.maximumDashDuration))
            {
                CancelSling();
                return;
            }

            UpdateTrackedNodeFacing();

            Vector3 directToLanding =
                BezierPath.End -
                transform.position;

            if (directToLanding.magnitude <=
                settings.landingTolerance)
            {
                ResolveNodeImpact(
                    BezierPath.End);
                return;
            }

            float nextProgress = DashProgression.PreviewNextProgress(dt, settings);

            Vector3 desiredPathRoot =
                EvaluateBezier(
                    nextProgress);

            Vector3 correction =
                desiredPathRoot -
                transform.position;

            motor.ApplyDisplacement(correction, PlayerMovementPhase.SlingPath);

            DashProgression.CommitProgress(nextProgress);

            if (_hasPreviousPosition)
            {
                Vector3 actualFrameVelocity =
                    (transform.position -
                     _previousPosition) /
                    dt;

                motor.ReportExternalTraversalVelocity(
                    actualFrameVelocity);
            }

            UpdateCurveBank();
            UpdateSlingFovDuringDash();

            Vector3 remaining =
                BezierPath.End -
                transform.position;

            if (DashProgression.Progress >= 1f && remaining.magnitude > settings.landingTolerance)
            {
                CancelSling();
                return;
            }
            if (remaining.magnitude <= settings.landingTolerance)
            {
                ResolveNodeImpact(
                    BezierPath.End);
            }
        }

        private void ResolveNodeImpact(
            Vector3 desiredRoot)
        {
            AirNode target =
                _trackedTarget;

            if (target == null)
            {
                CancelSling();
                return;
            }

            motor.ApplyDisplacement(desiredRoot - transform.position, PlayerMovementPhase.SlingImpact);

            FlowState.CaptureImpactRoot(transform.position);

            // Clean planted impact frame before the second reward.
            motor.StopForTraversalImpact();

            // Contact gameplay happens immediately. Only the final launch is delayed
            // so the authored Sling Impact pose has time to read.
            Presentation.ImpactEffects(target);

            bool releaseWasPerfect =
                ChargeState.CapturedPerfectQuality > 0f;

            int impactDamage =
                releaseWasPerfect
                    ? settings.perfectReleaseDamage
                    : settings.normalReleaseDamage;

            DamageTarget(target, impactDamage);

            NodeImpact?.Invoke(
                target);

            Presentation.ImpactResponse();

            FlowState.SetImpactHold(settings.impactPoseHoldDuration);

            if (FlowState.ShouldLaunchImmediately)
            {
                CompleteImpactLaunch();
                return;
            }

            FlowState.EnterImpactHold();
        }

        private void DamageTarget(AirNode target, int damage)
        {
            if (target.ApplyImpactDamage(damage) && target.Health != null && !target.Health.IsAlive)
                EnemyDefeated?.Invoke(target);
        }

        private void UpdateImpactHold()
        {
            if (_trackedTarget == null)
            {
                CancelSling();
                return;
            }

            // The PlayerMotor still updates normally, so counter its displacement
            // and keep the character planted on the target during the impact pose.
            motor.ApplyDisplacement(FlowState.ImpactRootPosition - transform.position, PlayerMovementPhase.SlingHold);

            motor.StopForTraversalImpact();

            if (FlowState.AdvanceImpactHold(Time.unscaledDeltaTime))
            {
                CompleteImpactLaunch();
            }
        }

        private void CompleteImpactLaunch()
        {
            AirNode target =
                _trackedTarget;

            if (target == null)
            {
                CancelSling();
                return;
            }

            bool releaseWasPerfect =
                ChargeState.CapturedPerfectQuality > 0f;

            Presentation.LaunchFov();

            ApplyFinalForwardReward();

            Presentation.LaunchFlip();

            FlowState.CompleteLaunch();
            _trackedTarget = null;

            target.SetSlingSelected(
                false);

            target.SetInteractionActive(
                false);

            float releaseQuality =
                releaseWasPerfect
                    ? ChargeState.CapturedPerfectQuality
                    : 0f;

            SlingLaunched?.Invoke(
                target,
                releaseQuality,
                releaseWasPerfect);

            if (releaseWasPerfect)
            {
                PerfectSlingLaunched?.Invoke(
                    target,
                    releaseQuality);
            }
        }

        private void ApplyFinalForwardReward()
        {
            Vector3 direction =
                BuildFinalForwardDirection();

            motor.AddRewardPlanarBoost(
                direction *
                settings.finalPlanarBoostImpulse,
                settings.finalMaxBoostedSpeed,
                settings.finalBoostHoldDuration,
                settings.finalBoostDecayPerSecond);

            motor.ApplyForcedAerialFlowReward(
                settings.finalRisingLift,
                settings.finalFallingLift,
                settings.finalFallingCancelFraction,
                settings.finalMaxUpwardSpeed,
                settings.finalGravityScale,
                settings.finalGravityDuration,
                settings.finalSteeringMultiplier,
                settings.finalSteeringDuration);
        }

        private Vector3 BuildFinalForwardDirection()
        {
            Vector3 forward =
                _incomingForwardDirection;

            forward.y = 0f;

            if (forward.sqrMagnitude <
                0.001f)
            {
                forward =
                    GetRegularRewardDirection(
                        0.75f);
            }
            else
            {
                forward.Normalize();
            }

            if (targetCamera == null ||
                settings.finalCameraInfluence <= 0f)
            {
                return forward;
            }

            Vector3 cameraForward =
                targetCamera.transform.forward;

            cameraForward.y = 0f;

            if (cameraForward.sqrMagnitude <
                0.001f)
            {
                return forward;
            }

            cameraForward.Normalize();

            Vector3 blended =
                Vector3.Slerp(
                    forward,
                    cameraForward,
                    settings.finalCameraInfluence);

            if (Vector3.Dot(
                    blended.normalized,
                    forward) <
                settings.minimumForwardDot)
            {
                return forward;
            }

            return blended.normalized;
        }

        private Vector3 GetRegularRewardDirection(
            float minimumTravelSpeed)
        {
            Vector3 planarVelocity =
                motor.PlanarVelocity;

            planarVelocity.y = 0f;

            if (planarVelocity.magnitude >=
                minimumTravelSpeed)
            {
                return planarVelocity.normalized;
            }

            if (targetCamera != null)
            {
                Vector3 cameraForward =
                    targetCamera.transform.forward;

                cameraForward.y = 0f;

                if (cameraForward.sqrMagnitude >
                    0.0001f)
                {
                    return cameraForward.normalized;
                }
            }

            Vector3 fallback =
                transform.forward;

            fallback.y = 0f;

            return
                fallback.sqrMagnitude >
                0.0001f
                    ? fallback.normalized
                    : Vector3.forward;
        }

        private float EvaluatePerfectQuality() =>
            ChargeState.EvaluatePerfectQuality(GetPerfectTime(), GetPerfectLeeway());

        private float GetPerfectTime()
        {
            return
                settings != null
                    ? settings.perfectTime
                    : 0.30f;
        }

        private float GetFullTimingTime()
        {
            return
                settings != null
                    ? settings.fullTimingTime
                    : 0.60f;
        }

        private float GetPerfectLeeway()
        {
            return
                settings != null
                    ? settings.perfectLeeway
                    : 0.09f;
        }

        private void BuildBezierPath()
        {
            BezierPath.Build(
                _dashStartRootPosition,
                _dashLandingRootPosition,
                transform.forward,
                motor != null ? motor.PlanarVelocity : Vector3.zero,
                targetCamera != null,
                targetCamera != null ? targetCamera.transform.right : Vector3.zero,
                settings);
        }

        private Vector3 EvaluateBezier(float t) => BezierPath.Evaluate(t);

        private Vector3 EvaluateBezierTangent(float t) => BezierPath.EvaluateTangent(t);

        private float EstimateBezierLength(int samples) => BezierPath.EstimateLength(samples);

        private void UpdateCurveBank() => Presentation.UpdateCurveBank(BezierPath, DashProgression.Progress);


        private void UpdateSlingFovDuringDash() => Presentation.UpdateSlingFovDuringDash(DashProgression.Progress);


        private void UpdateTrackedNodeFacing() => Presentation.UpdateTrackedNodeFacing(_trackedTarget, transform.position, Time.unscaledDeltaTime);


        private Vector3 GetLandingRootPosition()
        {
            Vector3 landing =
                _trackedTarget.LandingPosition;

            float rootToFeet =
                controller.bounds.min.y -
                transform.position.y;

            return new Vector3(
                landing.x,
                landing.y -
                rootToFeet,
                landing.z);
        }

        private bool TrySpendAirPower()
        {
            return AbilityResourcePolicy.TryCommitSling(airPower != null ? airPower : null, settings.useAirPower,
                settings.requireEnoughAirPower, settings.airPowerCost);
        }

        public void CancelSling()
        {
            AirNode previous =
                _trackedTarget;

            ForceIdleState();

            if (previous != null)
            {
                previous.SetSlingSelected(
                    false);

                previous.SetInteractionActive(
                    false);

                previous.PlayIdleAnimation();
            }

            Presentation.Reset();

            SlingCanceled?.Invoke();
        }

        private void ForceIdleState()
        {
            if (Blades && FlowState.IsCharging) Blades.EndCharge();
            pending = null;
            FlowState.Reset();
            _trackedTarget = null;

            _incomingForwardDirection =
                Vector3.zero;

            BezierPath.Clear();

            Presentation.Reset();

            if (motor != null)
            {
                motor.ClearExternalTraversalVelocity();
            }
        }

        private bool IsTrackedTargetAvailable()
        {
            return
                _trackedTarget != null &&
                _trackedTarget.IsAvailable;
        }

        private void FinishFrame()
        {
            _previousPosition =
                transform.position;

            _hasPreviousPosition = true;
        }

        private void OnDisable()
        {
            CancelSling();
            _hasPreviousPosition = false;
        }
    }
}
