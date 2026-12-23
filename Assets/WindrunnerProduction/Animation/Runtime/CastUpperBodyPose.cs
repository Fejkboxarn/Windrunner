using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Windrunner.Production.Animation
{
    // Applied to the newly sampled pose, never to last frame's scene transforms.
    internal sealed class CastUpperBodyPose
    {
        private readonly Animator animator;
        private readonly WindrunnerAnimationProfile profile;
        private AnimationScriptPlayable playable;
        private OffsetJob job;
        private Vector2 aim;
        private float time, releaseTime, strength;

        public CastUpperBodyPose(Animator animator, WindrunnerAnimationProfile profile)
        {
            this.animator = animator;
            this.profile = profile;
        }

        public Playable Connect(PlayableGraph graph, Playable source)
        {
            if (!animator.isHuman) return source;
            TransformStreamHandle Bind(HumanBodyBones bone)
            {
                var t = animator.GetBoneTransform(bone);
                return t ? animator.BindStreamTransform(t) : default;
            }
            job.leftThrow = new DaggerArm(animator,true);
            job.rightThrow = new DaggerArm(animator,false);
            job.spine = Bind(HumanBodyBones.Spine);
            job.chest = Bind(HumanBodyBones.Chest);
            job.leftArm = Bind(HumanBodyBones.LeftUpperArm);
            job.rightArm = Bind(HumanBodyBones.RightUpperArm);
            job.leftHand = Bind(HumanBodyBones.LeftHand);
            job.rightHand = Bind(HumanBodyBones.RightHand);
            playable = AnimationScriptPlayable.Create(graph, job, 1);
            if (!graph.Connect(source, 0, playable, 0))
                throw new System.InvalidOperationException("Could not connect Air Cast offsets.");
            playable.SetInputWeight(0, 1f);
            return playable;
        }

        public void Update(in WindrunnerMotionFrame motion, string action, bool isolated, DaggerArmPose left, DaggerArmPose right)
        {
            if (!playable.IsValid()) return;
            bool holding = action == "CastCharge" || action == "CastChargeLeft";
            bool firing = action == "CastRelease" || action == "CastReleaseLeft";
            bool allowThrow = !isolated && !motion.Slinging && action != "DoubleJumpFlip" && !action.StartsWith("Sling",System.StringComparison.Ordinal);
            job.leftPose = allowThrow ? left : default;
            job.rightPose = allowThrow ? right : default;
            float dt = motion.DeltaTime;
            if (isolated || (!holding && !firing && action != "None"))
            {
                strength = 0;
                aim = Vector2.zero;
            }
            else if (holding && motion.CastDirection.HasValue)
            {
                releaseTime = 0;
                job.left = action == "CastChargeLeft";
                var v = motion.CastDirection.Value.normalized;
                // Fade at the rear hemisphere instead of flipping across the +/-180 seam.
                float forward = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.25f, .3f, v.z));
                float yaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
                float pitch = Mathf.Asin(Mathf.Clamp(v.y, -1, 1)) * Mathf.Rad2Deg;
                var target = new Vector2(
                    Mathf.Clamp(yaw * .7f, -profile.castYawLimit, profile.castYawLimit),
                    Mathf.Clamp(pitch * .68f, -profile.castPitchLimit, profile.castPitchLimit)) * forward;
                aim = Vector2.Lerp(aim, target, 1 - Mathf.Exp(-13 * dt));
                strength = Mathf.Min(1, strength + dt * 5);
            }
            else
            {
                // Retain facing through the initial strike without tracking a new node.
                releaseTime += dt;
                if (!firing || releaseTime > .15f) aim *= Mathf.Exp(-16 * dt);
                strength = Mathf.Max(0, strength - dt * 9);
            }

            if (strength == 0 && aim.sqrMagnitude < .0001f && job.leftPose.weight == 0 && job.rightPose.weight == 0)
            {
                aim = Vector2.zero;
                if (job.active)
                {
                    job.active = false;
                    playable.SetJobData(job);
                }
                return;
            }
            // Independent frequencies avoid a visible restart at the charge clip seam.
            time += dt;
            float amount = Mathf.SmoothStep(0, 1, strength) * profile.castHoldMotion;
            float breath = Mathf.Sin(time * 3.2f) * amount;
            float drift = (Mathf.Sin(time * 5.3f) + Mathf.PerlinNoise(time * 1.8f, .37f) - .5f) * amount;
            float pulse = (Mathf.Sin(time * 7.1f) + Mathf.PerlinNoise(.73f, time * 2.4f) - .5f) * amount;
            float side = job.left ? -1 : 1;
            var basis = animator.transform.rotation;
            var inverse = Quaternion.Inverse(basis);
            job.active = true;
            job.basis = basis;
            var aimRotation = new Vector3(-aim.y - 1.15f * breath, aim.x + .7f * drift * side, 0);
            var throwTurn = Vector3.ClampMagnitude(job.leftPose.torso + job.rightPose.torso, 25f);
            job.torso = basis * Quaternion.Euler(aimRotation + throwTurn) * inverse;
            job.arm = basis * Quaternion.Euler(-2.2f * drift, side * 1.8f * pulse, side * 2.8f * breath) * inverse;
            job.wrist = basis * Quaternion.Euler(3.2f * pulse, side * 2.6f * drift, side * 4 * breath) * inverse;
            playable.SetJobData(job);
        }

        private struct OffsetJob : IAnimationJob
        {
            public TransformStreamHandle spine, chest, leftArm, rightArm, leftHand, rightHand;
            public Quaternion torso, arm, wrist, basis;
            public DaggerArm leftThrow, rightThrow;
            public DaggerArmPose leftPose, rightPose;
            public bool active, left;
            public void ProcessRootMotion(AnimationStream stream) { }
            public void ProcessAnimation(AnimationStream stream)
            {
                if (!active) return;
                leftThrow.Grip(stream,leftPose);
                rightThrow.Grip(stream,rightPose);
                bool split = spine.IsValid(stream) && chest.IsValid(stream);
                Rotate(stream, spine, split ? Quaternion.Slerp(Quaternion.identity, torso, .35f) : torso);
                Rotate(stream, chest, split ? Quaternion.Slerp(Quaternion.identity, torso, .65f) : torso);
                leftThrow.Apply(stream,chest,basis,leftPose);
                rightThrow.Apply(stream,chest,basis,rightPose);
                Rotate(stream, left ? leftArm : rightArm, arm);
                Rotate(stream, left ? leftHand : rightHand, wrist);
            }

            private static void Rotate(AnimationStream stream, TransformStreamHandle bone, Quaternion delta)
            {
                if (bone.IsValid(stream)) bone.SetRotation(stream, delta * bone.GetRotation(stream));
            }
        }
    }
}
