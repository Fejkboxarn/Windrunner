using System;
using UnityEditor;
using UnityEngine;
using Windrunner.Production.Animation;
using Windrunner.Production.Feedback;
using Object=UnityEngine.Object;

namespace AirflowPrototype.Editor
{
    internal enum WindMove { Idle, Run, Sprint, Jump, Sling }

    // Isolated presentation harness. No player controllers, progression services or gameplay input.
    internal sealed class WindStage : IDisposable
    {
        readonly PreviewRenderUtility studio=new PreviewRenderUtility();
        readonly FeedbackService events=new FeedbackService(null,null,null,null,null,false);
        readonly AirCastSettings cast;
        readonly FeedbackRequest request;
        readonly WindrunnerAnimationSession animation;
        readonly Transform pulse;
        readonly Animator rig;
        public readonly WindFlow flow;
        public readonly WindPresentation draft;
        public float yaw=144, distance=3.65f, power=1;
        public WindMove move;
        public bool perfect=true, follow=true;
        public float drawTime;
        public bool Charging { get; private set; }
        public bool Flying { get; private set; }
        int frame;
        float hold,travel,focus,linger;
        WindMove lastMove;
        static readonly Vector3 Origin=new Vector3(0,1.26f,.34f);

        public WindStage()
        {
            try
            {
                cast=AssetDatabase.LoadAssetAtPath<AirCastSettings>("Assets/AirflowPrototype/Generated/Batch4_AirCastSettings.asset");
                draft=Object.Instantiate(Resources.Load<WindPresentation>("WindPresentation"));
                draft.hideFlags=HideFlags.HideAndDontSave;
                var actor=studio.InstantiatePrefabInScene(AssetDatabase.LoadAssetAtPath<GameObject>(WindSurface.Hero));
                rig=actor.GetComponent<Animator>();
                rig.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                var profile=AssetDatabase.LoadAssetAtPath<WindrunnerAnimationProfile>(
                    "Assets/WindrunnerProduction/Animation/Generated/WindrunnerAnimationProfile.asset");
                animation=new WindrunnerAnimationSession(rig,profile,null);
                if(!animation.TryStartPortable())throw new InvalidOperationException(animation.LastError);
                animation.BindFeedback(events);
                request=FeedbackRequest.At(actor.transform);
                pulse=new GameObject("Preview shot").transform;
                studio.AddSingleGO(pulse.gameObject);
                flow=new WindFlow(rig,draft);
                studio.camera.fieldOfView=38;
                studio.camera.nearClipPlane=.04f;
                studio.camera.clearFlags=CameraClearFlags.SolidColor;
                studio.camera.backgroundColor=new Color(.13f,.176f,.23f);
                studio.lights[0].intensity=2.2f;
                studio.lights[0].transform.rotation=Quaternion.Euler(38,142,0);
                studio.lights[1].intensity=1.1f;
                studio.lights[1].transform.rotation=Quaternion.Euler(18,-35,0);
                studio.ambientColor=new Color(.43f,.49f,.54f);
                for(int i=0;i<30;i++)Tick(1f/60);
            }
            catch {Dispose();throw;}
        }

        public void Charge()
        {
            if(Charging || Flying)return;
            hold=0;
            focus=0;
            animation.PreferredCastLeft=draft.castingHands==WindHands.Left?true:
                draft.castingHands==WindHands.Right?false:(bool?)null;
            events.Publish(FeedbackKey.CastChargeStarted,request);
            Charging=true;
        }

        public void Release()
        {
            if(!Charging)return;
            Charging=false;
            Flying=true;
            pulse.position=Origin;
            travel=0;
            flow.Launch(pulse,Vector3.forward,animation.CastingLeft,perfect,Mathf.Clamp01(hold/cast.fullTimingTime));
            events.Publish(FeedbackKey.CastReleased,request);
        }

        public void Cancel()
        {
            if(Charging)events.Publish(FeedbackKey.CastCanceled,request);
            if(Flying)flow.Finish(pulse,false,default);
            Charging=Flying=false;
            focus=0;
        }

        public void Tick(float dt)
        {
            float speed=move==WindMove.Idle?0:move==WindMove.Sprint?15:move==WindMove.Sling?26:7.5f;
            bool jump=move==WindMove.Jump, sling=move==WindMove.Sling;
            bool changed=lastMove!=move;
            if(changed)
            {
                if(lastMove==WindMove.Sprint)events.Publish(FeedbackKey.DashStopped,request);
                if(lastMove==WindMove.Sling)events.Publish(FeedbackKey.SlingCanceled,request);
                if(move==WindMove.Sprint)events.Publish(FeedbackKey.DashStarted,request);
                if(jump)events.Publish(FeedbackKey.Jump,request);
                if(sling)events.Publish(FeedbackKey.SlingDashStarted,request);
                lastMove=move;
            }
            float vertical=jump?4:0;
            Vector3 velocity=new Vector3(0,vertical,speed);
            var motion=new WindrunnerMotionFrame(frame++,dt,velocity,speed,vertical,0,0,0,!jump&&!sling,
                jump&&changed,sling,castDirection:Vector3.forward);
            animation.Evaluate(in motion,false);
            if(Charging)hold+=dt;
            if(Flying)
            {
                travel=Mathf.Min(11,travel+cast.pulseSpeed*dt);
                pulse.position=Origin+Vector3.forward*travel;
                focus=travel;
                if(travel>=11)
                {
                    linger=draft.impactSeconds;
                    flow.Finish(pulse,true,pulse.position);
                    Flying=false;
                }
            }
            else if(linger>0)linger-=dt;
            else if(!Charging)focus=Mathf.MoveTowards(focus,0,dt*12);
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            flow.Step(dt,power,velocity,!jump&&!sling,move==WindMove.Sprint,sling,
                Charging,animation.CastingLeft,Mathf.Clamp01(hold/cast.fullTimingTime),Vector3.forward);
            drawTime=(float)((System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000000.0/System.Diagnostics.Stopwatch.Frequency);
        }

        public void Draw()
        {
            var c=studio.camera.transform;
            Vector3 center=new Vector3(0,1.05f,follow?focus:0);
            if(move==WindMove.Sling && !Flying)center=rig.GetBoneTransform(HumanBodyBones.Hips).position;
            float zoom=follow?Mathf.Clamp01(focus/4):0;
            center-=Vector3.forward*zoom*(Flying?1.04f:.2f);
            c.position=center-Quaternion.Euler(8,yaw,0)*Vector3.forward*(distance+zoom*1.9f);
            c.LookAt(center);
            studio.Render(true);
        }

        public Texture2D Snapshot()
        {
            studio.BeginStaticPreview(new Rect(0,0,768,512));
            Draw();
            return studio.EndStaticPreview();
        }

        public void View(Rect rect)
        {
            studio.BeginPreview(rect,GUIStyle.none);
            Draw();
            GUI.DrawTexture(rect,studio.EndPreview(),ScaleMode.StretchToFill,false);
        }

        public void Dispose()
        {
            flow?.Dispose();
            animation?.Dispose();
            events.Dispose();
            if(draft)Object.DestroyImmediate(draft);
            studio.Cleanup();
        }
    }

    public sealed class WindPreview : EditorWindow
    {
        WindStage stage;
        bool paused;
        float scale=1;
        double last;
        string issue;
        [MenuItem("Tools/Windrunner/Wind Preview")]
        static void Open()=>GetWindow<WindPreview>("Wind preview");
        void OnEnable()
        {
            minSize=new Vector2(510,575);
            EditorApplication.playModeStateChanged+=Mode;
        }
        void Mode(PlayModeStateChange state)=>CloseStage();
        void OnDisable()
        {
            EditorApplication.playModeStateChanged-=Mode;
            CloseStage();
        }
        void CloseStage(){stage?.Dispose();stage=null;}
        void Update()
        {
            double now=EditorApplication.timeSinceStartup;
            if(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling && issue==null && stage==null)
            {
                try{stage=new WindStage();}
                catch(Exception e){issue=e.Message;Debug.LogException(e);}
                Repaint();
            }
            if(stage!=null && !paused && now-last>=1.0/60)
            {
                stage.Tick(Mathf.Min(.05f,(float)(now-last))*scale);
                Repaint();
            }
            last=now;
        }
        void OnGUI()
        {
            if(stage==null)
            {
                EditorGUILayout.HelpBox(issue??"Preparing the preview in Edit Mode",MessageType.Info);
                if(issue!=null && GUILayout.Button("Retry"))issue=null;
                return;
            }
            var p=stage.draft;
            Rect rect=GUILayoutUtility.GetRect(200,218,GUILayout.ExpandHeight(true),GUILayout.ExpandWidth(true));
            if(Event.current.type==EventType.Repaint)stage.View(rect);
            if(Event.current.type==EventType.MouseDrag && rect.Contains(Event.current.mousePosition))
            {
                stage.yaw=Mathf.Repeat(stage.yaw+Event.current.delta.x,360);
                Event.current.Use();
                Repaint();
            }
            EditorGUILayout.LabelField($"AirPower {stage.flow.Power:P0}    •    {stage.flow.Particles} wisps    •    {stage.flow.Vertices} vertices    •    {stage.drawTime:0} μs CPU");
            stage.move=(WindMove)GUILayout.Toolbar((int)stage.move,new[]{"Idle","Run","Sprint","Jump","Sling"});
            stage.yaw=EditorGUILayout.Slider("Orbit",stage.yaw,0,360);
            stage.distance=EditorGUILayout.Slider("Camera distance",stage.distance,1.5f,10);
            stage.power=EditorGUILayout.Slider("Main AirPower",stage.power,0,1);
            p.ribbonStrength=EditorGUILayout.Slider("Aura ribbons",p.ribbonStrength,0,3);
            p.air=EditorGUILayout.ColorField("Air",p.air);
            p.highlight=EditorGUILayout.ColorField("Highlight",p.highlight);
            p.quality=(WindDetail)EditorGUILayout.EnumPopup("Detail",p.quality);
            using(new EditorGUI.DisabledScope(stage.Charging || stage.Flying))
                p.castingHands=(WindHands)EditorGUILayout.EnumPopup("Cast hand",p.castingHands);
            scale=EditorGUILayout.Slider("Playback",scale,.04f,1);
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button(paused?"Play":"Pause"))paused=!paused;
                if(GUILayout.Button("Step")){paused=true;stage.Tick(1f/60);}
                if(GUILayout.Button("Drain"))stage.power=0;
                if(GUILayout.Button("Refill"))stage.power=1;
                stage.follow=GUILayout.Toggle(stage.follow,"Track shot");
                stage.perfect=GUILayout.Toggle(stage.perfect,"Perfect");
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button(stage.Charging?"Release":"Charge"))
                { if(stage.Charging)stage.Release();else stage.Charge(); }
                if(GUILayout.Button("Cancel"))stage.Cancel();
                if(GUILayout.Button("Reset preview")){CloseStage();scale=1;paused=false;return;}
                if(GUILayout.Button("Select saved profile"))Selection.activeObject=Resources.Load<WindPresentation>("WindPresentation");
                if(GUILayout.Button("Before / after"))EditorUtility.OpenWithDefaultApp(System.IO.Path.GetFullPath("Documentation/WindComparison.jpg"));
            }
            EditorGUILayout.LabelField("Preview overrides are temporary. Edit the saved profile separately, then reset.");
        }
    }
}
