using UnityEngine;
using UnityEngine.Animations;

namespace Windrunner.Production.Animation
{
    // One arm, evaluated on top of the current montage in the existing animation stream.
    // The reach is measured from the animated shoulder. The back socket follows the chest.
    public struct DaggerArmPose
    {
        public float weight, back, close;
        public bool finishRelease;
        public Vector3 socket, offset, elbow, blade, gripOffset;
        public Quaternion socketRotation, gripRotation, modelRotation;
    }

    internal struct DaggerArm
    {
        TransformStreamHandle arm, forearm, hand;
        bool left;
        Quaternion restWrist;

        public DaggerArm(Animator rig, bool left)
        {
            this.left=left;
            TransformStreamHandle Bind(HumanBodyBones id)=>rig.BindStreamTransform(rig.GetBoneTransform(id));
            arm=Bind(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
            forearm=Bind(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
            restWrist=rig.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand).localRotation;
            hand=Bind(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
        }

        public void Grip(AnimationStream stream, DaggerArmPose pose)
        {
            if(pose.weight<=0 || pose.close<=0 || !stream.isHumanStream)return;
            var human=stream.AsHuman();
            float amount=pose.weight*pose.close;
            Curl(human,left?HumanPartDof.LeftIndex:HumanPartDof.RightIndex,amount);
            Curl(human,left?HumanPartDof.LeftMiddle:HumanPartDof.RightMiddle,amount);
            Curl(human,left?HumanPartDof.LeftRing:HumanPartDof.RightRing,amount);
            Curl(human,left?HumanPartDof.LeftLittle:HumanPartDof.RightLittle,amount);
        }

        static void Curl(AnimationHumanStream hand, HumanPartDof finger, float weight)
        {
            SetFinger(hand,new MuscleHandle(finger,FingerDof.ProximalDownUp),-.42f,weight);
            SetFinger(hand,new MuscleHandle(finger,FingerDof.IntermediateCloseOpen),-.66f,weight);
            SetFinger(hand,new MuscleHandle(finger,FingerDof.DistalCloseOpen),-.46f,weight);
        }

        static void SetFinger(AnimationHumanStream hand,MuscleHandle joint,float target,float weight)
        {
            hand.SetMuscle(joint,Mathf.Lerp(hand.GetMuscle(joint),target,weight));
        }

        public void Apply(AnimationStream stream, TransformStreamHandle chest, Quaternion basis, DaggerArmPose pose)
        {
            if(pose.weight<=0 || !arm.IsValid(stream) || !forearm.IsValid(stream) ||
               !hand.IsValid(stream) || !chest.IsValid(stream))return;
            var shoulder=arm.GetPosition(stream);
            var mid=forearm.GetPosition(stream);
            var end=hand.GetPosition(stream);
            float a=(mid-shoulder).magnitude,b=(end-mid).magnitude;
            if(a<.001f || b<.001f)return;
            var span=a+b;
            var chestRotation=chest.GetRotation(stream);
            var socket=chest.GetPosition(stream)+chestRotation*pose.socket;
            var pole=basis*pose.elbow;
            var goal=shoulder+basis*pose.offset*span;
            var wrist=Vector3.Lerp(goal,socket,pose.back);

            // Aim the hilt (rather than the wrist joint) at the socket during the handoff.
            var wristRotation=chestRotation*pose.socketRotation*Quaternion.Inverse(pose.gripRotation*pose.modelRotation);
            wrist-=pose.back*(wristRotation*pose.gripOffset);
            var delta=wrist-shoulder;
            var axis=delta.normalized;
            var outward=Vector3.ProjectOnPlane(pole,axis).normalized;
            if(axis.sqrMagnitude<.5f || outward.sqrMagnitude<.5f)return;
            float length=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.004f,span*.992f);
            float along=(a*a-b*b+length*length)/(2*length);
            var elbow=shoulder+along*axis+outward*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            var lower=shoulder+axis*length-elbow;
            var blade=basis*pose.blade;
            var face=Vector3.Cross(blade,lower)*(left?-1:1);
            if(face.sqrMagnitude>.00001f)
            {
                var grip=Quaternion.LookRotation(face,blade);
                var back=chestRotation*pose.socketRotation;
                var clearance=basis*new Vector3(left?-1:1,0,-.22f);
                var edge=pose.back<.5f?Vector3.Slerp(blade,clearance,2*pose.back)
                    :Vector3.Slerp(clearance,back*Vector3.up,2*pose.back-1);
                var carry=Quaternion.Slerp(grip*pose.modelRotation,back,pose.back);
                carry=Quaternion.FromToRotation(carry*Vector3.up,edge)*carry;
                wristRotation=carry*Quaternion.Inverse(pose.gripRotation*pose.modelRotation);
            }

            var upperRotation=arm.GetRotation(stream);
            var lowerRotation=forearm.GetRotation(stream);
            var original=hand.GetRotation(stream);
            var turn=Quaternion.FromToRotation(mid-shoulder,elbow-shoulder);
            // Carry roll with the hilt. Solving swing alone leaves the old open-palm
            // clip's forearm twist underneath the grip and can kink the wrist.
            var forearmAim=wristRotation*Quaternion.Inverse(restWrist);
            var childDirection=Quaternion.Inverse(lowerRotation)*(end-mid);
            var bend=Quaternion.FromToRotation(forearmAim*childDirection,lower);
            arm.SetRotation(stream,Quaternion.Slerp(upperRotation,turn*upperRotation,pose.weight));
            forearm.SetRotation(stream,Quaternion.Slerp(lowerRotation,bend*forearmAim,pose.weight));
            hand.SetRotation(stream,Quaternion.Slerp(original,wristRotation,pose.weight));
        }
    }
}
