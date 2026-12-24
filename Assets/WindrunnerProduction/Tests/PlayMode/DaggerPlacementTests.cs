#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Windrunner.Production.Input;
using Windrunner.Production.Animation;
using Windrunner.Production.Feedback;
using Windrunner.Production.Unity;
using Object=UnityEngine.Object;

namespace Windrunner.Production.Tests
{
    public sealed partial class MainMenuFlowTests
    {
        static void CaptureWindCamera(Camera camera,string label)
        {
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null ||
                Environment.GetEnvironmentVariable("WINDRUNNER_CAPTURE_WIND")!="1")return;
            var old=camera.targetTexture;
            var prior=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(1280,720,24);
            var copy=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=rt;
                camera.Render();
                RenderTexture.active=rt;
                copy.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                copy.Apply();
                File.WriteAllBytes("Logs/WindGame-"+label+".png",copy.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=prior;
                camera.targetTexture=old;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(copy);
            }
        }

        static void CaptureWeapons(string name, Animator rig, float view, float distance=3.3f)
        {
            if (SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var camera=new GameObject("Disposable weapon capture").AddComponent<Camera>();
            camera.enabled=false;
            camera.fieldOfView=39;
            camera.nearClipPlane=.05f;
            var rt=RenderTexture.GetTemporary(800,720,24);
            var prior=RenderTexture.active;
            var copy=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try
            {
                var chest=rig.GetBoneTransform(HumanBodyBones.Chest);
                var center=chest.position-Vector3.up*.07f;
                if(name.StartsWith("boots-"))center=rig.transform.position+Vector3.up*.17f;
                var forward=Vector3.ProjectOnPlane((name.StartsWith("seq-")||name.StartsWith("charge-"))?rig.transform.forward:chest.forward,Vector3.up).normalized;
                camera.transform.position=center-Quaternion.Euler(0,view,0)*forward*distance+Vector3.up*(name.StartsWith("boots-")?.035f:.32f);
                camera.transform.LookAt(center);
                camera.targetTexture=rt;
                camera.Render();
                RenderTexture.active=rt;
                copy.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                copy.Apply();
                File.WriteAllBytes(Path.GetFullPath("Logs/weapon-"+name+".png"),copy.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=prior;
                camera.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(copy);
                Object.Destroy(camera.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator CarrySelectsRunningArmsAndSprintCadence()
        {
            var profile=UnityEditor.AssetDatabase.LoadAssetAtPath<WindrunnerAnimationProfile>(
                "Assets/WindrunnerProduction/Animation/Generated/WindrunnerAnimationProfile.asset");
            var actor=Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Thief/Thief.prefab"));
            actor.transform.position=Vector3.up*125;
            var rig=actor.GetComponent<Animator>();
            rig.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            try
            {
                var arm=rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
                var leg=rig.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                var arms=new Quaternion[60];
                var legs=new Quaternion[60];
                float difference=0,legError=0,drawnCycles=0;
                foreach(bool back in new[]{false,true})
                {
                    using var actions=new FeedbackService(null,null,null,null,null,false);
                    using var session=new WindrunnerAnimationSession(rig,profile,null);
                    Assert.IsTrue(session.TryStartPortable(),session.LastError);
                    session.BindFeedback(actions);
                    session.DaggersSheathed=back;
                    int frame=0;
                    void Step(float speed)
                    {
                        var state=new WindrunnerMotionFrame(frame++,1f/60,Vector3.forward*speed,
                            speed,0,0,0,0,true,false,false);
                        session.Evaluate(in state);
                        Assert.IsTrue(session.PortableActive,session.LastError);
                    }
                    for(int i=0;i<120;i++)Step(7.5f);
                    for(int i=0;i<60;i++)
                    {
                        Step(7.5f);
                        if(!back){arms[i]=arm.localRotation;legs[i]=leg.localRotation;}
                        difference=Mathf.Max(difference,Quaternion.Angle(arms[i],arm.localRotation));
                        legError=Mathf.Max(legError,Quaternion.Angle(legs[i],leg.localRotation));
                    }
                    Assert.AreEqual("None",session.ActiveMontage);
                    Assert.AreEqual(!back,session.RunArmWeight>.4f);
                    actions.Publish(FeedbackKey.DashStarted,FeedbackRequest.At(actor.transform));
                    for(int i=0;i<120;i++)Step(15);
                    Assert.AreEqual("AirDash",session.ActiveMontage);
                    Assert.IsTrue(session.ReadRecordingPose(out var pose));
                    Debug.Log($"CARRY back={back} cycles={pose.cycles:F3} overlay={pose.actionWeight:F3} arms={difference:F2} legError={legError:F3}");
                    Assert.AreEqual(!back,pose.actionWeight>.5f);
                    if(!back)drawnCycles=pose.cycles;
                    else Assert.That(pose.cycles/drawnCycles,Is.InRange(1.15f,1.20f));

                    string transfer = back ? "DrawDaggers" : "SheatheDaggers";
                    Assert.IsTrue(session.TryCosmeticAction(transfer), transfer + " rejected during AirDash");
                    for(int i=0;i<5;i++)Step(15);
                    float progress=session.ActionProgress;
                    actions.Publish(FeedbackKey.DashStopped,FeedbackRequest.At(actor.transform));
                    actions.Publish(FeedbackKey.DashStarted,FeedbackRequest.At(actor.transform));
                    Step(15);
                    Assert.AreEqual(transfer,session.ActiveMontage,"Re-entering sprint cut off the transfer");
                    Assert.Greater(session.ActionProgress,progress);
                    actions.Publish(FeedbackKey.CastChargeStarted,FeedbackRequest.At(actor.transform));
                    Assert.AreEqual("CastCharge",session.ActiveMontage,"The throw still owns the arms");
                    Assert.IsFalse(session.TryCosmeticAction(transfer));
                }
                Assert.Greater(difference,10f);
                Assert.Less(legError,.25f);
            }
            finally {Object.Destroy(actor);}
            yield return null;
        }

        [UnityTest]
        public IEnumerator MovingChargeMatchesStationaryHandPose()
        {
            var profile=UnityEditor.AssetDatabase.LoadAssetAtPath<WindrunnerAnimationProfile>(
                "Assets/WindrunnerProduction/Animation/Generated/WindrunnerAnimationProfile.asset");
            var actor=Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Thief/Thief.prefab"));
            actor.transform.position=Vector3.up*125;
            var rig=actor.GetComponent<Animator>();
            rig.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            var light=new GameObject("pose light").AddComponent<Light>();
            light.type=LightType.Directional;
            light.transform.rotation=Quaternion.Euler(35,165,0);
            light.intensity=2;
            try
            {
                var chest=rig.GetBoneTransform(HumanBodyBones.Chest);
                var request=FeedbackRequest.At(actor.transform);
                foreach(bool left in new[]{false,true})
                {
                    var hand=rig.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
                    var local=new Quaternion[60];
                    var palm=new Quaternion[60];
                    var where=new Vector3[60];
                    foreach(float speed in new[]{0f,7.5f,15f})
                    {
                        using var actions=new FeedbackService(null,null,null,null,null,false);
                        using var session=new WindrunnerAnimationSession(rig,profile,null);
                        Assert.IsTrue(session.TryStartPortable(),session.LastError);
                        session.BindFeedback(actions);
                        int frame=0;
                        void Step()
                        {
                            var state=new WindrunnerMotionFrame(frame++,1f/60,Vector3.forward*speed,
                                speed,0,0,0,0,true,false,false,castDirection:Vector3.forward);
                            session.Evaluate(in state);
                        }
                        if(left)actions.Publish(FeedbackKey.CastReleased,request);
                        for(int i=0;i<80;i++)Step();
                        if(speed>10)actions.Publish(FeedbackKey.DashStarted,request);
                        actions.Publish(FeedbackKey.CastChargeStarted,request);
                        for(int i=0;i<35;i++)Step();
                        Assert.AreEqual(left?"CastChargeLeft":"CastCharge",session.ActiveMontage);
                        float bend=0,orientation=0,offset=0;
                        for(int i=0;i<60;i++)
                        {
                            Step();
                            var rotation=Quaternion.Inverse(chest.rotation)*hand.rotation;
                            var position=chest.InverseTransformPoint(hand.position);
                            if(speed==0){local[i]=hand.localRotation;palm[i]=rotation;where[i]=position;}
                            bend=Mathf.Max(bend,Quaternion.Angle(local[i],hand.localRotation));
                            orientation=Mathf.Max(orientation,Quaternion.Angle(palm[i],rotation));
                            offset=Mathf.Max(offset,Vector3.Distance(where[i],position));
                        }
                        Debug.Log($"CHARGE {hand.name} speed {speed:F1} bend {bend:F2} palm {orientation:F2} position {offset:F3}");
                        Assert.Less(bend,10f,"Do not fold the charging wrist when locomotion takes over.");
                        Assert.Less(orientation,15f,"Keep the palm oriented like the stationary charge relative to the chest.");
                        Assert.Less(offset,.04f,"Keep the same casting chamber relative to the chest.");
                        // Give Unity a new skinning frame for each preview.
                        yield return null;
                        Step();
                        CaptureWeapons("charge-"+(left?"L":"R")+(int)speed,rig,-140,2.1f);
                        CaptureWeapons("charge-back"+(left?"L":"R")+(int)speed,rig,15,2.1f);
                    }
                }
            }
            finally {Object.Destroy(actor);Object.Destroy(light.gameObject);}
            yield return null;
        }

        [UnityTest]
        public IEnumerator SheathedCastTraversalAndOffensiveSling()
        {
            if(ProjectRoot.Active){Object.Destroy(ProjectRoot.Active.gameObject);yield return null;}
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Legacy,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var original=InputSystem.settings;
            var flags=original.hideFlags;
            if(flags==HideFlags.HideAndDontSave) original.hideFlags=HideFlags.DontSave;
            var isolated=Object.Instantiate(original);
            isolated.hideFlags=HideFlags.DontSave;
            isolated.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            isolated.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings=isolated;
            var mouse=InputSystem.AddDevice<Mouse>();
            var keys=InputSystem.AddDevice<Keyboard>();
            float capture=Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime=1f/60;
                var lane=Type.GetType("Windrunner.Frontend.TraversalAcceptance, Assembly-CSharp",true);
                var deck=(Component)lane.GetMethod("Install").Invoke(null,new object[]{Session()});
                WindrunnerInputHost.Active.Input.Actions.RemoveAllBindingOverrides();
                var player=(Component)Object.FindAnyObjectByType(Type.GetType("Windrunner.Daggers.DaggerPlayer, Assembly-CSharp",true));
                var rig=(Animator)player.GetType().GetField("rig").GetValue(player);
                rig.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                Component OnPlayer(string name)=>player.GetComponent(Type.GetType("AirflowPrototype."+name+", Assembly-CSharp",true));
                var sling=OnPlayer("AirSlingController");
                var caster=OnPlayer("AirCaster");
                var pulseType=Type.GetType("AirflowPrototype.AirPulseProjectile, Assembly-CSharp",true);
                void KeyState(params Key[] buttons)=>InputSystem.QueueStateEvent(keys,new KeyboardState(buttons));
                void Check(bool leftBack,bool? rightBack=null)
                {
                    bool allBack=leftBack && (rightBack ?? leftBack);
                    Assert.AreEqual(allBack,Prop<bool>(player,"Sheathed"));
                    Assert.AreEqual(allBack,OnPlayer("AirflowPortableAnimationBridge").GetType()
                        .GetProperty("DaggersSheathed").GetValue(OnPlayer("AirflowPortableAnimationBridge")));
                    foreach(string side in new[]{"Left","Right"})
                    {
                        bool back=side=="Left" ? leftBack : rightBack ?? leftBack;
                        var model=Prop<GameObject>(player,side+"Model");
                        Assert.AreSame(Prop<Transform>(player,side+(back?"Back":"Grip")),model.transform.parent,side+" carry");
                        Assert.AreEqual(1,model.transform.parent.childCount);
                        if(back) Assert.Less(Vector3.Dot(model.transform.up,rig.GetBoneTransform(HumanBodyBones.Chest).up),-.6f);
                    }
                }
                for(int i=0;i<35;i++)yield return null;
                var bridge = (Behaviour)OnPlayer("AirflowPortableAnimationBridge");
                var animation=(Windrunner.Production.Animation.WindrunnerAnimationSession)bridge.GetType()
                    .GetField("session",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(bridge);
                var feet=animation.Grounding;
                Assert.NotNull(feet);
                Assert.IsTrue(feet.LeftPlanted && feet.RightPlanted);
                var boots=rig.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(x=>x.name=="Thief_Main");
                var deckSurface=deck.transform.Find("Acceptance deck").GetComponent<Collider>().bounds.max.y;
                float BootClearance()
                {
                    var mesh=new Mesh();
                    try
                    {
                        boots.BakeMesh(mesh);
                        var vertices=mesh.vertices.Select(v=>boots.transform.TransformPoint(v)).ToArray();
                        foreach(var bone in new[]{HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot})
                        {
                            var foot=rig.GetBoneTransform(bone);
                            float min=vertices.Where(v=>(v-foot.position).sqrMagnitude<.1f).Min(v=>v.y)-deckSurface;
                            if(!animation.DebugIsolateLocomotion)
                                Assert.Less(Mathf.Abs(min),.018f,$"{bone} boot clearance {min}m");
                        }
                        return vertices.Min(v=>v.y)-deckSurface;
                    }
                    finally { Object.Destroy(mesh); }
                }
                float corrected=BootClearance();
                CaptureWeapons("boots-grounded",rig,158,1.67f);
                animation.DebugIsolateLocomotion=true;
                for(int i=0;i<3;i++)yield return null;
                float uncorrected=BootClearance();
                CaptureWeapons("boots-original",rig,158,1.67f);
                Debug.Log($"BOOT visible mesh scale {rig.transform.lossyScale} before {uncorrected:F4} after {corrected:F4}");
                animation.DebugIsolateLocomotion=false;
                for(int i=0;i<20;i++)yield return null;
                Check(false);
                CaptureWeapons("hands",rig,155);
                bool record=Environment.GetEnvironmentVariable("WINDRUNNER_CAPTURE_GESTURES")=="1";
                int frame=0;
                void Frame(string group,float view,float distance)
                {
                    if(record && frame++%4==0)CaptureWeapons($"seq-{group}-{frame:000}",rig,view,distance);
                }
                Frame("carry",38,4.4f);
                KeyState(Key.Z);yield return null;KeyState();yield return null;
                Check(false);
                for(int i=0;i<80 && !Prop<bool>(player,"Sheathed");i++)
                {
                    Frame("carry",38,4.4f);
                    if(i==15)CaptureWeapons("sweep",rig,0);
                    if(i==36)CaptureWeapons("reach",rig,0);
                    yield return null;
                }
                Check(true);
                foreach(string side in new[]{"Left","Right"})
                {
                    float gap=Vector3.Distance(Prop<Transform>(player,side+"Grip").position,Prop<GameObject>(player,side+"Model").transform.position);
                    Debug.Log($"Shoulder transfer {side} gap {gap:F3}m");
                    Assert.Less(gap,.09f,side);
                }
                CaptureWeapons("handoff",rig,0);
                for(int i=0;i<40;i++){Frame("carry",38,4.4f);yield return null;}
                CaptureWeapons("back",rig,0);
                CaptureWeapons("side",rig,72);
                if(record)
                {
                    KeyState(Key.Z); yield return null; KeyState();
                    for(int i=0;i<82;i++){Frame("carry",38,4.4f);yield return null;}
                    Check(false);
                    KeyState(Key.Z); yield return null; KeyState();
                    for(int i=0;i<82;i++)yield return null;
                    Check(true);
                }
                frame=0;
                InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right,true));
                for(int i=0;i<36;i++){Frame("arc",-110,3.4f);yield return null;}
                Assert.IsTrue(Prop<bool>(caster,"IsCharging"));
                CaptureWeapons("windup",rig,-90,2.5f);
                var chest=rig.GetBoneTransform(HumanBodyBones.Chest);
                var wrist=rig.GetBoneTransform(HumanBodyBones.RightHand);
                var spine=rig.GetBoneTransform(HumanBodyBones.Spine);
                var locked=Prop<Component>(caster,"ChargingTarget");
                Assert.IsTrue(locked.transform.IsChildOf(Prop<Transform>(deck,"Targets")));
                var originalNode=locked.transform.position;
                // This prefab's hover restores its local position in LateUpdate.
                var hover=locked.GetComponentInChildren(Type.GetType("AirflowPrototype.AirNodeIdleHover, Assembly-CSharp",true)) as Behaviour;
                bool wasHovering=hover && hover.enabled;
                if(wasHovering)hover.enabled=false;
                var forward=rig.transform.forward;
                var rootPosition=player.transform.position;
                var referenceWrist=wrist.localRotation;
                float movement=0;
                for(int i=0;i<120;i++)
                {
                    Frame("hold",-110,3.2f);
                    yield return null;
                    movement=Mathf.Max(movement,Quaternion.Angle(referenceWrist,wrist.localRotation));
                }
                Assert.That(movement,Is.InRange(2f,18f),"The held wrist should stay alive without shaking.");
                var neutral=chest.rotation;
                var lower=spine.rotation;
                for(int i=0;i<136;i++)
                {
                    var offset=i<44?new Vector3(14,9,0):i<88?new Vector3(-14,-7,0):Vector3.zero;
                    locked.transform.position=originalNode+offset;
                    Frame("track",0,3.8f);
                    yield return null;
                    Assert.AreSame(locked,Prop<Component>(caster,"ChargingTarget"));
                    if(i!=43 && i!=87)continue;
                    var direction=chest.rotation*Quaternion.Inverse(neutral)*forward;
                    float yaw=Vector3.SignedAngle(forward,Vector3.ProjectOnPlane(direction,Vector3.up),Vector3.up);
                    float pitch=Mathf.Asin(direction.y)*Mathf.Rad2Deg;
                    float bend=Quaternion.Angle(lower,spine.rotation);
                    var target=Prop<Vector3>(locked,"TargetPosition");
                    Debug.Log($"Cast hold wrist {movement:F2}, spine {bend:F2}, yaw {yaw:F2}, pitch {pitch:F2}, target {target-originalNode} heading {forward}");
                    float side=i==43?1:-1;
                    Assert.That(yaw*side,Is.InRange(15f,29f));
                    Assert.That(pitch*side,Is.InRange(6f,22f));
                    Assert.That(bend,Is.InRange(4f,15f));
                }
                Assert.Less(Quaternion.Angle(neutral,chest.rotation),5f);
                if(wasHovering)hover.enabled=true;
                Assert.Less(Vector3.Distance(rootPosition,player.transform.position),.05f);
                float chamber=Vector3.Dot(wrist.position-chest.position,chest.forward);
                var gameCamera=Prop<Camera>(caster,"ViewCamera");
                CaptureWindCamera(gameCamera,"hold");
                Check(true);
                var rightGrip=Prop<Transform>(player,"RightGrip");
                var rightBlade=Prop<GameObject>(player,"RightModel").transform;
                Assert.That(Vector3.Distance(rightGrip.position,rightBlade.position),Is.InRange(.045f,.16f));
                InputSystem.QueueStateEvent(mouse,new MouseState());
                yield return null;yield return null;
                var pulse=(Component)Object.FindObjectsByType(pulseType).Single();
                var wind=OnPlayer("WindPlayer");
                Assert.IsTrue(Prop<bool>(wind,"Active"));
                var flow=Prop<object>(wind,"Flow");
                T ReadWind<T>(string property)=>(T)flow.GetType().GetProperty(property).GetValue(flow);
                Assert.Greater(ReadWind<int>("SurfaceSamples"),0);
                Assert.Zero(ReadWind<int>("Vertices"),"No hand flare while drawing the dagger.");
                Assert.IsNull(pulse.GetComponentInChildren<TrailRenderer>());
                Assert.Less(Vector3.Distance(wrist.position,ReadWind<Vector3>("LastMuzzle")),.15f);
                int impacts=ReadWind<int>("Impacts");
                CaptureWeapons("cast",rig,103,4.2f);
                float strike=0;
                bool drewRight=false,sawDeparture=false;
                for(int i=0;i<22;i++)
                {
                    Frame("arc",-110,3.4f);yield return null;
                    if(rightBlade.parent==rightGrip)drewRight=true;
                    if(Prop<bool>(player,"RightInFlight") && ReadWind<int>("Impacts")==impacts)
                    {
                        sawDeparture=true;
                        Assert.Zero(ReadWind<int>("Vertices"),"The departing dagger needs no muzzle burst or projectile trail.");
                    }
                    Assert.AreSame(Prop<Transform>(player,"LeftBack"),Prop<GameObject>(player,"LeftModel").transform.parent);
                    strike=Mathf.Max(strike,Vector3.Dot(wrist.position-chest.position,chest.forward)-chamber);
                }
                CaptureWeapons("palm",rig,-90,2.5f);
                CaptureWeapons("palm-front",rig,180,2.5f);
                Assert.IsTrue(sawDeparture,"Sample the departing blade before the node impact.");
                Assert.IsTrue(drewRight,"Only the selected blade should leave the back after release.");
                Assert.Greater(strike,.26f);
                for(int i=0;i<65;i++)
                {
                    if(i%4==0)CaptureWindCamera(gameCamera,"flight"+i.ToString("00"));
                    Frame("arc",-110,3.4f);
                    yield return null;
                }
                Assert.AreEqual(impacts+1,ReadWind<int>("Impacts"));
                for(int i=0;i<60 && Prop<GameObject>(player,"RightModel").transform.parent!=Prop<Transform>(player,"RightBack");i++)yield return null;
                Check(true);

                var targets=Prop<Transform>(deck,"Targets");
                var template=targets.Cast<Transform>().First(t=>t.name.StartsWith("Acceptance Air Node"));
                var dash=OnPlayer("AirDash");
                IEnumerator NextShot(bool left,bool moving,bool sprint)
                {
                    Call(deck,"StageSling",false);
                    Call(dash,"CancelAutoDash");
                    Call(OnPlayer("AirPower"),"Refill");
                    // Isolate this throw from the nearer central node. Instantiate in
                    // position so the prefab's hover uses the intended baseline.
                    targets.gameObject.SetActive(false);
                    var offset=sprint ? new Vector3(left?-2.5f:2.5f,2,19) : new Vector3(0,2,17);
                    var target=Object.Instantiate(template.gameObject,player.transform.position+offset,template.rotation);
                    var bob=target.GetComponentInChildren(Type.GetType("AirflowPrototype.AirNodeIdleHover, Assembly-CSharp",true),true) as Behaviour;
                    if(bob)bob.enabled=false;
                    target.SetActive(true);
                    for(int i=0;i<18;i++)yield return null;
                    if(moving)KeyState(sprint?new[]{Key.W,Key.LeftShift}:new[]{Key.W});
                    for(int i=0;i<17;i++)yield return null;
                    string suffix=left?"Left":"";
                    string group=moving?"travel":"arc";
                    float angle=moving?(sprint?77:-46):-110;
                    if(sprint)Assert.IsTrue(Prop<bool>(dash,"IsDashing"));
                    InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(left?MouseButton.Left:MouseButton.Right,true));
                    for(int i=0;i<29;i++){Frame(group,angle,3.4f);yield return null;}
                    Assert.AreEqual("CastCharge"+suffix,Prop<string>(bridge,"ActiveAnimationAction"));
                    CaptureWeapons("charge-game"+suffix+(moving?"Move":"Idle"),rig,-140,2.6f);
                    var hand=rig.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
                    if(!moving)
                    {
                        var initial=hand.localRotation;
                        float delta=0;
                        for(int i=0;i<80;i++)
                        {
                            Frame("leftHold",117,3.2f);
                            yield return null;
                            delta=Mathf.Max(delta,Quaternion.Angle(initial,hand.localRotation));
                        }
                        Debug.Log($"Cast{suffix} held wrist excursion {delta:F2}");
                        Assert.That(delta,Is.InRange(2f,18f));
                    }
                    var lockedNode=Prop<Component>(caster,"ChargingTarget");
                    Assert.AreSame(target,lockedNode.gameObject);
                    var shotDirection=(Prop<Vector3>(lockedNode,"TargetPosition")-Prop<Vector3>(caster,"WindEmission")).normalized;
                    Vector3 held=hand.position-chest.position;
                    float handDistance=float.PositiveInfinity;
                    int launches=0;
                    Action<float,bool> observe=(charge,ready)=>
                    {
                        launches++;
                        handDistance=Vector3.Distance(hand.position,ReadWind<Vector3>("LastMuzzle"));
                    };
                    var releaseEvent=caster.GetType().GetEvent("PulseReleased");
                    releaseEvent.AddEventHandler(caster,observe);
                    float releasedAt=Time.time;
                    InputSystem.QueueStateEvent(mouse,new MouseState());
                    // A perfect release slows the 280 ms back draw. Sample the strike
                    // through blade departure, never the later reach for the catch.
                    float reach=float.NegativeInfinity,elevation=0;
                    bool departed=false;
                    // Keep the game-time deadline when the perfect window spans more
                    // than 60 rendered frames at the reduced time scale.
                    for(int i=0;i<96 && !departed && Time.time-releasedAt<.36f;i++)
                    {
                        Frame(group,angle,3.4f);yield return null;
                        if(i==2)
                        {
                            Assert.AreEqual("CastRelease"+suffix,Prop<string>(bridge,"ActiveAnimationAction"));
                            releaseEvent.RemoveEventHandler(caster,observe);
                            Assert.AreEqual(1,launches);
                            Debug.Log($"WIND RELEASE left={left}, moving={moving}, sprint={sprint}, hand distance={handDistance:F4}");
                            Assert.Less(handDistance,.12f,"The effect must launch from the animated hand.");
                            CaptureWindCamera(gameCamera,"release"+suffix+(moving?"Move":"Idle"));
                        }
                        departed=Prop<bool>(player,left?"LeftInFlight":"RightInFlight");
                        if(i==20 || i==59 || departed)Debug.Log($"Cast{suffix} frame {i} elapsed={Time.time-releasedAt:F3} departed={departed} speed={Time.timeScale:F2}");
                        float advance=Vector3.Dot(hand.position-chest.position-held,shotDirection);
                        if(advance<=reach)continue;
                        reach=advance;
                        elevation=hand.position.y-chest.position.y;
                    }
                    float speed=Prop<float>(OnPlayer("PlayerMotor"),"HorizontalSpeed");
                    Assert.IsTrue(departed,"Blade did not leave the throwing hand within the sweep window.");
                    Assert.LessOrEqual(Time.time-releasedAt,.36f);
                    Debug.Log($"Cast{suffix} sprint={sprint} speed={speed:F2} wrist advance={reach:F3} height above chest={elevation:F3}");
                    Assert.Greater(reach,.22f);
                    Assert.Greater(elevation,0f,"The casting wrist must clear the chest during the strike.");
                    if(moving)Assert.Greater(speed,sprint?10f:4f);
                    var blade=Prop<GameObject>(player,left?"LeftModel":"RightModel").transform;
                    var start=blade.position;
                    var course=(Prop<Vector3>(lockedNode,"TargetPosition")-start).normalized;
                    var last=start;
                    var lead=start-player.transform.position;
                    float minStep=float.PositiveInfinity,minLead=0;
                    int hits=ReadWind<int>("Impacts"),samples=0;
                    for(int i=0;i<43;i++)
                    {
                        Frame(group,angle,3.4f);
                        yield return null;
                        if(ReadWind<int>("Impacts")!=hits)continue;
                        var step=Vector3.Dot(blade.position-last,course);
                        var ahead=Vector3.Dot(blade.position-player.transform.position-lead,course);
                        minStep=Mathf.Min(minStep,step);
                        minLead=Mathf.Min(minLead,ahead);
                        last=blade.position;
                        samples++;
                        if(sprint && i<15)CaptureWindCamera(gameCamera,"bladeSprint"+suffix+i.ToString("00"));
                    }
                    Debug.Log($"Blade flight left={left} sprint={sprint} speed={speed:F2} samples={samples} minStep={minStep:F3} minLead={minLead:F3} hits={ReadWind<int>("Impacts")-hits}");
                    Assert.Greater(samples,5,"Sample actual outbound frames before the catch.");
                    Assert.Greater(minStep,0f,"The visible blade reversed on the way to a stationary forward node.");
                    Assert.GreaterOrEqual(minLead,-.01f,"The blade fell behind its departure point relative to the runner.");
                    Assert.AreEqual(hits+1,ReadWind<int>("Impacts"),"Exactly one impact per throw.");
                    if(sprint)
                    {
                        // Perfect feedback can slow the clock. Bound the 0.83 s release in game time.
                        for(int i=0;i<240 && Time.time-releasedAt<1f && Prop<string>(bridge,"ActiveAnimationAction")!="AirDash";i++)yield return null;
                        Debug.Log($"Post-cast recovery after {Time.time-releasedAt:F3} scaled seconds");
                        Assert.IsTrue(Prop<bool>(dash,"IsDashing"));
                        Assert.AreEqual("AirDash",Prop<string>(bridge,"ActiveAnimationAction"));
                    }
                    KeyState();Object.Destroy(target);
                    for(int i=0;i<45;i++)yield return null;
                }
                yield return NextShot(true,false,false);
                frame=0;
                yield return NextShot(false,true,false);
                yield return NextShot(true,true,true);
                yield return NextShot(false,true,true);

                IEnumerator Commit(bool attack,bool expectBack)
                {
                    var equipment=Gear(player);
                    InvokeRule(equipment,"EquipHand",Enum.Parse(Type.GetType("Windrunner.Daggers.DaggerHand, Assembly-CSharp",true),"RightHand"),Definition(equipment,"carnage"));
                    Call(deck,"StageSling",attack);
                    foreach(Transform entry in targets)
                        if(entry.name.StartsWith("Acceptance Air Node"))entry.gameObject.SetActive(false);
                    for(int i=0;i<22;i++) yield return null;
                    KeyState(Key.Space);yield return null;KeyState();
                    for(int i=0;i<5;i++)yield return null;
                    Assert.Zero(feet.LeftWeight+feet.RightWeight,"Jump must release both feet.");
                    bool standardBack=Prop<Windrunner.Production.Progression.ProgressionService>(Session(),"Progression").DaggersSheathed;
                    Check(standardBack,expectBack);
                    if (expectBack) CaptureWeapons("jump",rig,22);
                    if (expectBack) CaptureWindCamera(gameCamera,"jump");
                    InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right,true));
                    yield return null;yield return null;
                    Assert.IsTrue(Prop<bool>(sling,"IsCharging"),"Charge on staged target");
                    for(int i=0;i<90 && !Prop<bool>(sling,"IsPerfectWindow");i++)yield return null;
                    Assert.IsTrue(Prop<bool>(sling,"IsPerfectWindow"));
                    Check(standardBack,expectBack);
                    InputSystem.QueueStateEvent(mouse,new MouseState());
                    yield return null;yield return null;
                    Assert.IsFalse(Prop<bool>(sling,"IsThrowing"));
                    Assert.IsFalse(Prop<bool>(player,"RightInFlight"));
                    Assert.IsNull(Object.FindAnyObjectByType(Type.GetType("AirflowPrototype.AirPulseProjectile, Assembly-CSharp",true)));
                    Assert.IsTrue(Prop<bool>(sling,"IsSlinging"));
                    Assert.AreEqual(attack,Prop<bool>(sling,"RequiresAttackWeapons"));
                    yield return null; // let LateUpdate apply the offensive draw
                    Check(standardBack,expectBack && !attack);
                }
                yield return Commit(false,true);
                Call(sling,"CancelSling");
                for(int i=0;i<70;i++)yield return null;
                Check(true);
                yield return Commit(true,true);
                var gear = Gear(player);
                Assert.IsTrue((bool)InvokeRule(gear,"Equip",Definition(gear,"farseer")));
                Check(true); // Replacing both blades mid-attack cannot draw Farseer.
                yield return null;yield return null;
                Check(true);
                Assert.IsTrue(Prop<Windrunner.Production.Progression.ProgressionService>(Session(),"Progression").ReadDaggers().sheathed);
                Call(sling,"CancelSling");yield return null;yield return null;
                Check(true);
                CaptureWeapons("farseer",rig,0);
                Assert.IsTrue((bool)InvokeRule(gear,"Equip",Definition(gear,"training")));
                Check(true);
                yield return Commit(true,true);
                bool travel=false,impact=false;
                int held=0;
                for(int i=0;i<180 && Prop<bool>(sling,"IsSlinging");i++)
                {
                    Check(true,false);
                    if(!travel && Prop<bool>(sling,"IsDashingToNode"))
                    {travel=true;CaptureWeapons("attack",rig,150);CaptureWindCamera(gameCamera,"attack");}
                    if(!impact && Prop<object>(sling,"PresentationPhase").ToString()=="ImpactHold")
                    {impact=true;CaptureWeapons("impact",rig,135);}
                    if (impact && ++held == 6) CaptureWeapons("contact",rig,180);
                    yield return null;
                }
                Assert.IsTrue(travel && impact);
                float firstLaunch=Time.time;
                for(int i=0;i<90;i++) yield return null;
                Check(true,false);
                var handType=Type.GetType("Windrunner.Daggers.DaggerHand, Assembly-CSharp",true);
                void Swap(string hand,string id)=>Assert.IsTrue((bool)InvokeRule(gear,"EquipHand",
                    Enum.Parse(handType,hand+"Hand"),Definition(gear,id)));
                Swap("Left","farseer");
                Check(true,false);
                Swap("Left","carnage");
                Check(false);
                Swap("Right","training");
                yield return null;yield return null;
                Check(false,true);
                Swap("Right","carnage");
                Swap("Left","training");
                Check(true,false);
                // StageSling first cancels any current sling. Neither this nor a new
                // charge may clear the previous launch's temporary draw.
                yield return Commit(false,false);
                for(int i=0;i<180 && Prop<bool>(sling,"IsSlinging");i++)yield return null;
                Assert.IsFalse(Prop<bool>(sling,"IsSlinging"));
                float restart=Time.time;
                Check(true,false);
                Assert.IsTrue(Prop<Windrunner.Production.Progression.ProgressionService>(Session(),"Progression").ReadDaggers().sheathed);
                using(UnityTimeAuthority.Pause())
                {
                    for(int i=0;i<20;i++)yield return null;
                    Assert.AreEqual(restart,Time.time,.02f);
                    Check(true,false);
                }
                for(int i=0;i<720 && Time.time-restart<7.96f;i++)
                {
                    Assert.IsFalse(Prop<bool>(player,"Sheathed"),"Early auto-sheathe after the second Sling.");
                    Assert.AreNotEqual("SheatheDaggers",Prop<string>(bridge,"ActiveAnimationAction"));
                    yield return null;
                }
                Assert.Greater(Time.time-firstLaunch,8f);
                Check(true,false);
                for(int i=0;i<15 && Prop<string>(bridge,"ActiveAnimationAction")!="SheatheDaggers";i++)yield return null;
                Assert.AreEqual("SheatheDaggers",Prop<string>(bridge,"ActiveAnimationAction"));
                Debug.Log($"Auto-sheathe started {Time.time-restart:F3}s after second Sling, {Time.time-firstLaunch:F3}s after first");
                Assert.That(Time.time-restart,Is.InRange(7.98f,8.05f));
                Check(true,false);
                for(int i=0;i<90 && !Prop<bool>(player,"Sheathed");i++)yield return null;
                Check(true);
                for(int i=0;i<42;i++)yield return null;
                CaptureWeapons("restored",rig,0);
                // A launch can chain into a higher-priority flip. Test manual draw after recovery.
                for(int i=0;i<120;i++)
                {
                    var active=Prop<string>(bridge,"ActiveAnimationAction");
                    if(active!="DoubleJumpFlip" && !active.StartsWith("Sling"))break;
                    yield return null;
                }
                KeyState(Key.Z);yield return null;KeyState();yield return null;
                Assert.AreEqual("DrawDaggers",Prop<string>(bridge,"ActiveAnimationAction"));
                Check(true);
                for(int i=0;i<80 && Prop<bool>(player,"Sheathed");i++)yield return null;
                Check(false);
                CaptureWeapons("draw",rig,0);
                for(int i=0;i<52;i++)yield return null;
                // A manual draw must survive a complete traversal and a cancelled attack.
                yield return Commit(false,false);
                for(int i=0;i<180 && Prop<bool>(sling,"IsSlinging");i++)yield return null;
                Assert.IsFalse(Prop<bool>(sling,"IsSlinging"));
                Assert.IsFalse(Prop<Windrunner.Production.Progression.ProgressionService>(Session(),"Progression").ReadDaggers().sheathed);
                Check(false);
                yield return Commit(true,false);
                var enemy=Prop<Component>(sling,"CurrentTarget");
                Object.Destroy(enemy.gameObject);
                for(int i=0;i<10;i++)yield return null;
                Assert.IsFalse(Prop<bool>(sling,"RequiresAttackWeapons"));
                for(int i=0;i<80 && Prop<bool>(player,"RightInFlight");i++)yield return null;
                Check(false);
                KeyState(Key.Z); yield return null; KeyState(); yield return null;
                Call(deck,"StageSling",false);
                for(int i=0;i<60;i++)yield return null;
                // Keep both one-shots on the disposable deck even when W points across its short edge.
                var runway=deck.transform.Find("Acceptance deck");
                runway.localScale=new Vector3(150,runway.localScale.y,150);
                Physics.SyncTransforms();
                var runner=OnPlayer("PlayerMotor");
                Call(OnPlayer("AirPower"),"Refill");
                KeyState(Key.W,Key.LeftShift);
                for(int i=0;i<38;i++)yield return null;
                Check(true);
                CaptureWeapons("sprint",rig,25);
                // Keep sprint held across both transfers. DaggerPlayer reads the previous
                // evaluated pose before the bridge advances the graph in LateUpdate.
                foreach(bool toBack in new[]{false,true})
                {
                    Assert.AreEqual("AirDash",animation.ActiveMontage);
                    string transfer=toBack ? "SheatheDaggers" : "DrawDaggers";
                    var pair=gear.GetType().GetProperty(toBack ? "RightHand" : "LeftHand").GetValue(gear);
                    float marker=(float)pair.GetType().GetField(toBack ? "sheatheAt" : "drawAt").GetValue(pair);
                    KeyState(Key.W,Key.LeftShift,Key.Z);
                    yield return null;
                    KeyState(Key.W,Key.LeftShift);
                    Assert.AreEqual(transfer,animation.ActiveMontage);
                    bool switched=false;
                    int samples=0;
                    while(animation.ActiveMontage==transfer && samples++<90)
                    {
                        float phase=animation.ActionProgress;
                        Assert.IsTrue(Prop<bool>(runner,"IsGrounded"),transfer);
                        Assert.IsTrue(Prop<bool>(dash,"IsDashing"));
                        Check(switched ? toBack : !toBack);
                        yield return null;
                        if(!switched && phase>=marker)
                        {
                            switched=true;
                            Assert.IsTrue(animation.ReadRecordingPose(out var snapshot));
                            Assert.AreEqual(transfer,snapshot.action);
                            Assert.Greater(snapshot.actionWeight,.85f);
                            float speed=Prop<float>(runner,"HorizontalSpeed");
                            Assert.Greater(speed,10f);
                            Debug.Log($"Sprint {transfer} phase={phase:F3} weight={snapshot.actionWeight:F2} speed={speed:F2}");
                            foreach(string side in new[]{"Left","Right"})
                            {
                                var hand=Prop<Transform>(player,side+"Grip");
                                var socket=Prop<Transform>(player,side+"Back");
                                var equipped=gear.GetType().GetProperty(side+"Hand").GetValue(gear);
                                var offset=(Vector3)equipped.GetType().GetField(side.ToLowerInvariant()+"BackOffset").GetValue(equipped);
                                float gap=Vector3.Distance(hand.position,socket.TransformPoint(offset));
                                Debug.Log($"Sprint {transfer} {side} grip gap={gap:F3}m");
                                Assert.Less(gap,.09f,side);
                            }
                        }
                        Check(switched ? toBack : !toBack);
                    }
                    Assert.IsTrue(switched);
                    Assert.That(samples,Is.InRange(10,89));
                    for(int i=0;i<4 && animation.ActiveMontage=="None";i++)yield return null;
                    Assert.AreEqual("AirDash",animation.ActiveMontage);
                    Check(toBack);
                }
                KeyState();
                for(int i=0;i<80;i++)yield return null;
                // Verify a temporary Studio override still uses the configured transfer marker.
                var profile = Object.Instantiate(Prop<Windrunner.Production.Animation.WindrunnerAnimationProfile>(bridge,"Profile"));
                var actions = Object.Instantiate(profile.standaloneActionProfile);
                profile.standaloneActionProfile = actions;
                lane.GetMethod("OwnDraft").Invoke(deck,new object[]{new Object[]{profile,actions}});
                var draw = Enumerable.Range(0,actions.Count).Select(actions.Action).Single(a=>a.id=="DrawDaggers");
                draw.clip = actions.Action(4).clip;
                bridge.enabled=false;
                using(var draft = new UnityEditor.SerializedObject(bridge))
                {
                    draft.FindProperty("profile").objectReferenceValue = profile;
                    draft.ApplyModifiedPropertiesWithoutUndo();
                }
                bridge.enabled=true;
                yield return null;
                KeyState(Key.Z); yield return null; KeyState(); yield return null;
                Assert.AreEqual("DrawDaggers",Prop<string>(bridge,"ActiveAnimationAction"));
                Check(true);
                for(int i=0;i<70 && Prop<bool>(player,"Sheathed");i++)yield return null;
                Check(false);
                Assert.That(Prop<float>(bridge,"ActionProgress"),Is.InRange(.35f,.4f));
                var presentation=(Behaviour)OnPlayer("AirPresentationController");
                var power=OnPlayer("AirPower");
                Call(power,"Refill");
                for(int i=0;i<60;i++)yield return null;
                flow=Prop<object>(wind,"Flow");
                Assert.AreEqual(Prop<float>(power,"Normalized"),ReadWind<float>("Power"),.005f);
                // Compare on the real bound player. The selector must never edit the resource or
                // survive destruction of its presentation owner.
                Assert.IsNull(ReadWind<Object>("Study"));
                foreach(string name in new[]{"WhisperingCurrents","StormThreads","TempestEnergy"})
                {
                    var study=UnityEditor.AssetDatabase.LoadMainAssetAtPath(
                        "Assets/AirflowPrototype/Editor/WindStudies/"+name+".asset");
                    Assert.IsNotNull(study);
                    flow.GetType().GetMethod("SetStudy").Invoke(flow,new object[]{study});
                    yield return null;
                    yield return null;
                    Assert.AreSame(study,ReadWind<Object>("Study"));
                    Assert.Greater(ReadWind<int>("StudyVertices"),0);
                    Assert.Zero(ReadWind<int>("Vertices"));
                    Assert.AreEqual(1f,Prop<float>(power,"Normalized"),.005f);
                    Assert.AreEqual(Prop<float>(power,"Normalized"),ReadWind<float>("Power"),.005f);
                    Assert.AreEqual(1,rig.GetComponentsInChildren<MeshRenderer>(true).Count(r=>r.name=="Wind currents" && r.enabled));
                }
                for(int i=0;i<2;i++)
                {
                    presentation.enabled=false;
                    yield return null;
                    Assert.IsNull(Prop<object>(wind,"Flow"));
                    Assert.IsTrue(ReadWind<bool>("IsDisposed"));
                    presentation.enabled=true;
                    yield return null;yield return null;
                    Assert.IsTrue(Prop<bool>(wind,"Active"));
                    flow=Prop<object>(wind,"Flow");
                    Assert.IsNull(ReadWind<Object>("Study"));
                    Assert.AreEqual(1,rig.GetComponentsInChildren<MeshRenderer>(true).Count(r=>r.name=="Wind currents"));
                }
            }
            finally
            {
                Time.captureDeltaTime=capture;
                InputSystem.RemoveDevice(keys);InputSystem.RemoveDevice(mouse);
                InputSystem.settings=original;original.hideFlags=flags;Object.Destroy(isolated);
                if(ProjectRoot.Active)Object.Destroy(ProjectRoot.Active.gameObject);
            }
            yield return null;
            var prior=SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Weapon test teardown"));
            yield return SceneManager.UnloadSceneAsync(prior);
            Assert.IsFalse(Object.FindObjectsByType<MeshRenderer>().Any(r=>r.name=="Wind currents"));
        }
    }
}
#endif
