#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEditor;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Windrunner.Production.Unity;
using Object=UnityEngine.Object;
namespace Windrunner.Production.Tests
{
    public sealed partial class MainMenuFlowTests
    {
        sealed class ArtCaptureSize : IDisposable
        {
            readonly EditorWindow view;readonly PropertyInfo selected;readonly object group;readonly int before,index;
            public ArtCaptureSize(int width)
            {
                var assembly=typeof(UnityEditor.Editor).Assembly;var viewType=assembly.GetType("UnityEditor.GameView");
                view=EditorWindow.GetWindow(viewType);selected=viewType.GetProperty("selectedSizeIndex",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);before=(int)selected.GetValue(view);
                var sizesType=assembly.GetType("UnityEditor.GameViewSizes");var sizes=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
                group=sizesType.GetMethod("GetGroup").Invoke(sizes,new object[]{GameViewSizeGroupType.Standalone});
                index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null);
                var sizeType=assembly.GetType("UnityEditor.GameViewSize");var enumType=assembly.GetType("UnityEditor.GameViewSizeType");
                var size=Activator.CreateInstance(sizeType,Enum.Parse(enumType,"FixedResolution"),width,width*9/16,"UI artwork disposable capture");
                group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});selected.SetValue(view,index);view.Repaint();
            }
            public void Dispose(){selected.SetValue(view,before);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
        static readonly string ArtCaptureFolder="Logs/UIArt/Captures/"+DateTime.UtcNow.Ticks;
        static IEnumerator CaptureArt(string name)
        {
            string folder=Path.GetFullPath(ArtCaptureFolder);Directory.CreateDirectory(folder);
            foreach(int width in new[]{1280,1920,2560})using(var size=new ArtCaptureSize(width))
            {
                for(int i=0;i<10;i++)yield return null;
                Assert.AreEqual(width,Screen.width);Assert.AreEqual(width*9/16,Screen.height);
                string path=Path.Combine(folder,name+"-"+width+".png");ScreenCapture.CaptureScreenshot(path);
                for(int i=0;i<60&&!File.Exists(path);i++)yield return null;
                Assert.IsTrue(File.Exists(path));Debug.Log("UI_ART_CAPTURE "+path);
            }
        }
        static Sprite DemoSprite(out Texture2D texture)
        {
            texture=new Texture2D(64,64);texture.name="Disposable artwork demonstration";
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)texture.SetPixel(x,y,(x<5||y<5||x>58||y>58)?new Color(.3f,.9f,.8f,1):new Color(.06f,.12f,.2f,.6f));
            texture.Apply();return Sprite.Create(texture,new Rect(0,0,64,64),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(5,5,5,5));
        }
        [UnityTest] public IEnumerator UIArtMenuReplacementRestoresFallbackAndFocus()
        {
            var theme=WindrunnerUITheme.Current;var original=theme.artwork;
            var config=ScriptableObject.CreateInstance<UIArtConfiguration>();var sprite=DemoSprite(out var texture);
            var pad=InputSystem.AddDevice<Gamepad>();var keyboard=InputSystem.AddDevice<Keyboard>();
            string directory=Path.Combine(Path.GetTempPath(),"Windrunner-art-"+Guid.NewGuid().ToString("N"));
            if(ProjectRoot.Active){Object.Destroy(ProjectRoot.Active.gameObject);yield return null;}
            try
            {
                theme.artwork=null;
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Title,new LoadSceneParameters(LoadSceneMode.Single));yield return null;
                Call(Session(),"UseTestDirectory",directory);Submit("Settings");Submit("Back");yield return null;
                var initial=Choice("New game").GetComponent<Image>().sprite;
                yield return CaptureArt("menu-placeholder");
                config.entries=new[]{new UIArtEntry{screen=UIArtScreen.MainMenu,part=UIArtPart.Selection,sprite=sprite},new UIArtEntry{screen=UIArtScreen.Shared,part=UIArtPart.Button,state=UIArtState.Focused,sprite=sprite,sliced=true,tint=Color.yellow},new UIArtEntry{screen=UIArtScreen.Shared,part=UIArtPart.Button,state=UIArtState.Disabled,sprite=sprite,sliced=true,tint=Color.gray},new UIArtEntry{screen=UIArtScreen.Shared,part=UIArtPart.Button,sprite=sprite,sliced=true},new UIArtEntry{screen=UIArtScreen.MainMenu,part=UIArtPart.Logo,sprite=sprite},new UIArtEntry{screen=UIArtScreen.MainMenu,part=UIArtPart.Background,sprite=sprite}};
                theme.artwork=config;
                Submit("Settings");Submit("Back");yield return null;yield return null;
                var button=Choice("New game");Assert.AreSame(sprite,button.GetComponent<Image>().sprite);
                Assert.AreEqual(Image.Type.Sliced,button.GetComponent<Image>().type);
                Assert.AreSame(sprite,Object.FindObjectsByType<Image>().Single(i=>i.name=="Presentation logo").sprite);
                EventSystem.current.SetSelectedGameObject(button.gameObject);yield return null;
                Assert.AreSame(button.gameObject,EventSystem.current.currentSelectedGameObject);
                yield return CaptureArt("menu-replacement-focus");
                Assert.AreEqual(Color.yellow,button.GetComponent<Image>().color,"Focused artwork override must be consumed by the selected control.");
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.DpadDown));yield return null;yield return null;
                Assert.AreNotSame(button.gameObject,EventSystem.current.currentSelectedGameObject,"Controller navigation must still move focus with artwork assigned.");
                InputSystem.QueueStateEvent(pad,new GamepadState());yield return null;
                var selected=EventSystem.current.currentSelectedGameObject;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.DownArrow));yield return null;yield return null;
                Assert.AreNotSame(selected,EventSystem.current.currentSelectedGameObject,"Keyboard navigation must still move focus.");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
                Submit("New game");Submit("Back");yield return null;
                theme.artwork=null;Submit("Settings");Submit("Back");yield return null;yield return null;
                Assert.AreSame(initial,Choice("New game").GetComponent<Image>().sprite);
            }
            finally
            {
                theme.artwork=original;InputSystem.RemoveDevice(pad);InputSystem.RemoveDevice(keyboard);Object.Destroy(config);Object.Destroy(sprite);Object.Destroy(texture);
                if(ProjectRoot.Active)Object.Destroy(ProjectRoot.Active.gameObject);
            }
        }
        [UnityTest] public IEnumerator UIArtChargeLayersSelectRealPresentationStatesAndRevert()
        {
            var theme=WindrunnerUITheme.Current;var original=theme.artwork;
            var config=ScriptableObject.CreateInstance<UIArtConfiguration>();var sprite=DemoSprite(out var texture);
            var objects=new System.Collections.Generic.List<Object>();
            try
            {
                theme.artwork=config;
                foreach(bool sling in new[]{false,true})
                {
                    var type=Type.GetType("AirflowPrototype."+(sling?"AirSlingTargetChargeGraphic":"AirTargetChargeGraphic")+", Assembly-CSharp",true);
                    var settingsType=Type.GetType("AirflowPrototype."+(sling?"AirSlingTargetUISettings":"AirTargetUISettings")+", Assembly-CSharp",true);
                    var settings=ScriptableObject.CreateInstance(settingsType);objects.Add(settings);
                    var go=new GameObject("Disposable target art",typeof(RectTransform),typeof(CanvasRenderer));objects.Add(go);
                    var graphic=go.AddComponent(type);type.GetMethod("Configure").Invoke(graphic,new object[]{settings});
                    var category=sling?UIArtScreen.SlingEnemy:UIArtScreen.AirCast;
                    type.GetProperty("ArtCategory").SetValue(graphic,category);
                    config.entries=new[]{new UIArtEntry{screen=category,part=UIArtPart.Target,sprite=sprite},new UIArtEntry{screen=category,part=UIArtPart.Charge,state=UIArtState.Charging,sprite=sprite},new UIArtEntry{screen=category,part=UIArtPart.PerfectFlash,state=UIArtState.Perfect,sprite=sprite}};
                    var set=type.GetMethod("SetState");
                    set.Invoke(graphic,new object[]{.25f,.5f,.1f,true,0f,0f});
                    var charge=go.transform.Find("Artist Charge").GetComponent<Image>();var early=charge.transform.localScale.x;
                    Assert.IsTrue(charge.enabled);Assert.AreSame(sprite,charge.sprite);
                    set.Invoke(graphic,new object[]{.75f,.5f,.1f,true,0f,0f});Assert.Less(charge.transform.localScale.x,early,"Compression follows supplied authoritative progress.");
                    set.Invoke(graphic,new object[]{1f,.5f,.1f,false,0f,.8f});
                    var flash=go.transform.Find("Artist PerfectFlash").GetComponent<Image>();Assert.IsTrue(flash.enabled);Assert.AreEqual(.8f,flash.color.a,.001f);
                    theme.artwork=null;set.Invoke(graphic,new object[]{0f,.5f,.1f,false,0f,0f});
                    Assert.IsTrue(go.GetComponentsInChildren<Image>().All(i=>!i.enabled),"Returning to procedural art hides every replacement layer.");
                    theme.artwork=config;
                }
                yield return null;
            }
            finally{theme.artwork=original;foreach(var o in objects)Object.Destroy(o);Object.Destroy(config);Object.Destroy(sprite);Object.Destroy(texture);}
        }
        [UnityTest] public IEnumerator UIArtResourcesFollowDisplayClockAndRestoreOriginalImage()
        {
            var theme=WindrunnerUITheme.Current;var original=theme.artwork;var config=ScriptableObject.CreateInstance<UIArtConfiguration>();
            var sprite=DemoSprite(out var texture);var go=new GameObject("Disposable animated meter",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            var source=go.GetComponent<Image>();var type=Type.GetType("AirflowPrototype.ResourceArtLayers, Assembly-CSharp",true);var presenter=go.AddComponent(type);
            try
            {
                type.GetMethod("Bind").Invoke(presenter,new object[]{source,UIArtScreen.SecondWind});
                config.entries=new[]{new UIArtEntry{screen=UIArtScreen.AirPower,part=UIArtPart.MeterFill,sprite=sprite,sliced=true},new UIArtEntry{screen=UIArtScreen.SecondWind,part=UIArtPart.Frame,sprite=sprite}};theme.artwork=config;
                source.fillAmount=.25f;yield return null;yield return null;
                Assert.AreEqual(.25f,(float)type.GetProperty("DisplayedFraction").GetValue(presenter),.001f);Assert.IsFalse(source.enabled);
                int count=go.GetComponentsInChildren<Image>(true).Length;
                source.fillAmount=.75f;yield return null;Assert.AreEqual(.75f,(float)type.GetProperty("DisplayedFraction").GetValue(presenter),.001f);
                Assert.AreEqual(count,go.GetComponentsInChildren<Image>(true).Length,"Balance changes must not rebuild the artwork hierarchy.");
                config.entries=new[]{new UIArtEntry{screen=UIArtScreen.SecondWind,part=UIArtPart.Frame,sprite=sprite}};yield return null;Assert.IsTrue(source.enabled,"Frame-only art must retain the original animated meter.");Assert.IsFalse(go.transform.Find("Artist resource layers/Animated fill clip").gameObject.activeSelf);
                theme.artwork=null;yield return null;Assert.IsTrue(source.enabled);Assert.IsFalse(go.transform.Find("Artist resource layers").gameObject.activeSelf);
            }
            finally{theme.artwork=original;Object.Destroy(go);Object.Destroy(config);Object.Destroy(sprite);Object.Destroy(texture);}
        }
        static Sprite DemoFloatingIcon(out Texture2D texture,bool arrow=false)
        {
            texture=new Texture2D(64,64);texture.name="Disposable floating diamond";
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {float d=Mathf.Abs(x-31.5f)+Mathf.Abs(y-31.5f);float a=x-31.5f,b=y-31.5f;bool visible=arrow?((b>2&&b<26&&Mathf.Abs(a)<26-b)||(Mathf.Abs(a)<3&&b>-20&&b<6)):d>20&&d<26;texture.SetPixel(x,y,visible?Color.cyan:Color.clear);}
            texture.Apply();return Sprite.Create(texture,new Rect(0,0,64,64),Vector2.one*.5f);
        }
        [UnityTest] public IEnumerator UIArtJournalAndWayfinderPreserveFourStoriesAndBonuses()
        {
            var theme=WindrunnerUITheme.Current;var original=theme.artwork;var config=ScriptableObject.CreateInstance<UIArtConfiguration>();var sprite=DemoSprite(out var texture);
            var floating=DemoFloatingIcon(out var floatingTexture);var arrow=DemoFloatingIcon(out var arrowTexture,true);
            config.entries=new[]{new UIArtEntry{screen=UIArtScreen.Journal,part=UIArtPart.QuestStatus,sprite=floating},new UIArtEntry{screen=UIArtScreen.Journal,part=UIArtPart.Objective,sprite=floating},new UIArtEntry{screen=UIArtScreen.BonusObjective,part=UIArtPart.Objective,sprite=floating},new UIArtEntry{screen=UIArtScreen.Notification,part=UIArtPart.Panel,sprite=sprite,sliced=true},new UIArtEntry{screen=UIArtScreen.Hud,part=UIArtPart.Frame,sprite=sprite,sliced=true},new UIArtEntry{screen=UIArtScreen.Journal,part=UIArtPart.Scrollbar,sprite=sprite},new UIArtEntry{screen=UIArtScreen.Journal,part=UIArtPart.ScrollbarThumb,sprite=sprite},new UIArtEntry{screen=UIArtScreen.Journal,part=UIArtPart.Panel,sprite=sprite,sliced=true},new UIArtEntry{screen=UIArtScreen.Journal,part=UIArtPart.Button,sprite=sprite,sliced=true},new UIArtEntry{screen=UIArtScreen.Wayfinder,part=UIArtPart.Icon,sprite=floating},new UIArtEntry{screen=UIArtScreen.Wayfinder,part=UIArtPart.Arrow,sprite=arrow},new UIArtEntry{screen=UIArtScreen.BonusObjective,part=UIArtPart.Panel,sprite=sprite,sliced=true},new UIArtEntry{screen=UIArtScreen.AirPower,part=UIArtPart.MeterFill,sprite=sprite,sliced=true}};
            try{theme.artwork=config;uiArtCaptureAllSizes=true;using(new UIArtWorldFixture(World))yield return CinematicZoneFourQuestRenderedIntegration();}
            finally{Object.Destroy(floating);Object.Destroy(floatingTexture);Object.Destroy(arrow);Object.Destroy(arrowTexture);uiArtCaptureAllSizes=false;theme.artwork=original;Object.Destroy(config);Object.Destroy(sprite);Object.Destroy(texture);}
        }
        [UnityTest] public IEnumerator UIArtTargetReplacementPreservesAcquisitionAndModalLifecycle()
        {
            var theme=WindrunnerUITheme.Current;var original=theme.artwork;
            var config=ScriptableObject.CreateInstance<UIArtConfiguration>();var sprite=DemoSprite(out var texture);
            config.entries=new[]{new UIArtEntry{screen=UIArtScreen.AirNode,part=UIArtPart.Target,sprite=sprite},new UIArtEntry{screen=UIArtScreen.AirSling,part=UIArtPart.Target,sprite=sprite},new UIArtEntry{screen=UIArtScreen.SlingEnemy,part=UIArtPart.Target,sprite=sprite}};
            try
            {
                theme.artwork=config;
                var test=AcceptanceLaneReticlesRespectModalOwnershipAcrossReload();
                bool observed=false,captured=false;
                while(test.MoveNext())
                {
                    yield return test.Current;
                    foreach(var image in Object.FindObjectsByType<Image>())if(image.name=="Artist Target")
                    {Assert.AreSame(sprite,image.sprite);Assert.IsFalse(image.raycastTarget);observed=true;
                        var group=image.GetComponentInParent<CanvasGroup>();
                        if(!captured && group && group.alpha>.1f)
                        {
                            captured=true;yield return CaptureArt("air-node-replacement");
                            theme.artwork=null;yield return null;yield return CaptureArt("air-node-placeholder");theme.artwork=config;yield return null;
                        }
                    }
                }
                Assert.IsTrue(observed,"The real production target UI must consume assigned artwork.");
            }
            finally{theme.artwork=original;Object.Destroy(config);Object.Destroy(sprite);Object.Destroy(texture);}
        }
    }
}
#endif
