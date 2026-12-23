using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace AirflowPrototype.Editor
{
    public static class TrailReview
    {
        const string Dir="Logs/WindTrails/";
        const string Root=SurfaceAuthoring.Root;

        static void Install()
        {
            var profile=SkinWindReview.Profile;
            if(profile.trailMaterial)return;
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Root+"Slipstream.shader");
            if(!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))throw new Exception("Trail shader unavailable");
            var mat=new Material(shader);
            foreach(string texture in new[]{"_Stroke","_Eddy","_Fibres"})mat.SetTexture(texture,profile.material.GetTexture(texture));
            AssetDatabase.CreateAsset(mat,Root+"Slipstream.mat");
            profile.trailMaterial=mat;
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
        }

        public static void Proof()=>Render(false);
        public static void Motion()=>Render(true);

        static void Render(bool movie)
        {
            Install();
            using var s=new WindStage(true);
            s.flow.SetSurface(SkinWindReview.Profile);
            s.power=1;
            for(int i=0;i<60;i++)s.Tick(1f/60);
            Object.DestroyImmediate(s.Snapshot());
            string[] shots={"Side","Chase","Rear"};
            foreach(string shot in shots)Directory.CreateDirectory(Dir+shot);
            for(int f=0;f<108;f++)
            {
                s.move=f<24?WindMove.Run:f<54?WindMove.Sprint:f<64?WindMove.Jump:
                    f<79?WindMove.AirDash:f<89?WindMove.Fall:f<97?WindMove.Run:WindMove.Idle;
                s.Tick(1f/60);
                s.Tick(1f/60);
                if(!movie && f%9!=0)continue;
                foreach(string shot in shots)
                {
                    s.FrameCamera=cam=>{
                        bool side=shot=="Side",rear=shot=="Rear";
                        var center=s.Rig.transform.position+Vector3.up*1.04f-Vector3.forward*(side?.97f:rear?0:.46f);
                        var dir=side?new Vector3(1,.17f,.17f):rear?new Vector3(0,.39f,-1):new Vector3(.82f,.29f,-1);
                        cam.fieldOfView=36;
                        cam.transform.position=center+dir.normalized*(side?4.7f:rear?4.6f:4.15f);
                        cam.transform.LookAt(center);
                    };
                    var image=s.Snapshot(960,600);
                    try{File.WriteAllBytes($"{Dir}{shot}/{f:000}.png",image.EncodeToPNG());}
                    finally{Object.DestroyImmediate(image);}
                }
                if(f%9==0)Debug.Log($"WAKE {s.move} {f} {s.flow.TrailVertices} vertices");
            }
        }
    }
}
