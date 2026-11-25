using UnityEngine;
using UnityEngine.UI;
using Windrunner.Production;
namespace AirflowPrototype
{
    /// <summary>Projects the existing animated meter material into replaceable art. Never reads/writes resource gameplay.</summary>
    public sealed class ResourceArtLayers : MonoBehaviour
    {
        Image source,background,fill,maskImage,frame,highlight,icon,status;
        RectTransform root,clip,maskRect;Mask mask;
        UIArtScreen screen;bool originalEnabled,replaced;
        static readonly UIArtPart[] Parts={UIArtPart.MeterBackground,UIArtPart.MeterFill,UIArtPart.MeterMask,UIArtPart.Frame,UIArtPart.Highlight,UIArtPart.Icon,UIArtPart.Empty,UIArtPart.Full,UIArtPart.LowResource};
        public float DisplayedFraction {get;private set;}
        public void Bind(Image value,UIArtScreen scope){source=value;screen=scope;originalEnabled=source.enabled;}
        Image Image(string name,Transform parent)
        {
            var image=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)).GetComponent<Image>();image.transform.SetParent(parent,false);image.raycastTarget=false;
            image.rectTransform.anchorMin=Vector2.zero;image.rectTransform.anchorMax=Vector2.one;image.rectTransform.offsetMin=image.rectTransform.offsetMax=Vector2.zero;return image;
        }
        void Create()
        {
            root=new GameObject("Artist resource layers",typeof(RectTransform)).GetComponent<RectTransform>();root.SetParent(source.transform,false);
            background=Image("Meter background",root);
            clip=new GameObject("Animated fill clip",typeof(RectTransform),typeof(RectMask2D)).GetComponent<RectTransform>();clip.SetParent(root,false);
            maskImage=Image("Optional fill mask",clip);maskRect=maskImage.rectTransform;
            mask=maskImage.gameObject.AddComponent<Mask>();mask.showMaskGraphic=false;
            fill=Image("Animated resource fill",maskRect);
            frame=Image("Meter frame",root);highlight=Image("Meter highlight",root);icon=Image("Resource icon",root);status=Image("Resource state",root);
            icon.rectTransform.anchorMin=icon.rectTransform.anchorMax=new Vector2(0,.5f);icon.rectTransform.sizeDelta=new Vector2(24,24);icon.rectTransform.anchoredPosition=new Vector2(-18,0);
            status.rectTransform.anchorMin=status.rectTransform.anchorMax=new Vector2(1,.5f);status.rectTransform.sizeDelta=new Vector2(24,24);status.rectTransform.anchoredPosition=new Vector2(18,0);
        }
        static void Apply(Image image,UIArtEntry art,Color fallback,bool optional)
        {
            image.enabled=art!=null||!optional;image.sprite=art?.sprite;image.material=art?.material;
            image.color=art!=null?art.tint:fallback;image.type=art!=null&&art.sliced?UnityEngine.UI.Image.Type.Sliced:UnityEngine.UI.Image.Type.Simple;
        }
        void LateUpdate()
        {
            if(!source)return;
            var config=WindrunnerUITheme.Current.artwork;bool any=false;
            if(config)foreach(var part in Parts)if(config.Resolve(screen,part)!=null){any=true;break;}
            if(!any){if(root)root.gameObject.SetActive(false);if(replaced)source.enabled=originalEnabled;replaced=false;return;}
            bool replaceMeter=config.Resolve(screen,UIArtPart.MeterFill)!=null||config.Resolve(screen,UIArtPart.MeterBackground)!=null||config.Resolve(screen,UIArtPart.MeterMask)!=null;
            if(!root)Create();root.gameObject.SetActive(true);source.enabled=replaceMeter?false:originalEnabled;replaced=true;
            root.anchorMin=new Vector2(.5f-config.meterWidthFraction*.5f,.5f-config.meterHeightFraction*.5f);root.anchorMax=Vector2.one-root.anchorMin;root.offsetMin=root.offsetMax=Vector2.zero;
            var material=source.material;
            DisplayedFraction=material&&material.HasProperty("_Fill_Amount")?Mathf.Clamp01(material.GetFloat("_Fill_Amount")):source.fillAmount;
            clip.anchorMin=Vector2.zero;clip.anchorMax=new Vector2(DisplayedFraction,1);clip.offsetMin=clip.offsetMax=Vector2.zero;
            maskRect.anchorMin=Vector2.zero;maskRect.anchorMax=new Vector2(0,1);maskRect.pivot=new Vector2(0,.5f);maskRect.sizeDelta=new Vector2(root.rect.width,0);maskRect.anchoredPosition=Vector2.zero;
            Apply(background,config.Resolve(screen,UIArtPart.MeterBackground),WindrunnerUITheme.Current.panel,false);
            Apply(fill,config.Resolve(screen,UIArtPart.MeterFill),WindrunnerUITheme.Current.accent,false);
            var masking=config.Resolve(screen,UIArtPart.MeterMask);Apply(maskImage,masking,Color.white,true);mask.enabled=masking!=null;
            Apply(frame,config.Resolve(screen,UIArtPart.Frame),Color.clear,true);
            Apply(highlight,config.Resolve(screen,UIArtPart.Highlight),Color.clear,true);
            Apply(icon,config.Resolve(screen,UIArtPart.Icon),Color.clear,true);
            var state=DisplayedFraction<=.001f?UIArtPart.Empty:DisplayedFraction>=.999f?UIArtPart.Full:UIArtPart.LowResource;
            Apply(status,DisplayedFraction<=.2f||DisplayedFraction>=.999f?config.Resolve(screen,state):null,Color.clear,true);
            background.enabled&=replaceMeter;clip.gameObject.SetActive(replaceMeter);
            // Preserve the reserve's existing collection flash on supplied artwork as well.
            if(screen==UIArtScreen.SecondWind)fill.color*=source.color;
        }
        void OnDisable(){if(source&&replaced)source.enabled=originalEnabled;if(root)root.gameObject.SetActive(false);replaced=false;}
        void OnDestroy(){if(source&&replaced)source.enabled=originalEnabled;if(root)Destroy(root.gameObject);}
    }
}
