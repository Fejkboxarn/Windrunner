using System;
using UnityEngine;
namespace Windrunner.Production
{
    public enum UIArtScreen { Shared, MainMenu, Pause, Settings, SaveLoad, Journal, Arsenal, Hud, BonusObjective, Wayfinder, AirNode, AirCast, AirSling, SlingEnemy, Notification, Dialog, AirPower, SecondWind }
    public enum UIArtPart { Button, Selection, Background, Logo, Panel, Tab, Icon, Divider, Frame, MeterBackground, MeterFill, MeterMask, Highlight, Empty, Full, LowResource, Target, Charge, PerfectWindow, PerfectFlash, Arrow, Toggle, Slider, Scrollbar, Warning, Reward, Objective, QuestStatus, Relationship, Equipped, ScrollbarThumb, ScrollUp, ScrollDown, ScrollLeft, ScrollRight }
    public enum UIArtState { Normal, Focused, Pressed, Disabled, Charging, Perfect, Completed, Failed, Available, Active, ReadyToTurnIn }
    [Serializable]
    public sealed class UIArtEntry
    {
        [Tooltip("Shared is inherited by screens without an assigned override.")] public UIArtScreen screen;
        public UIArtPart part;
        public UIArtState state;
        [Tooltip("Empty uses the screen's Normal, then Shared style, then its original presentation.")] public Sprite sprite;
        [Tooltip("Optional compatible UI shader. No runtime material clones are created.")] public Material material;
        public Color tint=Color.white;
        [Min(.05f),Tooltip("Target-layer presentation scale only; menus retain their existing responsive layout. Does not affect acquisition.")] public float scale=1;
        public Vector2 offset;
        [Tooltip("Use Sprite Editor borders for scalable controls; target icons should normally be unsliced.")] public bool sliced;
    }
    [CreateAssetMenu(menuName="Windrunner/UI Art Configuration")]
    public sealed class UIArtConfiguration : ScriptableObject
    {
        [Header("Resource artwork bounds within the existing meter canvas")]
        [Range(.1f,1)] public float meterWidthFraction=.75f;
        [Range(.01f,.2f)] public float meterHeightFraction=.04f;
        [Header("Shared artwork and screen overrides")]
        [Tooltip("Assign one element at a time. Unassigned entries retain the existing presentation.")]
        public UIArtEntry[] entries=Array.Empty<UIArtEntry>();
        public UIArtEntry Resolve(UIArtScreen screen,UIArtPart part,UIArtState state=UIArtState.Normal)
        {
            var value=Find(screen,part,state) ?? Find(screen,part,UIArtState.Normal);
            if(value==null && screen==UIArtScreen.AirCast)value=Find(UIArtScreen.AirNode,part,state) ?? Find(UIArtScreen.AirNode,part,UIArtState.Normal);
            if(value==null && screen==UIArtScreen.SlingEnemy)value=Find(UIArtScreen.AirSling,part,state) ?? Find(UIArtScreen.AirSling,part,UIArtState.Normal);
            if(value==null && screen==UIArtScreen.SecondWind)value=Find(UIArtScreen.AirPower,part,state) ?? Find(UIArtScreen.AirPower,part,UIArtState.Normal);
            value=value ?? Find(UIArtScreen.Shared,part,state) ?? Find(UIArtScreen.Shared,part,UIArtState.Normal);
            if(value!=null)return value;
            if(screen==UIArtScreen.Arsenal && part==UIArtPart.Equipped)return Resolve(screen,UIArtPart.Frame,state);
            if(part==UIArtPart.Tab || ((screen==UIArtScreen.Arsenal || screen==UIArtScreen.SaveLoad) && part==UIArtPart.Frame))return Resolve(screen,UIArtPart.Button,state);
            return null;
        }

        UIArtEntry Find(UIArtScreen screen,UIArtPart part,UIArtState state)
        {
            if(entries==null)return null;
            foreach(var e in entries)if(e!=null && e.screen==screen && e.part==part && e.state==state && e.sprite)return e;
            return null;
        }
    }
}
