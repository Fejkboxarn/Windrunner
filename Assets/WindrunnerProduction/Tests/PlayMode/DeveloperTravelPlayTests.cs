#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEditor.SceneManagement;
using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Windrunner.Production.Input;
using Windrunner.Production.Unity;
using Object=UnityEngine.Object;
namespace Windrunner.Production.Tests
{
    public sealed class DeveloperTravelPlayTests
    {
        const string World="Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity";
        static Type T(string n)=>Type.GetType(n+", Assembly-CSharp",true);
        static object Call(object o,string m,params object[] args)=>o.GetType().GetMethod(m).Invoke(o,args);
        static P Get<P>(object o,string p)=>(P)o.GetType().GetProperty(p).GetValue(o);
        Component session,host;CharacterController character;GameObject wall;string testDirectory;
        [UnitySetUp] public IEnumerator Setup()
        {
            if(ProjectRoot.Active){Object.Destroy(ProjectRoot.Active.gameObject);yield return null;}
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(World,new LoadSceneParameters(LoadSceneMode.Single));
            for(int i=0;i<5;i++)yield return null;
            session=(Component)Object.FindAnyObjectByType(T("Windrunner.Frontend.PlayerSession"));
            Assert.IsNotNull(session);Assert.IsNull(Get<string>(session,"Error"));Assert.IsNull(Get<string>(session,"SlotId"));
            character=(CharacterController)session.GetType().GetField("character").GetValue(session);
            host=session.GetComponent(T("Windrunner.Developer.DeveloperTravelHost"));
            if(!host){host=session.gameObject.AddComponent(T("Windrunner.Developer.DeveloperTravelHost"));Call(host,"Bind",session);}
            Assert.IsTrue(Get<bool>(host,"Allowed"));
            Assert.IsTrue((host.hideFlags & HideFlags.DontSaveInEditor)!=0);
        }
        [UnityTearDown] public IEnumerator Teardown()
        {
            Time.timeScale=1;if(wall)Object.Destroy(wall);
            if(host)Object.Destroy(host);
            if(ProjectRoot.Active)Object.Destroy(ProjectRoot.Active.gameObject);
            yield return null;
            var scene=SceneManager.CreateScene("Developer travel teardown");SceneManager.SetActiveScene(scene);
            var world=SceneManager.GetSceneByPath(World);if(world.IsValid())yield return SceneManager.UnloadSceneAsync(world);
            if(testDirectory!=null && System.IO.Directory.Exists(testDirectory)){System.IO.Directory.Delete(testDirectory,true);testDirectory=null;}
        }
        [UnityTest] public IEnumerator RepeatedTeleportFlightCollisionPauseAndCleanupUseProductionPlayer()
        {
            var destination=new Vector3(10000,300,10000);
            Assert.IsFalse((bool)Call(host,"Teleport",destination,Quaternion.identity,float.NaN,true));
            for(int i=0;i<3;i++)
            {
                Assert.IsTrue((bool)Call(host,"Teleport",destination+Vector3.right*i*3,Quaternion.Euler(20,75,0),1f,false));
                Assert.That(Vector3.Distance(character.transform.position,destination+Vector3.right*i*3+Vector3.up),Is.LessThan(.001));
                Assert.That(Mathf.DeltaAngle(75,character.transform.eulerAngles.y),Is.EqualTo(0).Within(.01));
            }
            Assert.IsFalse(Get<bool>(session,"CanCopy"));
            Assert.IsTrue(Get<bool>(session,"DeveloperSession"));
            Assert.Throws<TargetInvocationException>(()=>Call(session,"NewGame","must not save",null,false,null));
            var motor=Get<object>(host,"Motor");
            var sling=(Behaviour)character.GetComponent(T("AirflowPrototype.AirSlingController"));bool wasSling=sling.enabled;
            Assert.IsTrue((bool)Call(host,"SetFlight",true,false));Assert.IsFalse(sling.enabled);Assert.IsTrue(character.enabled);
            var start=character.transform.position;for(int i=0;i<5;i++)yield return null;
            Assert.That(Vector3.Distance(start,character.transform.position),Is.LessThan(.001),"normal gravity must not fight flight");
            using(WindrunnerInputHost.Active.Input.BlockGameplay())
            {
                Assert.IsFalse((bool)Call(host,"Teleport",destination,Quaternion.identity,1f,false));
                for(int i=0;i<3;i++)yield return null;
                Assert.That(Vector3.Distance(start,character.transform.position),Is.LessThan(.001));
            }
            wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Disposable developer collision fixture";
            wall.transform.position=start+Vector3.forward*3+Vector3.up;wall.transform.localScale=new Vector3(10,10,1);Physics.SyncTransforms();
            var phase=Enum.Parse(T("AirflowPrototype.PlayerMovementPhase"),"DeveloperFlight");
            Call(motor,"ApplyDisplacement",Vector3.forward*3,phase);
            Assert.Less(character.transform.position.z,start.z+3,"collision-enabled flight stops at obstacle");
            Assert.IsTrue((bool)Call(host,"SetFlight",true,true));Assert.IsFalse(character.enabled);
            Assert.IsTrue((bool)Call(host,"Teleport",wall.transform.position,Quaternion.identity,0f,true));
            Assert.IsFalse((bool)Call(host,"SetFlight",false,false),"cannot restore collision inside wall");
            Assert.IsTrue((bool)Call(host,"ReturnToSafePosition"));Assert.IsTrue(character.enabled);Assert.AreEqual(wasSling,sling.enabled);
            Assert.IsNull(motor.GetType().GetProperty("DeveloperStep").GetValue(motor));
            Call(host,"SetGodMode",true);Call(host,"SetUnlimitedReserve",true);
            Call(host,"SetUnlimitedAirPower",false);
            var daggerPlayer=session.GetType().GetField("daggers").GetValue(session);
            Assert.IsTrue(Get<bool>(Get<object>(daggerPlayer,"Equipment"),"DeveloperUnlimitedReserve"));
            Call(host,"SetGodMode",true);Call(host,"SetFlight",true,true);
            ((Behaviour)host).enabled=false;
            Assert.IsTrue(character.enabled);Assert.AreEqual(wasSling,sling.enabled);
            Assert.IsFalse(Get<bool>(Get<object>(host,"Power"),"DeveloperUnlimited"));
            Assert.IsNull(motor.GetType().GetProperty("DeveloperStep").GetValue(motor));
        }
        [UnityTest] public IEnumerator SceneCameraCaptureIsOneShotAndFlightUsesProductionInput()
        {
            var bootstrap=Type.GetType("Windrunner.Developer.Editor.DeveloperTravelBootstrap, Assembly-CSharp-Editor",true);
            var capture=bootstrap.GetMethod("Capture",BindingFlags.Static|BindingFlags.NonPublic);
            var loaded=bootstrap.GetMethod("Loaded",BindingFlags.Static|BindingFlags.NonPublic);
            var cameraObject=new GameObject("Disposable Scene View camera pose");var camera=cameraObject.AddComponent<Camera>();camera.enabled=false;
            var prior=InputSystem.settings;var originalFlags=prior.hideFlags;prior.hideFlags=HideFlags.DontSave;var settings=Object.Instantiate(prior);settings.hideFlags=HideFlags.DontSave;
            settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings=settings;
            var keys=InputSystem.AddDevice<Keyboard>();
            float oldOffset=EditorPrefs.GetFloat("Windrunner.DeveloperTravel.Offset",1);bool hadOffset=EditorPrefs.HasKey("Windrunner.DeveloperTravel.Offset");
            try
            {
                Assert.IsTrue((bool)Call(host,"SetFlight",true,false));
                camera.transform.SetPositionAndRotation(new Vector3(10000,300,10000),Quaternion.Euler(15,60,0));
                EditorPrefs.SetFloat("Windrunner.DeveloperTravel.Offset",2);
                capture.Invoke(null,new object[]{camera,World});loaded.Invoke(null,new object[]{session.gameObject.scene,LoadSceneMode.Single});
                for(int i=0;i<10;i++)yield return null;
                Assert.That(Vector3.Distance(camera.transform.position+Vector3.up*2,character.transform.position),Is.LessThan(.01));
                Assert.That(Mathf.DeltaAngle(60,character.transform.eulerAngles.y),Is.EqualTo(0).Within(.01));
                Assert.IsEmpty(SessionState.GetString("Windrunner.DeveloperTravel.Pending",""));
                var start=character.transform.position;
                InputSystem.QueueStateEvent(keys,new KeyboardState(Key.W,Key.Space,Key.LeftShift));
                for(int i=0;i<15;i++)yield return null;
                Assert.Greater(Vector3.Distance(start,character.transform.position),.05f);
                Assert.Greater(character.transform.position.y,start.y);
                InputSystem.QueueStateEvent(keys,new KeyboardState());yield return null;
                Call(host,"SetFlight",false,false);
                InputSystem.QueueStateEvent(keys,new KeyboardState(Key.F11));yield return null;yield return null;
                Assert.IsTrue(Get<bool>(host,"Flying"));
                InputSystem.QueueStateEvent(keys,new KeyboardState());yield return null;
                InputSystem.QueueStateEvent(keys,new KeyboardState(Key.F11));yield return null;yield return null;
                Assert.IsFalse(Get<bool>(host,"Flying"));
                LogAssert.Expect(LogType.Warning,"No Scene View camera: normal spawn will be used.");
                capture.Invoke(null,new object[]{null,World});Assert.IsEmpty(SessionState.GetString("Windrunner.DeveloperTravel.Pending",""));
            }
            finally
            {
                if(hadOffset)EditorPrefs.SetFloat("Windrunner.DeveloperTravel.Offset",oldOffset);else EditorPrefs.DeleteKey("Windrunner.DeveloperTravel.Offset");
                SessionState.EraseString("Windrunner.DeveloperTravel.Pending");InputSystem.RemoveDevice(keys);InputSystem.settings=prior;prior.hideFlags=originalFlags;Object.Destroy(settings);Object.Destroy(cameraObject);
            }
        }
        [UnityTest] public IEnumerator LoadingDisposableSlotDropsDeveloperBalancesAndBlocksSpawnOverride()
        {
            testDirectory=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"Windrunner-DeveloperTravel-"+Guid.NewGuid().ToString("N"));
            Call(session,"UseTestDirectory",testDirectory);
            var slots=Get<Windrunner.Production.Progression.PlaythroughSlots>(session,"Slots");
            var saved=slots.Create("Disposable developer isolation",world:Windrunner.Production.Progression.PlaythroughSlots.Zone01);
            var progression=Get<Windrunner.Production.Progression.ProgressionService>(session,"Progression");
            progression.SetDaggerReserve("farseer",13);
            Assert.IsTrue((bool)Call(host,"SetGodMode",true));Assert.IsTrue((bool)Call(host,"SetUnlimitedReserve",true));
            Assert.IsTrue((bool)Call(host,"SetFlight",true,true));
            Assert.IsFalse(Get<bool>(session,"CanCopy"));
            var bootstrap=Type.GetType("Windrunner.Developer.Editor.DeveloperTravelBootstrap, Assembly-CSharp-Editor",true);
            var pose=new GameObject("Disposable saved-route camera");var camera=pose.AddComponent<Camera>();camera.enabled=false;pose.transform.position=new Vector3(10000,300,10000);
            bootstrap.GetMethod("Capture",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{camera,World});
            Object.Destroy(pose);
            LogAssert.Expect(LogType.Warning,"Scene View override skipped: missing player, changed startup route or saved playthrough. Normal spawn retained.");
            var old=session;Call(session,"Load",saved.slotId);
            for(int i=0;i<600 && old;i++)yield return null;
            Assert.IsTrue(old==null);for(int i=0;i<10;i++)yield return null;
            session=(Component)Object.FindAnyObjectByType(T("Windrunner.Frontend.PlayerSession"));
            Assert.AreEqual(saved.slotId,Get<string>(session,"SlotId"));Assert.IsFalse(Get<bool>(session,"DeveloperSession"));
            host=session.GetComponent(T("Windrunner.Developer.DeveloperTravelHost"));Assert.IsNotNull(host);Assert.IsFalse(Get<bool>(host,"Allowed"));
            Assert.IsFalse(Get<bool>(Get<object>(host,"Power"),"DeveloperUnlimited"));Assert.IsFalse(Get<bool>(host,"Flying"));
            Assert.Zero(Get<Windrunner.Production.Progression.ProgressionService>(session,"Progression").StoredDaggerReserve("farseer"));
            Assert.IsFalse((bool)Call(host,"SetGodMode",true));
            character=(CharacterController)session.GetType().GetField("character").GetValue(session);
            Assert.Less(character.transform.position.magnitude,10000,"saved route retained production spawn");
        }

        [UnityTest] public IEnumerator PersistentSessionRefusesAllOverridesAndReloadClearsTemporaryState()
        {
            var slot=session.GetType().GetProperty("SlotId");slot.SetValue(session,"disposable-policy-fixture");
            try
            {
                Assert.IsFalse(Get<bool>(host,"Allowed"));Assert.IsFalse((bool)Call(host,"SetGodMode",true));
                Assert.IsFalse((bool)Call(host,"SetUnlimitedReserve",true));Assert.IsFalse((bool)Call(host,"SetFlight",true,true));
                Assert.IsFalse((bool)Call(host,"Teleport",Vector3.up*100,Quaternion.identity,1f,false));
            }
            finally{slot.SetValue(session,null);}
            Assert.IsTrue((bool)Call(host,"SetGodMode",true));
            var old=host;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(World,new LoadSceneParameters(LoadSceneMode.Single));
            for(int i=0;i<5;i++)yield return null;
            Assert.IsTrue(old==null);
            session=(Component)Object.FindAnyObjectByType(T("Windrunner.Frontend.PlayerSession"));
            Assert.IsFalse(Get<bool>(session,"DeveloperSession"));
            character=(CharacterController)session.GetType().GetField("character").GetValue(session);
            Assert.IsFalse(Get<bool>(character.GetComponent(T("AirflowPrototype.AirPower")),"DeveloperUnlimited"));
            host=session.GetComponent(T("Windrunner.Developer.DeveloperTravelHost"));
        }
    }
}
#endif
