using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace AirflowPrototype.Editor
{
    public static partial class SurfaceCapture
    {
        internal static void Frame(WindStage stage,string shot)
        {
            var rig=stage.Rig;
            Vector3 Bone(HumanBodyBones b)=>rig.GetBoneTransform(b).position;
            stage.FrameCamera=cam=>{
                var upper=Bone(HumanBodyBones.RightUpperArm);
                var elbow=Bone(HumanBodyBones.RightLowerArm);
                var hand=Bone(HumanBodyBones.RightHand);
                var neck=Bone(HumanBodyBones.Neck);
                var point=Vector3.Lerp(upper,neck,.58f)-Vector3.up*.053f;
                var dir=new Vector3(1,.32f,.85f);
                float distance=.89f;
                if(shot=="Arm" || shot=="Bend")
                {
                    point=Vector3.Lerp(elbow,hand,shot=="Arm"?.45f:.12f);
                    dir=new Vector3(1,.18f,.27f);
                    distance=shot=="Arm"?.77f:1.28f;
                }
                if(shot=="Back"){dir=new Vector3(.48f,.25f,-1);distance=1.27f;}
                if(shot=="Body" || shot=="Regions")
                {
                    dir=new Vector3(.65f,.14f,1);
                    point=rig.transform.position+Vector3.up*1.03f;
                    distance=3.28f;
                }
                if(shot=="Run" || shot=="Jump" || shot=="Drain" || shot=="Levels" || shot=="Sprint")
                {
                    dir=new Vector3(.88f,.21f,-1);
                    point=rig.transform.position+Vector3.up*.99f;
                    distance=3.52f;
                }
                cam.fieldOfView=38;
                cam.transform.position=point+dir.normalized*distance;
                cam.transform.LookAt(point);
            };
        }
        static void Save(WindStage s,string name,int w=864)
        {
            var t=s.Snapshot(w,w*3/4);
            try{File.WriteAllBytes(Output+"/"+name+".png",t.EncodeToPNG());}
            finally{Object.DestroyImmediate(t);}
        }
    }
}
