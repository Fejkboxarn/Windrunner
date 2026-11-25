using System;
using UnityEditor;
using UnityEngine;
namespace Windrunner.Production.Editor
{
    public static class UIArtImport
    {
        [MenuItem("Tools/Windrunner/UI Artwork/Prepare Selected Artist PNGs")]
        public static void PrepareSelected()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Import artwork outside Play Mode.");
            int count=0;
            foreach(var item in Selection.objects)
            {
                string path=AssetDatabase.GetAssetPath(item);
                if(!path.StartsWith("Assets/Windrunner/UI/ArtistAssets/",StringComparison.Ordinal) || !path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))
                {Debug.LogWarning("Skipped: select PNGs inside Assets/Windrunner/UI/ArtistAssets. Source/vendor artwork is never reimported by this command.");continue;}
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(!importer)continue;
                importer.textureType=TextureImporterType.Sprite;
                // Existing slices, pivots, borders, platform overrides and max size are retained.
                importer.alphaIsTransparency=true;importer.alphaSource=TextureImporterAlphaSource.FromInput;
                importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;importer.sRGBTexture=true;
                importer.SaveAndReimport();count++;
            }
            Debug.Log("Prepared "+count+" artist PNGs. Inspect alpha and Sprite Editor borders before assigning. SVG requires a separately verified importer; PNG is the supported runtime delivery.");
        }
    }
    [CustomPropertyDrawer(typeof(UIArtEntry))]
    public sealed class UIArtEntryDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property,GUIContent label)
        {return property.isExpanded?EditorGUIUtility.singleLineHeight*11+20:EditorGUIUtility.singleLineHeight;}
        public override void OnGUI(Rect rect,SerializedProperty property,GUIContent label)
        {
            var screen=property.FindPropertyRelative("screen");var part=property.FindPropertyRelative("part");var state=property.FindPropertyRelative("state");
            string title=screen.enumDisplayNames[screen.enumValueIndex]+" / "+part.enumDisplayNames[part.enumValueIndex]+" / "+state.enumDisplayNames[state.enumValueIndex];
            if(!property.FindPropertyRelative("sprite").objectReferenceValue)title+=" (placeholder / inherited)";
            EditorGUI.BeginProperty(rect,label,property);rect.height=EditorGUIUtility.singleLineHeight;
            property.isExpanded=EditorGUI.Foldout(rect,property.isExpanded,title,true);
            if(property.isExpanded)
            {
                EditorGUI.indentLevel++;
                foreach(string field in new[]{"screen","part","state","sprite","material","tint","scale","offset","sliced"})
                {rect.y+=EditorGUIUtility.singleLineHeight+2;EditorGUI.PropertyField(rect,property.FindPropertyRelative(field));}
                EditorGUI.indentLevel--;
            }
            EditorGUI.EndProperty();
        }
    }
}
