using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Windrunner.Production.Tests
{
    public sealed class UIArtAbilityTests
    {
        AbilityExecutionTests fixture;
        UIArtConfiguration config,original;
        ScriptableObject settings;
        Texture2D texture;Sprite sprite;
        static readonly BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        static object Read(object o,string name)=>o.GetType().GetField(name,fields).GetValue(o);
        static Type T(string name)=>Type.GetType("AirflowPrototype."+name+", Assembly-CSharp",true);
        [UnityTearDown] public IEnumerator Cleanup()
        {
            WindrunnerUITheme.Current.artwork=original;
            if(fixture!=null)yield return fixture.Teardown();
            if(config)Object.Destroy(config);if(settings)Object.Destroy(settings);if(sprite)Object.Destroy(sprite);if(texture)Object.Destroy(texture);
        }
        [UnityTest] public IEnumerator UIArtRealCastPreservesPerfectProjectileAndRewardOrder(){yield return Run(false);}
        [UnityTest] public IEnumerator UIArtRealSlingPreservesPerfectTraversalAndLaunchOrder(){yield return Run(true);}
        IEnumerator Run(bool sling)
        {
            original=WindrunnerUITheme.Current.artwork;fixture=new AbilityExecutionTests();yield return fixture.Setup();
            texture=new Texture2D(64,64);
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){float r=new Vector2(x-31.5f,y-31.5f).magnitude;texture.SetPixel(x,y,r>25&&r<29?Color.cyan:Color.clear);}
            texture.Apply();sprite=Sprite.Create(texture,new Rect(0,0,64,64),Vector2.one*.5f);
            config=ScriptableObject.CreateInstance<UIArtConfiguration>();var category=sling?UIArtScreen.AirSling:UIArtScreen.AirCast;
            config.entries=new[]{new UIArtEntry{screen=category,part=UIArtPart.Target,sprite=sprite},new UIArtEntry{screen=category,part=UIArtPart.Charge,sprite=sprite},new UIArtEntry{screen=category,part=UIArtPart.PerfectWindow,sprite=sprite},new UIArtEntry{screen=category,part=UIArtPart.PerfectFlash,sprite=sprite}};
            WindrunnerUITheme.Current.artwork=config;
            var player=(GameObject)Read(fixture,"player");var ability=(Component)Read(fixture,sling?"sling":"caster");var camera=(Camera)Read(fixture,"camera");
            settings=ScriptableObject.CreateInstance(T(sling?"AirSlingTargetUISettings":"AirTargetUISettings"));
            var ui=player.AddComponent(T(sling?"AirSlingTargetChargeUI":"AirTargetChargeUI"));ui.GetType().GetMethod("Configure").Invoke(ui,new object[]{ability,camera,settings});
            string folder=Path.GetFullPath("Logs/UIArt/AbilityCaptures/"+DateTime.UtcNow.Ticks);Directory.CreateDirectory(folder);
            string prefix=sling?"sling":"cast";bool charged=false,perfect=false;
            Action<Component,float> success=(node,value)=>{perfect=true;ScreenCapture.CaptureScreenshot(Path.Combine(folder,prefix+"-perfect.png"));};
            var evt=ability.GetType().GetEvent(sling?"InitialBoostDelivered":"PerfectReleased");var handler=Delegate.CreateDelegate(evt.EventHandlerType,success.Target,success.Method);evt.AddEventHandler(ability,handler);
            try
            {
                var stack=new Stack<IEnumerator>();stack.Push(sling?fixture.SlingPerfectInputChargeCurveImpactLaunchPreservesEventOrder():fixture.CastPerfectReleaseProjectileAndRewardPreserveOrder());
                while(stack.Count>0)
                {
                    var iterator=stack.Peek();if(!iterator.MoveNext()){stack.Pop();continue;}
                    if(iterator.Current is IEnumerator nested){stack.Push(nested);continue;}
                    yield return iterator.Current;
                    if(!charged && (bool)ability.GetType().GetProperty("IsCharging").GetValue(ability))
                    {charged=true;ScreenCapture.CaptureScreenshot(Path.Combine(folder,prefix+"-charging.png"));}
                }
                for(int i=0;i<10;i++)yield return null;
                Assert.IsTrue(charged);Assert.IsTrue(perfect);
                Assert.IsTrue(File.Exists(Path.Combine(folder,prefix+"-charging.png")));Assert.IsTrue(File.Exists(Path.Combine(folder,prefix+"-perfect.png")));
                Debug.Log("UI_ART_REAL_ABILITY "+folder+"; "+Screen.width+"x"+Screen.height+"; real input/events, isolated production-component fixture");
            }
            finally{evt.RemoveEventHandler(ability,handler);}
        }
    }
}
