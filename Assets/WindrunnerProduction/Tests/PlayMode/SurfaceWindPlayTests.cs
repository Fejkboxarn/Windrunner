#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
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
        public IEnumerator SurfaceWindFollowsGameplayPowerAndCamera()
        {
            if(ProjectRoot.Active){Object.Destroy(ProjectRoot.Active.gameObject);yield return null;}
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Legacy,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            bool capture=Environment.GetEnvironmentVariable("WINDRUNNER_SURFACE_REEL")=="1";
            var settings=InputSystem.settings;
            var oldFlags=settings.hideFlags;
            if(oldFlags==HideFlags.HideAndDontSave)settings.hideFlags=HideFlags.DontSave;
            var test=Object.Instantiate(settings);
            test.hideFlags=HideFlags.DontSave;
            test.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            test.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings=test;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var mouse=InputSystem.AddDevice<Mouse>();
            float previous=Time.captureDeltaTime;
            const string dir="Logs/SurfaceWind/Game";
            try
            {
                if(capture)Directory.CreateDirectory(dir);
                Time.captureDeltaTime=1f/60;
                var lane=Type.GetType("Windrunner.Frontend.TraversalAcceptance, Assembly-CSharp",true);
                var deck=(Component)lane.GetMethod("Install").Invoke(null,new object[]{Session()});
                Prop<Transform>(deck,"Targets").gameObject.SetActive(false);
                WindrunnerInputHost.Active.Input.Actions.RemoveAllBindingOverrides();
                var player=(Component)Object.FindAnyObjectByType(Type.GetType("Windrunner.Daggers.DaggerPlayer, Assembly-CSharp",true));
                var rig=(Animator)player.GetType().GetField("rig").GetValue(player);
                Component OnPlayer(string name)=>player.GetComponent(Type.GetType("AirflowPrototype."+name+", Assembly-CSharp",true));
                var wind=OnPlayer("WindPlayer");
                var caster=OnPlayer("AirCaster");
                var power=OnPlayer("AirPower");
                Call(power,"Refill");
                for(int i=0;i<60;i++)yield return null;
                var flow=Prop<object>(wind,"Flow");
                T Read<T>(string name)=>(T)flow.GetType().GetProperty(name).GetValue(flow);
                var profile=AssetDatabase.LoadMainAssetAtPath("Assets/AirflowPrototype/Editor/SurfaceWind/SurfaceWind.asset");
                Assert.IsNotNull(profile);
                void Apply(Object value)=>flow.GetType().GetMethod("SetSurface").Invoke(flow,new object[]{value});
                var skin=AssetDatabase.LoadMainAssetAtPath("Assets/AirflowPrototype/Runtime/Wind/SurfaceWind/SkinWind.asset");
                Assert.IsNotNull(skin);
                Assert.AreSame(skin,Read<Object>("SurfaceProfile"));
                Assert.AreEqual(3,Read<int>("SurfaceCount"));
                Assert.Zero(Read<int>("Vertices"));
                var main=rig.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name=="Thief_Main");
                var originals=main.sharedMaterials;
                Apply(profile);
                yield return null;
                var cam=Prop<Camera>(caster,"ViewCamera");
                Assert.IsTrue(cam && cam.isActiveAndEnabled);
                var origin=player.transform.position;
                var start=cam.transform.position;
                var marker=Read<float>("SurfaceClock");
                for(int frame=0;frame<144;frame++)
                {
                    if(frame==18)InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
                    if(frame==128)InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                    Assert.AreEqual(Prop<float>(power,"Normalized"),Read<float>("Power"),.005f);
                    Assert.AreEqual(5,Read<int>("SurfaceCount"));
                    Assert.Zero(Read<int>("Particles"));
                    Assert.Zero(Read<int>("Vertices"));
                    if(capture && frame%2==0)SurfaceFrame(cam,dir+"/"+(frame/2).ToString("000")+".png");
                }
                Assert.Greater(Vector3.Distance(origin,player.transform.position),5);
                Assert.Greater(Vector3.Distance(start,cam.transform.position),5);
                Assert.Greater(Read<float>("SurfaceClock"),marker);
                Assert.AreSame(cam,Prop<Camera>(caster,"ViewCamera"));
                CollectionAssert.AreEqual(originals,main.sharedMaterials);
                Call(power,"Spend",Prop<float>(power,"Current"));
                yield return null;
                Assert.Zero(Prop<float>(power,"Current"));
                Assert.Zero(Read<int>("SurfaceCount"));
                Call(power,"Refill");
                yield return null;
                Assert.AreEqual(5,Read<int>("SurfaceCount"));
                flow.GetType().GetMethod("RestoreDefault").Invoke(flow,null);
                yield return null;
                yield return null;
                Assert.AreEqual(3,Read<int>("SurfaceCount"));
                var hairstyle=rig.GetComponent<ThiefAppearance>();
                var priorOutfit=hairstyle.Current;
                foreach(var outfit in new[]{ThiefAppearance.Outfit.HoodUp,ThiefAppearance.Outfit.HoodDown})
                {
                    hairstyle.SetOutfit(outfit);
                    yield return null;
                    var hair=rig.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.enabled && r.name.StartsWith("Surface wind • Thief_Hair"));
                    Assert.IsTrue(hair.name.EndsWith(outfit==ThiefAppearance.Outfit.HoodUp?"Thief_HairForCape":"Thief_Hair"));
                    Assert.AreEqual(3,Read<int>("SurfaceCount"));
                }
                hairstyle.SetOutfit(priorOutfit);
                Assert.Zero(Read<int>("Particles"));
                Assert.Zero(Read<int>("Vertices"));
                var overlay=rig.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name=="Surface wind • Thief_Main");
                Assert.IsTrue(overlay.sharedMaterial.IsKeywordEnabled("_EXPOSED_SKIN"));
                var block=new MaterialPropertyBlock();
                flow.GetType().GetProperty("PreviewLift").SetValue(flow,16f);
                yield return null;
                overlay.GetPropertyBlock(block);
                Assert.AreEqual(.016f*Read<float>("Power"),block.GetVector("_Lift").x,.00001f);
                Call(power,"Spend",Prop<float>(power,"Current"));
                yield return null;
                Assert.Zero(Read<int>("SurfaceCount"));
                Call(power,"Refill");
                yield return null;
                Assert.AreEqual(3,Read<int>("SurfaceCount"));
                Assert.AreSame(cam,Prop<Camera>(caster,"ViewCamera"));
                CollectionAssert.AreEqual(originals,main.sharedMaterials);
                Apply(null);
                yield return null;yield return null;
                Assert.Greater(Read<int>("Vertices"),0);
                Assert.IsFalse(rig.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r=>r.name.StartsWith("Surface wind")));
                CollectionAssert.AreEqual(originals,main.sharedMaterials);
                flow.GetType().GetMethod("RestoreDefault").Invoke(flow,null);
                yield return null;
                Assert.AreSame(skin,Read<Object>("SurfaceProfile"));
                yield return VerifyImpactTrails(deck,player,OnPlayer("AirSlingController"),keyboard,mouse,cam);
                Debug.Log($"SW GAME {cam.name} fov={cam.fieldOfView} character delta={Vector3.Distance(origin,player.transform.position):F2}");
            }
            finally
            {
                Time.captureDeltaTime=previous;
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings=settings;
                settings.hideFlags=oldFlags;
                Object.Destroy(test);
                if(ProjectRoot.Active)Object.Destroy(ProjectRoot.Active.gameObject);
            }
            yield return null;
            var prior=SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Surface wind teardown"));
            yield return SceneManager.UnloadSceneAsync(prior);
        }

        static IEnumerator VerifyImpactTrails(Component deck,Component player,Component sling,Keyboard keys,Mouse mouse,Camera cam)
        {
            var owner=player.GetComponentInChildren(Type.GetType("AirflowPrototype.PlayerHandAirTrails, Assembly-CSharp",true),true);
            Assert.IsNotNull(owner);
            var trails=player.GetComponentsInChildren<TrailRenderer>(true).Where(r=>r.name.EndsWith("Hand Air Trail")).ToArray();
            Assert.AreEqual(2,trails.Length);
            // Non-emitting trails can store many points with entirely degenerate triangles.
            float Area(TrailRenderer trail)
            {
                var baked=new Mesh();
                try
                {
                    trail.BakeMesh(baked,cam,false);
                    var pts=baked.vertices;
                    var idx=baked.triangles;
                    float area=0;
                    for(int k=0;k<idx.Length;k+=3)
                        area+=Vector3.Cross(pts[idx[k+1]]-pts[idx[k]],pts[idx[k+2]]-pts[idx[k]]).magnitude;
                    return area*.5f;
                }
                finally{ Object.Destroy(baked); }
            }
            foreach(var trail in trails)
            {
                Assert.IsFalse(trail.emitting);
                Assert.Zero(Area(trail));
            }
            int impacts=0;
            Action impact=()=>impacts++;
            var started=owner.GetType().GetEvent("SlingImpactTrailsStarted");
            started.AddEventHandler(owner,impact);
            try
            {
                var gear=Gear(player);
                InvokeRule(gear,"Equip",Definition(gear,"carnage"));
                Call(deck,"StageSling",false);
                for(int i=0;i<22;i++)yield return null;
                InputSystem.QueueStateEvent(keys,new KeyboardState(Key.Space));
                yield return null;
                InputSystem.QueueStateEvent(keys,new KeyboardState());
                for(int i=0;i<5;i++)yield return null;
                InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right,true));
                yield return null;yield return null;
                Assert.IsTrue(Prop<bool>(sling,"IsCharging"));
                for(int i=0;i<90 && !Prop<bool>(sling,"IsPerfectWindow");i++)yield return null;
                Assert.IsTrue(Prop<bool>(sling,"IsPerfectWindow"));
                Assert.IsTrue(trails.All(r=>!r.emitting));
                InputSystem.QueueStateEvent(mouse,new MouseState());
                for(int i=0;i<180 && impacts==0;i++)yield return null;
                Assert.AreEqual(1,impacts);
                var ink=AssetDatabase.LoadAssetAtPath<Material>("Assets/AirflowPrototype/Runtime/Wind/HandCurrent.mat");
                Assert.IsTrue(ink && ink.shader.isSupported && ink.GetTexture("_Stroke") && ink.GetTexture("_Eddy"));
                foreach(var trail in trails)
                {
                    Assert.AreSame(ink,trail.sharedMaterial);
                    Assert.IsTrue(trail.emitting);
                    Assert.AreEqual(LineTextureMode.Stretch,trail.textureMode);
                    Assert.AreEqual(.085f,trail.startWidth,.0001f);
                    Assert.AreEqual(1.1f,trail.time,.0001f);
                    Assert.Zero(trail.endColor.a);
                }
                float start=Time.unscaledTime;
                bool painted=false;
                while(trails[0].emitting && Time.unscaledTime-start<2f)
                {
                    yield return null;
                    if(!painted && trails.All(r=>r.positionCount>3))
                        painted=trails.All(r=>Area(r)>0);
                }
                Assert.IsTrue(painted,"Both hands must draw visible geometry after impact.");
                Assert.IsTrue(trails.All(r=>!r.emitting));
                // Emission counts real seconds. Allow the renderer its full scaled lifetime too.
                float stop=Time.unscaledTime;
                yield return new WaitForSeconds(trails[0].time+.15f);
                while(Time.unscaledTime-stop<trails[0].time+.15f)yield return null;
                foreach(var trail in trails)Assert.Zero(Area(trail));
                Assert.AreEqual(1,impacts);
            }
            finally
            {
                started.RemoveEventHandler(owner,impact);
            }
        }

        static void SurfaceFrame(Camera camera,string path)
        {
            // Exclude scene particle renderers for this one camera submission only.
            var effects=Object.FindObjectsByType<ParticleSystemRenderer>().Where(r=>r.enabled).ToArray();
            var old=camera.targetTexture;
            var prior=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(1440,810,24);
            var copy=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try
            {
                foreach(var e in effects)e.enabled=false;
                camera.targetTexture=rt;
                camera.Render();
                RenderTexture.active=rt;
                copy.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                copy.Apply();
                File.WriteAllBytes(path,copy.EncodeToPNG());
            }
            finally
            {
                foreach(var e in effects)if(e)e.enabled=true;
                camera.targetTexture=old;
                RenderTexture.active=prior;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(copy);
            }
        }
    }
}
#endif
