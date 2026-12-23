using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;
using Clock=System.Diagnostics.Stopwatch;

namespace AirflowPrototype.Editor
{
    public static partial class SurfaceCapture
    {
        public static void Render()
        {
            if(!SurfaceAuthoring.Profile)throw new InvalidOperationException("Surface profile missing");
            foreach(string shot in new[]{"Arm","Bend","Shoulder","Back","Regions","Body","Run","Jump","Drain","Levels","Sprint","ElbowMap"})
            {
                Directory.CreateDirectory(Output+"/"+shot);
                using var s=new WindStage(true);
                if(s.Actor.GetComponentsInChildren<ParticleSystem>(true).Length!=0)
                    throw new Exception("Unexpected particles");
                s.flow.SetSurface(SurfaceAuthoring.Profile);
                s.flow.RegionView=shot=="Regions" || shot=="ElbowMap";
                s.move=shot=="Run" || shot=="Jump"?WindMove.Run:shot=="Sprint"?WindMove.Sprint:WindMove.Idle;
                Frame(s,shot=="ElbowMap"?"Bend":shot);
                for(int f=0;f<72;f++)s.Tick(1f/60);
                Object.DestroyImmediate(s.Snapshot());
                var rig=s.Rig;
                var upper=rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
                var elbow=rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
                var hand=rig.GetBoneTransform(HumanBodyBones.RightHand);
                var min=180f;var max=0f;
                int count=shot=="Levels"?120:72;
                for(int f=0;f<count;f++)
                {
                    if(shot=="Bend" || shot=="Shoulder" || shot=="ElbowMap")
                    {
                        if(f==9)s.Bend(true);
                        if(f==43)s.Bend(false);
                    }
                    if(shot=="Jump")
                    {
                        if(f==8)s.move=WindMove.Jump;
                        if(f==31)s.move=WindMove.Fall;
                        if(f==54)s.move=WindMove.Run;
                    }
                    s.power=shot=="Drain"?1-Mathf.Clamp01(f/53f):shot=="Levels"?(f/24)*.25f:1;
                    if(shot=="Arm") // Locked-pose control. The only moving input is advection.
                        s.flow.Step(1f/30,1,Vector3.zero,true,false,false,false,false,0,Vector3.forward);
                    else
                    {
                        float dt=shot=="Bend" || shot=="ElbowMap"?1f/120:1f/60;
                        s.Tick(dt);s.Tick(dt);
                    }
                    if(s.flow.Particles!=0 || s.Vertices!=0 || s.flow.SurfaceCount!=(s.power>0?5:0))
                        throw new Exception($"Unexpected draw state {shot} {f}");
                    float angle=Vector3.Angle(upper.position-elbow.position,hand.position-elbow.position);
                    min=Mathf.Min(min,angle);
                    max=Mathf.Max(max,angle);
                    Save(s,shot+"/"+f.ToString("000"),1024);
                }
                Debug.Log($"SW SHOT {shot} frames={count} elbow={min:F2}/{max:F2} visible={s.flow.SurfaceCount}");
                if(shot=="Bend" && max-min<25)throw new Exception("Elbow did not animate");
            }
            CheckSilhouette();
            Measure();
        }

        static int Delta(Color32 a,Color32 b)=>Math.Max(Math.Abs(a.r-b.r),Math.Max(Math.Abs(a.g-b.g),Math.Abs(a.b-b.b)));

        public static void CheckSilhouette()
        {
            Directory.CreateDirectory(Output);
            using var s=new WindStage(true);
            Frame(s,"Body");
            s.flow.SetSurface(SurfaceAuthoring.Profile);
            void Step(float power,float dt)=>s.flow.Step(dt,power,Vector3.zero,true,false,false,false,false,0,Vector3.forward);
            Color32[] Read()
            {
                var snap=s.Snapshot(1024,768);
                try{return snap.GetPixels32();}
                finally{Object.DestroyImmediate(snap);}
            }
            Step(0,1);
            Object.DestroyImmediate(s.Snapshot());
            var baseline=Read();
            Save(s,"ZeroControl",1024);
            foreach(float power in new[]{.25f,.5f,.75f,1f})
            {
                Step(power,1);
                int outside=0,changed=0,motion=0;
                var prior=Read();
                for(int f=0;f<16;f++)
                {
                    Step(power,.125f);
                    var image=Read();
                    for(int i=0;i<image.Length;i++)
                    {
                        if(Delta(image[i],prior[i])>12)motion++;
                        if(Delta(image[i],baseline[i])<=12)continue;
                        changed++;
                        if(Delta(baseline[i],baseline[0])<=1)outside++;
                    }
                    prior=image;
                }
                Debug.Log($"SW SILHOUETTE {power:F2} mean changed={changed/16} moving={motion/16} outside={outside}");
                if(changed<100 || motion<100 || outside>changed*.001)throw new Exception("Check moving surface coverage");
            }
            Step(0,1f/60);
            if(!Read().SequenceEqual(baseline))throw new Exception("The locked zero-power pose differs from the original");
            Debug.Log("SW SILHOUETTE empty pose pixel-identical");
        }

        public static void Measure()
        {
            foreach(var move in new[]{WindMove.Idle,WindMove.Run})
            {
                using var s=new WindStage(true);
                s.move=move;
                s.flow.SetSurface(SurfaceAuthoring.Profile);
                Frame(s,move==WindMove.Run?"Run":"Body");
                for(int k=0;k<120;k++)s.Tick(1f/60);
                var cpu=new float[1200];
                long allocated=GC.GetAllocatedBytesForCurrentThread();
                for(int k=0;k<cpu.Length;k++){s.Tick(1f/60);cpu[k]=s.drawTime;}
                allocated=GC.GetAllocatedBytesForCurrentThread()-allocated;
                Array.Sort(cpu);
                var copies=s.Actor.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r=>r.name.StartsWith("Surface wind")).ToList();
                Debug.Log($"SW STEP {move} us={cpu[599]:F2}/{cpu[1139]:F2} managed={allocated} vertices={copies.Sum(r=>r.sharedMesh.vertexCount)} tris={copies.Sum(r=>r.sharedMesh.triangles.Length/3)} layers={copies.Count}");
                // Same frozen rig and preview lens, AB/BA ordering. Includes GPU synchronization,
                // readback and Unity's preview setup. Excludes PNG compression and disk access.
                var off=new double[64];
                var on=new double[64];
                for(int k=-12;k<off.Length;k++)
                for(int j=0;j<2;j++)
                {
                    bool draw=(k&1)==j;
                    foreach(var r in copies)r.enabled=draw;
                    long start=Clock.GetTimestamp();
                    var t=s.Snapshot(1024,768);
                    double ms=(Clock.GetTimestamp()-start)*1000.0/Clock.Frequency;
                    Object.DestroyImmediate(t);
                    if(k>=0)(draw?on:off)[k]=ms;
                }
                Array.Sort(off);Array.Sort(on);
                Debug.Log($"SW DRAW {move} off={off[31]:F3}/{off[60]:F3} on={on[31]:F3}/{on[60]:F3} ms");
            }
        }
    }
}
