using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Windrunner.Production;
namespace Windrunner.Frontend
{
    /// <summary>Presentation adapter on an existing image; never owns navigation or input.</summary>
    public sealed class UIArtImage : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        Image image; Selectable selectable; UIArtScreen screen; UIArtPart part;
        Sprite original; Material originalMaterial; Color originalColor; Image.Type originalType;
        bool pressed,hover,applied,optional; ColorBlock originalColors;
        public void Bind(Image target,UIArtScreen scope,UIArtPart element,bool hideWhenUnassigned=false)
        {
            if(image==target && image){screen=scope;part=element;optional=hideWhenUnassigned;Refresh();return;}
            image=target;screen=scope;part=element;optional=hideWhenUnassigned;selectable=GetComponentInParent<Selectable>();
            if(selectable)originalColors=selectable.colors;
            original=image.sprite;originalMaterial=image.material;originalColor=image.color;originalType=image.type;
            Refresh();
        }
        public void OnPointerDown(PointerEventData e){pressed=true;}
        public void OnPointerUp(PointerEventData e){pressed=false;}
        public void OnPointerEnter(PointerEventData e){hover=true;}
        public void OnPointerExit(PointerEventData e){hover=false;pressed=false;}
        void OnDisable(){pressed=hover=false;}
        void LateUpdate()=>Refresh();
        public void Refresh()
        {
            if(!image)return;
            var state=selectable&&!selectable.IsInteractable()?UIArtState.Disabled:pressed?UIArtState.Pressed:
                hover||(EventSystem.current&&EventSystem.current.currentSelectedGameObject==(selectable?selectable.gameObject:gameObject))?UIArtState.Focused:UIArtState.Normal;
            var config=WindrunnerUITheme.Current.artwork;
            var art=config?config.Resolve(screen,part,state):null;
            if(optional)image.enabled=art!=null;
            if(art!=null)
            {
                if(!applied && selectable && (part==UIArtPart.Button || part==UIArtPart.Frame || part==UIArtPart.Equipped))
                {
                    var colors=originalColors;colors.normalColor=colors.highlightedColor=colors.selectedColor=colors.pressedColor=Color.white;
                    colors.disabledColor=new Color(1,1,1,.45f);selectable.colors=colors;
                }
                image.sprite=art.sprite;image.material=art.material;image.type=art.sliced?Image.Type.Sliced:Image.Type.Simple;
                // Native interaction/fade remains; assigned artwork is not multiplied by the placeholder dark panel tint.
                var tint=art.tint;if(part==UIArtPart.Selection)tint.a*=image.color.a;image.color=tint;applied=true;
            }
            else if(applied)
            {if(selectable && (part==UIArtPart.Button || part==UIArtPart.Frame || part==UIArtPart.Equipped))selectable.colors=originalColors;image.sprite=original;image.material=originalMaterial;image.color=originalColor;image.type=originalType;applied=false;}
        }
    }
}
