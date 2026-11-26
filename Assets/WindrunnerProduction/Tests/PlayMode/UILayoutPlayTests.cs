#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Windrunner.Production.Unity;
using Windrunner.Production.Progression;
using Object=UnityEngine.Object;
namespace Windrunner.Production.Tests
{
    public sealed partial class MainMenuFlowTests
    {
        static UILayoutEntry Layout(UIArtScreen screen,string id,Rect rect)
        {var e=UILayoutCatalog.Default(screen,UILayoutCatalog.Find(screen,id));e.anchor=e.pivot=Vector2.zero;e.offset=rect.position;e.size=rect.size;return e;}
        [Test] public void UILayoutPausedDraftRestoresWithoutSaving()
        {
            var type=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("Windrunner.Production.Editor.UILayoutStudio")).First(t=>t!=null);
            var window=(UnityEditor.EditorWindow)ScriptableObject.CreateInstance(type);window.Show();var saved=JsonUtility.ToJson(WindrunnerUITheme.Current.layout);bool paused=UnityEditor.EditorApplication.isPaused;
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            try
            {
                var draft=(UILayoutProfile)type.GetProperty("Draft").GetValue(window);draft.entries.Add(Layout(UIArtScreen.Hud,"bonus",new Rect(800,40,380,320)));
                type.GetMethod("BeginLive",flags).Invoke(window,null);Assert.IsTrue(UnityEditor.EditorApplication.isPaused);Assert.AreSame(draft,UILayoutRuntime.Preview);
                type.GetMethod("SaveDraft").Invoke(window,null);Assert.AreEqual(saved,JsonUtility.ToJson(WindrunnerUITheme.Current.layout),"Play Mode must not save persistent layout.");
                type.GetMethod("EndLive",flags).Invoke(window,null);Assert.IsNull(UILayoutRuntime.Preview);Assert.AreEqual(paused,UnityEditor.EditorApplication.isPaused);
            }
            finally{type.GetMethod("EndLive",flags).Invoke(window,null);window.DiscardChanges();window.Close();Assert.AreEqual(saved,JsonUtility.ToJson(WindrunnerUITheme.Current.layout));}
        }
        [UnityTest] public IEnumerator UILayoutMovedMenuUsesRealRaycastAndRestoresFallback()
        {
            var p=ScriptableObject.CreateInstance<UILayoutProfile>();var theme=WindrunnerUITheme.Current;var art=theme.artwork;var demo=ScriptableObject.CreateInstance<UIArtConfiguration>();var sprite=DemoSprite(out var texture);
            string saved=JsonUtility.ToJson(theme.layout);string dir=Path.Combine(Path.GetTempPath(),"Windrunner-layout-"+Guid.NewGuid().ToString("N"));
            if(ProjectRoot.Active){Object.Destroy(ProjectRoot.Active.gameObject);yield return null;}
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Title,new LoadSceneParameters(LoadSceneMode.Single));yield return null;Call(Session(),"UseTestDirectory",dir);Submit("Settings");Submit("Back");yield return null;
                var choices=Object.FindObjectsByType<ScrollRect>().Single(x=>x.name=="Choices");var rt=(RectTransform)choices.transform;var oldMin=rt.anchorMin;var oldMax=rt.anchorMax;
                p.entries.Add(Layout(UIArtScreen.MainMenu,"navigation",new Rect(680,260,460,380)));UILayoutRuntime.Preview=p;yield return null;yield return null;Canvas.ForceUpdateCanvases();
                var corners=new Vector3[4];rt.GetWorldCorners(corners);var target=UILayoutRuntime.Pixels(UIArtScreen.MainMenu,"navigation",default);Assert.AreEqual(target.xMin,corners[0].x,2);Assert.AreEqual(Screen.height-target.yMax,corners[0].y,2);
                var b=Choice("Settings");var br=(RectTransform)b.transform;var point=RectTransformUtility.WorldToScreenPoint(null,br.TransformPoint(br.rect.center));var pointer=new PointerEventData(EventSystem.current){position=point};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);Assert.IsTrue(hits.Any(h=>h.gameObject==b.gameObject),"Moved hitbox must be raycast at the rendered button.");
                EventSystem.current.SetSelectedGameObject(b.gameObject);Assert.AreSame(b.gameObject,EventSystem.current.currentSelectedGameObject);
                yield return CaptureArt("layout-main-moved");ExecuteEvents.Execute(b.gameObject,pointer,ExecuteEvents.pointerClickHandler);yield return null;Assert.IsNotNull(Choice("Back"));Submit("Back");yield return null;
                demo.entries=new[]{new UIArtEntry{screen=UIArtScreen.Shared,part=UIArtPart.Button,sprite=sprite,sliced=true}};theme.artwork=demo;Submit("Settings");Submit("Back");yield return null;yield return null;
                choices=Object.FindObjectsByType<ScrollRect>().Single(x=>x.name=="Choices");rt=(RectTransform)choices.transform;rt.GetWorldCorners(corners);target=UILayoutRuntime.Pixels(UIArtScreen.MainMenu,"navigation",default);Assert.AreEqual(target.xMin,corners[0].x,2);Assert.AreSame(sprite,Choice("New game").GetComponent<Image>().sprite);
                UILayoutRuntime.Preview=null;yield return null;Assert.AreEqual(oldMin,rt.anchorMin);Assert.AreEqual(oldMax,rt.anchorMax);Assert.AreEqual(saved,JsonUtility.ToJson(theme.layout));
            }
            finally{UILayoutRuntime.Preview=null;theme.artwork=art;Object.Destroy(demo);Object.Destroy(sprite);Object.Destroy(texture);Object.Destroy(p);if(ProjectRoot.Active)Object.Destroy(ProjectRoot.Active.gameObject);}
        }
        [UnityTest] public IEnumerator UILayoutWorldArtworkMenusAndFourQuestFlow()
        {
            var p=ScriptableObject.CreateInstance<UILayoutProfile>();var saved=JsonUtility.ToJson(WindrunnerUITheme.Current.layout);
            p.entries.Add(Layout(UIArtScreen.Hud,"tracker",new Rect(30,32,360,230)));
            p.entries.Add(Layout(UIArtScreen.Hud,"bonus",new Rect(900,32,350,330)));
            p.entries.Add(Layout(UIArtScreen.Hud,"airpower",new Rect(32,650,420,28)));
            p.entries.Add(Layout(UIArtScreen.Hud,"reserve",new Rect(32,620,280,20)));
            p.entries.Add(Layout(UIArtScreen.Journal,"navigationColumn",new Rect(50,135,280,520)));
            p.entries.Add(Layout(UIArtScreen.Journal,"detailsColumn",new Rect(354,135,540,520)));
            p.entries.Add(Layout(UIArtScreen.Arsenal,"navigation",new Rect(32,150,320,480)));
            try{UILayoutRuntime.Preview=p;yield return UIArtJournalAndWayfinderPreserveFourStoriesAndBonuses();Assert.AreEqual(saved,JsonUtility.ToJson(WindrunnerUITheme.Current.layout));}
            finally{UILayoutRuntime.Preview=null;Object.Destroy(p);}
        }
        [UnityTest] public IEnumerator UILayoutBonusLongObjectivesStayInScrollableContainer()
        {
            var p=ScriptableObject.CreateInstance<UILayoutProfile>();ProgressionCatalog cloned=null;BonusObjectiveHud hud=null;ProgressionCatalog original=null;
            if(ProjectRoot.Active){Object.Destroy(ProjectRoot.Active.gameObject);yield return null;}
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(World,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
                hud=Object.FindAnyObjectByType<BonusObjectiveHud>();var region=hud.regions.First(r=>r&&r.questId=="zone01-bonus-hunt");Place(hud.actor,region.transform.position);region.Sample();yield return null;Assert.IsTrue(hud.Visible);
                p.entries.Add(Layout(UIArtScreen.Hud,"bonus",new Rect(850,36,360,260)));UILayoutRuntime.Preview=p;
                var before=BonusObjectiveHud.ScreenRect;Assert.AreEqual(360,before.width);yield return CaptureArt("layout-bonus-short");
                original=hud.catalog;cloned=Object.Instantiate(original);cloned.definitions=JsonUtility.FromJson<ProgressionDefinitions>(JsonUtility.ToJson(original.definitions));hud.catalog=cloned;
                var quest=cloned.definitions.quests.Find(q=>q.id==hud.DisplayedQuestId);
                for(int i=0;i<10;i++)quest.groups[0].objectives.Add(new ObjectiveDefinition{id="visual-only-"+i,description="Disposable long objective row "+i+": this extended description exercises wrapping and scrolling without changing production quest data or rewards.",count=12});
                yield return null;yield return CaptureArt("layout-bonus-long");Assert.IsTrue(hud.Visible);Assert.AreEqual(UILayoutRuntime.Resolve(UIArtScreen.Hud,"bonus",default),BonusObjectiveHud.ScreenRect);Assert.AreEqual(before.size,BonusObjectiveHud.ScreenRect.size);
                typeof(BonusObjectiveHud).GetField("contentScroll",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(hud,new Vector2(0,900));yield return CaptureArt("layout-bonus-scrolled");
            }
            finally{UILayoutRuntime.Preview=null;if(hud&&original)hud.catalog=original;if(cloned)Object.Destroy(cloned);Object.Destroy(p);if(ProjectRoot.Active)Object.Destroy(ProjectRoot.Active.gameObject);}
        }
    }
}
#endif
