using UnityEngine;
using UnityEngine.Animations;

namespace Windrunner.Production.Animation
{
    // One arm, evaluated on top of the current montage in the existing animation stream.
    // The reach is measured from the animated shoulder. The back socket follows the chest.
    public struct DaggerArmPose
    {
        public float weight, back, socketTipWeight, close;
        public bool finishRelease, fromBack, charging;
        public float gripLock;
        public Vector3 socket, offset, elbow, blade, gripOffset, torso;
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
            var target=Vector3.Lerp(goal,socket,pose.back);

            // Reach to the palm at the socket. The back mount sets the blade
            // direction, but its roll around the hilt is not a wrist rotation.
            float palm=pose.gripOffset.magnitude*pose.back;
            float reach=b+palm;
            var delta=target-shoulder;
            var axis=delta.normalized;
            var outward=Vector3.ProjectOnPlane(pole,axis).normalized;
            if(axis.sqrMagnitude<.5f || outward.sqrMagnitude<.5f)return;
            float length=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-reach)+.004f,(a+reach)*.992f);
            float along=(a*a-reach*reach+length*length)/(2*length);
            var elbow=shoulder+along*axis+outward*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            var lower=(shoulder+axis*length-elbow).normalized;
            var blade=basis*pose.blade.normalized;
            var back=chestRotation*pose.socketRotation*Vector3.up;
            var clearance=basis*new Vector3(left?-1:1,0,-.22f).normalized;
            // Pickup has its own tip trajectory, independent of how fast the palm
            // leaves the socket. Keep the outside clearance arc for re-sheathing.
            var edge=pose.socketTipWeight>0 ? Vector3.Slerp(blade,back,pose.socketTipWeight) :
                pose.back<.5f?Vector3.Slerp(blade,clearance,2*pose.back)
                :Vector3.Slerp(clearance,back,2*pose.back-1);
            // Keep the handle across the palm, limiting flexion as the elbow opens.
            var across=Vector3.ProjectOnPlane(edge,lower).normalized;
            if(across.sqrMagnitude<.5f)across=Vector3.ProjectOnPlane(outward,lower).normalized;
            if(across.sqrMagnitude<.5f)return;
            const float maxFlex=22f*Mathf.Deg2Rad;
            edge=Vector3.RotateTowards(across,edge,maxFlex,0);
            var localEdge=pose.gripRotation*pose.modelRotation*Vector3.up;
            var localFace=Vector3.Cross(localEdge,pose.gripOffset);
            if(localFace.sqrMagnitude<.000001f)return;
            var wristRotation=Quaternion.LookRotation(Vector3.Cross(edge,lower),edge)
                *Quaternion.Inverse(Quaternion.LookRotation(localFace,localEdge));
            // The hilt stays on the socket when the wrist bends.
            lower=lower*reach-pose.back*(wristRotation*pose.gripOffset);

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
