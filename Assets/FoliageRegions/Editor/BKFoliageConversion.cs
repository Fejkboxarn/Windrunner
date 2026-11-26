using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Windrunner.Foliage.Editor
{
    // Asset-only conversion. Never visits or replaces scene objects or Terrain prototypes.
    public static class BKFoliageConversion
    {
        public const string Root = "Assets/FoliageRegions/BK/Library";
        static readonly string[] Families = { "Grass", "Vegetation Leaves", "Vegetation Trunk", "Impostor" };
        public static string ShaderName(Material source)
        {
            if (!source || !source.shader || !Families.Any(f => source.shader.name == "BK/" + f)) return null;
            return "Windrunner/Environment/BK Regional " + source.shader.name.Substring(3).Replace(" ", "");
        }
        public static string Preview(Object source)
        {
            string path = AssetDatabase.GetAssetPath(source);
            if (!BKFoliageAudit.Roots.Any(r => path.StartsWith(r + "/", StringComparison.Ordinal))) throw new InvalidOperationException("Select an original Oasis or Mesa prefab/material asset.");
            var prefab = source as GameObject;
            if (prefab && PrefabUtility.GetPrefabAssetType(prefab) == PrefabAssetType.NotAPrefab) throw new InvalidOperationException("Select a prefab asset, not a scene instance.");
            var mats = prefab ? prefab.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Distinct().ToArray() : new[] { source as Material };
            if (!mats.Any(m => ShaderName(m) != null)) throw new InvalidOperationException("No audited BK foliage shaders found.");
            if (prefab && prefab.GetComponentsInChildren<MonoBehaviour>(true).Length != 0) throw new InvalidOperationException("Prefabs with behaviours require a separate review; environment managers are never copied.");
            if (prefab)
                foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh = filter.sharedMesh;
                    if (!mesh || mesh.colors.Length != mesh.vertexCount || mesh.uv.Length != mesh.vertexCount) throw new InvalidOperationException("Missing required vertex colors/UV0: " + filter.name);
                    if (mesh.uv4.Length != 0) throw new InvalidOperationException("UV3 already in use; no channel may be overwritten: " + filter.name);
                }
            return path + "\n" + string.Join("\n", mats.Select(m => (m ? m.name : "MISSING") + ": " + (ShaderName(m) ?? "KEEP ORIGINAL (unsupported)"))) +
                "\nRetain all texture/property values, create shared material copies and root-anchor mesh copies; linked prefab variant retains LODs. No scene replacement. Material-only copies require a prepared UV3 mesh. Review wind and impostor transitions in the comparison scene.";
        }
        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = path.Substring(0, path.LastIndexOf('/')); Folder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(path.LastIndexOf('/') + 1));
        }
        static string Key(Object obj)
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out string guid, out long id);
            return guid + "_" + id.ToString().Replace('-', 'n');
        }
        public static Material MaterialCopy(Material source)
        {
            var shader = ShaderName(source); if (shader == null) return source;
            Folder(Root + "/Materials");
            var path = Root + "/Materials/" + source.name + "_" + Key(source) + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path); if (existing) return existing;
            if (File.Exists(path)) throw new IOException("Refusing to overwrite " + path);
            var resolved = Shader.Find(shader); if (!resolved) throw new InvalidOperationException("Missing adapter shader " + shader);
            var copy = new Material(source) { name = source.name + " Regional", shader = resolved, enableInstancing = true };
            NormalizeMissingReferences(source,copy);
            AssetDatabase.CreateAsset(copy, path); return copy;
        }
        public static void NormalizeMissingReferences(Material source,Material copy)
        {
            // Broken imported references already resolve to shader defaults. Make that fallback
            // explicit in OUR copies, never rewrite the purchased material or guess a texture.
            var yaml=File.ReadAllText(AssetDatabase.GetAssetPath(source));
            foreach(Match match in Regex.Matches(yaml,@"- ([_A-Za-z0-9]+):\s*\r?\n\s*m_Texture: \{fileID: [-0-9]+, guid: ([a-f0-9]{32})"))
            {
                string property=match.Groups[1].Value,guid=match.Groups[2].Value;
                if(!string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(guid))||guid.StartsWith("0000000000000000"))continue;
                if(copy.HasProperty(property)){copy.SetTexture(property,null);copy.SetTextureScale(property,source.GetTextureScale(property));copy.SetTextureOffset(property,source.GetTextureOffset(property));}
                else
                {
                    var so=new SerializedObject(copy);var entries=so.FindProperty("m_SavedProperties.m_TexEnvs");
                    for(int i=entries.arraySize-1;i>=0;i--)if(entries.GetArrayElementAtIndex(i).FindPropertyRelative("first").stringValue==property)entries.DeleteArrayElementAtIndex(i);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                Directory.CreateDirectory("Logs/BKFoliage");File.AppendAllText("Logs/BKFoliage/missing-source-references.txt",AssetDatabase.GetAssetPath(source)+" | "+property+" | "+guid+" | "+(copy.HasProperty(property)?"explicit existing shader-default fallback":"unused stale property removed from copy")+"\n");
            }
        }
        public static void NormalizeOwnedCopies()
        {
            foreach(var id in AssetDatabase.FindAssets("t:Material",BKFoliageAudit.Roots))
            {
                var source=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(id));if(ShaderName(source)==null)continue;
                var path=Root+"/Materials/"+source.name+"_"+Key(source)+".mat";var copy=AssetDatabase.LoadAssetAtPath<Material>(path);if(!copy)continue;
                NormalizeMissingReferences(source,copy);EditorUtility.SetDirty(copy);AssetDatabase.SaveAssetIfDirty(copy);
            }
        }
        public static Mesh MeshCopy(Mesh source)
        {
            Folder(Root + "/Meshes");
            var path = Root + "/Meshes/" + Key(source) + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (existing) return existing;
            if (File.Exists(path)) throw new IOException("Refusing to overwrite " + path);
            var copy = Object.Instantiate(source); copy.name = source.name + " Regional Root Anchor";
            var b = source.bounds;
            copy.uv4 = source.vertices.Select(v => new Vector2(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(b.min.y, b.min.y + Mathf.Max(.001f, b.size.y * .15f), v.y)), 0)).ToArray();
            // Vertex shader motion otherwise may be culled using undeformed source bounds.
            b.Expand(2); copy.bounds = b;
            AssetDatabase.CreateAsset(copy, path); return copy;
        }
        public static Object Convert(Object source)
        {
            Preview(source); // Always revalidate even when called after a dry run.
            if (source is Material material) return MaterialCopy(material);
            var prefab = (GameObject)source;
            Folder(Root + "/Prefabs");
            string path = Root + "/Prefabs/" + prefab.name + "_" + Key(prefab) + ".prefab";
            if (File.Exists(path)) throw new IOException("Existing output is preserved: " + path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(MaterialCopy).ToArray();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
                foreach (var filter in instance.GetComponentsInChildren<MeshFilter>(true))
                {
                    filter.sharedMesh = MeshCopy(filter.sharedMesh);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                }
                var result = PrefabUtility.SaveAsPrefabAsset(instance, path);
                File.AppendAllText("Logs/BKFoliage/conversion-manifest.txt", AssetDatabase.GetAssetPath(source) + " -> " + path + "\n");
                return result;
            }
            finally { Object.DestroyImmediate(instance); }
        }
    }

    public sealed class BKFoliageConversionWindow : EditorWindow
    {
        Object[] sources = Array.Empty<Object>(); string report = "Select original BK foliage prefab/material assets, then inspect selection."; Vector2 scroll;
        BKFoliagePreview preview;bool showConverted;
        void OnDisable(){preview?.Dispose();preview=null;}
        void RefreshPreview(){preview?.Dispose();preview=null;if(sources.FirstOrDefault() is GameObject prefab)preview=new BKFoliagePreview(prefab,showConverted);}
        [MenuItem("Tools/Windrunner/Environment/BK Foliage Compatibility")]
        static void Open() => GetWindow<BKFoliageConversionWindow>("BK Foliage Compatibility");
        void OnGUI()
        {
            EditorGUILayout.HelpBox("Project-owned copies only. Original palettes, normals and material slots are retained. No scene or Terrain changes. Preview is a dry-run mapping; compare rendered assets in the disposable scene before world placement.", MessageType.Info);
            if (GUILayout.Button("Inspect selected assets (dry run)"))
            {
                preview?.Dispose();preview=null;
                sources = Array.Empty<Object>();
                try { var selected = Selection.objects; report = string.Join("\n\n", selected.Select(BKFoliageConversion.Preview)); sources = selected; RefreshPreview(); }
                catch (Exception e) { report = e.Message; }
            }
            if(sources.FirstOrDefault() is GameObject)
            {
                bool next=GUILayout.Toolbar(showConverted?1:0,new[]{"Original preview","Proposed regional preview"})==1;
                if(next!=showConverted){showConverted=next;RefreshPreview();}
                preview?.Draw(GUILayoutUtility.GetRect(160,220,GUILayout.ExpandWidth(true)));
                EditorGUILayout.HelpBox("Isolated first-prefab preview. Uses current wind globals without changing them; compare wind settings in the disposable scene. No files are created by preview.",MessageType.None);
            }
            scroll = EditorGUILayout.BeginScrollView(scroll); EditorGUILayout.TextArea(report); EditorGUILayout.EndScrollView();
            using (new EditorGUI.DisabledScope(sources.Length == 0))
                if (GUILayout.Button("Generate compatible copies...") && EditorUtility.DisplayDialog("Create regional BK copies", report + "\n\nExisting outputs will not be overwritten. Continue?", "Create copies", "Cancel"))
                {
                    try { Directory.CreateDirectory("Logs/BKFoliage"); foreach (var source in sources) BKFoliageConversion.Convert(source); report = "Created compatible assets under " + BKFoliageConversion.Root; }
                    catch (Exception e) { report = "Stopped; existing/new outputs preserved. " + e.Message; }
                    sources = Array.Empty<Object>();
                }
        }
    }
}
