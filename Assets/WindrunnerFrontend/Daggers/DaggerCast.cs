using UnityEngine;
using Windrunner.Production.Animation;

namespace Windrunner.Daggers
{
    // One cast owns one equipped model. The swept gameplay hit is outbound only.
    // Time.time is scaled so pause and hit-stop freeze the blade and its hand together.
    internal sealed class DaggerCast
    {
        enum Phase { Hold, Sweep, Outbound, Recall, Recover, Done }
        readonly Transform model, hand, socket, owner, basis;
        readonly DaggerPair pair;
        readonly bool fromBack;
        readonly float began, side;
        readonly Vector3 hover;
        readonly DaggerArmPose binding;
        public readonly bool Left;
        Phase phase;
        float graspAt, sweepAt, released, recallAt, duration, caught;
        Vector3 launch, turn, axis, lateral, spinAxis;
        Vector3 aimPoint, bank;
        float aimDistance;
        Quaternion launchRotation, turnRotation;
        bool pickedUp;
        const float Draw=.135f, Grasp=.05f, Windup=.26f, Swing=.105f;
        internal NodeAbility Ability => pair.nodeAbility;
        internal Vector3 Position => launch;
        // The visible travelling blade is also the contact point for a locked Sling.
        internal Vector3 Seek(Vector3 target, float speed)
        {
            launch = Vector3.MoveTowards(launch, target, speed * Time.deltaTime);
            model.SetPositionAndRotation(launch, Spin(Time.time - released) * launchRotation);
            return launch;
        }
        public bool Done=>phase==Phase.Done || !model || !owner || !hand;
        public bool Available=>Done || phase==Phase.Recover;
        public bool InFlight=>phase==Phase.Outbound || phase==Phase.Recall;

        public DaggerCast(DaggerPlayer player, DaggerPair pair, bool left)
            : this(player.transform,player.rig.transform,pair,left,player.Sheathed,
                (left?player.LeftModel:player.RightModel).transform,left?player.LeftGrip:player.RightGrip,
                left?player.LeftBack:player.RightBack,Time.time) { }

        internal DaggerCast(Transform owner,Transform basis,DaggerPair pair,bool left,bool back,
            Transform model,Transform hand,Transform socket,float now)
        {
            this.owner=owner;
            this.basis=basis;
            this.pair=pair;
            this.model=model;
            this.hand=hand;
            this.socket=socket;
            Left=left;
            side=left?-1:1;
            fromBack=back;
            pickedUp=!fromBack;
            began=now;
            var backOffset=left?pair.leftBackOffset:pair.rightBackOffset;
            // Keep the open palm just outside the hilt in the chest socket frame.
            hover=Quaternion.Inverse(socket.rotation)*basis.TransformDirection(new Vector3(side*.10f,.025f,.03f));
            binding=new DaggerArmPose
            {
                socket=Quaternion.Inverse(socket.rotation)*socket.TransformVector(backOffset),
                socketRotation=Quaternion.Euler(left?pair.leftBackEuler:pair.rightBackEuler),
                gripOffset=Quaternion.Inverse(hand.parent.rotation)*(hand.position-hand.parent.position),
                gripRotation=hand.localRotation,
                modelRotation=Quaternion.Euler(left?pair.leftEuler:pair.rightEuler)
            };
        }

        public void Commit(Vector3 direction)=>Commit(direction,Time.time);

        internal void Commit(Vector3 direction,float now)
        {
            axis=direction.normalized;
            lateral=Vector3.Cross(Vector3.up,axis).normalized*side;
            if(lateral.sqrMagnitude<.5f)lateral=owner.right*side;
            // Only a committed release closes the gap. A tap still needs time to reach the back.
            graspAt=Mathf.Max(now+Grasp,began+Draw);
            sweepAt=fromBack ? graspAt+(Windup-Draw) : Mathf.Max(now,began+Swing);
            phase=Phase.Sweep;
        }

        public bool TryLaunch()=>TryLaunch(Time.time);

        internal bool TryLaunch(float now)
        {
            if(phase==Phase.Outbound)return true;
            if(phase!=Phase.Sweep || now<sweepAt+Swing)return false;
            if(!pickedUp)Grab();
            released=now;
            launch=model.position;
            launchRotation=model.rotation;
            // Continue from the actual grip. Pitch an overhead release or bank the
            // low serve towards the target without snapping to a new flight pose.
            spinAxis=Vector3.Cross(model.up,axis);
            if(spinAxis.sqrMagnitude<.01f)spinAxis=fromBack?lateral*side:-Vector3.up*side;
            spinAxis.Normalize();
            model.SetParent(owner,true);
            phase=Phase.Outbound;
            return true;
        }

        Quaternion Spin(float age)=>Quaternion.AngleAxis(age*1150f,spinAxis);

        public void BeginFlight(Vector3 origin, Vector3 target, float range)
        {
            // The swept test starts at button release. By the time the hand opens it
            // can be several metres ahead. Meet the committed ray at the node's depth,
            // never pull the visible blade back towards the old origin. Preserve misses.
            float depth = Vector3.Dot(target - origin, axis);
            aimDistance = Mathf.Max(.001f, depth > 0 ? Mathf.Min(depth, range) : range);
            aimPoint = origin + axis * aimDistance;
            var course = aimPoint - launch;
            bank = Vector3.Cross(Vector3.up, course).normalized * (side * Mathf.Min(.36f, course.magnitude * .1f));
        }

        public void Outbound(float speed)
        {
            if(phase!=Phase.Outbound)return;
            float age = Time.time - released;
            float distance = age * speed;
            float progress = Mathf.Clamp01(distance / aimDistance);
            var path = Vector3.Lerp(launch, aimPoint, progress) + axis * Mathf.Max(0, distance - aimDistance);
            float arc = Ease(Mathf.Max(progress, age / .12f));
            model.SetPositionAndRotation(path + bank * (4 * arc * (1 - arc)), Spin(age) * launchRotation);
        }

        public void Recall(Vector3 position)
        {
            // A disabled or destroyed carrier can end before the palm opens.
            if(Done)return;
            if(phase==Phase.Sweep){Restore(fromBack);return;}
            if(phase!=Phase.Outbound)return;
            turn=position;
            turnRotation=model.rotation;
            model.position=turn;
            recallAt=Time.time;
            duration=Mathf.Clamp(Vector3.Distance(turn,hand.position)/42f,.235f,.65f);
            phase=Phase.Recall;
        }

        // Called after the graph so even a sprinting or airborne catch tracks this frame's grip.
        public void Follow()
        {
            if(Done || phase!=Phase.Recall)return;
            float t=Mathf.Clamp01((Time.time-recallAt)/duration);
            float curve=4*t*(1-t);
            var grip=hand.TransformPoint(Left?pair.leftOffset:pair.rightOffset);
            var home=hand.rotation*Quaternion.Euler(Left?pair.leftEuler:pair.rightEuler);
            // Stop the spin before matching the palm. Slerping directly from a spinning
            // source can flip the shortest rotation during the final half-turn.
            var spin=Spin(duration*Mathf.Min(t,.71f))*turnRotation;
            var pos=Vector3.Lerp(turn,grip,t)+(lateral*(.64f+duration*1.6f)+Vector3.up*.45f)*curve;
            model.SetPositionAndRotation(pos,Quaternion.Slerp(spin,home,Ease((t-.71f)/.29f)));
            if(t<1)return;
            Grab();
            phase=Phase.Recover;
            caught=Time.time;
        }

        void Grab()
        {
            DaggerPlayer.Place(model,pair,Left,false,hand,socket);
            // Capture the hilt's roll at pickup and keep it through the throw.
            if(!pickedUp)AlignHilt(180);
            pickedUp=true;
        }

        void AlignHilt(float maxDegrees)
        {
            var mountedFace=socket.rotation*binding.socketRotation*Vector3.forward;
            var face=Vector3.ProjectOnPlane(mountedFace,model.up);
            if(face.sqrMagnitude<.0001f)return;
            float roll=Vector3.SignedAngle(model.forward,face,model.up);
            model.localRotation*=Quaternion.AngleAxis(Mathf.Clamp(roll,-maxDegrees,maxDegrees),Vector3.up);
        }

        public void Restore(bool back)
        {
            if(!Done && model && owner && owner.gameObject.activeInHierarchy)
                DaggerPlayer.Place(model,pair,Left,back,hand,socket);
            phase=Phase.Done;
        }

        static float Ease(float t)=>Mathf.SmoothStep(0,1,t);

        public DaggerArmPose Advance(bool back)=>Advance(back,Time.time);

        internal DaggerArmPose Advance(bool back,float now)
        {
            if(Done)return default;
            float age=now-began;
            if(!pickedUp && phase==Phase.Sweep && now>=graspAt)Grab();
            var pose=binding;
            pose.fromBack=fromBack;
            pose.charging=phase==Phase.Hold;
            float grasp=phase==Phase.Hold ? 0 : Ease(1+(now-graspAt)/Grasp);
            if(fromBack && grasp<1)pose.socket+=hover*(1-grasp);
            float swing=phase==Phase.Hold?0:Mathf.Clamp01((now-sweepAt)/Swing);
            float attack=Ease(swing);
            float reach=0;
            float recoil=phase==Phase.Recover?now-caught:0;
            // The hilt leaves the mount early in a single uninterrupted overhead stroke.
            float stroke=phase==Phase.Hold ? 0 : Mathf.Clamp01((now-graspAt)/(Windup-Draw+Swing));
            float pickup=fromBack ? 1-Ease(stroke/.54f) : 0;
            float putAway=0;
            pose.weight=Ease(age/(fromBack?Draw:.12f));
            if(InFlight)
            {
                // Relinquish the arm to the current locomotion, even on a long miss.
                float afterStrike=now-released-.04f;
                pose.finishRelease=afterStrike>=0;
                float followWeight=1-Ease((afterStrike-.025f)/.14f);
                if(phase==Phase.Recall)
                {
                    // Start near the last six metres. Bound the lead time for very short or long returns.
                    float lead=Mathf.Clamp(duration*6f/Mathf.Max(.1f,Vector3.Distance(turn,hand.position)),.10f,.155f);
                    float remaining=duration-(now-recallAt);
                    reach=Ease((lead-remaining)/(lead-.015f));
                }
                pose.weight=Mathf.Max(followWeight,reach);
                if(pose.weight<=0)return pose;
                // Weight already blends from the rest pose. Aim directly at the catch
                // unless the blade is so close it overlaps the follow-through.
                if(reach>0)reach/=pose.weight;
            }
            if(phase==Phase.Recover)
            {
                reach=1;
                putAway=back?Ease((recoil-.065f)/.235f):0;
                float transfer=back ? .30f : .07f;
                // Ease into the back mount's roll before the handoff.
                if(putAway>.45f && pickedUp)AlignHilt(840f*Time.deltaTime);
                if(back && putAway>=1 && pickedUp)
                {
                    DaggerPlayer.Place(model,pair,Left,true,hand,socket);
                    pickedUp=false;
                }
                pose.weight=1-Ease((recoil-transfer)/.155f);
                if(pose.weight<=0){Restore(back);return default;}
            }
            pose.back=Mathf.Max(putAway,pickup);
            pose.close=phase==Phase.Recover ? Ease(recoil/.045f)*(1-Ease((recoil-.29f)/.075f)) :
                InFlight ? 0 : (fromBack?grasp:1)*(1-Ease((attack-.74f)/.26f));
            float follow=InFlight || phase==Phase.Recover ? Mathf.Clamp01((now-released)/.105f):0;
            // Shoulder-relative arcs in arm lengths, mirrored for the selected hand.
            // Carry momentum beyond release, then blend back into locomotion.
            float coast=follow*(2-follow);
            // Preserve full contact during the pickup, launch and catch, even
            // when the designer softens the preparation or follow-through.
            pose.gripLock=phase==Phase.Hold ? 0 : phase==Phase.Sweep ? (fromBack?grasp:Ease(swing*3)) :
                Mathf.Max(1-coast,reach);
            var catchPole=new Vector3(side*.93f,-.76f,-.64f);
            float drive=fromBack?Ease((stroke-.42f)/.58f):attack;
            Vector3 goal, edge, pole;
            if(fromBack)
            {
                float arc=Mathf.Lerp(-.80f,1.44f,stroke*stroke);
                float radius=Mathf.Lerp(.70f,.97f,Ease((stroke-.56f)/.44f));
                goal=new Vector3(side*(.42f-.35f*stroke),radius*Mathf.Cos(arc),radius*Mathf.Sin(arc));
                goal=Vector3.Lerp(goal,new Vector3(-side*.65f,-.58f,.44f),coast);
                // Keep the tip trailing the rising hilt before turning it over the shoulder.
                pose.socketTipWeight=1-Ease(stroke/.56f);
                // Lead with a bent elbow before extending over the shoulder.
                pole=Vector3.Lerp(new Vector3(side,.38f,.76f),catchPole,drive);
                float turnOver=Ease((stroke-.41f)/.59f);
                edge=Vector3.Slerp(new Vector3(side*.84f,-.48f,-.51f),new Vector3(side*.21f,.96f,-.12f),turnOver);
            }
            else
            {
                // Start behind the hip. Sweep out and up in a tilted plane and fold
                // the forearm across the chest after the dagger leaves the hand.
                float arc=Mathf.Lerp(-.94f,1.86f,swing*(.7f+.3f*swing));
                float radius=Mathf.Lerp(.59f,.97f,attack);
                goal=new Vector3(side*radius*Mathf.Cos(arc),Mathf.Lerp(-.70f,-.13f,swing*swing),radius*Mathf.Sin(arc));
                goal=Vector3.Lerp(goal,new Vector3(-side*.88f,.28f,.42f),coast);
                pole=Vector3.Lerp(new Vector3(side*.27f,-.31f,-1),new Vector3(side*.92f,-.80f,.04f),attack);
                pole=Vector3.Lerp(pole,new Vector3(side*.45f,-.42f,1),coast);
                edge=Vector3.Slerp(new Vector3(side*.76f,.63f,-.19f),new Vector3(side,.23f,.22f),attack);
            }
            var receive=new Vector3(side*.40f,-.04f,.86f);
            if(phase==Phase.Recover)receive+=new Vector3(side*.08f,-.22f,-.31f)*Ease(recoil/.09f);
            // Bias the strike towards the locked aim and the catch towards the
            // incoming blade. Cap the turn if movement has put it behind us.
            if(attack>0)
            {
                var aiming=Vector3.RotateTowards(Vector3.forward,basis.InverseTransformDirection(axis),.60f,0);
                goal=Quaternion.Slerp(Quaternion.identity,Quaternion.LookRotation(aiming),attack)*goal;
            }
            if(reach>0)
            {
                var incoming=basis.InverseTransformDirection(turn-owner.position).normalized;
                var facing=Vector3.RotateTowards(Vector3.forward,incoming,.54f,0);
                receive=Quaternion.LookRotation(facing)*receive;
            }
            pose.offset=Vector3.Lerp(goal,receive,reach);
            // The return keeps its own path around the hood.
            float clearance=Mathf.Sin(Mathf.PI*putAway);
            pose.offset+=new Vector3(side*.48f,.64f,0)*clearance;
            pole=Vector3.Lerp(pole,catchPole,reach);
            pose.elbow=Vector3.Lerp(pole,new Vector3(side,1.3f,.62f),pose.back);
            pose.elbow.z+=clearance*1.5f;
            // Uncoil the throwing shoulder ahead of the wrist. Give the torso
            // back to the base clip before reaching out to catch.
            var coil=fromBack?Vector3.zero:new Vector3(6,side*12,-side*7);
            var finish=fromBack?new Vector3(9,-side*13,side*5):new Vector3(3,-side*22,side*8);
            pose.torso=Vector3.Lerp(coil,finish,drive)*(pose.weight*(1-reach));
            pose.blade=Vector3.Lerp(edge,new Vector3(side*.74f,.64f,.15f),reach);
            return pose;
        }
    }

#if UNITY_EDITOR
    // A disposable Studio character can sample the production draw without
    // player services, input, a projectile or a gameplay clock.
    public sealed class DaggerStrokePreview
    {
        readonly Transform rig, model, grip, socket;
        readonly DaggerPair pair;
        readonly bool left;
        DaggerCast cast;
        bool committed;

        public DaggerStrokePreview(Animator animator,DaggerPair pair,bool left,Transform model,Transform grip)
        {
            this.pair=pair;
            this.left=left;
            this.model=model;
            this.grip=grip;
            rig=animator.transform;
            socket=animator.GetBoneTransform(HumanBodyBones.Chest) ?? animator.GetBoneTransform(HumanBodyBones.Spine);
        }

        public void Reset(bool sheathed)
        {
            cast=null;
            committed=false;
            model.gameObject.SetActive(true);
            DaggerPlayer.Place(model,pair,left,sheathed,grip,socket);
        }

        public DaggerArmPose Sample(float seconds,bool sheathed,bool release)
        {
            if(cast==null)
            {
                cast=new DaggerCast(rig,rig,pair,left,sheathed,model,grip,socket,release ? -.45f : 0);
            }
            if(release && !committed && seconds>=0)
            {
                cast.Commit(rig.forward,0);
                committed=true;
            }
            if(release && !cast.InFlight && cast.TryLaunch(seconds))model.gameObject.SetActive(false);
            return cast.Advance(sheathed,seconds);
        }
    }
#endif
}
