using UnityEngine;
using UnityEngine.UI;
using Windrunner.Production;
namespace AirflowPrototype
{
    // Child artwork inherits its existing owner's CanvasGroup, anchoring and lifecycle.
    // This class never queries targets, changes gameplay clocks or owns a canvas.
    internal sealed class TargetArtLayers
    {
        readonly RectTransform parent;
        readonly Image[] images=new Image[4];
        static readonly UIArtPart[] parts={UIArtPart.Target,UIArtPart.Charge,UIArtPart.PerfectWindow,UIArtPart.PerfectFlash};
        readonly bool[] replaced=new bool[4];
        public TargetArtLayers(RectTransform owner){parent=owner;}
        public bool Replaces(int layer)=>replaced[layer];
        public void Update(UIArtScreen category,UIArtState state,float progress,float minimum,float maximum,float perfect,float flash,bool charging,float rotation,bool focusOnly=false)
        {
            var config=WindrunnerUITheme.Current.artwork;
            for(int i=0;i<4;i++)
            {
                var art=config && (!focusOnly || i==0) ? config.Resolve(category,parts[i],state) : null;
                replaced[i]=art!=null;
                if(art==null){if(images[i])images[i].enabled=false;continue;}
                if(!images[i])
                {
                    images[i]=new GameObject("Artist "+parts[i],typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)).GetComponent<Image>();
                    images[i].transform.SetParent(parent,false);images[i].raycastTarget=false;
                    images[i].rectTransform.anchorMin=Vector2.zero;images[i].rectTransform.anchorMax=Vector2.one;
                    images[i].rectTransform.offsetMin=images[i].rectTransform.offsetMax=Vector2.zero;
                }
                var image=images[i];image.enabled=i!=1||charging;
                if(i==2)image.enabled=charging || category==UIArtScreen.AirCast || category==UIArtScreen.AirNode;
                if(i==3)image.enabled=flash>.001f;
                image.sprite=art.sprite;image.material=art.material;image.type=Image.Type.Simple;image.preserveAspect=true;
                float radius=i==1?Mathf.Lerp(maximum,minimum,progress):i==2?Mathf.Lerp(maximum,minimum,perfect):1;
                image.rectTransform.localScale=Vector3.one*(radius*art.scale);
                image.rectTransform.anchoredPosition=art.offset;
                image.rectTransform.localRotation=Quaternion.Euler(0,0,i==0?rotation:0);
                var tint=art.tint;if(i==3)tint.a*=flash;image.color=tint;
            }
        }
    }
}
