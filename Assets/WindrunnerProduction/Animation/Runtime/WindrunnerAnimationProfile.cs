using System;
using PortableAnimation;
using UnityEngine;
using Windrunner.Production.Feedback;

namespace Windrunner.Production.Animation
{
    public enum WindrunnerAnimationOperation { Play, Cancel }
    [Serializable]
    public sealed class WindrunnerAnimationActionBinding
    {
        public FeedbackKey feedbackEvent;
        [Tooltip("Index in the portable montage profile. -1 means observe only.")]
        public int montageSlot = -1;
        public WindrunnerAnimationOperation operation;
        [Tooltip("Optional phase slot canceled before playing this action. -1 leaves other phases alone.")]
        public int cancelBeforePlaySlot = -1;
        [Tooltip("Cancel the active phase in this group before processing the event. Empty leaves other phases alone.")]
        public string cancelGroup = "";
    }

    /// <summary>
    /// Project-specific animation configuration without any Windrunner motor
    /// dependencies. Importing this asset cannot steal an Animator.
    /// </summary>
    [CreateAssetMenu(menuName = "Windrunner/Production/Animation Profile",
        fileName = "WindrunnerAnimationProfile")]
    public sealed class WindrunnerAnimationProfile : ScriptableObject
    {
        [Header("Production ownership")]
        [Tooltip("Start the configured portable graph when the character becomes active.")]
        public bool automaticallyStartPortableInPlayMode = true;
        [Tooltip("Never restore legacy pose writers or an Animator controller on stop/failure. Missing action clips use portable locomotion fallback.")]
        public bool productionOnly = true;

        [Header("Batch 4B: independent character locomotion (recommended)")]
        [Tooltip("Uses a standalone eight-way locomotion graph. No weapon/hero/hit/aim testbed dependencies.")]
        public bool useStandaloneCharacterGraph = true;
        [System.NonSerialized] public bool previewOriginalTiming;
        public GroundMotionProfile standaloneGroundProfile;
        public PortableCharacterActionProfile standaloneActionProfile;
        [Tooltip("Optional calibrated boot contacts for the production rig. Leave empty to use the authored stride alone.")]
        public FootGroundingProfile footGrounding;

        [Header("Legacy integrated profile chain (optional advanced mode)")]
        public WeaponPoseProfile weaponProfile;
        public GroundMotionProfile groundProfile;
        public AeroMotionProfile aeroProfile;
        public CharacterExtensionProfile extensionProfile;
        public PostPoseIKProfile postPoseIKProfile;
        public ContextualActionInfluenceProfile contextualActionProfile;

        [Header("Motion normalization")]
        [Min(0.1f)] public float fullRunSpeed = 8.5f;
        [Range(0.25f, 2f)] public float motionSpeedMultiplier = 1f;
        [Tooltip("Rotation of locomotion coordinates around local Y. Use only if character rig has a heading offset.")]
        [Range(-180f, 180f)] public float locomotionYawOffset;
        public bool enableNativeAimOffset;

        [Header("Air Cast presentation")]
        [Range(0, 40)] public float castYawLimit = 25f;
        [Range(0, 30)] public float castPitchLimit = 16f;
        [Range(0, 2)] public float castHoldMotion = 1f;

        [Header("Semantic event -> montage slot")]
        [Tooltip("Assignments begin at -1 so the test never plays a random animation.")]
        public WindrunnerAnimationActionBinding[] actionBindings =
        {
            new WindrunnerAnimationActionBinding { feedbackEvent = FeedbackKey.Flip },
            new WindrunnerAnimationActionBinding { feedbackEvent = FeedbackKey.CastReleased },
            new WindrunnerAnimationActionBinding { feedbackEvent = FeedbackKey.SlingDashStarted },
            new WindrunnerAnimationActionBinding { feedbackEvent = FeedbackKey.SlingImpact },
            new WindrunnerAnimationActionBinding { feedbackEvent = FeedbackKey.SlingLaunched },
        };

        public bool ValidateForLiveGraph(out string error)
        {
            if (useStandaloneCharacterGraph)
            {
                try
                {
                    if (standaloneGroundProfile == null)
                        throw new InvalidOperationException(
                            "Batch 4B requires a standalone GroundMotionProfile. " +
                            "Run 'Batch 4B - Bind Windrunner Clips' in the Editor.");
                    standaloneGroundProfile.AssertStandaloneValid();
                    standaloneActionProfile?.AssertValid();
                    ValidateBindings(standaloneActionProfile != null
                        ? standaloneActionProfile.Count : 0);
                    if (fullRunSpeed < 0.1f)
                        throw new InvalidOperationException("Full-run speed must exceed zero.");
                    error = "";
                    return true;
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                    return false;
                }
            }
            if (weaponProfile == null || groundProfile == null)
            {
                error = "A valid weapon-profile chain and 18-pose GroundMotionProfile " +
                        "are required before Playables can own the Animator. " +
                        "Observation mode works without them.";
                return false;
            }
            if (groundProfile.PreviousPipeline != weaponProfile)
            {
                error = "GroundMotionProfile.PreviousPipeline must point to this weapon profile.";
                return false;
            }
            if (aeroProfile != null && aeroProfile.PreviousPipeline != groundProfile)
            {
                error = "AeroMotionProfile.PreviousPipeline must point to this ground profile.";
                return false;
            }
            if (extensionProfile != null && (aeroProfile == null ||
                extensionProfile.PreviousPipeline != aeroProfile))
            {
                error = "CharacterExtensionProfile requires the selected AeroMotionProfile.";
                return false;
            }
            if (postPoseIKProfile != null && (extensionProfile == null ||
                postPoseIKProfile.PreviousPipeline != extensionProfile))
            {
                error = "PostPoseIKProfile requires the selected CharacterExtensionProfile.";
                return false;
            }
            try
            {
                weaponProfile.AssertValid();
                groundProfile.AssertValid();
                aeroProfile?.AssertValid();
                extensionProfile?.AssertValid();
                postPoseIKProfile?.AssertValid();
                if (fullRunSpeed < 0.1f)
                    throw new InvalidOperationException("Full-run speed must exceed zero.");
                int actionCount = weaponProfile.PreviousPipeline.PreviousPipeline
                    .AimOffsetProfile.MontageProfile.Actions.Count;
                ValidateBindings(actionCount);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            error = "";
            return true;
        }

        private void ValidateBindings(int actionCount)
        {
            if (actionBindings == null) return;
            var seen = new System.Collections.Generic.HashSet<FeedbackKey>();
            foreach (WindrunnerAnimationActionBinding binding in actionBindings)
            {
                if (binding == null) continue;
                if (!useStandaloneCharacterGraph && (binding.operation != WindrunnerAnimationOperation.Play ||
                    binding.cancelBeforePlaySlot >= 0 || !string.IsNullOrEmpty(binding.cancelGroup)))
                    throw new InvalidOperationException("Phase cancellation requires the standalone character graph.");
                if (binding.montageSlot < -1 || binding.montageSlot >= actionCount)
                    throw new InvalidOperationException("Invalid action slot for " +
                        binding.feedbackEvent + ": " + binding.montageSlot +
                        ". Available actions=" + actionCount);
                if (binding.cancelBeforePlaySlot < -1 || binding.cancelBeforePlaySlot >= actionCount)
                    throw new InvalidOperationException("Invalid phase cancellation slot for " + binding.feedbackEvent);
                if (!seen.Add(binding.feedbackEvent))
                    throw new InvalidOperationException(
                        "Duplicate semantic binding for " + binding.feedbackEvent);
            }
        }
    }
}
