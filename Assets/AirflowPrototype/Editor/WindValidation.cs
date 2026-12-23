using UnityEngine;
using System.IO;
using System;
using UnityEditor;
using Object=UnityEngine.Object;

namespace AirflowPrototype.Editor
{
    // Batch acceptance uses the same scene, draft and manually evaluated graph as Wind Preview.
    public static class WindValidation
    {
        public static void InstallAndCapture()
        {
            if(!Resources.Load<WindPresentation>("WindPresentation"))WindSurface.Install();
            Capture();
        }

        public static void Capture()
        {
            Directory.CreateDirectory("Logs/Wind");
            using var s=new WindStage();
            Object.DestroyImmediate(s.Snapshot()); // Warm preview lighting and shader variants.
            void Run(int frames){for(int i=0;i<frames;i++)s.Tick(1f/60);}
            void Save(string key)
            {
                var t=s.Snapshot();
                try {File.WriteAllBytes("Logs/Wind/"+key+".png",t.EncodeToPNG());}
                finally{ Object.DestroyImmediate(t); }
            }
            void Series(string name,int frames,int stride)
            {
                for(int i=0;i<frames;i++)
                {
                    Run(1);
                    if(i%stride==0)Save(name+"-"+i.ToString("00"));
                }
            }

            for(int i=0;i<=4;i++)
            {
                s.power=i*.25f;
                Run(54);
                Series("Idle"+(25*i),12,4);
            }
            foreach(int angle in new[]{0,90,180})
            {
                s.yaw=angle;
                Series("Orbit"+angle,12,4);
            }
            for(int i=0;i<=60;i++)
            {
                s.power=Mathf.Abs(i-30)/30f;
                Run(1);
                if(i%5==0)Save("Drain-"+i.ToString("00"));
            }
            s.yaw=26;
            foreach(var move in new[]{WindMove.Run,WindMove.Sprint,WindMove.Jump,WindMove.Sling})
            {
                s.move=move;
                Run(4);
                Series(move.ToString(),30,5);
            }
            s.move=WindMove.Idle;
            Run(80);
            s.yaw=100;
            foreach(var hand in new[]{WindHands.Right,WindHands.Left,WindHands.Both})
            {
                s.draft.castingHands=hand;
                s.perfect=hand!=WindHands.Right;
                s.move=hand==WindHands.Right?WindMove.Idle:hand==WindHands.Left?WindMove.Run:WindMove.Jump;
                Run(36);
                s.Charge();
                Series(hand+"Charge",30,5);
                s.Release();
                Series(hand+"Shot",18,2);
                s.yaw=24;
                Series(hand+"Hit",24,4);
                s.yaw=100;
                Run(50);
            }
            s.move=WindMove.Idle;
            s.draft.castingHands=WindHands.Animation;
            for(int i=0;i<3;i++)
            {
                s.Charge();
                Series("Rapid"+i,16,5);
                s.Release();
                Run(4);
                s.Cancel();
                Series("Interrupted"+i,9,3);
            }
            Debug.Log($"WIND CAPTURE samples={s.flow.SurfaceSamples}, impacts={s.flow.Impacts}");
            Measure();
        }

        public static void Measure()
        {
            foreach(bool cast in new[]{false,true})
            foreach(int q in new[]{-1,0,1,2})
            {
                using var s=new WindStage();
                s.draft.effectsEnabled=q>=0;
                if(q>=0)s.draft.quality=(WindDetail)q;
                s.move=WindMove.Sprint;
                const int frames=600;
                var times=new float[frames];
                int vertices=0,particles=0;
                for(int i=0;i<120;i++)s.Tick(1f/60);
                long before=GC.GetAllocatedBytesForCurrentThread();
                long start=System.Diagnostics.Stopwatch.GetTimestamp();
                for(int i=0;i<frames;i++)
                {
                    if(cast && i%60==0)s.Charge();
                    if(cast && i%60==24)s.Release();
                    s.Tick(1f/60);
                    times[i]=s.drawTime;
                    vertices=Mathf.Max(vertices,s.flow.Vertices);
                    particles=Mathf.Max(particles,s.flow.Particles);
                }
                long elapsed=System.Diagnostics.Stopwatch.GetTimestamp()-start;
                long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
                Array.Sort(times);
                Debug.Log($"WIND BENCH cast={cast} tier={q} frames={frames} maxVertices={vertices} maxWisps={particles} flowUs={times[300]:F2}/{times[569]:F2} graphPlusFlowMeanUs={elapsed*1e6/System.Diagnostics.Stopwatch.Frequency/frames:F2} bytes={bytes}");
            }
        }
    }
}
