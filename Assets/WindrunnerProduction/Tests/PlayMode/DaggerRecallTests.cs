#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Windrunner.Production.Input;
using Windrunner.Production.Unity;
using Object=UnityEngine.Object;

namespace Windrunner.Production.Tests
{
    public sealed partial class MainMenuFlowTests
    {
        [UnityTest]
        public IEnumerator DaggerSideDrawThrowAndRecall()
        {
            if(ProjectRoot.Active){Object.Destroy(ProjectRoot.Active.gameObject);yield return null;}
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Legacy,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var original=InputSystem.settings;
            var flags=original.hideFlags;
            if(flags==HideFlags.HideAndDontSave)original.hideFlags=HideFlags.DontSave;
            var settings=Object.Instantiate(original);
            settings.hideFlags=HideFlags.DontSave;
            settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings=settings;
            var mouse=InputSystem.AddDevice<Mouse>();
            var keys=InputSystem.AddDevice<Keyboard>();
            var before=Time.captureDeltaTime;
            bool render=Environment.GetEnvironmentVariable("WINDRUNNER_CAPTURE_THROW")=="1";
            try
            {
                Time.captureDeltaTime=1f/60;
                Type Air(string type)=>Type.GetType("AirflowPrototype."+type+", Assembly-CSharp",true);
                var lane=Type.GetType("Windrunner.Frontend.TraversalAcceptance, Assembly-CSharp",true);
                var deck=(Component)lane.GetMethod("Install").Invoke(null,new object[]{Session()});
                WindrunnerInputHost.Active.Input.Actions.RemoveAllBindingOverrides();
                var player=(Component)Object.FindAnyObjectByType(Type.GetType("Windrunner.Daggers.DaggerPlayer, Assembly-CSharp",true));
                var rig=(Animator)player.GetType().GetField("rig").GetValue(player);
                rig.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                var caster=player.GetComponent(Air("AirCaster"));
                var wind=player.GetComponent(Air("WindPlayer"));
                var bridge=player.GetComponent(Air("AirflowPortableAnimationBridge"));
                var targets=Prop<Transform>(deck,"Targets");
                bool useLeft=false;
                void Press(bool held)=>InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(useLeft?MouseButton.Left:MouseButton.Right,held));
                void Keys(params Key[] buttons)=>InputSystem.QueueStateEvent(keys,new KeyboardState(buttons));
                void Shot(string label,int index,float angle)
                {
                    if(!render || (label!="drawn" && label!="back"))return;
                    CaptureWeapons($"seq-{label}-{index:000}",rig,angle,3.55f);
                    CaptureWindCamera(Prop<Camera>(caster,"ViewCamera"),label+index.ToString("000"));
                }
                for(int i=0;i<32;i++)yield return null;
                IEnumerator Throw(bool left,bool back,bool toggle,bool miss,string label)
                {
                    useLeft=left;
                    bool spinTest=label.StartsWith("spin",StringComparison.Ordinal);
                    bool jumping=spinTest || label=="jump";
                    Call(deck,"StageSling",false);
                    targets.gameObject.SetActive(false);
                    Call(player.GetComponent(Air("AirDash")),"CancelAutoDash");
                    Call(player.GetComponent(Air("AirPower")),"Refill");
                    var node=new GameObject("Throw target").AddComponent(Air("AirNode"));
                    node.transform.position=player.transform.position+new Vector3(left?-3:3,2,15);
                    for(int i=0;i<22;i++)yield return null;
                    Assert.AreEqual(back,Prop<bool>(player,"Sheathed"));
                    var side=left?"Left":"Right";
                    var other=left?"Right":"Left";
                    var blade=Prop<GameObject>(player,side+"Model").transform;
                    var rest=Prop<GameObject>(player,other+"Model").transform;
                    var hand=Prop<Transform>(player,side+"Grip");
                    var socket=Prop<Transform>(player,side+"Back");
                    Assert.AreSame(back?socket:hand,blade.parent);
                    var flow=Prop<object>(wind,"Flow");
                    int Impacts()=>(int)flow.GetType().GetProperty("Impacts").GetValue(flow);
                    int previous=Impacts();
                    float angle=left?28:-112;
                    Press(true);
                    var backPosition=socket.InverseTransformPoint(blade.position);
                    var chest=rig.GetBoneTransform(HumanBodyBones.Chest);
                    Vector3 Wrist()=>Quaternion.Inverse(chest.rotation)*(hand.position-chest.position);
                    var restWrist=Wrist();
                    float gap=0,hoverGap=0;
                    var wrist=hand.parent;
                    var elbow=rig.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
                    float Bend()=>Vector3.Angle(wrist.position-elbow.position,hand.position-wrist.position);
                    float maxBend=0,bladeStep=0,wristStep=0;
                    void CaptureGrip(int frame)
                    {
                        if(render && (label=="back" || label=="right"))
                            CaptureWeapons($"seq-grip-{label}-{frame:00}",rig,left?48:-48,3.35f);
                    }
                    for(int i=0;i<30;i++)
                    {
                        yield return null;
                        Assert.AreSame(back?socket:hand,blade.parent,"Charging must not move the weapon.");
                        if(back && i>=20)
                        {
                            hoverGap=Vector3.Distance(hand.position,blade.position);
                            Assert.That(hoverGap,Is.InRange(.045f,.16f),"Keep the palm poised beside the hilt.");
                        }
                        if(i%2==0)Shot(label,i,angle);
                    }
                    Assert.AreSame(node,Prop<Component>(caster,"ChargingTarget"));
                    Assert.AreEqual(left,Prop<bool?>(player,"ChargingLeft"));
                    Assert.AreEqual(left?"CastChargeLeft":"CastCharge",Prop<string>(bridge,"ActiveAnimationAction"));
                    Assert.AreSame(back?socket:hand,blade.parent);
                    Assert.AreSame(Prop<Transform>(player,other+(back?"Back":"Grip")),rest.parent);
                    Assert.Zero((int)flow.GetType().GetProperty("Vertices").GetValue(flow),"Charging must leave the hand clear.");
                    float heldBend=Bend();
                    if(jumping)
                    {
                        float startHeight=player.transform.position.y;
                        float largestGap=0;
                        Keys(Key.Space);yield return null;Keys();
                        for(int j=0;j<5;j++)yield return null;
                        if(spinTest)
                        {
                            Windrunner.Production.Feedback.WindrunnerFeedbackHost.Active.Service.Publish(
                                Windrunner.Production.Feedback.FeedbackKey.Flip,Windrunner.Production.Feedback.FeedbackRequest.At(bridge.transform));
                        }
                        for(int j=0;j<11;j++)
                        {
                            yield return null;
                            Assert.AreSame(node,Prop<Component>(caster,"ChargingTarget"));
                            if(spinTest)Assert.AreEqual("DoubleJumpFlip",Prop<string>(bridge,"ActiveAnimationAction"));
                            if(back)largestGap=Mathf.Max(largestGap,Vector3.Distance(hand.position,blade.position));
                            if(render && spinTest)CaptureWeapons($"seq-priority-{label}-{j:00}",rig,24,4.8f);
                        }
                        Assert.Greater(player.transform.position.y-startHeight,.5f,"Must charge in a real jump.");
                        if(back)Assert.That(largestGap,Is.InRange(.045f,.16f),"Keep the palm poised through the airborne action.");
                        Debug.Log($"AIR {label} max hover {largestGap:F3}m");
                    }
                    // A spinning torso can turn over 30 degrees in one frame.
                    // Measure the additional grip motion in that moving frame.
                    var previousChest=chest.rotation;
                    float worldStep=0;
                    float GripStep(Quaternion previous,Quaternion current)
                    {
                        worldStep=Mathf.Max(worldStep,Quaternion.Angle(previous,current));
                        if(spinTest)previous=chest.rotation*Quaternion.Inverse(previousChest)*previous;
                        return Quaternion.Angle(previous,current);
                    }
                    var priorHand=wrist.rotation;
                    var shoulder=rig.GetBoneTransform(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
                    Vector3 HandOffset()
                    {
                        var offset=hand.position-shoulder.position;
                        if(!spinTest)return rig.transform.InverseTransformDirection(offset);
                        var up=chest.position-rig.GetBoneTransform(HumanBodyBones.Hips).position;
                        var lateral=rig.GetBoneTransform(HumanBodyBones.RightUpperArm).position-
                            rig.GetBoneTransform(HumanBodyBones.LeftUpperArm).position;
                        return Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(lateral,up),up))*offset;
                    }
                    void CaptureStroke(int frame)
                    {
                        if(render && (label=="drawn" || label=="back"))
                            CaptureWeapons($"seq-style-{label}-{frame:00}",rig,left?88:-165,left?5.3f:4f);
                    }
                    float highPoint=HandOffset().y,across=0,flightStep=0,followStep=0;
                    if(!back)
                    {
                        Assert.Less(highPoint,-.30f,"Wind up low beside the hip.");
                        Assert.Less(HandOffset().z,-.12f,"Start the serve behind the shoulder.");
                    }
                    CaptureStroke(0);
                    CaptureGrip(0);
                    Press(false);
                    bool away=false,caught=false,grasped=!back;
                    float distance=0,spin=0,awayAt=0,restError=float.PositiveInfinity;
                    int relaxed=0;
                    float catchReach=0;
                    int catchFrame=0,flightFrames=0;
                    if(label=="toggle")Keys(Key.W);
                    var prior=blade.rotation;
                    var gripRotation=blade.localRotation;
                    for(int i=0;i<(miss?190:110);i++)
                    {
                        yield return null;
                        if(spinTest && !away)
                            Assert.AreEqual("DoubleJumpFlip",Prop<string>(bridge,"ActiveAnimationAction"),"Throwing must preserve the spin.");
                        if(render && spinTest && i<24)CaptureWeapons($"seq-priority-{label}-{i+11:00}",rig,24,4.8f);
                        if(i<34)CaptureStroke(i+1);
                        if(!away && blade.parent!=player.transform)
                        {
                            highPoint=Mathf.Max(highPoint,HandOffset().y);
                            if(blade.parent==hand)gripRotation=blade.localRotation;
                            maxBend=Mathf.Max(maxBend,Bend());
                            bladeStep=Mathf.Max(bladeStep,GripStep(prior,blade.rotation));
                            wristStep=Mathf.Max(wristStep,GripStep(priorHand,wrist.rotation));
                            priorHand=wrist.rotation;
                            CaptureGrip(i+1);
                        }
                        if(caught && back && !toggle && blade.parent==hand)
                            Assert.Less(Quaternion.Angle(prior,blade.rotation),80f,"No flip on the way back to the shoulder.");
                        if(!grasped && blade.parent==hand)
                        {
                            gap=Vector3.Distance(hand.position,socket.TransformPoint(backPosition));
                            grasped=true;
                        }
                        if(Prop<bool>(player,side+"InFlight"))
                        {
                            Assert.IsTrue(grasped,"The back draw must pass through the hand after release.");
                            if(!away)
                            {
                                // Launch runs in Update. This sample still has the last
                                // LateUpdate wrist pose and zero elapsed flight time.
                                awayAt=Time.time;
                                Assert.Less(Quaternion.Angle(hand.rotation*gripRotation,blade.rotation),.5f,
                                    "Departure must inherit the last held rotation.");
                                bladeStep=Mathf.Max(bladeStep,GripStep(prior,blade.rotation));
                                wristStep=Mathf.Max(wristStep,GripStep(priorHand,wrist.rotation));
                            }
                            // Time input from actual departure, independent of the draw duration.
                            flightFrames++;
                            if(flightFrames<=6)
                            {
                                across=Mathf.Max(across,(left?1:-1)*HandOffset().x);
                                if(away)flightStep=Mathf.Max(flightStep,Quaternion.Angle(prior,blade.rotation));
                                followStep=Mathf.Max(followStep,GripStep(priorHand,wrist.rotation));
                                priorHand=wrist.rotation;
                            }
                            if(flightFrames==7 && miss)Object.Destroy(node.gameObject);
                            if(flightFrames==8 && toggle)Keys(label=="toggle"?new[]{Key.W,Key.Z}:new[]{Key.Z});
                            if(flightFrames==9 && toggle)Keys(label=="toggle"?new[]{Key.W}:Array.Empty<Key>());
                            var delta=Vector3.Distance(Wrist(),restWrist);
                            if(!toggle && !jumping && Time.time-awayAt>.23f && Vector3.Distance(blade.position,hand.position)>8f)
                            {
                                Assert.AreEqual("None",Prop<string>(bridge,"ActiveAnimationAction"));
                                restError=Mathf.Min(restError,delta);
                                if(delta<.10f)relaxed++;
                            }
                            if(relaxed>0 && Vector3.Distance(blade.position,hand.position)<4f)
                                catchReach=Mathf.Max(catchReach,delta);
                            Assert.AreSame(player.transform,blade.parent);
                            Assert.IsTrue(blade.gameObject.activeInHierarchy);
                            distance=Mathf.Max(distance,Vector3.Distance(blade.position,hand.position));
                            if(away)spin+=Quaternion.Angle(prior,blade.rotation);
                            away=true;
                        }
                        else if(away && !caught)
                        {
                            Assert.AreSame(hand,blade.parent);
                            Assert.Less(Vector3.Distance(blade.position,hand.position),.01f);
                            caught=true;
                            catchFrame=i;
                        }
                        if(i%2==0 && i<100)Shot(label,i+30,angle);
                        previousChest=chest.rotation;
                        prior=blade.rotation;
                    }
                    Keys();
                    Debug.Log($"BLADE {label} hover={hoverGap:F3} pickup gap={gap:F3} max={distance:F2} spin={spin:F1} catch={catchFrame} impacts={Impacts()-previous}");
                    if(!toggle && !jumping)
                    {
                        Debug.Log($"WAIT {label} relaxed frames={relaxed} closest to rest={restError:F3}m catch reach={catchReach:F3}m");
                        Assert.GreaterOrEqual(relaxed,5,"The arm must visibly return to idle between strike and catch.");
                        Assert.Greater(catchReach,.30f,"Reach back out when the dagger approaches.");
                    }
                    // Fixed 60 Hz. Measure the actual bones and blade before free flight.
                    Debug.Log($"GRIP {label} hold={heldBend:F1} peak bend={maxBend:F1} wrist step={wristStep:F1} blade step={bladeStep:F1}");
                    Debug.Log($"SWEEP {label} high={highPoint:F2} across={across:F2} flight step={flightStep:F1} follow wrist={followStep:F1} world step={worldStep:F1}");
                    Assert.Less(heldBend,30f,"Charging should leave the wrist close to the forearm line.");
                    Assert.Less(maxBend,45f,"Avoid a folded wrist at pickup or during the swing.");
                    Assert.Less(wristStep,45f,"The wrist must not reverse when the elbow extends.");
                    Assert.Less(bladeStep,45f,"No sudden blade flip at pickup or before release.");
                    Assert.Less(worldStep,70f,"No absolute flip even during the spin.");
                    Assert.Less(followStep,45f,"Keep the wrist continuous through the follow-through.");
                    Assert.That(flightStep,Is.InRange(18f,21f),"Free spin starts from the final grip at 1150 degrees/sec.");
                    if(back)Assert.Greater(highPoint,.35f,"Draw up over the shoulder.");
                    else
                    {
                        Assert.Less(highPoint,.15f,"Serve from below shoulder height.");
                        Assert.Greater(across,.26f,"Follow through across the body.");
                    }
                    Assert.IsTrue(away && caught);
                    Assert.Less(gap,.11f);
                    Assert.Greater(distance,10);
                    Assert.Greater(spin,360);
                    Assert.AreEqual(previous+(miss?0:1),Impacts());
                    bool sheathed=back!=toggle;
                    Assert.AreSame(sheathed?socket:hand,blade.parent);
                    Assert.AreSame(Prop<Transform>(player,other+(sheathed?"Back":"Grip")),rest.parent);
                    Assert.IsFalse(Prop<bool>(player,side+"InFlight"));
                    Assert.AreEqual(sheathed,Prop<bool>(player,"Sheathed"));
                    Assert.IsFalse(Object.FindAnyObjectByType(Air("AirPulseProjectile")));
                    if(node)Object.Destroy(node.gameObject);
                }
                yield return Throw(false,false,false,false,"drawn");
                yield return Throw(true,false,false,false,"serveLeft");
                yield return Throw(false,false,false,false,"spinDrawn");
                yield return Throw(true,false,false,false,"spinLeftDrawn");
                Keys(Key.Z); yield return null;Keys();
                for(int i=0;i<85;i++)yield return null;
                yield return Throw(true,true,false,false,"back");
                yield return Throw(false,true,false,false,"right");
                yield return Throw(false,true,false,false,"jump");
                yield return Throw(true,true,false,false,"spin");
                yield return Throw(false,true,false,false,"spinRight");
                yield return Throw(true,true,true,false,"toggle");
                yield return Throw(false,false,true,true,"miss");

                Call(deck,"StageSling",false);
                targets.gameObject.SetActive(false);
                var rapid=new GameObject("Repeated target").AddComponent(Air("AirNode"));
                rapid.transform.position=player.transform.position+new Vector3(3,2,18);
                for(int i=0;i<20;i++)yield return null;
                Press(true);
                for(int i=0;i<19;i++)yield return null;
                Assert.AreEqual(false,Prop<bool?>(player,"ChargingLeft"));
                Assert.AreSame(Prop<Transform>(player,"RightBack"),Prop<GameObject>(player,"RightModel").transform.parent);
                rapid.gameObject.SetActive(false);
                yield return null;yield return null;
                Assert.IsFalse(Prop<bool>(caster,"IsCharging"));
                Assert.AreSame(Prop<Transform>(player,"RightBack"),Prop<GameObject>(player,"RightModel").transform.parent);
                Press(false);rapid.gameObject.SetActive(true);
                for(int i=0;i<8;i++)yield return null;

                // Two early releases can overlap. A hand that has thrown cannot supply another copy.
                Press(true);
                for(int i=0;i<10;i++)yield return null;
                Assert.AreEqual(false,Prop<bool?>(player,"ChargingLeft"));
                Press(false);
                for(int i=0;i<27 && !Prop<bool>(player,"RightInFlight");i++)yield return null;
                Assert.IsTrue(Prop<bool>(player,"RightInFlight"));
                Press(true); yield return null;
                Assert.IsFalse(Prop<bool>(caster,"IsCharging"),"Never borrow the other hand.");
                Press(false); yield return null;
                useLeft=true;
                Press(true);
                for(int i=0;i<10;i++)yield return null;
                Assert.AreEqual(true,Prop<bool?>(player,"ChargingLeft"));
                Press(false);
                for(int i=0;i<27 && !Prop<bool>(player,"LeftInFlight");i++)yield return null;
                Assert.IsTrue(Prop<bool>(player,"LeftInFlight") && Prop<bool>(player,"RightInFlight"));
                var right=Prop<GameObject>(player,"RightModel");
                using(UnityTimeAuthority.Pause())
                {
                    yield return null;
                    var frozen=right.transform.position;
                    for(int i=0;i<5;i++)yield return null;
                    Assert.Less(Vector3.Distance(frozen,right.transform.position),.001f);
                }
                yield return null;
                Press(true);yield return null;yield return null;
                Assert.IsFalse(Prop<bool>(caster,"IsCharging"));
                Press(false);
                var gear=Gear(player);
                Assert.IsTrue((bool)InvokeRule(gear,"Equip",Definition(gear,"farseer")));
                yield return null;yield return null;
                Assert.IsFalse(right.activeSelf);
                Assert.IsFalse(Object.FindAnyObjectByType(Air("AirPulseProjectile")));
                Assert.IsFalse(Prop<bool>(player,"LeftInFlight") || Prop<bool>(player,"RightInFlight"));
                foreach(string side in new[]{"Left","Right"})
                    Assert.AreSame(Prop<Transform>(player,side+"Back"),Prop<GameObject>(player,side+"Model").transform.parent);
                Object.Destroy(rapid.gameObject);
            }
            finally
            {
                Time.captureDeltaTime=before;
                InputSystem.RemoveDevice(keys);InputSystem.RemoveDevice(mouse);
                InputSystem.settings=original;original.hideFlags=flags;Object.Destroy(settings);
                if(ProjectRoot.Active)Object.Destroy(ProjectRoot.Active.gameObject);
            }
            yield return null;
            var priorScene=SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Dagger recall teardown"));
            yield return SceneManager.UnloadSceneAsync(priorScene);
        }
    }
}
#endif
