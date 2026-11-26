using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEngine.TestTools;
using Windrunner.Production.Editor;
namespace Windrunner.Production.Tests
{
    public sealed class UILayoutTests
    {
        [TestCase(1280,720)][TestCase(1600,900)][TestCase(1920,1080)][TestCase(2560,1440)][TestCase(1920,1200)][TestCase(3440,1440)]
        public void AnchorsRetainSafeEdgeDistance(int w,int h)
        {
            var v=UILayoutRuntime.Viewport(new Vector2(w,h),new Rect(20,15,w-40,h-30));
            var e=new UILayoutEntry{anchor=Vector2.one,pivot=Vector2.one,offset=new Vector2(-24,-32),size=new Vector2(300,200)};
            var r=UILayoutRuntime.Effective(e,v,8);Assert.AreEqual(v.xMax-32,r.xMax,.001f);Assert.AreEqual(v.yMax-40,r.yMax,.001f);Assert.AreEqual(new Vector2(300,200),r.size);
        }
        [Test] public void PresetsAndWarningsDoNotRewriteArtOrInvalidDraft()
        {
            var p=ScriptableObject.CreateInstance<UILayoutProfile>();try{
            UILayoutCatalog.Preset(p,2);Assert.AreEqual(2,p.entries.Count);Assert.AreEqual("tracker",p.entries[0].id);
            p.entries[0].offset=new Vector2(-999,-999);var before=JsonUtility.ToJson(p);Assert.IsNotEmpty(UILayoutRuntime.Validate(p,UIArtScreen.Hud,new Rect(0,0,1280,720)));Assert.AreEqual(before,JsonUtility.ToJson(p));
            UILayoutCatalog.Preset(p,0);Assert.IsEmpty(p.entries);
            foreach(var s in UILayoutCatalog.Screens)Assert.IsFalse(s==UIArtScreen.Wayfinder||s==UIArtScreen.AirCast||s==UIArtScreen.AirSling||s==UIArtScreen.SlingEnemy);
            }finally{UnityEngine.Object.DestroyImmediate(p);}
        }
        [UnityTest] public IEnumerator StudioDraftUndoAndMouseDragNeverMutateSavedProfile()
        {
            var saved=WindrunnerUITheme.Current.layout;string original=JsonUtility.ToJson(saved);var w=ScriptableObject.CreateInstance<UILayoutStudio>();
            try{
                w.position=new Rect(40,40,1400,800);w.Show();w.Repaint();yield return null;yield return null;
                Assert.IsTrue(w.PreviewBounds.ContainsKey("tracker"));var rect=w.PreviewBounds["tracker"];var start=rect.center;
                w.SendEvent(new Event{type=EventType.MouseDown,button=0,mousePosition=start});
                w.SendEvent(new Event{type=EventType.MouseDrag,button=0,mousePosition=start+new Vector2(-60,25),delta=new Vector2(-60,25)});
                w.SendEvent(new Event{type=EventType.MouseUp,button=0,mousePosition=start+new Vector2(-60,25)});yield return null;
                Assert.IsNotNull(w.Draft.Find(UIArtScreen.Hud,"tracker"));Assert.AreNotEqual(UILayoutCatalog.Default(UIArtScreen.Hud,UILayoutCatalog.Find(UIArtScreen.Hud,"tracker")).offset,w.Draft.Find(UIArtScreen.Hud,"tracker").offset);
                Assert.AreEqual(original,JsonUtility.ToJson(saved));
                var entry=w.Draft.Find(UIArtScreen.Hud,"tracker").Copy();entry.size=new Vector2(400,340);w.SetEntry(entry);Undo.FlushUndoRecordObjects();yield return null;Undo.PerformUndo();yield return null;
                Assert.AreNotEqual(new Vector2(400,340),w.Draft.Find(UIArtScreen.Hud,"tracker")?.size);
                w.DiscardChanges();Assert.AreEqual(original,JsonUtility.ToJson(saved));Assert.IsNull(w.Draft.Find(UIArtScreen.Hud,"tracker"));
            }finally{w.DiscardChanges();w.Close();}
        }
        [UnityTest] public IEnumerator StudioDraftSurvivesPlayModeDomainReload()
        {
            var w=EditorWindow.GetWindow<UILayoutStudio>();w.DiscardChanges();
            var e=UILayoutCatalog.Default(UIArtScreen.Hud,UILayoutCatalog.Find(UIArtScreen.Hud,"bonus"));e.offset=new Vector2(123,45);w.SetEntry(e);
            yield return new EnterPlayMode();
            w=EditorWindow.GetWindow<UILayoutStudio>();Assert.IsNotNull(w.Draft.Find(UIArtScreen.Hud,"bonus"));Assert.AreEqual(new Vector2(123,45),w.Draft.Find(UIArtScreen.Hud,"bonus").offset);
            yield return new ExitPlayMode();
            w=EditorWindow.GetWindow<UILayoutStudio>();
            try{Assert.AreEqual(new Vector2(123,45),w.Draft.Find(UIArtScreen.Hud,"bonus").offset);Assert.IsEmpty(WindrunnerUITheme.Current.layout.entries);}
            finally{w.DiscardChanges();w.Close();}
        }
        const string Probe="Assets/__UILayoutPersistenceProbe.asset";
        public static void WritePersistenceProbe()
        {
            if(AssetDatabase.LoadAssetAtPath<UILayoutProfile>(Probe))throw new InvalidOperationException("Probe already exists; do not overwrite it.");
            var p=ScriptableObject.CreateInstance<UILayoutProfile>();var e=UILayoutCatalog.Default(UIArtScreen.Hud,UILayoutCatalog.Find(UIArtScreen.Hud,"bonus"));e.anchor=Vector2.right;e.pivot=Vector2.right;e.offset=new Vector2(-32,40);e.size=new Vector2(360,330);p.entries.Add(e);AssetDatabase.CreateAsset(p,Probe);AssetDatabase.SaveAssetIfDirty(p);Debug.Log("LAYOUT_PERSISTENCE_WRITTEN");
        }
        public static void VerifyPersistenceProbe()
        {
            var p=AssetDatabase.LoadAssetAtPath<UILayoutProfile>(Probe);Assert.IsNotNull(p);var e=p.Find(UIArtScreen.Hud,"bonus");Assert.AreEqual(new Vector2(-32,40),e.offset);Assert.AreEqual(new Vector2(360,330),e.size);Assert.AreEqual(Vector2.right,e.anchor);Assert.IsTrue(AssetDatabase.DeleteAsset(Probe));Debug.Log("LAYOUT_PERSISTENCE_VERIFIED_AFTER_EDITOR_RESTART");
        }
    }
}
