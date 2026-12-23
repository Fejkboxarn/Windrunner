using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Windrunner.Production.Animation;
using Windrunner.Production.Feedback;
using Windrunner.Daggers;
using Windrunner.Production;
using MagicaCloth2;
using Object=UnityEngine.Object;

namespace AirflowPrototype.Editor
{
    internal enum WindMove { Idle, Run, Sprint, Jump, Sling, Fall, AirDash }

    // Isolated presentation harness. No player controllers, progression services or gameplay input.
    internal sealed class WindStage : IDisposable
    {
        // Several manual graph evaluations can happen during one Editor frame.
        // Render the current skin explicitly rather than reusing the first GPU skin of the frame.
        // Only used on the disposable preview clone, never on a gameplay renderer.
        readonly List<(SkinnedMeshRenderer source,Mesh mesh)> surfaces=new List<(SkinnedMeshRenderer,Mesh)>();

        void PrepareSkins()
        {
            foreach(var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if(!skin.enabled || !skin.sharedMesh)continue;
                var proxy=new GameObject("Preview skin",typeof(MeshFilter),typeof(MeshRenderer));
                proxy.transform.SetParent(skin.transform,false);
                proxy.layer=skin.gameObject.layer;
                var mesh=new Mesh {name="Preview deformation",hideFlags=HideFlags.HideAndDontSave};
                mesh.MarkDynamic();
                surfaces.Add((skin,mesh));
                proxy.GetComponent<MeshFilter>().sharedMesh=mesh;
                proxy.GetComponent<MeshRenderer>().sharedMaterials=skin.sharedMaterials;
                skin.enabled=false;
            }
        }
        readonly PreviewRenderUtility studio=new PreviewRenderUtility();
        readonly FeedbackService events=new FeedbackService(null,null,null,null,null,false);
        readonly AirCastSettings cast;
        readonly FeedbackRequest request;
        readonly WindrunnerAnimationSession animation;
        readonly Transform pulse;
        readonly Animator rig;
        readonly Transform[] locks;
        readonly Quaternion[] savedLocks;
        internal readonly ThiefAppearance Outfit;
        readonly DaggerPair pair;
        readonly Transform[] blades=new Transform[2], grips=new Transform[2];
        readonly float gameplayFov;
        public readonly float gameplayDistance;
        public bool Sheathed { get; private set; }
        public bool gameplayView;
        public int Vertices => flow.Vertices+flow.StudyVertices+flow.TrailVertices;
        public Vector3 Foot => rig.GetBoneTransform(HumanBodyBones.LeftFoot).position-rig.transform.position;
        public Vector3 Wrist => rig.GetBoneTransform(HumanBodyBones.RightHand).position-rig.transform.position;
        internal Transform Actor => rig.transform;
        internal float GameplayFov => gameplayFov;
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

        public WindStage(bool directSkin=false)
        {
            try
            {
                cast=AssetDatabase.LoadAssetAtPath<AirCastSettings>("Assets/AirflowPrototype/Generated/Batch4_AirCastSettings.asset");
                draft=Object.Instantiate(Resources.Load<WindPresentation>("WindPresentation"));
                draft.hideFlags=HideFlags.HideAndDontSave;
                var actor=studio.InstantiatePrefabInScene(AssetDatabase.LoadAssetAtPath<GameObject>(WindSurface.Hero));
                rig=actor.GetComponent<Animator>();
                Outfit=actor.GetComponent<ThiefAppearance>();
                if(directSkin)
                {
                    var hair=Array.Find(actor.GetComponentsInChildren<MagicaCloth>(true),c=>c.name=="MC Hair");
                    if(hair)
                    {
                        locks=hair.SerializeData.rootBones.ToArray();
                        savedLocks=new Quaternion[locks.Length];
                    }
                }
                rig.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                var tuning=AssetDatabase.LoadAssetAtPath<AirflowMovementSettings>(
                    "Assets/AirflowPrototype/Generated/Batch1_MovementSettings.asset");
                gameplayDistance=tuning.cameraDistance;
                gameplayFov=tuning.baseFov;
                pair=AssetDatabase.LoadAssetAtPath<DaggerPair>("Assets/WindrunnerFrontend/Daggers/Defaults/Training Daggers.asset");
                for(int i=0;i<2;i++)
                {
                    var hand=rig.GetBoneTransform(i==0?HumanBodyBones.RightHand:HumanBodyBones.LeftHand);
                    grips[i]=DaggerPlayer.CreateHandGrip(rig,hand,
                        i==0?HumanBodyBones.RightMiddleProximal:HumanBodyBones.LeftMiddleProximal,hand);
                    blades[i]=DaggerPlayer.Mount(i==0?pair.rightModel:pair.leftModel,grips[i],Vector3.zero,Vector3.zero).transform;
                }
                var profile=AssetDatabase.LoadAssetAtPath<WindrunnerAnimationProfile>(
                    "Assets/WindrunnerProduction/Animation/Generated/WindrunnerAnimationProfile.asset");
                animation=new WindrunnerAnimationSession(rig,profile,null);
                if(!animation.TryStartPortable())throw new InvalidOperationException(animation.LastError);
                animation.BindFeedback(events);
                Carry(true);
                request=FeedbackRequest.At(actor.transform);
                pulse=new GameObject("Preview shot").transform;
                studio.AddSingleGO(pulse.gameObject);
                flow=new WindFlow(rig,draft);
                if(!directSkin)PrepareSkins();
                else foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    skin.forceMatrixRecalculationPerRender=true;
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

        public void Carry(bool back)
        {
            Sheathed=back;
            animation.DaggersSheathed=back;
            var chest=rig.GetBoneTransform(HumanBodyBones.Chest);
            for(int i=0;i<2;i++)
            {
                var blade=blades[i];
                bool l=i==1;
                blade.SetParent(back?chest:grips[i],false);
                blade.localPosition=back?(l?pair.leftBackOffset:pair.rightBackOffset):(l?pair.leftOffset:pair.rightOffset);
                blade.localRotation=Quaternion.Euler(back?(l?pair.leftBackEuler:pair.rightBackEuler):(l?pair.leftEuler:pair.rightEuler));
                var scale=back?(l?pair.leftBackScale:pair.rightBackScale):(l?pair.leftScale:pair.rightScale);
                blade.localScale=Vector3.Scale((l?pair.leftModel:pair.rightModel).transform.localScale,scale);
            }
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

        internal void Bend(bool start) => events.Publish(start?FeedbackKey.CastChargeStarted:FeedbackKey.CastCanceled,request);
        internal Animator Rig=>rig;
        internal Action<Camera> FrameCamera;

        public void Release()
        {
            if(!Charging)return;
            Charging=false;
            Flying=true;
            pulse.position=rig.transform.position+Origin;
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
            bool dash=move==WindMove.Sprint || move==WindMove.AirDash;
            float speed=move==WindMove.Idle?0:dash?15:move==WindMove.Sling?26:7.5f;
            bool jump=move==WindMove.Jump, sling=move==WindMove.Sling;
            bool grounded=!jump && !sling && move!=WindMove.Fall && move!=WindMove.AirDash;
            bool changed=lastMove!=move;
            if(changed)
            {
                if(lastMove==WindMove.Sprint || lastMove==WindMove.AirDash)events.Publish(FeedbackKey.DashStopped,request);
                if(lastMove==WindMove.Sling)events.Publish(FeedbackKey.SlingCanceled,request);
                if(dash)events.Publish(FeedbackKey.DashStarted,request);
                if(jump)events.Publish(FeedbackKey.Jump,request);
                if(sling)events.Publish(FeedbackKey.SlingDashStarted,request);
                lastMove=move;
            }
            float vertical=jump?4:move==WindMove.Fall?-7:0;
            Vector3 velocity=new Vector3(0,vertical,speed);
            rig.transform.position+=velocity*dt;
            var motion=new WindrunnerMotionFrame(frame++,dt,velocity,speed,vertical,0,0,0,grounded,
                jump&&changed,sling,castDirection:Vector3.forward);
            animation.Evaluate(in motion,false);
            if(!animation.PortableActive)throw new InvalidOperationException(animation.LastError);
            if(Charging)hold+=dt;
            if(Flying)
            {
                travel=Mathf.Min(11,travel+cast.pulseSpeed*dt);
                pulse.position+=Vector3.forward*(cast.pulseSpeed*dt);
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
            flow.Step(dt,power,velocity,grounded,dash,sling,
                Charging,animation.CastingLeft,Mathf.Clamp01(hold/cast.fullTimingTime),Vector3.forward);
            drawTime=(float)((System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000000.0/System.Diagnostics.Stopwatch.Frequency);
        }

        public void Draw()
        {
            foreach(var surface in surfaces)surface.source.BakeMesh(surface.mesh);
            var c=studio.camera.transform;
            studio.camera.fieldOfView=gameplayView?gameplayFov:38;
            Vector3 center=rig.transform.position+Vector3.up*1.05f;
            if(follow && focus>0)center=Vector3.Lerp(center,pulse.position,Mathf.Clamp01(focus/3));
            if(move==WindMove.Sling && !Flying)center=rig.GetBoneTransform(HumanBodyBones.Hips).position;
            float zoom=follow?Mathf.Clamp01(focus/4):0;
            center-=Vector3.forward*zoom*(Flying?1.04f:.2f);
            c.position=center-Quaternion.Euler(gameplayView?16:8,yaw,0)*Vector3.forward*(distance+zoom*1.9f);
            c.LookAt(center);
            FrameCamera?.Invoke(studio.camera);
            // Magica only runs in Play Mode. Approximate the measured sweep on
            // the disposable preview actor just during this camera submission.
            var profile=flow.SurfaceProfile;
            if(Application.isPlaying || locks==null || !profile || !profile.SkinOnly || power<=0 || profile.hairGust<=0)
            {
                studio.Render(true);
                return;
            }
            var head=rig.GetBoneTransform(HumanBodyBones.Head);
            var gust=WindFlow.HairCurrent(flow.SurfaceClock,flow.Power,profile.hairGust);
            var turn=Quaternion.AngleAxis(Mathf.Min(10,9*gust.magnitude),
                head.TransformDirection(Vector3.Cross(Vector3.down, gust)));
            for(int i=0;i<locks.Length;i++)savedLocks[i]=locks[i].localRotation;
            try
            {
                foreach(var root in locks)root.rotation=turn*root.rotation;
                studio.Render(true);
            }
            finally{for(int i=0;i<locks.Length;i++)locks[i].localRotation=savedLocks[i];}
        }

        public Texture2D Snapshot(int width=768,int height=512)
        {
            studio.BeginStaticPreview(new Rect(0,0,width,height));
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
            foreach(var surface in surfaces)Object.DestroyImmediate(surface.mesh);
            surfaces.Clear();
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
        int choice=1;
        static readonly string[] Choices={"Original","Exposed skin + hair","Full surface (backup)"};
        static SurfaceWindProfile Profile(int id)=>id==1?SkinWindReview.Profile:id==2?SurfaceAuthoring.Profile:null;

        static bool Lift(WindFlow flow)
        {
            var profile=flow.SurfaceProfile;
            if(!profile || !profile.SkinOnly)return false;
            using(new EditorGUILayout.HorizontalScope())
            using(new EditorGUI.DisabledScope(flow.RegionView))
            {
                EditorGUI.BeginChangeCheck();
                float mm=EditorGUILayout.Slider("Preview lift (mm)",flow.PreviewLift??profile.liftMillimetres,0,25);
                bool changed=EditorGUI.EndChangeCheck();
                if(changed)flow.PreviewLift=mm;
                if(GUILayout.Button("Use profile",GUILayout.Width(100))){flow.PreviewLift=null;return true;}
                return changed;
            }
        }
        WindPlayer player;
        WindFlow live;
        void ClearLive()
        {
            if(live!=null && !live.IsDisposed)live.SetStudy(null);
            live=null;
        }

        void LiveCompare()
        {
            EditorGUILayout.HelpBox("Optional Play Mode comparison uses this player's real AirPower and movement. Closing the window restores Original.",MessageType.Info);
            var next=(WindPlayer)EditorGUILayout.ObjectField("Player",player,typeof(WindPlayer),true);
            if(next!=player){ClearLive();player=next;}
            if(!player && GUILayout.Button("Find active wind player"))player=FindAnyObjectByType<WindPlayer>();
            using(new EditorGUI.DisabledScope(!player || !player.Active))
            {
                int id=live!=null && !live.IsDisposed && live.SurfaceProfile?(live.SurfaceProfile.SkinOnly?1:2):0;
                int selected=EditorGUILayout.Popup("Compare aura",id,Choices);
                if(selected!=id)
                {
                    ClearLive();
                    if(selected>0)
                    {
                        live=player.Flow;
                        live.SetSurface(Profile(selected));
                    }
                }
            }
            if(live!=null && !live.IsDisposed)
            {
                live.RegionView=EditorGUILayout.Toggle("Show region masks",live.RegionView);
                if(live.SurfaceProfile && live.SurfaceProfile.SkinOnly)
                    live.HideTrails=!EditorGUILayout.Toggle("Movement trails",!live.HideTrails);
                Lift(live);
                if(GUILayout.Button("Restore original"))ClearLive();
            }
        }
        [MenuItem("Tools/Windrunner/Wind Preview")]
        static void Open()=>GetWindow<WindPreview>("Wind preview");
        void OnEnable()
        {
            minSize=new Vector2(570,680);
            EditorApplication.playModeStateChanged+=Mode;
        }
        void Mode(PlayModeStateChange state)=>CloseStage();
        void OnDisable()
        {
            EditorApplication.playModeStateChanged-=Mode;
            CloseStage();
        }
        void CloseStage(){ClearLive();stage?.Dispose();stage=null;}
        void Update()
        {
            double now=EditorApplication.timeSinceStartup;
            if(!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling && issue==null && stage==null)
            {
                try
                {
                    stage=new WindStage(true){yaw=147,distance=3.45f};
                    if(choice!=0)stage.flow.SetSurface(Profile(choice));
                }
                catch(Exception e){issue=e.Message;Debug.LogException(e);}
                Repaint();
            }
            if(stage!=null && !paused)
            {
                if(now-last<1.0/60)return;
                stage.Tick(Mathf.Min(.05f,(float)(now-last))*scale);
                Repaint();
            }
            last=now;
        }
        void OnGUI()
        {
            if(Application.isPlaying){LiveCompare();return;}
            if(stage==null)
            {
                EditorGUILayout.HelpBox(issue??"Preparing the preview in Edit Mode",MessageType.Info);
                if(issue!=null && GUILayout.Button("Retry"))issue=null;
                return;
            }
            var p=stage.draft;
            using(new EditorGUILayout.HorizontalScope())
            {
                int next=EditorGUILayout.Popup("Compare aura",choice,Choices);
                if(next!=choice)
                {
                    choice=next;
                    stage.flow.SetSurface(Profile(choice));
                    stage.Tick(0);
                    Repaint();
                }
                if(GUILayout.Button("Inspect profile",GUILayout.Width(114)))
                    Selection.activeObject=choice==0?(Object)Resources.Load<WindPresentation>("WindPresentation"):Profile(choice);
            }
            Rect rect=GUILayoutUtility.GetRect(200,218,GUILayout.ExpandHeight(true),GUILayout.ExpandWidth(true));
            if(Event.current.type==EventType.Repaint)stage.View(rect);
            if(Event.current.type==EventType.MouseDrag && rect.Contains(Event.current.mousePosition))
            {
                stage.FrameCamera=null;
                stage.yaw=Mathf.Repeat(stage.yaw+Event.current.delta.x,360);
                Event.current.Use();
                Repaint();
            }
            EditorGUILayout.LabelField($"AirPower {stage.flow.Power:P0}   •   {stage.flow.SurfaceCount} layers   •   {stage.flow.TrailVertices} trail vertices   •   {stage.flow.Particles} wisps   •   {stage.drawTime:0} μs CPU");
            stage.move=(WindMove)GUILayout.Toolbar((int)stage.move,new[]{"Idle","Run","Sprint","Jump","Sling","Fall","Air Dash"});
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("Gameplay distance")){stage.FrameCamera=null;stage.gameplayView=true;stage.distance=stage.gameplayDistance;stage.yaw=0;}
                if(GUILayout.Button("Full body")){stage.FrameCamera=null;stage.gameplayView=false;stage.distance=3.45f;stage.yaw=147;}
                if(choice==1)
                {
                    if(GUILayout.Button("Arm"))SkinWindReview.Frame(stage,"Arm");
                    if(GUILayout.Button("Fingers"))SkinWindReview.Frame(stage,"Fingers");
                    if(GUILayout.Button("Neck"))SkinWindReview.Frame(stage,"Neck");
                    if(GUILayout.Button("Hair"))HairWindReview.Frame(stage);
                }
                else
                {
                    if(GUILayout.Button("Arm"))SurfaceCapture.Frame(stage,"Arm");
                    if(GUILayout.Button("Scarf"))SurfaceCapture.Frame(stage,"Shoulder");
                }
                if(GUILayout.Button(stage.Sheathed?"Draw daggers":"Sheathe daggers"))stage.Carry(!stage.Sheathed);
            }
            EditorGUI.BeginChangeCheck();
            stage.yaw=EditorGUILayout.Slider("Orbit",stage.yaw,0,360);
            stage.distance=EditorGUILayout.Slider("Camera distance",stage.distance,1.5f,10);
            if(EditorGUI.EndChangeCheck())stage.FrameCamera=null;
            stage.power=EditorGUILayout.Slider("Main AirPower",stage.power,0,1);
            if(choice==0)
            {
                p.ribbonStrength=EditorGUILayout.Slider("Aura ribbons",p.ribbonStrength,0,3);
                p.air=EditorGUILayout.ColorField("Air",p.air);
                p.highlight=EditorGUILayout.ColorField("Highlight",p.highlight);
            }
            else
            {
                bool masks=EditorGUILayout.Toggle("Show region masks",stage.flow.RegionView);
                if(masks!=stage.flow.RegionView){stage.flow.RegionView=masks;stage.Tick(0);Repaint();}
                if(Lift(stage.flow)){stage.Tick(0);Repaint();}
                if(choice==1 && stage.Outfit)
                {
                    bool trails=EditorGUILayout.Toggle("Movement trails",!stage.flow.HideTrails);
                    if(trails==stage.flow.HideTrails){stage.flow.HideTrails=!trails;stage.Tick(0);Repaint();}
                    using(new EditorGUILayout.HorizontalScope())
                    {
                        bool hood=stage.Outfit.Current==ThiefAppearance.Outfit.HoodUp;
                        if(GUILayout.Button(hood?"Lower hood":"Raise hood",GUILayout.Width(110)))
                        {
                            if(hood)stage.Outfit.ShowHoodDown();else stage.Outfit.ShowHoodUp();
                            stage.Tick(0);
                            Repaint();
                        }
                        EditorGUILayout.LabelField("Hair sway is approximate here. Play Mode uses Magica Cloth.");
                    }
                }
                EditorGUILayout.LabelField(choice==1?"Cyan arms    •    Gold fingers    •    Violet neck sides    •    Rose rigged hair":
                    "Cyan arms    •    Gold shoulders    •    Violet torso    •    Rose scarf and cloth");
            }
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
                if(GUILayout.Button("Surface gallery"))EditorUtility.OpenWithDefaultApp(System.IO.Path.GetFullPath("Documentation/SurfaceWind.html"));
            }
            EditorGUILayout.LabelField("Window adjustments are temporary. Edits made in the Inspector persist.");
        }
    }
}
