using PortableAnimation;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Windrunner.Production.Animation
{
    // Applied to the newly sampled pose, never to last frame's scene transforms.
    public sealed class CastUpperBodyPose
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
            job.hips = Bind(HumanBodyBones.Hips);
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

        private Vector2 leftMix, rightMix;
        private bool hasLeft, hasRight;

        private bool? CarryForAction(string id)
        {
            if (id=="CastCharge" || id=="CastRelease") return hasRight ? job.rightPose.fromBack : null;
            if (id=="CastChargeLeft" || id=="CastReleaseLeft") return hasLeft ? job.leftPose.fromBack : null;
            return null;
        }

        private static void MixArm(PortableCharacterActionProfile actions, ActionGait gait, bool left, float dt,
            ref DaggerArmPose pose, ref Vector2 mix, ref bool live)
        {
            if (pose.weight<=0 || !actions) { live=false; return; }
            string id=pose.charging ? (left?"CastChargeLeft":"CastCharge") : (left?"CastReleaseLeft":"CastRelease");
            ActionBlend row=null;
            for (int i=0;i<actions.Count;i++)
            {
                var clip=actions.Action(i);
                if (clip.id!=id) continue;
                row=clip.Blend(gait,pose.fromBack);
                break;
            }
            var target=row==null ? Vector2.one : new Vector2(row.arm,row.torso);
            mix=live ? Vector2.Lerp(mix,target,1-Mathf.Exp(-3*dt/actions.contextFadeSeconds)) : target;
            live=true;
            pose.weight*=Mathf.Lerp(mix.x,1,pose.gripLock);
            pose.torso*=mix.y;
        }

        public void Update(in WindrunnerMotionFrame motion, GroundOnlyPipelineRuntime graph, bool? sheathed,
            DaggerArmPose left, DaggerArmPose right)
        {
            string action=graph.ActiveAction;
            bool isolated=graph.DebugIsolateLocomotion;
            var actions=graph.ActionProfile;
            graph.Sheathed=sheathed;
            if (graph.ActionCarry==null) graph.ActionCarry=CarryForAction;
            if (actions)
            {
                var context=actions.SelectContext(motion.Grounded,motion.HorizontalSpeed,graph.Context);
                float rate=motion.HorizontalSpeed*profile.motionSpeedMultiplier/Mathf.Max(.1f,profile.fullRunSpeed);
                graph.Gait=context==ActionMotionContext.Airborne ? (motion.VerticalSpeed>.15f?ActionGait.Rising:ActionGait.Falling) :
                    context==ActionMotionContext.Stationary ? ActionGait.Idle :
                    rate<profile.standaloneGroundProfile.WalkToRunStart ? ActionGait.Walk : rate>1?ActionGait.Sprint:ActionGait.Run;
            }
            if (!playable.IsValid()) return;
            bool holding = action == "CastCharge" || action == "CastChargeLeft";
            bool firing = action == "CastRelease" || action == "CastReleaseLeft";
            // Flip owns the base action. The participating hand still owns the
            // live dagger even when the montage cannot accept a Cast request.
            // A Sling now starts with the same hand-specific grip and sweep as Cast.
            // The arm job already fades to zero once the dagger has departed.
            bool allowThrow = !isolated;
            job.spin = Mathf.MoveTowards(job.spin, action=="DoubleJumpFlip" ? 1f : 0f, motion.DeltaTime*18f);
            job.leftPose = allowThrow ? left : default;
            job.rightPose = allowThrow ? right : default;
            float dt = motion.DeltaTime;
            MixArm(actions,graph.Gait,true,dt,ref job.leftPose,ref leftMix,ref hasLeft);
            MixArm(actions,graph.Gait,false,dt,ref job.rightPose,ref rightMix,ref hasRight);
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

            if (strength == 0 && aim.sqrMagnitude < .0001f && !hasLeft && !hasRight)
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
            if (job.left ? hasLeft : hasRight) aimRotation *= job.left ? leftMix.y : rightMix.y;
            var throwTurn = Vector3.ClampMagnitude(job.leftPose.torso + job.rightPose.torso, 25f);
            job.torso = basis * Quaternion.Euler(aimRotation + throwTurn) * inverse;
            job.arm = basis * Quaternion.Euler(-2.2f * drift, side * 1.8f * pulse, side * 2.8f * breath) * inverse;
            job.wrist = basis * Quaternion.Euler(3.2f * pulse, side * 2.6f * drift, side * 4 * breath) * inverse;
            playable.SetJobData(job);
        }

        private struct OffsetJob : IAnimationJob
        {
            public float spin;
            public TransformStreamHandle hips, spine, chest, leftArm, rightArm, leftHand, rightHand;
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
                // Solve in the animated torso frame during a spin. Steering
                // the elbow in world space while the hilt rotates can invert the wrist.
                var armFrame=basis;
                if(spin>0 && hips.IsValid(stream) && chest.IsValid(stream) &&
                    leftArm.IsValid(stream) && rightArm.IsValid(stream))
                {
                    var up=chest.GetPosition(stream)-hips.GetPosition(stream);
                    var across=rightArm.GetPosition(stream)-leftArm.GetPosition(stream);
                    var forward=Vector3.Cross(across,up);
                    if(forward.sqrMagnitude>1e-6f)
                        armFrame=Quaternion.Slerp(basis,Quaternion.LookRotation(forward,up),spin);
                }
                leftThrow.Apply(stream,chest,armFrame,leftPose);
                rightThrow.Apply(stream,chest,armFrame,rightPose);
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
