using System;
using System.Collections.Generic;
using UnityEngine;
namespace Windrunner.Production
{
    [Serializable] public sealed class UILayoutEntry
    {
        public UIArtScreen screen; public string id;
        public Vector2 anchor=new Vector2(.5f,.5f),pivot=new Vector2(.5f,.5f),offset,size;
        public Vector2 minimum=new Vector2(40,24),maximum=new Vector2(2400,1400);
        public bool visible=true,lockAspect;
        public float padding=12,spacing=8;
        public TextAnchor alignment=TextAnchor.UpperLeft;
        public UILayoutEntry Copy()=>JsonUtility.FromJson<UILayoutEntry>(JsonUtility.ToJson(this));
    }
    [CreateAssetMenu(menuName="Windrunner/UI Layout Profile")]
    public sealed class UILayoutProfile:ScriptableObject
    {
        public List<UILayoutEntry> entries=new List<UILayoutEntry>();
        [Range(0,80)] public float safeMargin;
        public UILayoutEntry Find(UIArtScreen screen,string id)
        {for(int i=0;i<entries.Count;i++){var e=entries[i];if(e!=null&&e.screen==screen&&e.id==id)return e;}return null;}
    }
    public sealed class UILayoutElement
    {
        public readonly string id,label; public readonly Rect rect; public readonly bool optional,column;
        public UILayoutElement(string id,string label,Rect rect,bool optional=false,bool column=false){this.id=id;this.label=label;this.rect=rect;this.optional=optional;this.column=column;}
    }
    public static class UILayoutCatalog
    {
        public static readonly UIArtScreen[] Screens={UIArtScreen.MainMenu,UIArtScreen.Pause,UIArtScreen.Settings,UIArtScreen.SaveLoad,UIArtScreen.Arsenal,UIArtScreen.Journal,UIArtScreen.Hud};
        public static UILayoutElement[] Elements(UIArtScreen s)
        {
            if(s==UIArtScreen.Hud)return new[]{E("tracker","Active quest tracker",940,32,308,210,true),E("bonus","Bonus objectives",28,170,310,260,true),E("prompt","Interaction / notification",360,520,560,104,true),E("airpower","AirPower",378,668,525,28),E("reserve","Second Wind",472,642,336,18),E("retrieval","Timed retrieval notice",430,22,420,34,true)};
            if(s==UIArtScreen.Journal)return new[]{E("panel","Journal panel",32,24,1216,660),E("navigationColumn","Quest list column",50,135,300,520,false,true),E("detailsColumn","Quest details column",374,135,520,520,false,true)};
            bool home=s==UIArtScreen.MainMenu,slots=s==UIArtScreen.SaveLoad,arsenal=s==UIArtScreen.Arsenal;
            var list=new List<UILayoutElement>{E("heading","Page heading",96,home?237.6f:36,1094.4f,home?43.2f:72),E("navigation","Navigation / hitboxes",96,home?295.2f:151.2f,arsenal?288:slots?800:505.6f,home?338.4f:482.4f),E("details","Details / status",arsenal?908.8f:slots?960:780.8f,216,arsenal?294.4f:slots?243.2f:422.4f,374.4f),E("hints","Input hints",96,673.2f,1107.2f,28.8f)};
            if(home)list.Add(E("title","Title / logo",96,93.6f,998.4f,108));
            if(arsenal)list.Add(E("portrait","Live character preview",409.6f,115.2f,460.8f,518.4f));
            return list.ToArray();
        }
        static UILayoutElement E(string id,string label,float x,float y,float w,float h,bool optional=false,bool column=false)=>new UILayoutElement(id,label,new Rect(x,y,w,h),optional,column);
        public static UILayoutElement Find(UIArtScreen screen,string id)=>Array.Find(Elements(screen),e=>e.id==id);
        public static UILayoutEntry Default(UIArtScreen screen,UILayoutElement e)=>new UILayoutEntry{screen=screen,id=e.id,offset=e.rect.center-new Vector2(640,360),size=e.rect.size,padding=screen==UIArtScreen.Journal?18:12,spacing=screen==UIArtScreen.Journal?24:8,alignment=TextAnchor.MiddleLeft};
        public static void Preset(UILayoutProfile p,int preset)
        {
            p.entries.Clear();p.safeMargin=0;if(preset==0)return;
            void Set(string id,Rect rect){var e=Default(UIArtScreen.Hud,Find(UIArtScreen.Hud,id));e.anchor=Vector2.zero;e.pivot=Vector2.zero;e.offset=rect.position;e.size=rect.size;p.entries.Add(e);}
            if(preset==1){Set("tracker",new Rect(1000,32,248,170));Set("bonus",new Rect(28,150,260,220));Set("prompt",new Rect(400,550,480,90));}
            else if(preset==2){Set("tracker",new Rect(28,32,380,280));Set("bonus",new Rect(872,32,380,320));}
            else{Set("airpower",new Rect(32,650,420,28));Set("reserve",new Rect(32,620,280,20));foreach(string id in new[]{"tracker","bonus"}){var e=Default(UIArtScreen.Hud,Find(UIArtScreen.Hud,id));e.visible=false;p.entries.Add(e);}}
        }
    }
    public static class UILayoutRuntime
    {
#if UNITY_EDITOR
        public static UILayoutProfile Preview;
#endif
        public static UILayoutProfile Profile {
            get {
#if UNITY_EDITOR
                if(Preview)return Preview;
#endif
                return WindrunnerUITheme.Current.layout;
            }
        }
        public static Rect Viewport(Vector2 pixels,Rect safe)
        {float s=Mathf.Min(safe.width/1280f,safe.height/720f);return new Rect(640-safe.width/s*.5f,360-safe.height/s*.5f,safe.width/s,safe.height/s);}
        public static Rect Effective(UILayoutEntry e,Rect viewport,float margin=0)
        {
            viewport=new Rect(viewport.x+margin,viewport.y+margin,viewport.width-2*margin,viewport.height-2*margin);
            var size=new Vector2(Mathf.Max(8,e.size.x),Mathf.Max(8,e.size.y));
            return new Rect(viewport.position+Vector2.Scale(viewport.size,e.anchor)+e.offset-Vector2.Scale(size,e.pivot),size);
        }
        public static Rect Resolve(UIArtScreen screen,string id,Rect fallback)
        {var p=Profile;var e=p?p.Find(screen,id):null;return e==null?fallback:Effective(e,Viewport(new Vector2(Screen.width,Screen.height),Screen.safeArea),p.safeMargin);}
        public static bool Visible(UIArtScreen screen,string id)=>Profile?.Find(screen,id)?.visible??true;
        public static float Column(string id,float fallback,float available)=>Mathf.Clamp(Profile?.Find(UIArtScreen.Journal,id)?.size.x??fallback,120,Mathf.Max(120,available));
        public static Rect Pixels(UIArtScreen screen,string id,Rect fallback)
        {if(Profile?.Find(screen,id)==null)return fallback;var safe=Screen.safeArea;float scale=Mathf.Min(safe.width/1280f,safe.height/720f);var r=Resolve(screen,id,default);return new Rect(new Vector2(safe.center.x-640*scale,Screen.height-safe.center.y-360*scale)+r.position*scale,r.size*scale);}
        public static List<string> Validate(UILayoutProfile p,UIArtScreen screen,Rect viewport)
        {
            var warnings=new List<string>();var seen=new HashSet<string>();var rects=new List<(string,Rect)>();
            foreach(var e in p.entries){if(e==null){warnings.Add("Missing entry.");continue;}if(e.screen!=screen)continue;
                var def=UILayoutCatalog.Find(screen,e.id);if(def==null){warnings.Add(e.id+": unknown layout identifier.");continue;}
                if(!seen.Add(e.id))warnings.Add(e.id+": duplicate identifier; first entry wins.");
                if(e.anchor.x<0||e.anchor.x>1||e.anchor.y<0||e.anchor.y>1||e.pivot.x<0||e.pivot.x>1||e.pivot.y<0||e.pivot.y>1)warnings.Add(e.id+": anchor/pivot must be within 0–1.");
                if(e.size.x<e.minimum.x||e.size.y<e.minimum.y||e.size.x>e.maximum.x||e.size.y>e.maximum.y||e.minimum.x>e.maximum.x||e.minimum.y>e.maximum.y)warnings.Add(e.id+": size is outside configured limits.");
                var r=Effective(e,viewport,p.safeMargin);if(!viewport.Contains(r.min)||!viewport.Contains(r.max))warnings.Add(e.id+": outside safe bounds.");
                if(e.visible&&!def.column){foreach(var prev in rects)if(prev.Item2.Overlaps(r))warnings.Add(e.id+": overlaps "+prev.Item1);rects.Add((e.id,r));}
                if((e.id=="tracker"||e.id=="bonus"||e.id=="prompt")&&(e.size.x<220||e.size.y<100))warnings.Add(e.id+": narrow text viewport; content will scroll. Review long objectives.");
            }return warnings;
        }
    }
}
