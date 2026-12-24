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
using UnityEngine.UI;
using Windrunner.Production.Input;
using Windrunner.Production.Progression;
using Windrunner.Production.Unity;
using Object=UnityEngine.Object;

namespace Windrunner.Production.Tests
{
    public sealed partial class MainMenuFlowTests
    {
        static Color32[] PortraitPixels(RenderTexture target,string pair)
        {
            var previous=RenderTexture.active;
            var copy=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=target;copy.ReadPixels(new Rect(0,0,target.width,target.height),0,0);copy.Apply();
                File.WriteAllBytes(Path.GetFullPath("Logs/ProductionMigration/dagger-portrait-"+pair+".png"),copy.EncodeToPNG());
                return copy.GetPixels32();
            }
            finally{RenderTexture.active=previous;Object.Destroy(copy);}
        }
        [UnityTest] public IEnumerator DaggerArsenalThroughProductionMenuAndSlot()
        {
            if(ProjectRoot.Active){Object.Destroy(ProjectRoot.Active.gameObject);yield return null;}
            string folder=Path.Combine(Path.GetTempPath(),"Windrunner-daggers-"+Guid.NewGuid().ToString("N"));
            var original=InputSystem.settings;var flags=original.hideFlags;
            if(flags==HideFlags.HideAndDontSave)original.hideFlags=HideFlags.DontSave;
            var settings=Object.Instantiate(original);settings.hideFlags=HideFlags.DontSave;
            settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings=settings;
            var keys=InputSystem.AddDevice<Keyboard>();var pad=InputSystem.AddDevice<Gamepad>();
            void Keys(params Key[] pressed)=>InputSystem.QueueStateEvent(keys,new KeyboardState(pressed));
            var playerType=Type.GetType("Windrunner.Daggers.DaggerPlayer, Assembly-CSharp",true);
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Title,new LoadSceneParameters(LoadSceneMode.Single));yield return null;
                var title=Session();Call(title,"UseTestDirectory",folder);Submit("New game");Submit("Start a new playthrough");
                yield return Changed(World,title);
                var session=Session();var slots=Prop<PlaythroughSlots>(session,"Slots");string id=Prop<string>(session,"SlotId");
                var player=(Component)Object.FindAnyObjectByType(playerType);var power=(Component)playerType.GetField("power").GetValue(player);
                var progression=Prop<ProgressionService>(session,"Progression");var host=WindrunnerInputHost.Active;
                host.Input.Actions.RemoveAllBindingOverrides();
                Assert.AreEqual("training",progression.EquippedDagger);
                var other=slots.Create("Independent test slot",world:PlaythroughSlots.Zone01);Assert.AreNotEqual("farseer",slots.Open(other.slotId).Load().daggers?.equipped);
                var oldLeft=Prop<GameObject>(player,"LeftModel");
                var oldRight=Prop<GameObject>(player,"RightModel");
                for(int toggle=0;toggle<4;toggle++)
                {
                    Keys(Key.Z); yield return null; yield return null;
                    bool back=toggle%2==0;
                    Assert.AreEqual(back,progression.DaggersSheathed);
                    float startTransfer=Time.time;
                    while(Time.time-startTransfer<1.6f && Prop<bool>(player,"Sheathed")!=back) yield return null;
                    Assert.AreEqual(back,Prop<bool>(player,"Sheathed"),"Toggle "+toggle);
                    Assert.AreSame(oldLeft,Prop<GameObject>(player,"LeftModel"));
                    Assert.AreSame(oldRight,Prop<GameObject>(player,"RightModel"));
                    Assert.AreSame(Prop<Transform>(player,back?"LeftBack":"LeftGrip"),oldLeft.transform.parent);
                    Assert.AreSame(Prop<Transform>(player,back?"RightBack":"RightGrip"),oldRight.transform.parent);
                    Keys(); yield return null;
                }
                int listeners=Object.FindObjectsByType<AudioListener>().Length;
                var start=player.transform.position;
                Keys(Key.I);yield return null;yield return null;Keys();yield return null;
                Assert.IsTrue(host.IsPaused);Assert.IsTrue(host.Input.IsGameplayBlocked);
                Keys(Key.Z);yield return null;Keys();yield return null;
                Assert.IsFalse(progression.DaggersSheathed);
                var surface=Object.FindObjectsByType<RawImage>().Single(r=>r.name=="Dagger portrait");
                var target=(RenderTexture)surface.texture;
                bool rendered=SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null;
                Color32[] training=null;
                if(rendered)
                {
                    Assert.IsTrue(target.IsCreated());training=PortraitPixels(target,"training");
                    Assert.Greater(training.Count(pixel=>!pixel.Equals(training[0])),training.Length/30,"Expected a visible full-body subject.");
                }
                Submit("Right hand");Submit("Carnage");Submit("Equip right");yield return null;
                Assert.AreEqual("training",progression.LeftDagger);
                Assert.AreEqual("carnage",slots.Open(id).Load().daggers.Right);
                Assert.AreSame(oldLeft,Prop<GameObject>(player,"LeftModel"));
                Assert.IsTrue(Prop<GameObject>(player,"RightModel").name.StartsWith("Carnage"));
                var mixedMenu=Object.FindAnyObjectByType(Type.GetType("Windrunner.Frontend.SessionMenu, Assembly-CSharp",true));
                var hidden=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                var mixed=mixedMenu.GetType().GetField("portrait",hidden).GetValue(mixedMenu);
                string Preview(string field)=>((GameObject)mixed.GetType().GetField(field,hidden).GetValue(mixed)).name;
                Assert.IsTrue(Preview("leftModel").StartsWith("training") && Preview("rightModel").StartsWith("Carnage"));
                if(rendered)
                {
                    var path=Path.GetFullPath("Logs/ProductionMigration/dagger-mixed-"+DateTime.UtcNow.Ticks+".png");
                    var gameView=UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));
                    gameView.Show();gameView.Repaint();yield return null;
                    ScreenCapture.CaptureScreenshot(path);
                    for(int i=0;i<60 && !File.Exists(path);i++){gameView.Repaint();yield return null;}
                    Assert.IsTrue(File.Exists(path));
                }
                Submit("Left hand");Submit("Carnage");Submit("Equip left");yield return null;
                Assert.AreEqual("carnage",progression.EquippedDagger);
                Assert.AreNotSame(Prop<GameObject>(player,"LeftModel"),Prop<GameObject>(player,"RightModel"));
                Submit("Both hands");Submit("Standard Daggers");Submit("Equip");yield return null;
                Submit("Farseer's Daggers");yield return null;
                if(rendered)
                {
                    var wind=PortraitPixels(target,"farseer");
                    Assert.Greater(wind.Where((pixel,i)=>!pixel.Equals(training[i])).Count(),30,"Selecting a different pair must change the rendered portrait.");
                    string capture=Path.GetFullPath("Logs/ProductionMigration/dagger-arsenal-"+DateTime.UtcNow.Ticks+".png");
                    var view=UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));
                    view.Show();view.Repaint();yield return null;
                    ScreenCapture.CaptureScreenshot(capture);
                    for(int i=0;i<60 && !File.Exists(capture);i++){view.Repaint();yield return null;}
                    Assert.IsTrue(File.Exists(capture));
                }
                Assert.AreEqual("training",progression.EquippedDagger,"Preview selection cannot equip.");
                var menu=Object.FindAnyObjectByType(Type.GetType("Windrunner.Frontend.SessionMenu, Assembly-CSharp",true));
                var fields=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                var preview=menu.GetType().GetField("portrait",fields).GetValue(menu);
                var previewModel=preview.GetType().GetField("leftModel",fields);
                var selectedModel=(GameObject)previewModel.GetValue(preview);
                Submit("Preview hand / back");
                Assert.AreEqual("Left back",selectedModel.transform.parent.name);
                Assert.IsFalse(Prop<bool>(player,"Sheathed"));
                Submit("Preview hand / back");
                Submit("Rotate character");Submit("Equip");yield return null;
                Assert.AreSame(selectedModel,previewModel.GetValue(preview),"Equipping the selection must retain its displayed portrait model.");
                Assert.AreEqual("farseer",progression.EquippedDagger);
                Assert.IsFalse(oldLeft.activeSelf);Assert.IsFalse(oldRight.activeSelf);
                Assert.IsFalse(oldLeft.transform.IsChildOf(Prop<Transform>(player,"LeftGrip")));
                Assert.IsNotNull(Prop<GameObject>(player,"RightModel"));Assert.AreEqual(listeners,Object.FindObjectsByType<AudioListener>().Length);
                var animator=(Animator)playerType.GetField("rig").GetValue(player);
                Assert.IsTrue(Prop<GameObject>(player,"LeftModel").transform.IsChildOf(animator.GetBoneTransform(HumanBodyBones.LeftHand)));
                Assert.IsTrue(Prop<GameObject>(player,"RightModel").transform.IsChildOf(animator.GetBoneTransform(HumanBodyBones.RightHand)));
                foreach(bool left in new[]{true,false})
                {
                    string side=left?"Left":"Right";
                    var model=Prop<GameObject>(player,side+"Model").transform;
                    var index=animator.GetBoneTransform(left?HumanBodyBones.LeftIndexProximal:HumanBodyBones.RightIndexProximal);
                    var little=animator.GetBoneTransform(left?HumanBodyBones.LeftLittleProximal:HumanBodyBones.RightLittleProximal);
                    Assert.IsNotNull(index,side+" index knuckle");Assert.IsNotNull(little,side+" little knuckle");
                    Assert.Greater(Vector3.Dot(model.up,(index.position-little.position).normalized),.92f,side+" blade towards thumb");
                    var portraitModel=(GameObject)preview.GetType().GetField(left?"leftModel":"rightModel",fields).GetValue(preview);
                    Assert.That(Quaternion.Angle(model.localRotation,portraitModel.transform.localRotation),Is.LessThan(.01f));
                    Assert.That(Vector3.Distance(model.localPosition,portraitModel.transform.localPosition),Is.LessThan(.0001f));
                }
                Assert.AreEqual(start.x,player.transform.position.x,.02f);
                Submit("Back");yield return null;yield return null;
                Assert.IsFalse(host.IsPaused);Assert.IsTrue(surface==null);
                float Stored()=>progression.StoredDaggerReserve("farseer");
                Type Runtime(string name)=>Type.GetType("AirflowPrototype."+name+", Assembly-CSharp",true);
                var meter=GameObject.Find("Second Wind reserve");
                Assert.IsNotNull(meter);
                var reserveImage=meter.transform.Find("Stored AirPower").GetComponent<Image>();
                var mainImage=meter.transform.parent.GetComponent<Image>();
                Assert.AreSame(mainImage.material.shader,reserveImage.material.shader);
                Assert.AreNotSame(mainImage.material,reserveImage.material);
                Assert.IsTrue(reserveImage.material.HasProperty("_Fill_Amount"));
                var caption=meter.GetComponentInChildren<Text>();
                Assert.That(caption.text,Does.Contain("0 / 50"));
                var health=(Component)Object.FindAnyObjectByType(Runtime("AirSlingNodeHealth"));
                Assert.IsTrue((bool)Call(health,"TakeDamage",int.MaxValue));
                Assert.IsFalse((bool)Call(health,"TakeDamage",int.MaxValue));
                for(int i=0;i<240 && Stored()==0;i++)yield return null;
                float charged=Stored();Assert.Greater(charged,0);Assert.LessOrEqual(charged,50);
                Assert.That(caption.text,Does.Not.Contain("   0 /"));
                Assert.AreEqual(charged/50,reserveImage.material.GetFloat("_Fill_Amount"),.0001);
                if(rendered)
                {
                    var view=UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));
                    string shot=Path.GetFullPath("Logs/ProductionMigration/reserve-hud-"+DateTime.UtcNow.Ticks+".png");
                    view.Repaint();yield return null;ScreenCapture.CaptureScreenshot(shot);
                    for(int i=0;i<60 && !File.Exists(shot);i++){view.Repaint();yield return null;}
                    Assert.IsTrue(File.Exists(shot));
                    var frame=new Texture2D(2,2);
                    try
                    {
                        Assert.IsTrue(frame.LoadImage(File.ReadAllBytes(shot)));
                        var fill=(RectTransform)meter.transform.Find("Stored AirPower");
                        Vector2 center=RectTransformUtility.WorldToScreenPoint(null,fill.TransformPoint(fill.rect.center));
                        Vector2 left=RectTransformUtility.WorldToScreenPoint(null,fill.TransformPoint(
                            new Vector3(fill.rect.xMin,fill.rect.center.y)));
                        int cyan=0;
                        for(int y=(int)center.y-2;y<=(int)center.y+2;y++)
                            for(int x=Mathf.Max(0,(int)left.x);x<(int)center.x;x++)
                            {
                                var pixel=frame.GetPixel(x,y);
                                if(pixel.g-pixel.r>.12f && pixel.b-pixel.r>.12f) cyan++;
                            }
                        Assert.Greater(cyan,40,"Expected a visible cyan fill band in the left half of the reserve.");
                    }
                    finally {Object.Destroy(frame);}
                }
                Keys(Key.R);yield return null;yield return null;
                Assert.AreEqual(charged,Stored(),"Full main bar preserves stored energy.");
                Keys();yield return null;Call(power,"Spend",10f);
                using(var block=host.Input.BlockGameplay())
                {
                    Keys(Key.R);yield return null;yield return null;Assert.AreEqual(charged,Stored());
                    Keys();yield return null;
                }
                yield return null;
                var film=Object.FindAnyObjectByType<ProgressionCinematicPlayer>();
                Assert.IsNotNull(film);
                using(film.Acquire())
                {
                    Assert.IsFalse(film.gameplayCamera.enabled);Assert.IsTrue(film.cinematicCamera.enabled);
                    Keys(Key.R);yield return null;yield return null;Assert.AreEqual(charged,Stored());
                }
                yield return null;Assert.AreEqual(charged,Stored(),"A held cinematic input cannot transfer on restoration.");
                Assert.IsTrue(film.gameplayCamera.enabled);Keys();yield return null;
                using(UnityTimeAuthority.Pause())
                {
                    Keys(Key.R);yield return null;yield return null;Assert.AreEqual(charged,Stored());
                }
                yield return null;Keys();yield return null;
                int bursts()=>Object.FindObjectsByType<ParticleSystem>().Count(ps=>ps.name.StartsWith("Second Wind burst"));
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.DpadLeft));yield return null;yield return null;
                Assert.AreEqual(Prop<float>(power,"Max"),Prop<float>(power,"Current"),.01f);
                Assert.Zero(Stored());Assert.AreEqual(1,bursts());
                var animationBridge=player.GetComponent(Runtime("AirflowPortableAnimationBridge"));
                Assert.AreEqual("SecondWind",Prop<string>(animationBridge,"ActiveAnimationAction"));
                InputSystem.RemoveDevice(pad);yield return null;
                pad=InputSystem.AddDevice<Gamepad>();yield return null;
                Call(power,"Spend",15f);
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.DpadLeft));yield return null;
                Assert.Less(Prop<float>(power,"Current"),Prop<float>(power,"Max"));Assert.AreEqual(1,bursts());
                InputSystem.QueueStateEvent(pad,new GamepadState());yield return null;
                var caster=player.GetComponent(Runtime("AirCaster"));
                var node=new GameObject("Disposable return target").AddComponent(Runtime("AirNode"));
                node.transform.position=player.transform.position+Vector3.forward*2;
                caster.GetType().GetMethod("NotifyPulseHit",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
                    .Invoke(caster,new object[]{node,1f});
                // Change ownership while the first return is in flight.
                var equipment=Gear(player);InvokeRule(equipment,"Equip",Definition(equipment,"training"));
                Assert.AreSame(oldLeft,Prop<GameObject>(player,"LeftModel"));
                Assert.AreSame(oldRight,Prop<GameObject>(player,"RightModel"));
                yield return new WaitForSeconds(.35f);
                Assert.Zero(Stored());Assert.AreEqual(Prop<float>(power,"Max"),Prop<float>(power,"Current"),.01);
                InvokeRule(equipment,"Equip",Definition(equipment,"farseer"));
                caster.GetType().GetMethod("NotifyPulseHit",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
                    .Invoke(caster,new object[]{node,1f});
                for(int i=0;i<240 && Stored()==0;i++)yield return null;
                float bank=Stored();Assert.Greater(bank,0);
                Keys(Key.Z);yield return null;Keys();yield return null;
                Assert.IsTrue(progression.DaggersSheathed);
                host.SetPaused(true);yield return null;Submit("Dagger Arsenal");yield return null;
                Assert.IsFalse(meter.activeInHierarchy);
                Submit("Standard Daggers");Submit("Equip");yield return null;Submit("Back");Submit("Resume");yield return null;
                Assert.IsFalse(meter.activeInHierarchy);
                host.SetPaused(true);yield return null;Submit("Dagger Arsenal");Submit("Farseer's Daggers");Submit("Equip");yield return null;
                Assert.AreEqual(bank,Stored());Submit("Back");Submit("Resume");yield return null;yield return null;
                Assert.IsTrue(meter.activeInHierarchy);Assert.AreEqual(bank,Stored());
                Call(session,"Save");Assert.AreEqual(bank,slots.Open(id).Load().daggers.Stored("farseer"));
                Assert.IsTrue(slots.Open(id).Load().daggers.sheathed);
                Assert.IsFalse(slots.Open(other.slotId).Load().daggers?.sheathed ?? false);
                Assert.Zero(slots.Open(other.slotId).Load().daggers?.Stored("farseer")??0);
                Call(session,"ReturnToTitle");yield return Changed(Title,session);title=Session();Submit("Continue");yield return Changed(World,title);
                var restored=Prop<ProgressionService>(Session(),"Progression");
                Assert.AreEqual("farseer",restored.EquippedDagger);Assert.AreEqual(bank,restored.StoredDaggerReserve("farseer"));
                player=DaggerOwner();power=Resource(player);var dash=player.GetComponent(Runtime("AirDash"));
                Assert.IsTrue(restored.DaggersSheathed);
                Assert.IsTrue(Prop<bool>(player,"Sheathed"));
                Assert.AreSame(Prop<Transform>(player,"LeftBack"),Prop<GameObject>(player,"LeftModel").transform.parent);
                var action=WindrunnerInputHost.Active.Input.GetAction("Gameplay","DaggerAbility");
                action.ApplyBindingOverride(0,"<Keyboard>/u"); // Runtime clone in a disposable session.
                Keys(Key.W,Key.LeftShift);yield return null;yield return null;yield return null;
                Assert.IsTrue(Prop<bool>(dash,"IsDashing"));Assert.Less(Prop<float>(power,"Current"),Prop<float>(power,"Max"));
                var duringDash=Gear(player);
                InvokeRule(duringDash,"Equip",Definition(duringDash,"training"));
                float missing=Prop<float>(power,"Max")-Prop<float>(power,"Current");
                NodeReturn(power,missing+6);
                Assert.AreEqual(bank,restored.StoredDaggerReserve("farseer"));Assert.IsTrue(Prop<bool>(dash,"IsDashing"));
                InvokeRule(duringDash,"Equip",Definition(duringDash,"farseer"));
                NodeReturn(power,3);bank=Mathf.Min(50,bank+3);
                Assert.AreEqual(bank,restored.StoredDaggerReserve("farseer"));
                Keys(Key.W,Key.LeftShift,Key.R);yield return null;Assert.AreEqual(bank,restored.StoredDaggerReserve("farseer"));
                using(UnityTimeAuthority.Slowdown(.12f))
                {
                    Keys(Key.W,Key.LeftShift,Key.U);yield return null;yield return null;
                    Assert.Zero(restored.StoredDaggerReserve("farseer"));Assert.IsTrue(Prop<bool>(dash,"IsDashing"));
                    Assert.LessOrEqual(Prop<float>(power,"Current"),Prop<float>(power,"Max"));
                }
                Keys();yield return null;
            }
            finally
            {
                if(ProjectRoot.Active)Object.Destroy(ProjectRoot.Active.gameObject);
                if(keys.added)InputSystem.RemoveDevice(keys);if(pad.added)InputSystem.RemoveDevice(pad);
                InputSystem.settings=original;original.hideFlags=flags;Object.Destroy(settings);
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
            yield return null;var prev=SceneManager.GetActiveScene();SceneManager.SetActiveScene(SceneManager.CreateScene("Arsenal teardown"));
            yield return SceneManager.UnloadSceneAsync(prev);
        }
    }
}
#endif
