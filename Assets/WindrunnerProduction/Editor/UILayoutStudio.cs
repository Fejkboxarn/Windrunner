using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Windrunner.Production.Editor
{
    public sealed class UILayoutStudio:EditorWindow
    {
        [SerializeField] UILayoutProfile profile,draft;
        [SerializeField] UIArtScreen screen=UIArtScreen.Hud;
        [SerializeField] string selected="tracker";
        [SerializeField] string retainedDraft;
        [SerializeField] int resolution=2;
        Vector2 pan,propertiesScroll;float zoom=1;bool snap=true,dragging,resizing,live,wasPaused;Vector2 lastMouse;
        UILayoutEntry clipboard;
        public readonly System.Collections.Generic.Dictionary<string,Rect> PreviewBounds=new();
        static readonly Vector2[] Resolutions={new Vector2(1280,720),new Vector2(1600,900),new Vector2(1920,1080),new Vector2(2560,1440),new Vector2(1920,1200),new Vector2(3440,1440)};
        static readonly string[] ResolutionNames={"1280 × 720","1600 × 900","1920 × 1080","2560 × 1440","1920 × 1200 (16:10)","3440 × 1440 (21:9)"};
        [MenuItem("Tools/Windrunner/UI Layout Studio")]
        public static void Open(){var w=GetWindow<UILayoutStudio>();w.titleContent=new GUIContent("UI Layout Studio");w.minSize=new Vector2(1000,600);}
        public static UILayoutProfile PrepareProfile()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Exit Play Mode before saving layout assets.");
            const string path="Assets/WindrunnerProduction/Runtime/Resources/UILayoutProfile.asset";
            var theme=WindrunnerUITheme.Current;
            if(theme.layout)return theme.layout;
            var p=AssetDatabase.LoadAssetAtPath<UILayoutProfile>(path);
            if(!p){p=CreateInstance<UILayoutProfile>();AssetDatabase.CreateAsset(p,path);}
            Undo.RecordObject(theme,"Assign UI layout profile");theme.layout=p;EditorUtility.SetDirty(theme);AssetDatabase.SaveAssetIfDirty(theme);return p;
        }
        void OnEnable(){titleContent=new GUIContent("UI Layout Studio");Undo.undoRedoPerformed+=Refresh;EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=ModeChanged; if(!draft){var retained=retainedDraft;LoadDraft();if(!string.IsNullOrEmpty(retained))JsonUtility.FromJsonOverwrite(retained,draft);}}
        void OnDisable(){if(draft)retainedDraft=JsonUtility.ToJson(draft);EndLive();Undo.undoRedoPerformed-=Refresh;EditorApplication.update-=Tick;EditorApplication.playModeStateChanged-=ModeChanged;if(draft)DestroyImmediate(draft);}
        void ModeChanged(PlayModeStateChange state){if(state==PlayModeStateChange.ExitingPlayMode)EndLive();}
        void Tick(){if(live){UILayoutRectBinding.RefreshAll();UnityEditorInternal.InternalEditorUtility.RepaintAllViews();} }
        void Refresh(){Repaint();}
        void LoadDraft()
        {
            EndLive();if(draft)DestroyImmediate(draft);profile=profile?profile:WindrunnerUITheme.Current.layout;
            draft=profile?Instantiate(profile):CreateInstance<UILayoutProfile>();draft.name="Unsaved layout draft";draft.hideFlags=HideFlags.HideAndDontSave;hasUnsavedChanges=false;retainedDraft=null;
        }
        bool Dirty=>JsonUtility.ToJson(draft)!=(profile?JsonUtility.ToJson(profile):"{\"entries\":[],\"safeMargin\":0.0}");
        public override void SaveChanges(){SaveDraft();if(!Application.isPlaying)base.SaveChanges();}
        public override void DiscardChanges(){LoadDraft();base.DiscardChanges();}
        public void SaveDraft()
        {
            if(Application.isPlaying){ShowNotification(new GUIContent("Exit Play Mode before committing the retained draft."));return;}
            if(!profile)profile=PrepareProfile();Undo.RecordObject(profile,"Save UI layout");EditorUtility.CopySerialized(draft,profile);profile.hideFlags=HideFlags.None;profile.name="UILayoutProfile";EditorUtility.SetDirty(profile);AssetDatabase.SaveAssetIfDirty(profile);hasUnsavedChanges=false;
        }
        void EndLive(){if(!live)return;UILayoutRuntime.Preview=null;UILayoutRectBinding.RefreshAll();live=false;if(EditorApplication.isPlaying)EditorApplication.isPaused=wasPaused;}
        void BeginLive(){if(!Application.isPlaying)return;wasPaused=EditorApplication.isPaused;EditorApplication.isPaused=true;UILayoutRuntime.Preview=draft;live=true;}
        public UILayoutProfile Draft=>draft;
        public void SetEntry(UILayoutEntry e){Undo.RecordObject(draft,"Edit UI layout draft");draft.entries.RemoveAll(x=>x!=null&&x.screen==e.screen&&x.id==e.id);draft.entries.Add(e);hasUnsavedChanges=true;Repaint();}
        void OnGUI()
        {
            if(!draft)LoadDraft();
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label(live?"PAUSED GAMEPLAY • TEMPORARY DRAFT":"EDITOR GEOMETRY PREVIEW • UNSAVED DRAFT",GUILayout.Width(360));
                using(new EditorGUI.DisabledScope(Application.isPlaying)){if(GUILayout.Button("Save layout",EditorStyles.toolbarButton))SaveDraft();}
                if(GUILayout.Button("Revert",EditorStyles.toolbarButton))LoadDraft();
                if(GUILayout.Button("Undo",EditorStyles.toolbarButton))Undo.PerformUndo();if(GUILayout.Button("Redo",EditorStyles.toolbarButton))Undo.PerformRedo();
                using(new EditorGUI.DisabledScope(!Application.isPlaying)){bool value=GUILayout.Toggle(live,"Paused gameplay preview",EditorStyles.toolbarButton);if(value!=live){if(value)BeginLive();else EndLive();}}
            }
            hasUnsavedChanges=Dirty;saveChangesMessage="Save the UI layout draft before closing? Production assets are only written by Save layout outside Play Mode.";
            using(new EditorGUILayout.HorizontalScope())
            {
                using(new EditorGUILayout.VerticalScope(GUILayout.Width(180)))
                {
                    GUILayout.Label("Screens / groups",EditorStyles.boldLabel);
                    foreach(var s in UILayoutCatalog.Screens)if(GUILayout.Toggle(screen==s,s.ToString(),"Button")){if(screen!=s){screen=s;selected=UILayoutCatalog.Elements(s)[0].id;}}
                    GUILayout.Space(16);foreach(var e in UILayoutCatalog.Elements(screen))if(GUILayout.Toggle(selected==e.id,e.label,"Button"))selected=e.id;
                    GUILayout.FlexibleSpace();if(GUILayout.Button("Reset screen")){Undo.RecordObject(draft,"Reset screen layout");draft.entries.RemoveAll(e=>e.screen==screen);}
                    int preset=EditorGUILayout.Popup("Preset",0,new[]{"Choose…","Production defaults","Compact traversal","Prominent objectives","Resources first"});
                    if(preset>0){Undo.RecordObject(draft,"Layout preset");UILayoutCatalog.Preset(draft,preset-1);}
                    EditorGUILayout.HelpBox("Targeting and world Wayfinder are deliberately excluded.",MessageType.Info);
                }
                using(new EditorGUILayout.VerticalScope())
                {
                    resolution=EditorGUILayout.Popup("Preview resolution",resolution,ResolutionNames);
                    EditorGUI.BeginChangeCheck();float margin=EditorGUILayout.Slider("Safe inset (logical units)",draft.safeMargin,0,80);if(EditorGUI.EndChangeCheck()){Undo.RecordObject(draft,"Edit safe inset");draft.safeMargin=margin;}snap=EditorGUILayout.ToggleLeft("Snap to 8-unit grid / center guides",snap);
                    EditorGUILayout.HelpBox("Geometry preview uses production layout rules, not a mock gameplay rendering. Journal columns flow inside their panel; drag their resize handles for width only. Use paused gameplay preview + Game View for actual text/art and hitboxes.",MessageType.Info);
                    var area=GUILayoutUtility.GetRect(300,300,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));DrawCanvas(area);
                    GUILayout.Label("Drag group • lower-right handle resizes • middle mouse pans • wheel zooms. Changes stay in draft.");
                    if(GUILayout.Button("Open actual Game View (Play Mode required for content)"))GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));
                }
                using(new EditorGUILayout.VerticalScope(GUILayout.Width(280))){propertiesScroll=EditorGUILayout.BeginScrollView(propertiesScroll);Properties();EditorGUILayout.EndScrollView();}
            }
        }
        Rect Viewport=>UILayoutRuntime.Viewport(Resolutions[resolution],new Rect(Vector2.zero,Resolutions[resolution]));
        void DrawCanvas(Rect area)
        {
            GUI.Box(area,GUIContent.none);PreviewBounds.Clear();var view=Viewport;float scale=Mathf.Min((area.width-28)/view.width,(area.height-28)/view.height)*zoom;var origin=area.center-view.size*scale*.5f+pan;
            Rect Map(Rect r)=>new Rect(origin+(r.position-view.position)*scale,r.size*scale);
            var safe=Map(new Rect(view.x+draft.safeMargin,view.y+draft.safeMargin,view.width-2*draft.safeMargin,view.height-2*draft.safeMargin));EditorGUI.DrawRect(safe,new Color(.06f,.09f,.12f));Handles.BeginGUI();Handles.color=Color.gray;Handles.DrawWireCube(safe.center,safe.size);Handles.color=new Color(.2f,.5f,.5f);Handles.DrawLine(new Vector3(safe.center.x,safe.y),new Vector3(safe.center.x,safe.yMax));Handles.DrawLine(new Vector3(safe.x,safe.center.y),new Vector3(safe.xMax,safe.center.y));Handles.EndGUI();
            var ev=Event.current;var defs=UILayoutCatalog.Elements(screen);
            foreach(var def in defs)
            {
                var entry=draft.Find(screen,def.id);var r=entry==null?def.rect:UILayoutRuntime.Effective(entry,view,draft.safeMargin);
                if(def.column){var panel=draft.Find(screen,"panel");var pr=panel==null?new Rect(32,24,1216,660):UILayoutRuntime.Effective(panel,view,draft.safeMargin);float nav=draft.Find(screen,"navigationColumn")?.size.x??300;float gap=panel?.spacing??24;r=new Rect(pr.x+18+(def.id=="detailsColumn"?nav+gap:0),pr.y+111,r.width,Mathf.Max(80,pr.height-140));}
                var box=Map(r);PreviewBounds[def.id]=box;var color=selected==def.id?new Color(.15f,.65f,.7f,.65f):new Color(.18f,.3f,.4f,.6f);EditorGUI.DrawRect(box,color);GUI.Label(box,def.label+(entry?.visible==false?" (hidden)":""),EditorStyles.whiteLabel);
                var handle=new Rect(box.xMax-9,box.yMax-9,9,9);EditorGUI.DrawRect(handle,Color.white);
                if(entry!=null){var anchor=origin+(Vector2.Scale(view.size,entry.anchor))*scale;EditorGUI.DrawRect(new Rect(anchor-Vector2.one*3,Vector2.one*6),Color.yellow);}
                if(ev.type==EventType.MouseDown&&ev.button==0&&box.Contains(ev.mousePosition)&&area.Contains(ev.mousePosition)){selected=def.id;dragging=true;resizing=handle.Contains(ev.mousePosition);lastMouse=ev.mousePosition;Undo.RecordObject(draft,"Drag UI layout");GUIUtility.hotControl=GUIUtility.GetControlID(FocusType.Passive);ev.Use();}
            }
            if(ev.type==EventType.ScrollWheel&&area.Contains(ev.mousePosition)){zoom=Mathf.Clamp(zoom-ev.delta.y*.04f,.25f,3);ev.Use();}
            if(ev.type==EventType.MouseDrag&&ev.button==2&&area.Contains(ev.mousePosition)){pan+=ev.delta;ev.Use();}
            if(dragging&&ev.type==EventType.MouseDrag)
            {
                var def=UILayoutCatalog.Find(screen,selected);var e=draft.Find(screen,selected);if(e==null){e=UILayoutCatalog.Default(screen,def);draft.entries.Add(e);}
                var delta=(ev.mousePosition-lastMouse)/scale;lastMouse=ev.mousePosition;
                if(resizing){float aspect=e.size.x/Mathf.Max(1,e.size.y);e.size+=delta;if(e.lockAspect)e.size.y=e.size.x/aspect;if(def.column)e.size.y=def.rect.height;}
                else if(!def.column)e.offset+=delta;
                hasUnsavedChanges=true;ev.Use();Repaint();
            }
            if(dragging&&ev.type==EventType.MouseUp){var e=draft.Find(screen,selected);if(e!=null&&snap){e.offset=new Vector2(Mathf.Round(e.offset.x/8)*8,Mathf.Round(e.offset.y/8)*8);e.size=new Vector2(Mathf.Round(e.size.x/8)*8,Mathf.Round(e.size.y/8)*8);if(!resizing){var r=UILayoutRuntime.Effective(e,view,draft.safeMargin);if(Mathf.Abs(r.center.x-view.center.x)<8)e.offset.x+=view.center.x-r.center.x;if(Mathf.Abs(r.center.y-view.center.y)<8)e.offset.y+=view.center.y-r.center.y;}}dragging=false;GUIUtility.hotControl=0;ev.Use();}
        }
        void Properties()
        {
            var def=UILayoutCatalog.Find(screen,selected);if(def==null)return;var e=(draft.Find(screen,selected)??UILayoutCatalog.Default(screen,def)).Copy();
            GUILayout.Label(def.label,EditorStyles.boldLabel);GUILayout.Label("Stable ID: "+screen+" / "+selected);
            EditorGUI.BeginChangeCheck();
            if(!def.column){int anchor=EditorGUILayout.Popup("Anchor preset",-1,new[]{"Top left","Top center","Top right","Center","Bottom left","Bottom center","Bottom right"});if(anchor>=0)e.anchor=new[]{Vector2.zero,new Vector2(.5f,0),Vector2.right,new Vector2(.5f,.5f),Vector2.up,new Vector2(.5f,1),Vector2.one}[anchor];e.anchor=EditorGUILayout.Vector2Field("Anchor (0–1)",e.anchor);e.pivot=EditorGUILayout.Vector2Field("Pivot (0–1)",e.pivot);e.offset=EditorGUILayout.Vector2Field("Anchor offset",e.offset);}
            e.size=EditorGUILayout.Vector2Field(def.column?"Column width (height flows)":"Size (logical units)",e.size);e.minimum=EditorGUILayout.Vector2Field("Minimum warning",e.minimum);e.maximum=EditorGUILayout.Vector2Field("Maximum warning",e.maximum);e.lockAspect=EditorGUILayout.Toggle("Lock aspect on resize",e.lockAspect);
            if(selected=="navigation"){e.padding=EditorGUILayout.FloatField("Row side padding",e.padding);e.spacing=EditorGUILayout.FloatField("Row spacing",e.spacing);e.alignment=(TextAnchor)EditorGUILayout.EnumPopup("Text alignment",e.alignment);}
            if(screen==UIArtScreen.Journal&&selected=="panel")e.spacing=EditorGUILayout.FloatField("Column spacing",e.spacing);
            if(def.optional)e.visible=EditorGUILayout.Toggle("Visible when gameplay allows",e.visible);
            if(EditorGUI.EndChangeCheck())SetEntry(e);
            if(GUILayout.Button("Reset selected")){Undo.RecordObject(draft,"Reset element");draft.entries.RemoveAll(x=>x.screen==screen&&x.id==selected);}
            if(GUILayout.Button("Copy"))clipboard=e.Copy();using(new EditorGUI.DisabledScope(clipboard==null))if(GUILayout.Button("Paste")){var c=clipboard.Copy();c.id=selected;c.screen=screen;SetEntry(c);}
            EditorGUILayout.Space();GUILayout.Label(hasUnsavedChanges?"Unsaved draft changes":"Matches saved profile",EditorStyles.boldLabel);
            foreach(var warning in UILayoutRuntime.Validate(draft,screen,Viewport))EditorGUILayout.HelpBox(warning,MessageType.Warning);
            if(live)EditorGUILayout.HelpBox("Unity is paused. The real UI uses this draft; no gameplay input/timers advance. Stop preview before resuming. Exit Play Mode, then Save layout to commit.",MessageType.Info);
        }
    }
    [CustomEditor(typeof(UILayoutProfile))]
    sealed class UILayoutProfileEditor:UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            if(GUILayout.Button("Open visual UI Layout Studio"))UILayoutStudio.Open();
            EditorGUILayout.HelpBox("Use the Studio for visual draft editing. Saving is explicit. Persistent profiles are read-only in Play Mode.",MessageType.Info);
            using(new EditorGUI.DisabledScope(Application.isPlaying&&EditorUtility.IsPersistent(target)))DrawDefaultInspector();
        }
    }

}
