using NUnit.Framework;
using UnityEngine;
using UnityEditor;
namespace Windrunner.Production.Tests
{
    public sealed class UIArtTests
    {
        [Test] public void PackedControlKeepsFallbackTextureAndBorder()
        {
            var theme=WindrunnerUITheme.Current;var original=theme.artwork;var config=ScriptableObject.CreateInstance<UIArtConfiguration>();
            var texture=new Texture2D(16,16);var sprite=Sprite.Create(texture,new Rect(0,0,8,8),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,Vector4.one*2);
            try
            {
                config.entries=new[]{new UIArtEntry{screen=UIArtScreen.Journal,part=UIArtPart.Button,sprite=sprite,sliced=true}};theme.artwork=config;
                var style=new GUIStyle();UIArtDrawing.Style(style,UIArtScreen.Journal,UIArtPart.Button,Texture2D.whiteTexture,new Vector4(1,2,3,4));
                Assert.AreSame(Texture2D.whiteTexture,style.normal.background);Assert.AreEqual(1,style.border.left);Assert.AreEqual(2,style.border.bottom);Assert.AreEqual(3,style.border.right);Assert.AreEqual(4,style.border.top);
            }
            finally{theme.artwork=original;Object.DestroyImmediate(config);Object.DestroyImmediate(sprite);Object.DestroyImmediate(texture);}
        }
        [Test] public void ConfigurationRoundTripsAndCategoryInheritanceIsSpecific()
        {
            string path="Assets/UIArtTest-"+System.Guid.NewGuid().ToString("N")+".asset";
            var config=ScriptableObject.CreateInstance<UIArtConfiguration>();
            var texture=new Texture2D(4,4);var sprite=Sprite.Create(texture,new Rect(0,0,4,4),Vector2.one*.5f);
            try
            {
                AssetDatabase.CreateAsset(config,path);AssetDatabase.AddObjectToAsset(texture,config);AssetDatabase.AddObjectToAsset(sprite,config);
                config.entries=new[]{new UIArtEntry{screen=UIArtScreen.Shared,part=UIArtPart.Target,sprite=sprite},new UIArtEntry{screen=UIArtScreen.AirNode,part=UIArtPart.Target,sprite=sprite,tint=Color.cyan},new UIArtEntry{screen=UIArtScreen.AirSling,part=UIArtPart.Target,sprite=sprite,tint=Color.red}};
                EditorUtility.SetDirty(config);AssetDatabase.SaveAssets();AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
                var loaded=AssetDatabase.LoadAssetAtPath<UIArtConfiguration>(path);
                Assert.AreEqual(Color.cyan,loaded.Resolve(UIArtScreen.AirCast,UIArtPart.Target,UIArtState.Charging).tint);
                Assert.AreEqual(Color.red,loaded.Resolve(UIArtScreen.SlingEnemy,UIArtPart.Target).tint);
                Assert.IsNotNull(loaded.Resolve(UIArtScreen.AirNode,UIArtPart.Target).sprite);
            }
            finally{AssetDatabase.DeleteAsset(path);}
        }
        [Test] public void MissingAndPartialDeliveriesInheritWithoutInvisibleOverrides()
        {
            var config=ScriptableObject.CreateInstance<UIArtConfiguration>();
            var texture=new Texture2D(4,4);var sprite=Sprite.Create(texture,new Rect(0,0,4,4),Vector2.one*.5f);
            try
            {
                Assert.IsNull(config.Resolve(UIArtScreen.MainMenu,UIArtPart.Button));
                var shared=new UIArtEntry{screen=UIArtScreen.Shared,part=UIArtPart.Button,sprite=sprite};
                var incomplete=new UIArtEntry{screen=UIArtScreen.MainMenu,part=UIArtPart.Button,state=UIArtState.Focused};
                config.entries=new[]{shared,incomplete};
                Assert.AreSame(shared,config.Resolve(UIArtScreen.MainMenu,UIArtPart.Button,UIArtState.Focused));
                incomplete.sprite=sprite;
                Assert.AreSame(incomplete,config.Resolve(UIArtScreen.MainMenu,UIArtPart.Button,UIArtState.Focused));
                Assert.AreSame(shared,config.Resolve(UIArtScreen.Settings,UIArtPart.Button));
                Assert.IsNull(config.Resolve(UIArtScreen.AirNode,UIArtPart.Target));
            }
            finally{Object.DestroyImmediate(config);Object.DestroyImmediate(sprite);Object.DestroyImmediate(texture);}
        }
    }
}
