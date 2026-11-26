using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TerrainTools;
using UnityEngine;
using UnityEngine.TerrainTools;
namespace Windrunner.TerrainAuthoring.Editor
{
    public sealed class PaintTerrainColorTool : TerrainPaintToolWithOverlays<PaintTerrainColorTool>
    {
        [SerializeField] TerrainColorMode mode;
        [SerializeField] Color tint=new Color(.85f,1,.8f,1);
        [SerializeField] float rotation,falloff=.5f;
        [SerializeField] int resolution=512;
        TerrainColorPainting.Stroke stroke;
        Texture2D readableMask;Texture sourceMask;
        Terrain previewTerrain;Material previewOriginal,previewMaterial;
        string error;
        public override string GetName()=>"Paint Terrain Color";
        public override string GetDescription()=>"Paint independent linear terrain color: Darken, Lighten, Tint, Smooth or Erase. Terrain texture layers and heights are never edited.";
        public override TerrainCategory Category=>TerrainCategory.CustomBrushes;
        public override bool HasBrushMask=>true;
        public override bool HasBrushAttributes=>true;
        public override bool HasToolSettings=>true;
        public override void OnEnterToolMode(){Undo.undoRedoPerformed+=Repaint;EditorApplication.projectChanged+=ConfigurationChanged;EditorSceneManager.sceneSaving+=Saving;AssemblyReloadEvents.beforeAssemblyReload+=Finish;}
        public override void OnExitToolMode(){Finish();Undo.undoRedoPerformed-=Repaint;EditorApplication.projectChanged-=ConfigurationChanged;EditorSceneManager.sceneSaving-=Saving;AssemblyReloadEvents.beforeAssemblyReload-=Finish;}
        public override void OnDisable(){OnExitToolMode();}
        void Saving(UnityEngine.SceneManagement.Scene scene,string path)=>Finish();
        void ConfigurationChanged(){EndStroke();EndPreview();}
        void Repaint(){SceneView.RepaintAll();}
        void EndStroke(){var old=stroke;stroke=null;old?.Dispose();if(readableMask)DestroyImmediate(readableMask);readableMask=null;sourceMask=null;}
        void Finish(){EndStroke();EndPreview();if(readableMask)DestroyImmediate(readableMask);readableMask=null;sourceMask=null;}
        void EndPreview(){if(previewTerrain&&previewTerrain.materialTemplate==previewMaterial)previewTerrain.materialTemplate=previewOriginal;if(previewMaterial)DestroyImmediate(previewMaterial);previewTerrain=null;previewMaterial=null;}
        public override void OnInspectorGUI(Terrain terrain,IOnInspectorGUI context){OnToolSettingsGUI(terrain,context);context.ShowBrushesGUI(5,BrushGUIEditFlags.All);}
        public override void OnToolSettingsGUI(Terrain terrain,IOnInspectorGUI context)
        {
            mode=(TerrainColorMode)EditorGUILayout.EnumPopup("Operation",mode);if(mode==TerrainColorMode.Tint)tint=EditorGUILayout.ColorField("Tint multiplier",tint);
            rotation=EditorGUILayout.Slider("Rotation",rotation,-180,180);falloff=EditorGUILayout.Slider("Edge falloff",falloff,0,1);
            var b=terrain?terrain.GetComponent<TerrainColorBinding>():null;
            EditorGUILayout.HelpBox("Separate linear map; no height/splat/override changes. Setup and material activation are explicit. Paint all activated neighboring tiles in one stroke; unprepared tiles are not modified.",MessageType.Info);
            try
            {
                if(!b)
                {
                    resolution=EditorGUILayout.IntPopup("New map resolution",resolution,new[]{"64","128","256","512","1024","2048"},new[]{64,128,256,512,1024,2048});
                    GUILayout.Label($"RGBAHalf: {resolution*resolution*8/1048576f:F2} MiB GPU + readable CPU copy; Undo adds snapshots.");
                    if(GUILayout.Button(previewTerrain?"End material preview":"Preview neutral color shader"))
                    {if(previewTerrain)EndPreview();else{TerrainColorPainting.ValidateTerrain(terrain);previewOriginal=terrain.materialTemplate;if(previewOriginal&&previewOriginal.shader.name!="Universal Render Pipeline/Terrain/Lit")throw new InvalidOperationException("Custom source shader needs a separate compatibility audit.");previewTerrain=terrain;previewMaterial=previewOriginal?new Material(previewOriginal):new Material(Shader.Find(TerrainColorPainting.ShaderName));previewMaterial.shader=Shader.Find(TerrainColorPainting.ShaderName);previewMaterial.hideFlags=HideFlags.HideAndDontSave;terrain.materialTemplate=previewMaterial;}}
                    if(GUILayout.Button("Create independent color map…")){EndPreview();string path=EditorUtility.SaveFilePanelInProject("Create terrain color map",terrain.name+" Color","asset","Save under Assets/WindrunnerTerrain/ColorMaps; no existing asset is overwritten.","Assets/WindrunnerTerrain/ColorMaps");if(!string.IsNullOrEmpty(path))TerrainColorPainting.Create(terrain,path,resolution);}
                }
                else
                {
                    using(new EditorGUI.DisabledScope(true))EditorGUILayout.ObjectField("Color data",b.map,typeof(TerrainColorMap),false);
                    if(GUILayout.Button(terrain.materialTemplate==b.map?.paintedMaterial?"Disable color / restore original material":"Enable color material (Undoable)"))TerrainColorPainting.Activate(b,terrain.materialTemplate!=b.map.paintedMaterial);
                    if(GUILayout.Button("Preflight paint ownership (first scan may be slow)")){using(var check=new TerrainColorPainting.Stroke(new[]{b})){}error="Ownership validated; cached until unrelated assets change.";}
                    if(GUILayout.Button("Save painted data")){EndStroke();if(b.map&&b.map.texture)AssetDatabase.SaveAssetIfDirty(b.map.texture);}
                }
            }catch(Exception ex){error=ex.Message;}
            if(!string.IsNullOrEmpty(error))EditorGUILayout.HelpBox(error,MessageType.Warning);
        }
        public override void OnSceneGUI(Terrain terrain,IOnSceneGUI context)
        {if(Event.current.rawType==EventType.MouseUp)EndStroke();if(previewTerrain&&Selection.activeGameObject!=previewTerrain.gameObject)EndPreview();}
        public override void OnRenderBrushPreview(Terrain terrain,IOnSceneGUI context)
        {
            if(!context.hitValidTerrain||Event.current.type!=EventType.Repaint)return;
            var transform=TerrainPaintUtility.CalculateBrushTransform(terrain,context.raycastHit.textureCoord,context.brushSize,rotation);
            var paint=TerrainPaintUtility.BeginPaintHeightmap(terrain,transform.GetBrushXYBounds(),1);
            try{TerrainPaintUtilityEditor.DrawBrushPreview(paint,TerrainBrushPreviewMode.SourceRenderTexture,context.brushTexture,transform,TerrainPaintUtilityEditor.GetDefaultBrushPreviewMaterial(),0);}
            finally{TerrainPaintUtility.ReleaseContextResources(paint);}
        }
        Texture2D Mask(Texture source)
        {
            if(readableMask&&sourceMask==source)return readableMask;
            if(readableMask)DestroyImmediate(readableMask);sourceMask=source;if(!source)return null;
            var old=RenderTexture.active;var rt=RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGBFloat,RenderTextureReadWrite.Linear);
            try{Graphics.Blit(source,rt);RenderTexture.active=rt;readableMask=new Texture2D(source.width,source.height,TextureFormat.RGBAFloat,false,true){hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp};readableMask.ReadPixels(new Rect(0,0,source.width,source.height),0,0);readableMask.Apply(false,false);}
            finally{RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);}return readableMask;
        }
        public override bool OnPaint(Terrain terrain,IOnPaint context)
        {
            if(!context.hitValidTerrain)return false;
            try
            {
                EndPreview();if(stroke==null){TerrainColorPainting.Validate(terrain.GetComponent<TerrainColorBinding>());stroke=new TerrainColorPainting.Stroke(Terrain.activeTerrains.Select(t=>t.GetComponent<TerrainColorBinding>()).Where(b=>b&&b.map&&b.GetComponent<Terrain>().materialTemplate==b.map.paintedMaterial).ToArray());}
                var p=context.raycastHit.point;stroke.Dab(new Vector2(p.x,p.z),context.brushSize,context.brushStrength,rotation,falloff,mode,tint,Mask(context.brushTexture));error=null;
            }catch(Exception ex){EndStroke();error=ex.Message;Debug.LogWarning("Terrain color paint: "+error);}
            return false;
        }
    }
}
