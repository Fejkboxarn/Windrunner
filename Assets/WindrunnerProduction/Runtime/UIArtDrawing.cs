using UnityEngine;
namespace Windrunner.Production
{
    /// <summary>IMGUI adapter for the same theme-owned artwork used by the uGUI views.</summary>
    public static class UIArtDrawing
    {
        static GUISkin controlSkin,sourceSkin;
        static GUIStyle labelBox;
        static readonly UIArtPart[] ScrollParts={UIArtPart.Scrollbar,UIArtPart.ScrollbarThumb,UIArtPart.ScrollUp,UIArtPart.ScrollDown,UIArtPart.ScrollLeft,UIArtPart.ScrollRight};
        public readonly struct SkinScope : System.IDisposable
        {
            readonly GUISkin previous;
            public SkinScope(GUISkin value){previous=GUI.skin;GUI.skin=value;}
            public void Dispose(){GUI.skin=previous;}
        }
        public static SkinScope UseControlsSkin(UIArtScreen screen)
        {
            bool any=false;foreach(var p in ScrollParts)if(Resolve(screen,p)!=null){any=true;break;}
            if(!any)return new SkinScope(GUI.skin);
            if(!controlSkin || sourceSkin!=GUI.skin)
            {
                if(controlSkin)Object.Destroy(controlSkin);
                sourceSkin=GUI.skin;controlSkin=Object.Instantiate(sourceSkin);controlSkin.hideFlags=HideFlags.HideAndDontSave;
            }
            void Apply(GUIStyle target,GUIStyle original,UIArtPart part)
            {Style(target,screen,part,original.normal.background,new Vector4(original.border.left,original.border.bottom,original.border.right,original.border.top));}
            Apply(controlSkin.verticalScrollbar,sourceSkin.verticalScrollbar,UIArtPart.Scrollbar);Apply(controlSkin.horizontalScrollbar,sourceSkin.horizontalScrollbar,UIArtPart.Scrollbar);
            Apply(controlSkin.verticalScrollbarThumb,sourceSkin.verticalScrollbarThumb,UIArtPart.ScrollbarThumb);Apply(controlSkin.horizontalScrollbarThumb,sourceSkin.horizontalScrollbarThumb,UIArtPart.ScrollbarThumb);
            Apply(controlSkin.verticalScrollbarUpButton,sourceSkin.verticalScrollbarUpButton,UIArtPart.ScrollUp);Apply(controlSkin.verticalScrollbarDownButton,sourceSkin.verticalScrollbarDownButton,UIArtPart.ScrollDown);
            Apply(controlSkin.horizontalScrollbarLeftButton,sourceSkin.horizontalScrollbarLeftButton,UIArtPart.ScrollLeft);Apply(controlSkin.horizontalScrollbarRightButton,sourceSkin.horizontalScrollbarRightButton,UIArtPart.ScrollRight);
            return new SkinScope(controlSkin);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSkin()=>ReleaseControlsSkin();
        public static void ReleaseControlsSkin(){if(controlSkin)Object.Destroy(controlSkin);controlSkin=sourceSkin=null;labelBox=null;}
        public static void Box(Rect rect,string text,UIArtScreen screen,UIArtPart part=UIArtPart.Panel)
        {
            if(!Draw(rect,screen,part)){GUI.Box(rect,text);return;}
            if(labelBox==null){labelBox=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=false};}
            labelBox.font=WindrunnerUITheme.Current.Font;labelBox.normal.textColor=WindrunnerUITheme.Current.ink;
            GUI.Label(rect,text,labelBox);
        }
        public static UIArtEntry Resolve(UIArtScreen screen,UIArtPart part,UIArtState state=UIArtState.Normal)
        {var config=WindrunnerUITheme.Current.artwork;return config?config.Resolve(screen,part,state):null;}
        public static bool Draw(Rect rect,UIArtScreen screen,UIArtPart part,UIArtState state=UIArtState.Normal,bool preserveAspect=false)
        {
            var entry=Resolve(screen,part,state);if(entry==null)return false;
            var sprite=entry.sprite;var uv=UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
            if(preserveAspect)
            {
                float fit=Mathf.Min(rect.width/sprite.rect.width,rect.height/sprite.rect.height);
                var size=sprite.rect.size*fit;rect=new Rect(rect.center-size*.5f,size);
            }
            var old=GUI.color;GUI.color*=entry.tint;
            if(entry.sliced && sprite.border!=Vector4.zero)
            {
                var b=sprite.border;float units=100f/sprite.pixelsPerUnit;
                float xs=Mathf.Min(1,rect.width/Mathf.Max(1,(b.x+b.z)*units)),ys=Mathf.Min(1,rect.height/Mathf.Max(1,(b.y+b.w)*units));
                float X(int i)=>i==0?rect.xMin:i==1?rect.xMin+b.x*units*xs:i==2?rect.xMax-b.z*units*xs:rect.xMax;
                float Y(int i)=>i==0?rect.yMin:i==1?rect.yMin+b.w*units*ys:i==2?rect.yMax-b.y*units*ys:rect.yMax;
                float U(int i)=>i==0?uv.x:i==1?uv.x+(uv.z-uv.x)*b.x/sprite.rect.width:i==2?uv.z-(uv.z-uv.x)*b.z/sprite.rect.width:uv.z;
                float V(int i)=>i==0?uv.w:i==1?uv.w-(uv.w-uv.y)*b.w/sprite.rect.height:i==2?uv.y+(uv.w-uv.y)*b.y/sprite.rect.height:uv.y;
                for(int y=0;y<3;y++)for(int x=0;x<3;x++)GUI.DrawTextureWithTexCoords(Rect.MinMaxRect(X(x),Y(y),X(x+1),Y(y+1)),sprite.texture,Rect.MinMaxRect(U(x),V(y+1),U(x+1),V(y)),true);
            }
            else GUI.DrawTextureWithTexCoords(rect,sprite.texture,Rect.MinMaxRect(uv.x,uv.y,uv.z,uv.w),true);
            GUI.color=old;return true;
        }
        public static void Label(string text,UIArtScreen screen,UIArtPart part,UIArtState state,GUIStyle style,string fallbackPrefix="")
        {
            if(Resolve(screen,part,state)==null){GUILayout.Label(fallbackPrefix+text,style);return;}
            GUILayout.BeginHorizontal();var rect=GUILayoutUtility.GetRect(22,22,GUILayout.Width(22));Draw(rect,screen,part,state,true);GUILayout.Label(text,style);GUILayout.EndHorizontal();
        }
        public static void Fill(Rect rect,UIArtScreen screen,UIArtPart part,Color fallback,UIArtState state=UIArtState.Normal)
        {if(Draw(rect,screen,part,state))return;var old=GUI.color;GUI.color=fallback;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;}
        // GUIStyle accepts a full Texture2D, unlike the explicit Draw path above.
        // Standalone PNG controls are supported; packed/atlas controls keep their safe fallback.
        public static void Style(GUIStyle style,UIArtScreen screen,UIArtPart part,Texture2D fallback,Vector4 fallbackBorder=default)
        {
            Texture2D Texture(UIArtState state)
            {var e=Resolve(screen,part,state);return e!=null && e.sprite.rect==new Rect(0,0,e.sprite.texture.width,e.sprite.texture.height)?e.sprite.texture:fallback;}
            style.normal.background=Texture(UIArtState.Normal);style.hover.background=Texture(UIArtState.Focused);style.active.background=Texture(UIArtState.Pressed);style.focused.background=Texture(UIArtState.Focused);
            style.onNormal.background=style.onHover.background=style.onFocused.background=Texture(UIArtState.Focused);style.onActive.background=Texture(UIArtState.Pressed);
            var normal=Resolve(screen,part);bool standalone=normal!=null && normal.sprite.rect==new Rect(0,0,normal.sprite.texture.width,normal.sprite.texture.height);var b=standalone&&normal.sliced?normal.sprite.border:fallbackBorder;
            style.border.left=(int)b.x;style.border.bottom=(int)b.y;style.border.right=(int)b.z;style.border.top=(int)b.w;
        }
    }
}
