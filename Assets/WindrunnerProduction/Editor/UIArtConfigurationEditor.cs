using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace Windrunner.Production.Editor
{
    [CustomEditor(typeof(UIArtConfiguration))]
    public sealed class UIArtConfigurationEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("Empty sprites use the original presentation. Shared styles are inherited; a screen/state assignment overrides them. No text should be baked into artwork.",MessageType.Info);
            if(Application.isPlaying && EditorUtility.IsPersistent(target))
            {
                EditorGUILayout.HelpBox("Persistent art is read-only in Play Mode. Exit Play Mode to save artwork. Use a disposable configuration for automated previews.",MessageType.Info);
                using(new EditorGUI.DisabledScope(true))DrawDefaultInspector();return;
            }
            DrawDefaultInspector();
            if(GUILayout.Button("Add missing supported artwork slots"))AddSupported((UIArtConfiguration)target);
            if(GUILayout.Button("Select shared theme (fonts, spacing, transitions)"))Selection.activeObject=WindrunnerUITheme.Current;
            var config=(UIArtConfiguration)target;
            var serializedEntries=serializedObject.FindProperty("entries");
            for(int i=0;i<serializedEntries.arraySize;i++)
            {
                var reference=serializedEntries.GetArrayElementAtIndex(i).FindPropertyRelative("sprite");
                if(!reference.objectReferenceValue && reference.objectReferenceEntityIdValue!=default)EditorGUILayout.HelpBox("Entry "+i+": broken sprite reference. Reassign or clear it to use the fallback.",MessageType.Error);
            }
            var keys=new HashSet<string>();
            foreach(var e in config.entries??Array.Empty<UIArtEntry>())
            {
                if(e==null)continue;
                string key=e.screen+" / "+e.part+" / "+e.state;
                if(!keys.Add(key))EditorGUILayout.HelpBox("Duplicate: "+key+". First assigned entry wins.",MessageType.Warning);
                if(!Supported(e.screen,e.part)||!SupportedState(e.screen,e.part,e.state))EditorGUILayout.HelpBox(key+": no current production consumer. This assignment will not be displayed.",MessageType.Warning);
                if(!e.sprite){EditorGUILayout.LabelField(key,"Placeholder / inherited");continue;}
                bool legacy=e.screen==UIArtScreen.Journal||e.screen==UIArtScreen.Hud||e.screen==UIArtScreen.Notification||e.screen==UIArtScreen.BonusObjective||e.screen==UIArtScreen.Wayfinder;
                bool style=e.part==UIArtPart.Selection||e.part==UIArtPart.Button||e.part==UIArtPart.Tab||e.part==UIArtPart.Panel||e.part>=UIArtPart.ScrollbarThumb||e.part==UIArtPart.Scrollbar;
                if(legacy && e.material)EditorGUILayout.HelpBox(key+": IMGUI ignores custom UI materials; use sprite pixels and shared theme colors.",MessageType.Warning);
                if(legacy && style && (e.sprite.rect!=new Rect(0,0,e.sprite.texture.width,e.sprite.texture.height)||e.tint!=Color.white))EditorGUILayout.HelpBox(key+": GUIStyle requires a standalone full-texture sprite and does not apply entry tint. Packed sprites retain fallback.",MessageType.Warning);
                if(e.part==UIArtPart.Button && e.state==UIArtState.Normal)EditorGUILayout.HelpBox(key+": optional Focused/Pressed/Disabled overrides inherit Normal when absent. Native focus and disabled feedback remain active.",MessageType.Info);
                var path=AssetDatabase.GetAssetPath(e.sprite);
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                if(importer && importer.textureType!=TextureImporterType.Sprite)EditorGUILayout.HelpBox(key+": use Sprite import type.",MessageType.Error);
                if(importer && importer.alphaSource==TextureImporterAlphaSource.None)EditorGUILayout.HelpBox(key+": alpha is disabled.",MessageType.Warning);
                if(importer && e.part!=UIArtPart.Background && !importer.DoesSourceTextureHaveAlpha())EditorGUILayout.HelpBox(key+": source texture has no alpha channel; verify the opaque rectangle is intentional.",MessageType.Warning);
                if(e.sliced && e.sprite.border==Vector4.zero)EditorGUILayout.HelpBox(key+": sliced artwork has no borders.",MessageType.Warning);
                if(e.sprite.texture.width>4096 || e.sprite.texture.height>4096)EditorGUILayout.HelpBox(key+": unusually large texture; check UI memory cost.",MessageType.Warning);
                if(e.material && (!e.material.shader || !e.material.shader.isSupported))EditorGUILayout.HelpBox(key+": material shader is missing or unsupported.",MessageType.Error);
            }
        }
        public static bool Supported(UIArtScreen screen,UIArtPart part)
        {
            if(screen==UIArtScreen.Shared){foreach(UIArtScreen s in Enum.GetValues(typeof(UIArtScreen)))if(s!=UIArtScreen.Shared&&Supported(s,part))return true;return false;}
            if(screen==UIArtScreen.AirNode||screen==UIArtScreen.AirCast||screen==UIArtScreen.AirSling||screen==UIArtScreen.SlingEnemy)return part==UIArtPart.Target||part==UIArtPart.Charge||part==UIArtPart.PerfectWindow||part==UIArtPart.PerfectFlash;
            if(screen==UIArtScreen.AirPower||screen==UIArtScreen.SecondWind)return part==UIArtPart.MeterBackground||part==UIArtPart.MeterFill||part==UIArtPart.MeterMask||part==UIArtPart.Frame||part==UIArtPart.Highlight||part==UIArtPart.Icon||part==UIArtPart.Empty||part==UIArtPart.Full||part==UIArtPart.LowResource;
            if(screen==UIArtScreen.Wayfinder)return part==UIArtPart.Icon||part==UIArtPart.Arrow;
            if(screen==UIArtScreen.BonusObjective)return part==UIArtPart.Panel||part==UIArtPart.Icon||part==UIArtPart.Objective;
            if(screen==UIArtScreen.Notification)return part==UIArtPart.Panel||part==UIArtPart.Icon;
            if(screen==UIArtScreen.Journal||screen==UIArtScreen.Hud)return (screen==UIArtScreen.Hud&&part==UIArtPart.Frame)||part==UIArtPart.Panel||part==UIArtPart.Scrollbar||part>=UIArtPart.ScrollbarThumb||(screen==UIArtScreen.Journal&&(part==UIArtPart.Button||part==UIArtPart.Selection||part==UIArtPart.Tab||part==UIArtPart.Background||part==UIArtPart.Objective||part==UIArtPart.QuestStatus||part==UIArtPart.Relationship||part==UIArtPart.MeterBackground||part==UIArtPart.MeterFill));
            return part==UIArtPart.Button||part==UIArtPart.Selection||part==UIArtPart.Background||part==UIArtPart.Panel||(screen==UIArtScreen.MainMenu&&part==UIArtPart.Logo)||(screen==UIArtScreen.Dialog&&part==UIArtPart.Warning)||((screen==UIArtScreen.Arsenal||screen==UIArtScreen.SaveLoad)&&part==UIArtPart.Frame)||(screen==UIArtScreen.Arsenal&&part==UIArtPart.Equipped);
        }
        static bool SupportedState(UIArtScreen screen,UIArtPart part,UIArtState state)
        {
            if(state==UIArtState.Normal)return true;
            if(screen==UIArtScreen.Shared){foreach(UIArtScreen s in Enum.GetValues(typeof(UIArtScreen)))if(s!=UIArtScreen.Shared&&Supported(s,part)&&SupportedState(s,part,state))return true;return false;}
            if(screen==UIArtScreen.AirNode||screen==UIArtScreen.AirCast||screen==UIArtScreen.AirSling||screen==UIArtScreen.SlingEnemy)return state==UIArtState.Charging||state==UIArtState.Perfect;
            if(screen==UIArtScreen.AirPower||screen==UIArtScreen.SecondWind||screen==UIArtScreen.Wayfinder)return false;
            if(screen==UIArtScreen.BonusObjective)return (part==UIArtPart.Icon||part==UIArtPart.Objective)&&state==UIArtState.Completed;
            if(screen==UIArtScreen.Notification)return part==UIArtPart.Icon&&state==UIArtState.Completed;
            if(screen==UIArtScreen.Journal&&part==UIArtPart.QuestStatus)return state==UIArtState.Available||state==UIArtState.Active||state==UIArtState.ReadyToTurnIn||state==UIArtState.Completed;
            bool control=part==UIArtPart.Button||part==UIArtPart.Tab||part==UIArtPart.Selection||part==UIArtPart.Scrollbar||part>=UIArtPart.ScrollbarThumb;
            if(screen==UIArtScreen.Journal||screen==UIArtScreen.Hud)return control?(state==UIArtState.Focused||state==UIArtState.Pressed):(part==UIArtPart.Objective||part==UIArtPart.QuestStatus)&&state==UIArtState.Completed;
            control|=part==UIArtPart.Frame||part==UIArtPart.Equipped;
            return control&&(state==UIArtState.Focused||state==UIArtState.Pressed||state==UIArtState.Disabled);
        }
        static void AddSupported(UIArtConfiguration config)
        {
            Undo.RecordObject(config,"Add supported artwork slots");var list=new List<UIArtEntry>(config.entries??Array.Empty<UIArtEntry>());
            foreach(UIArtScreen screen in Enum.GetValues(typeof(UIArtScreen)))foreach(UIArtPart part in Enum.GetValues(typeof(UIArtPart)))
            {
                if(screen==UIArtScreen.Shared||!Supported(screen,part))continue;
                if(list.Exists(e=>e!=null&&e.screen==screen&&e.part==part&&e.state==UIArtState.Normal))continue;
                list.Add(new UIArtEntry{screen=screen,part=part});
            }
            config.entries=list.ToArray();EditorUtility.SetDirty(config);
        }
        [MenuItem("Tools/Windrunner/UI Artwork/Select Configuration")]
        public static void SelectConfiguration(){Selection.activeObject=WindrunnerUITheme.Current.artwork;EditorGUIUtility.PingObject(Selection.activeObject);}
        [MenuItem("Tools/Windrunner/UI Artwork/Prepare Configuration")]
        public static void Prepare()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Stop Play Mode before preparing artist assets.");
            const string path="Assets/WindrunnerProduction/Runtime/Resources/UIArtConfiguration.asset";
            var config=AssetDatabase.LoadAssetAtPath<UIArtConfiguration>(path);
            if(!config)
            {
                config=CreateInstance<UIArtConfiguration>();
                config.entries=new[]{new UIArtEntry{screen=UIArtScreen.Shared,part=UIArtPart.Button},new UIArtEntry{screen=UIArtScreen.MainMenu,part=UIArtPart.Background},new UIArtEntry{screen=UIArtScreen.MainMenu,part=UIArtPart.Logo},new UIArtEntry{screen=UIArtScreen.MainMenu,part=UIArtPart.Selection},new UIArtEntry{screen=UIArtScreen.AirNode,part=UIArtPart.Target},new UIArtEntry{screen=UIArtScreen.AirCast,part=UIArtPart.Charge},new UIArtEntry{screen=UIArtScreen.AirCast,part=UIArtPart.PerfectWindow},new UIArtEntry{screen=UIArtScreen.AirCast,part=UIArtPart.PerfectFlash},new UIArtEntry{screen=UIArtScreen.AirSling,part=UIArtPart.Target},new UIArtEntry{screen=UIArtScreen.SlingEnemy,part=UIArtPart.Target}};
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));AssetDatabase.CreateAsset(config,path);
            }
            var theme=WindrunnerUITheme.Current;
            if(!AssetDatabase.Contains(theme))throw new InvalidOperationException("Production theme asset is missing.");
            Undo.RecordObject(theme,"Assign UI art configuration");theme.artwork=config;EditorUtility.SetDirty(theme);
            foreach(string folder in new[]{"MainMenu","Shared","Journal","Arsenal","Settings","SaveLoad","HUD","Targeting","Wayfinder","Notifications","Fonts"})System.IO.Directory.CreateDirectory("Assets/Windrunner/UI/ArtistAssets/"+folder);
            AssetDatabase.Refresh();AssetDatabase.SaveAssets();Selection.activeObject=config;
        }
    }
    [CustomEditor(typeof(WindrunnerUITheme))]
    public sealed class WindrunnerUIThemeEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            bool locked=Application.isPlaying&&EditorUtility.IsPersistent(target);
            EditorGUILayout.HelpBox(locked?"Persistent presentation assets are read-only in Play Mode. Make deliberate font, layout and artwork changes after stopping Play Mode.":"Shared fonts, colors and transitions remain here. The optional Artwork asset supplies sprite families and screen overrides.",MessageType.Info);
            using(new EditorGUI.DisabledScope(locked))DrawDefaultInspector();
            if(!((WindrunnerUITheme)target).font)EditorGUILayout.HelpBox("No authored font assigned: Unity LegacyRuntime remains the safe fallback. Supply a licensed Unity Font asset; TMP font assets are not interchangeable.",MessageType.Info);
        }
    }

}
