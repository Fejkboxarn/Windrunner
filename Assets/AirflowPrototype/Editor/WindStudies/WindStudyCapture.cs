using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace AirflowPrototype.Editor
{
    internal static class WindStudies
    {
        const string Root="Assets/AirflowPrototype/Editor/WindStudies/";
        public static readonly string[] Names={"Original","A   Whispering Currents","B   Storm Threads","C   Tempest Energy"};
        public static WindStudyProfile Get(int slot)
        {
            if(slot==0)return null;
            var profile=AssetDatabase.LoadAssetAtPath<WindStudyProfile>(
                Root+(WindDirectionStudy)(slot-1)+".asset");
            if(!profile || !profile.material)throw new InvalidOperationException("Missing wind study "+Names[slot]);
            return profile;
        }

        public static void Install()
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Root+"PassingAir.shader");
            if(!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))throw new Exception("Invalid study shader");
            void Create(WindDirectionStudy id,string field,string fibres,Color air,Color edge,
                float cut,float vein,float spread,float tempo,float emission)
            {
                string dest=Root+id;
                if(AssetDatabase.LoadMainAssetAtPath(dest+".asset") || AssetDatabase.LoadMainAssetAtPath(dest+".mat"))
                    return;
                Texture Sample(string file)=>AssetDatabase.LoadAssetAtPath<Texture>(
                    "Assets/Spells Pack 2/Particles/Textures/"+file+".png");
                var m=new Material(shader);
                m.SetTexture("_Field",Sample(field));
                m.SetTexture("_Fibres",Sample(fibres));
                if(!m.GetTexture("_Field") || !m.GetTexture("_Fibres"))throw new Exception("Missing pack texture");
                m.SetFloat("_Cut",cut);
                m.SetFloat("_Vein",vein);
                m.SetFloat("_Spread",spread);
                AssetDatabase.CreateAsset(m,dest+".mat");
                var p=ScriptableObject.CreateInstance<WindStudyProfile>();
                p.direction=id;
                p.air=air;
                p.edge=edge;
                p.tempo=tempo;
                p.detachPerSecond=emission;
                p.material=m;
                p.strength=new AnimationCurve(new Keyframe(0,0,1.8f,1.8f),
                    new Keyframe(.25f,.40f,1.1f,1.1f),new Keyframe(1,1,.65f,.65f));
                AssetDatabase.CreateAsset(p,dest+".asset");
            }
            Create(WindDirectionStudy.WhisperingCurrents,"Noise 7","Noise 3",new Color(.49f,.82f,.91f),
                new Color(.93f,1,1),.43f,.27f,.32f,.92f,6);
            Create(WindDirectionStudy.StormThreads,"Noise 3","Noise 9",new Color(.035f,.64f,.94f),
                new Color(.89f,1.28f,1.4f),.28f,.61f,.48f,1,10);
            Create(WindDirectionStudy.TempestEnergy,"Noise 9","Noise 7",new Color(.06f,.55f,.81f),
                new Color(.81f,1.23f,1.32f),.54f,.36f,.59f,1,8);
        }
    }

    public static class WindStudyCapture
    {
        public const string Output="Logs/AuraStudies";
        static readonly string[] Cases={"Idle25","Idle50","Idle100","Run","Sprint","Airborne","Drain","Front","Side",
            "Close","Dash","Sling","Cast","Drawn"};
        static void Pose(WindStage stage,string pose,int frame)
        {
            stage.power=pose=="Idle25"?.25f:pose=="Idle50"?.5f:pose=="Drain"?1-Mathf.Clamp01(frame/84f):1;
            stage.move=pose=="Run"?WindMove.Run:pose=="Sprint" || pose=="Drawn"?WindMove.Sprint:
                pose=="Dash"?WindMove.AirDash:pose=="Airborne"?(frame<39?WindMove.Jump:WindMove.Fall):
                pose=="Sling"?WindMove.Sling:WindMove.Idle;
            if(frame<0 && (pose=="Airborne" || pose=="Dash" || pose=="Sling"))stage.move=WindMove.Run;
            stage.yaw=pose=="Side"?90:pose=="Front"?180:pose=="Close"?147:pose=="Sling"?62:
                pose=="Cast"?-135:pose=="Run" || pose=="Sprint" || pose=="Drawn"?30:0;
            stage.gameplayView=pose!="Close" && pose!="Cast";
            stage.distance=stage.gameplayView?stage.gameplayDistance:3.58f;
            if(pose=="Cast" && frame==0)stage.Charge();
            if(pose=="Cast" && frame==69)stage.Cancel();
        }

        static void Save(WindStage s,string path)
        {
            var t=s.Snapshot(1152,864);
            try{File.WriteAllBytes(path,t.EncodeToPNG());}
            finally{Object.DestroyImmediate(t);}
        }

        public static void Proof()
        {
            WindStudies.Install();
            Directory.CreateDirectory(Output);
            foreach(string pose in new[]{"Idle100","Close","Sprint","Airborne","Front","Sling","Run","Idle25"})
            for(int i=0;i<4;i++)
            {
                using var s=new WindStage();
                s.flow.SetStudy(WindStudies.Get(i));
                s.Carry(pose!="Sling");
                Object.DestroyImmediate(s.Snapshot());
                for(int f=-60;f<90;f++)
                {
                    Pose(s,pose,f);
                    s.Tick(1f/60);
                    if(f>=0 && f%15==0)
                    {
                        if(i==2)Debug.Log($"STUDY POSE {pose} {f} foot={s.Foot} wrist={s.Wrist}");
                        Save(s,Output+"/proof-"+pose+i+"-"+f+".png");
                    }
                }
            }
        }

        public static void Render()
        {
            Directory.CreateDirectory(Output);
            foreach(string pose in Cases)
            {
                string path=Output+"/"+pose;
                Directory.CreateDirectory(path);
                int count=pose=="Drain"?132:pose.StartsWith("Idle") || pose=="Sprint" || pose=="Run"?180:90;
                var foot=new Vector3[count];
                var wrist=new Vector3[count];
                for(int i=0;i<4;i++)
                {
                    using var s=new WindStage();
                    s.flow.SetStudy(WindStudies.Get(i));
                    s.Carry(pose!="Drawn" && pose!="Sling");
                    Object.DestroyImmediate(s.Snapshot());
                    for(int f=-60;f<count;f++)
                    {
                        Pose(s,pose,f);
                        s.Tick(1f/60);
                        if(f>=0)
                        {
                            if(i==0){foot[f]=s.Foot;wrist[f]=s.Wrist;}
                            else if((s.Foot-foot[f]).sqrMagnitude>1e-6f || (s.Wrist-wrist[f]).sqrMagnitude>1e-6f)
                                throw new Exception($"Unequal animation samples at {pose} {i} {f}");
                        }
                        if(f>=0 && f%3==0)Save(s,path+"/"+i+"-"+(f/3).ToString("00")+".png");
                    }
                    if(pose=="Drain" && (s.Vertices!=0 || s.flow.Particles!=0))throw new Exception("Stale after drain "+i);
                    Debug.Log($"STUDY RENDER {pose} {i} vertices={s.Vertices} particles={s.flow.Particles}");
                }
            }
            Benchmark();
        }

        public static void Benchmark()
        {
            foreach(var move in new[]{WindMove.Idle,WindMove.Sprint})
            for(int i=0;i<4;i++)
            {
                using var s=new WindStage();
                s.flow.SetStudy(WindStudies.Get(i));
                s.move=move;
                for(int j=0;j<180;j++)s.Tick(1f/60);
                var times=new float[1200];
                int peak=0,particles=0;
                long bytes=GC.GetAllocatedBytesForCurrentThread();
                for(int j=0;j<times.Length;j++)
                {
                    s.Tick(1f/60);
                    times[j]=s.drawTime;
                    peak=Math.Max(peak,s.Vertices);
                    particles=Math.Max(particles,s.flow.Particles);
                }
                bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
                Array.Sort(times);
                Debug.Log($"STUDY BENCH {move} {i} us={times[599]:F2}/{times[1139]:F2} vertices={peak} detached={particles} bytes={bytes}");
            }
            Coverage();
        }

        // A fill-cost proxy, independent of CPU timings. Project the expanded triangles
        // exactly once each, including overlaps and regions hidden by opaque surfaces.
        // No claim about time on the GPU or early depth rejection.
        public static void Coverage()
        {
            foreach(var move in new[]{WindMove.Idle,WindMove.Sprint})
            for(int i=0;i<4;i++)
            {
                using var s=new WindStage();
                s.flow.SetStudy(WindStudies.Get(i));
                s.move=move;
                for(int j=0;j<180;j++)s.Tick(1f/60);
                var renderers=s.Actor.GetComponentsInChildren<MeshRenderer>();
                var orientation=Quaternion.Euler(16,move==WindMove.Idle?0:30,0);
                var focal=432f/Mathf.Tan(s.GameplayFov*.5f*Mathf.Deg2Rad);
                var axes=new List<Vector4>();
                var polygon=new List<Vector3>(12);
                var next=new List<Vector3>(12);
                var planes=new[]{Vector3.forward,new Vector3(focal,0,576),new Vector3(-focal,0,576),
                    new Vector3(0,focal,432),new Vector3(0,-focal,432)};
                float sum=0,peak=0;
                for(int j=0;j<180;j++)
                {
                    s.Tick(1f/60);
                    Vector3 eye=s.Actor.position+Vector3.up*1.05f-orientation*Vector3.forward*s.gameplayDistance;
                    float area=0;
                    foreach(var r in renderers)
                    {
                        if(!r.enabled || r.name!="Wind currents")continue;
                        var mesh=r.GetComponent<MeshFilter>().sharedMesh;
                        var points=mesh.vertices;
                        mesh.GetUVs(1,axes);
                        var indices=mesh.triangles;
                        for(int k=0;k<points.Length;k++)
                        {
                            Vector3 v=r.transform.TransformPoint(points[k])-eye;
                            Vector3 lateral=Vector3.Cross(axes[k],-v.normalized);
                            v+=lateral*(axes[k].w/Mathf.Sqrt(Mathf.Max(lateral.sqrMagnitude,i==0?1e-7f:1e-10f)));
                            v=Quaternion.Inverse(orientation)*v;
                            points[k]=v;
                        }
                        for(int k=0;k<indices.Length;k+=3)
                        {
                            // Long lived detached flecks can pass the camera. Clip before division.
                            polygon.Clear();
                            for(int p=0;p<3;p++)polygon.Add(points[indices[k+p]]);
                            for(int plane=0;plane<planes.Length && polygon.Count>0;plane++)
                            {
                                next.Clear();
                                var a=polygon[polygon.Count-1];
                                float offset=plane==0?.04f:0;
                                float da=Vector3.Dot(a,planes[plane])-offset;
                                foreach(var b in polygon)
                                {
                                    float db=Vector3.Dot(b,planes[plane])-offset;
                                    if((da<0)!=(db<0))next.Add(Vector3.Lerp(a,b,da/(da-db)));
                                    if(db>=0)next.Add(b);
                                    a=b;
                                    da=db;
                                }
                                (polygon,next)=(next,polygon);
                            }
                            float cross=0;
                            for(int p=0;p<polygon.Count;p++)
                            {
                                var a=polygon[p];
                                var b=polygon[(p+1)%polygon.Count];
                                cross+=(a.x*b.y-a.y*b.x)/(a.z*b.z);
                            }
                            area+=.5f*Mathf.Abs(cross)*focal*focal;
                        }
                    }
                    sum+=area;
                    peak=Mathf.Max(peak,area);
                }
                Debug.Log($"STUDY AREA {move} {i} mean={sum/180:F0} peak={peak:F0}");
            }
        }
    }
}
