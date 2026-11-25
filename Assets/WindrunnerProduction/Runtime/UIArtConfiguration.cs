using System;
using UnityEngine;
namespace Windrunner.Production
{
    public enum UIArtScreen { Shared, MainMenu, Pause, Settings, SaveLoad, Journal, Arsenal, Hud, BonusObjective, Wayfinder, AirNode, AirCast, AirSling, SlingEnemy, Notification, Dialog }
    public enum UIArtPart { Button, Selection, Background, Logo, Panel, Tab, Icon, Divider, Frame, MeterBackground, MeterFill, MeterMask, Highlight, Empty, Full, LowResource, Target, Charge, PerfectWindow, PerfectFlash, Arrow, Toggle, Slider, Scrollbar, Warning, Reward }
    public enum UIArtState { Normal, Focused, Pressed, Disabled, Charging, Perfect, Completed, Failed }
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
        [Tooltip("Assign one element at a time. Unassigned entries retain the existing presentation.")]
        public UIArtEntry[] entries=Array.Empty<UIArtEntry>();
        public UIArtEntry Resolve(UIArtScreen screen,UIArtPart part,UIArtState state=UIArtState.Normal)
        {
            var value=Find(screen,part,state) ?? Find(screen,part,UIArtState.Normal);
            if(value==null && screen==UIArtScreen.AirCast)value=Find(UIArtScreen.AirNode,part,state) ?? Find(UIArtScreen.AirNode,part,UIArtState.Normal);
            if(value==null && screen==UIArtScreen.SlingEnemy)value=Find(UIArtScreen.AirSling,part,state) ?? Find(UIArtScreen.AirSling,part,UIArtState.Normal);
            return value ?? Find(UIArtScreen.Shared,part,state) ?? Find(UIArtScreen.Shared,part,UIArtState.Normal);
        }
        UIArtEntry Find(UIArtScreen screen,UIArtPart part,UIArtState state)
        {
            foreach(var e in entries)if(e!=null && e.screen==screen && e.part==part && e.state==state && e.sprite)return e;
            return null;
        }
    }
}
