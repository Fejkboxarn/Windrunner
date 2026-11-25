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
            if(Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Persistent art is read-only in Play Mode. Exit Play Mode to save artwork. Use a disposable configuration for automated previews.",MessageType.Info);
                using(new EditorGUI.DisabledScope(true))DrawDefaultInspector();return;
            }
            DrawDefaultInspector();
            var config=(UIArtConfiguration)target;
            var keys=new HashSet<string>();
            foreach(var e in config.entries)
            {
                if(e==null)continue;
                string key=e.screen+" / "+e.part+" / "+e.state;
                if(!keys.Add(key))EditorGUILayout.HelpBox("Duplicate: "+key+". First assigned entry wins.",MessageType.Warning);
                if(!e.sprite){EditorGUILayout.LabelField(key,"Placeholder / inherited");continue;}
                var path=AssetDatabase.GetAssetPath(e.sprite);
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                if(importer && importer.textureType!=TextureImporterType.Sprite)EditorGUILayout.HelpBox(key+": use Sprite import type.",MessageType.Error);
                if(importer && importer.alphaSource==TextureImporterAlphaSource.None)EditorGUILayout.HelpBox(key+": alpha is disabled.",MessageType.Warning);
                if(e.sliced && e.sprite.border==Vector4.zero)EditorGUILayout.HelpBox(key+": sliced artwork has no borders.",MessageType.Warning);
                if(e.sprite.texture.width>4096 || e.sprite.texture.height>4096)EditorGUILayout.HelpBox(key+": unusually large texture; check UI memory cost.",MessageType.Warning);
                if(e.material && (!e.material.shader || !e.material.shader.isSupported))EditorGUILayout.HelpBox(key+": material shader is missing or unsupported.",MessageType.Error);
            }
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
}
