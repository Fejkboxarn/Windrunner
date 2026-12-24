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
        public IEnumerator BothHandsSelectChargeUiAndSlingWithoutThrowingOnEitherNode()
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
                var sling=player.GetComponent(Air("AirSlingController"));
                var gear=Gear(player);
                var power=Resource(player);
                var camera=Prop<Camera>(caster,"ViewCamera");
                var handType=Type.GetType("Windrunner.Daggers.DaggerHand, Assembly-CSharp",true);
                void Equip(bool left,string id) => InvokeRule(gear,"EquipHand",
                    Enum.Parse(handType,left?"LeftHand":"RightHand"),Definition(gear,id));
                void Press(bool left,bool right)=>InputSystem.QueueStateEvent(mouse,new MouseState()
                    .WithButton(MouseButton.Left,left).WithButton(MouseButton.Right,right));
                var castGraphic=(Component)Object.FindAnyObjectByType(Air("AirTargetChargeGraphic"));
                var slingGraphic=(Component)Object.FindAnyObjectByType(Air("AirSlingTargetChargeGraphic"));
                var normal=castGraphic.GetComponent<CanvasGroup>();
                var red=slingGraphic.GetComponent<CanvasGroup>();
                void CheckUi(bool focus,bool carnage)
                {
                    Assert.AreEqual(!carnage,normal.alpha>0,"Neutral / normal canvas");
                    Assert.AreEqual(carnage,red.alpha>0,"Only Carnage charges get the red canvas");
                    if(!carnage) Assert.AreEqual(focus,Prop<bool>(castGraphic,"ShowingFocus"));
                }
                using var viewport=render ? new ArtCaptureSize(1920) : null;
                string folder=System.IO.Path.GetFullPath(ArtCaptureFolder);
                if(render) System.IO.Directory.CreateDirectory(folder);
                void Capture(string name)
                {
                    if(!render)return;
                    var view=UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));
                    view.Repaint();
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,name+".png"));
                }
                int hits=0,launches=0,paid=0,impacts=0;
                Component lastHit=null;
                float atCommit=0;
                void Listen(Component owner,string name,Delegate action)
                {
                    var evt=owner.GetType().GetEvent(name);
                    evt.AddEventHandler(owner,Delegate.CreateDelegate(evt.EventHandlerType,action.Target,action.Method));
                }
                Listen(caster,"PulseHit",(Action<Component,float>)((node,charge)=>{lastHit=node;hits++;}));
                Listen(sling,"SlingCommitted",(Action<Component,float,bool>)((node,quality,perfect)=>{
                    atCommit=Prop<float>(power,"Current");paid++;
                }));
                Listen(sling,"NodeImpact",(Action<Component>)(node=>{lastHit=node;impacts++;}));
                Listen(sling,"SlingLaunched",(Action<Component,float,bool>)((node,quality,perfect)=>launches++));
                var tuning=Prop<Object>(sling,"Settings");
                var cost=(bool)tuning.GetType().GetField("useAirPower").GetValue(tuning)
                    ? (float)tuning.GetType().GetField("airPowerCost").GetValue(tuning) : 0f;
                var origin=player.transform.position;
                void Home()
                {
                    Call(player.GetComponent(Air("PlayerMotor")),"StopForTraversalImpact");
                    Call(deck,"StageSling",false);
                    targets.gameObject.SetActive(false);
                    Call(player.GetComponent(Air("AirDash")),"CancelAutoDash");
                    Call(power,"Refill");
                }
                Component NewNode(bool legacy)
                {
                    var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    go.name=legacy?"Sling marker":"Cast marker";
                    go.GetComponent<Collider>().isTrigger=true;
                    go.transform.position=origin+new Vector3(1,2,13);
                    return go.AddComponent(Air(legacy?"AirSlingNode":"AirNode"));
                }
                IEnumerator UseHand(Component target, bool left, bool traversal, string label)
                {
                    Home();
                    for(int i=0;i<60;i++)yield return null;
                    for(int i=0;i<180 && Prop<string>(bridge,"ActiveAnimationAction")!="None";i++)yield return null;
                    Assert.AreEqual("None",Prop<string>(bridge,"ActiveAnimationAction"),"Let prior launch montage finish");
                    Assert.Less(Vector3.Distance(origin,player.transform.position),2f,"Return to the same deck before each combination");
                    var side=left?"Left":"Right";
                    var blade=Prop<GameObject>(player,side+"Model");
                    Assert.IsTrue(blade.name.StartsWith(traversal?"Carnage":"training"),label);
                    var grip=Prop<Transform>(player,side+"Grip");
                    Assert.AreSame(grip,blade.transform.parent);
                    Assert.IsTrue(Prop<bool>(target,"IsAvailable"),label);
                    int oldHits=hits,oldLaunches=launches,oldPaid=paid,oldImpact=impacts;
                    lastHit=null;
                    float startPower=Prop<float>(power,"Current");
                    CheckUi(true,false);
                    Capture(label+"-idle");
                    yield return null;
                    Press(left,!left);
                    for(int i=0;i<29;i++)
                    {
                        yield return null;
                        if(i==13){CheckUi(false,traversal);Capture(label+"-charging");}
                    }
                    CheckUi(false,traversal);
                    Assert.AreEqual(left,Prop<bool?>(player,"ChargingLeft"),label);
                    Assert.AreEqual(!traversal,Prop<bool>(caster,"IsCharging"),label);
                    Assert.AreEqual(traversal,Prop<bool>(sling,"IsCharging"),label);
                    Assert.AreSame(target,Prop<Component>(traversal?sling:caster,"CurrentTarget"),label);
                    object Pose(string which)=>bridge.GetType().GetField(which+"Throw",
                        System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(bridge);
                    var pose=Pose(side);
                    Assert.AreEqual(!traversal,(bool)pose.GetType().GetField("charging").GetValue(pose),label);
                    if(!traversal)Assert.Greater((float)pose.GetType().GetField("weight").GetValue(pose),0f,label);
                    else Assert.AreSame(grip,blade.transform.parent,"No grab or windup for Sling");
                    Assert.IsFalse((bool)pose.GetType().GetField("charging").GetValue(Pose(left?"Right":"Left")),label);
                    if(!traversal)Assert.AreEqual(left?"CastChargeLeft":"CastCharge",Prop<string>(bridge,"ActiveAnimationAction"));
                    Press(false,false);
                    bool away=false,returned=false;
                    int samples=0;
                    var last=blade.transform.position;
                    for(int i=0;i<270;i++)
                    {
                        yield return null;
                        if(traversal)
                        {
                            if(i==1)Assert.AreEqual(oldPaid+1,paid,"Sling commits immediately on release");
                            Assert.IsFalse(Prop<bool>(player,"RightInFlight") || Prop<bool>(player,"LeftInFlight"));
                            Assert.AreSame(grip,blade.transform.parent,"Carnage stays attached throughout");
                            if(i<20)Assert.IsNull(Object.FindAnyObjectByType(Air("AirPulseProjectile")));
                        }
                        if(render && i%4==0 && i<100)CaptureWindCamera(camera,"Direct-"+label+"-"+i.ToString("000"));
                        if(Prop<bool>(player,side+"InFlight"))
                        {
                            if(!away)
                            {
                                Assert.Less(Vector3.Distance(last,blade.transform.position),1.6f,"Departure from animated palm");
                                Assert.AreEqual(oldPaid,paid);
                                Assert.AreEqual(oldHits,hits);
                            }
                            away=true;samples++;
                            Assert.AreSame(player.transform,blade.transform.parent);
                            Assert.IsFalse(Prop<bool>(player,left?"RightInFlight":"LeftInFlight"));
                        }
                        else if(away) returned=true;
                        last=blade.transform.position;
                        if(i>100 && (traversal || returned) && !Prop<bool>(sling,"IsSlinging"))break;
                    }
                    if(traversal)Assert.Zero(samples,label);
                    else
                    {
                        Assert.Greater(samples,4,label);
                        Assert.IsTrue(returned,label);
                    }
                    if(render)
                    {
                        foreach(string state in new[]{"idle","charging"})
                        {
                            var path=System.IO.Path.Combine(folder,label+"-"+state+".png");
                            Assert.IsTrue(System.IO.File.Exists(path),path);
                            Debug.Log("NODE_FOCUS_CAPTURE "+path);
                        }
                    }
                    Assert.AreSame(grip,blade.transform.parent);
                    Assert.AreEqual(oldPaid+(traversal?1:0),paid,label);
                    Assert.AreEqual(oldImpact+(traversal?1:0),impacts,label);
                    Assert.AreEqual(oldLaunches+(traversal?1:0),launches,label);
                    Assert.AreEqual(oldHits+(traversal?0:1),hits,label);
                    Assert.AreSame(target,lastHit,label);
                    if(traversal)Assert.AreEqual(startPower-cost,atCommit,.01f,label);
                    Assert.IsNull(Object.FindAnyObjectByType(Air("AirPulseProjectile")));
                    Debug.Log($"HAND CHECK {label} {side} frames={samples} cost={(traversal?startPower-atCommit:0):F3} cast={hits-oldHits} launch={launches-oldLaunches}");
                    target.gameObject.SetActive(false);
                    target.gameObject.SetActive(true);
                }

                for(int i=0;i<24;i++)yield return null;
                var air=NewNode(false);
                yield return UseHand(air,true,false,"Standard-Air");
                Equip(true,"carnage");
                yield return UseHand(air,true,true,"Carnage-Air");
                air.gameObject.SetActive(false);
                var legacy=NewNode(true);
                Equip(false,"carnage");
                yield return UseHand(legacy,false,true,"Carnage-Sling");
                Equip(true,"training");
                Equip(false,"training");
                yield return UseHand(legacy,false,false,"Standard-Sling");
                Equip(false,"carnage");
                yield return UseHand(legacy,false,true,"Mixed-Sling");
                Home();
                for(int i=0;i<32;i++)yield return null;
                Press(true,true);yield return null;yield return null;
                Assert.IsTrue(Prop<bool>(caster,"IsCharging"));
                Assert.IsFalse(Prop<bool>(sling,"IsCharging"));
                Press(false,false);
                for(int i=0;i<8;i++)yield return null;
                Press(false,true);
                for(int i=0;i<19;i++)yield return null;
                Assert.IsTrue(Prop<bool>(sling,"IsCharging"));
                int beforeCancel=paid;
                Object.Destroy(legacy.gameObject);
                yield return null;
                Press(false,false);
                for(int i=0;i<55;i++)yield return null;
                Assert.IsFalse(Prop<bool>(sling,"IsSlinging"));
                Assert.IsFalse(Prop<bool>(player,"RightInFlight"));
                Assert.AreEqual(beforeCancel,paid);
                Assert.Zero(red.alpha);Assert.Zero(normal.alpha);
                Press(true,false);yield return null;yield return null;
                Assert.IsFalse(Prop<bool>(caster,"IsCharging"));
                Press(false,false);yield return null;
                air.gameObject.SetActive(true);
                var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.position=Prop<Vector3>(air,"LandingPosition")+Vector3.up;
                var alternative=NewNode(true);
                alternative.transform.position=origin+new Vector3(8,2,14);
                Physics.SyncTransforms();
                for(int i=0;i<12;i++)yield return null;
                Assert.AreSame(air,Prop<Component>(caster,"CurrentTarget"));
                Assert.AreSame(alternative,Prop<Component>(sling,"DisplayTarget"),"Sling has a different safe candidate");
                CheckUi(true,false);
                Press(false,true);yield return null;yield return null;
                Assert.IsFalse(Prop<bool>(sling,"IsCharging"),"Occupied landing");
                Press(false,false);Object.Destroy(wall);Object.Destroy(alternative.gameObject);
                for(int i=0;i<10;i++)yield return null;
                if(cost>0)
                {
                    Call(power,"Spend",Prop<float>(power,"Current"));
                    Press(false,true);yield return null;yield return null;
                    Assert.IsFalse(Prop<bool>(sling,"IsCharging"),"Insufficient AirPower");
                    Press(false,false);yield return null;
                }
                Call(power,"Refill");
                for(int i=0;i<8;i++)yield return null;
                Press(false,true);
                for(int i=0;i<18;i++)yield return null;
                Assert.IsTrue(Prop<bool>(sling,"IsCharging"),"Charge after refill");
                CheckUi(false,true);
                Equip(false,"training");
                Press(false,false);
                for(int i=0;i<4;i++)yield return null;
                Assert.IsFalse(Prop<bool>(sling,"IsSlinging"));
                Assert.IsFalse(Prop<bool>(player,"RightInFlight"));
                Assert.AreEqual(beforeCancel,paid);
                Assert.IsNull(Object.FindAnyObjectByType(Air("AirPulseProjectile")));

                var input=WindrunnerInputHost.Active;
                input.SetPaused(true);
                yield return null;
                Press(true,true);yield return null;yield return null;
                Assert.IsFalse(Prop<bool>(caster,"IsCharging") || Prop<bool>(sling,"IsCharging"));
                Assert.Zero(red.alpha);Assert.Zero(normal.alpha);
                Press(false,false);yield return null;
                input.SetPaused(false);
                for(int i=0;i<15;i++)yield return null;
                int beforeInterrupt=hits;
                Press(true,false);
                for(int i=0;i<29;i++)yield return null;
                Press(false,false);
                for(int i=0;i<50 && !Prop<bool>(player,"LeftInFlight");i++)yield return null;
                Assert.IsTrue(Prop<bool>(player,"LeftInFlight"));
                // Suspend the whole character together, including its movement writer.
                player.gameObject.SetActive(false);
                try { for(int i=0;i<4;i++)yield return null; }
                finally { player.gameObject.SetActive(true); }
                Assert.IsFalse(Prop<bool>(player,"LeftInFlight"));
                Assert.IsNull(Object.FindAnyObjectByType(Air("AirPulseProjectile")));
                Assert.AreEqual(beforeInterrupt,hits,"Player suspension must revoke flight");

                // Both hands can leave before the first hit. Only one hit may earn the node reward.
                Home();
                air.transform.position=origin+new Vector3(1,2,32);
                for(int i=0;i<35;i++)yield return null;
                foreach(bool left in new[]{true,false})
                {
                    Press(left,!left);
                    for(int i=0;i<34;i++)yield return null;
                    Assert.AreEqual(left,Prop<bool?>(player,"ChargingLeft"));
                    Assert.AreSame(air,Prop<Component>(caster,"ChargingTarget"));
                    Press(false,false);yield return null;yield return null;
                }
                for(int i=0;i<60 && !Prop<bool>(player,"RightInFlight");i++)yield return null;
                Assert.IsTrue(Prop<bool>(player,"RightInFlight"),"Right hand must depart");
                Assert.IsTrue(Prop<bool>(player,"LeftInFlight"),"Left hand still travelling");
                for(int i=0;i<165;i++)yield return null;
                Assert.AreEqual(beforeInterrupt+1,hits,"Only the first hit before cooldown can dispatch");
                Assert.IsFalse(Prop<bool>(player,"LeftInFlight") || Prop<bool>(player,"RightInFlight"));
                Assert.IsNull(Object.FindAnyObjectByType(Air("AirPulseProjectile")));
                Object.Destroy(air.gameObject);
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
