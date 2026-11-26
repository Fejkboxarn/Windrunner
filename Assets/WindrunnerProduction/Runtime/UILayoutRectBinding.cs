using System.Collections.Generic;
using UnityEngine;
namespace Windrunner.Production
{
    [DisallowMultipleComponent] public sealed class UILayoutRectBinding:MonoBehaviour
    {
        static readonly List<UILayoutRectBinding> bindings=new List<UILayoutRectBinding>();
        RectTransform rect; UIArtScreen screen;string id; Vector2 min,max,pivot,pos,size,fraction;CanvasGroup visibility;
        bool bound,changed,optional;
        public static void Bind(RectTransform r,UIArtScreen s,string key,Vector2 visualFraction=default)
        {var b=r.GetComponent<UILayoutRectBinding>();if(!b)b=r.gameObject.AddComponent<UILayoutRectBinding>();b.rect=r;b.screen=s;b.id=key;b.fraction=visualFraction==default?Vector2.one:visualFraction;b.min=r.anchorMin;b.max=r.anchorMax;b.pivot=r.pivot;b.pos=r.anchoredPosition;b.size=r.sizeDelta;b.optional=UILayoutCatalog.Find(s,key)?.optional==true;b.bound=true;b.changed=false;b.Apply();}
        void OnEnable(){if(!bindings.Contains(this))bindings.Add(this);}
        void OnDisable(){bindings.Remove(this);Restore();}
        void Restore(){if(!bound||!changed||!rect)return;rect.anchorMin=min;rect.anchorMax=max;rect.pivot=pivot;rect.anchoredPosition=pos;rect.sizeDelta=size;if(visibility){visibility.alpha=1;visibility.blocksRaycasts=true;}changed=false;}
        void LateUpdate()=>Apply();
        public static void RefreshAll(){foreach(var b in bindings.ToArray())if(b)b.Apply();}
        public void Apply()
        {
            if(!bound||!rect)return;var e=UILayoutRuntime.Profile?.Find(screen,id);if(e==null){Restore();return;}
            var target=UILayoutRuntime.Pixels(screen,id,default);var parent=rect.parent as RectTransform;if(!parent)return;
            var canvas=rect.GetComponentInParent<Canvas>();var cam=canvas&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,new Vector2(target.center.x,Screen.height-target.center.y),cam,out var center);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,new Vector2(target.xMax,Screen.height-target.yMin),cam,out var corner);
            var extent=new Vector2(Mathf.Abs(corner.x-center.x)*2/Mathf.Max(.001f,fraction.x),Mathf.Abs(corner.y-center.y)*2/Mathf.Max(.001f,fraction.y));
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=new Vector2(.5f,.5f);rect.sizeDelta=extent;rect.anchoredPosition=center-parent.rect.center;changed=true;
            if(optional){if(!visibility)visibility=gameObject.AddComponent<CanvasGroup>();visibility.alpha=e.visible?1:0;visibility.blocksRaycasts=e.visible;}
        }
    }
}
