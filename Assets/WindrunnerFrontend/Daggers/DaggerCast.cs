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
        readonly DaggerArmPose binding;
        public readonly bool Left;
        Phase phase;
        float sweepAt, released, recallAt, duration, caught;
        Vector3 launch, turn, axis, lateral;
        Quaternion launchRotation, turnRotation, spinBase;
        bool pickedUp;
        const float Draw=.135f, Windup=.26f, Swing=.105f;
        public bool Done=>phase==Phase.Done;
        public bool Available=>Done || phase==Phase.Recover;
        public bool InFlight=>phase==Phase.Outbound || phase==Phase.Recall;

        public DaggerCast(DaggerPlayer player, DaggerPair pair, bool left)
        {
            this.pair=pair;
            owner=player.transform;
            basis=player.rig.transform;
            Left=left;
            side=left?-1:1;
            fromBack=player.Sheathed;
            pickedUp=!fromBack;
            began=Time.time;
            model=(left?player.LeftModel:player.RightModel).transform;
            hand=left?player.LeftGrip:player.RightGrip;
            socket=left?player.LeftBack:player.RightBack;
            var backOffset=left?pair.leftBackOffset:pair.rightBackOffset;
            binding=new DaggerArmPose
            {
                socket=Quaternion.Inverse(socket.rotation)*socket.TransformVector(backOffset),
                socketRotation=Quaternion.Euler(left?pair.leftBackEuler:pair.rightBackEuler),
                gripOffset=Quaternion.Inverse(hand.parent.rotation)*(hand.position-hand.parent.position),
                gripRotation=hand.localRotation,
                modelRotation=Quaternion.Euler(left?pair.leftEuler:pair.rightEuler)
            };
        }

        public void Commit(Vector3 direction)
        {
            axis=direction.normalized;
            lateral=Vector3.Cross(Vector3.up,axis).normalized*side;
            if(lateral.sqrMagnitude<.5f)lateral=owner.right*side;
            spinBase=Quaternion.LookRotation((Vector3.up+lateral*.32f).normalized,axis);
            sweepAt=Mathf.Max(Time.time,began+(fromBack?Windup:.105f));
            phase=Phase.Sweep;
        }

        public bool TryLaunch()
        {
            if(phase==Phase.Outbound)return true;
            if(phase!=Phase.Sweep || Time.time<sweepAt+Swing)return false;
            Grab();
            released=Time.time;
            launch=model.position;
            launchRotation=model.rotation;
            model.SetParent(owner,true);
            phase=Phase.Outbound;
            return true;
        }

        Quaternion Spin(float age)=>Quaternion.AngleAxis(side*age*1150f,spinBase*Vector3.forward);

        public void Outbound(Vector3 point,float speed)
        {
            if(phase!=Phase.Outbound)return;
            float age=Time.time-released;
            float t=Ease(age/.12f);
            // Converge from the animated palm to the swept path, banking out on the throwing side.
            var path=Vector3.Lerp(launch+axis*(age*speed),point,t);
            model.SetPositionAndRotation(path+lateral*(.36f*4*t*(1-t)),
                Spin(age)*Quaternion.Slerp(launchRotation,spinBase,Ease(age/.055f)));
        }

        public void Recall(Vector3 position)
        {
            // A disabled or destroyed carrier can end before the palm opens.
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
            if(phase!=Phase.Recall)return;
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
            pickedUp=true;
            DaggerPlayer.Place(model,pair,Left,false,hand,socket);
        }

        public void Restore(bool back)
        {
            if(!Done && model && owner && owner.gameObject.activeInHierarchy)
                DaggerPlayer.Place(model,pair,Left,back,hand,socket);
            phase=Phase.Done;
        }

        static float Ease(float t)=>Mathf.SmoothStep(0,1,t);

        public DaggerArmPose Advance(bool back)
        {
            if(Done)return default;
            float age=Time.time-began;
            if(!pickedUp && phase!=Phase.Recover && age>=Draw)Grab();
            var pose=binding;
            float attack=phase==Phase.Hold?0:Ease((Time.time-sweepAt)/Swing);
            float reach=phase==Phase.Recall?Ease((Time.time-recallAt-duration+.2f)/.18f):0;
            float recoil=phase==Phase.Recover?Time.time-caught:0;
            float pickup=fromBack?1-Ease((age-Draw)/(Windup-Draw)):0;
            float putAway=0;
            pose.weight=Ease(age/(fromBack?Draw:.12f));
            if(phase==Phase.Recover)
            {
                reach=1;
                putAway=back?Ease((recoil-.065f)/.235f):0;
                float transfer=back ? .30f : .07f;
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
                InFlight ? 0 : (fromBack?Ease((age-.072f)/.069f):1)*(1-Ease((attack-.74f)/.26f));
            float follow=InFlight || phase==Phase.Recover ? Ease((Time.time-released)/.24f):0;
            // Shoulder-relative targets in arm lengths. The low drawn wind-up opens
            // sideways. A back draw clears the shoulder before the same forward snap.
            var ready=fromBack?new Vector3(side*.53f,.45f,-.61f):new Vector3(side*.68f,-.45f,-.39f);
            var sweep=new Vector3(side*.82f,fromBack ? .18f : -.39f,.21f);
            var strike=new Vector3(side*.14f,.075f,.96f);
            var goal=Vector3.Lerp(ready,strike,attack)+(sweep-(ready+strike)*.5f)*(4*attack*(1-attack));
            goal=Vector3.Lerp(goal,new Vector3(-side*.18f,-.14f,.72f),follow);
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
            // Pass outside the ear and hood when drawing and returning to the back.
            pose.offset+=new Vector3(side*.48f,.64f,0)*Mathf.Sin(Mathf.PI*pose.back);
            pose.elbow=Vector3.Lerp(new Vector3(side*.93f,-.76f,-.64f),new Vector3(side,1.3f,.62f),pose.back);
            var edge=Vector3.Lerp(new Vector3(side*.74f,.22f,.69f),new Vector3(side*.66f,.78f,.04f),attack);
            pose.blade=Vector3.Lerp(edge,new Vector3(side*.74f,.64f,.15f),reach);
            return pose;
        }
    }
}
