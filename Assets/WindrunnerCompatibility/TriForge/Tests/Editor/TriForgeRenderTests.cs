using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using Windrunner.TriForge.Editor;
using Object=UnityEngine.Object;

namespace Windrunner.TriForge.Tests
{
    public class TriForgeRenderTests
    {
        const string Output="Logs/TriForgeRepair";
        const string Variants="Assets/WindrunnerCompatibility/TriForge/Shaders/";
        [Serializable] public class Row { public string fixture,mode;public int lod,compatibility; public string reason;public bool drawerInitialized;public float meanDifference;public int magentaPixels; }
        [Serializable] public class Results { public List<Row> rows=new List<Row>(); }
        [Serializable] public class MigrationEntry { public string material,correctedShader; }
        [Serializable] public class Migration { public MigrationEntry[] entries; }
        [Test]
        public void SavedMaterialLinksUseCorrectedShaders()
        {
            var migration=JsonUtility.FromJson<Migration>(File.ReadAllText("Documentation/TriForgeMaterialMigration.json"));
            Assert.That(migration.entries,Is.Not.Empty);
            foreach(var entry in migration.entries)
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(entry.material);
                Assert.That(material,Is.Not.Null,entry.material);
                Assert.That(AssetDatabase.GetAssetPath(material.shader),Is.EqualTo(entry.correctedShader),entry.material);
            }
            foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{TriForgeShaderValidation.Source}))
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(material.shader.name,Is.Not.EqualTo("TriForge/Two Layer Blend"),material.name+": unmigrated/reimported material");
                Assert.That(material.shader.name,Is.Not.EqualTo("TriForge/Tree Bark"),material.name+": unmigrated/reimported material");
            }
        }
        static Shader Fixed(Shader source)
        {
            var path=Variants+Path.GetFileName(AssetDatabase.GetAssetPath(source));
            return AssetDatabase.LoadAssetAtPath<Shader>(path)??source;
        }
        static Shader Original(Shader shader)
        {
            if(!AssetDatabase.GetAssetPath(shader).StartsWith(Variants))return shader;
            return AssetDatabase.LoadAssetAtPath<Shader>("Assets/TriForge Assets/Fantasy Worlds - Common Files/Shaders/"+Path.GetFileName(AssetDatabase.GetAssetPath(shader)));
        }
        static Color32[] Capture(Camera camera,string path)
        {
            camera.Render();var old=RenderTexture.active;RenderTexture.active=camera.targetTexture;
            var texture=new Texture2D(camera.targetTexture.width,camera.targetTexture.height,TextureFormat.RGB24,false);
            try{texture.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());return texture.GetPixels32();}
            finally{RenderTexture.active=old;Object.DestroyImmediate(texture);}
        }
        static float Difference(Color32[] a,Color32[] b) => (float)a.Zip(b,(x,y)=>(Math.Abs(x.r-y.r)+Math.Abs(x.g-y.g)+Math.Abs(x.b-y.b))/765.0).Average();
        static bool DrawerInitialized() => (bool)typeof(GPUResidentDrawer).GetMethod("IsInitialized",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);

        [Test]
        public void CorrectedShadersPreserveAllVendorPassProgramsAndBufferLayouts()
        {
            foreach(var name in new[]{"TF_TwoLayerBlend.shader","TF_TreeBark.shader"})
            {
                var original=File.ReadAllText("Assets/TriForge Assets/Fantasy Worlds - Common Files/Shaders/"+name).Replace("\r\n","\n");
                var corrected=File.ReadAllText(Variants+name).Replace("\r\n","\n");
                Assert.That(corrected.Substring(corrected.IndexOf("SubShader",StringComparison.Ordinal)),Is.EqualTo(original.Substring(original.IndexOf("SubShader",StringComparison.Ordinal))),"Pass programs, UV/normal math, shadow/depth/LOD behavior and include dependencies must remain identical.");
                var buffers=System.Text.RegularExpressions.Regex.Matches(corrected,@"CBUFFER_START\(UnityPerMaterial\)(.*?)CBUFFER_END",System.Text.RegularExpressions.RegexOptions.Singleline).Cast<System.Text.RegularExpressions.Match>().Select(m=>m.Groups[1].Value).ToArray();
                Assert.That(buffers.Length,Is.EqualTo(10));Assert.That(buffers.Distinct().Count(),Is.EqualTo(1));
                var shader=AssetDatabase.LoadAssetAtPath<Shader>(Variants+name);var material=new Material(shader);
                try
                {
                    var fields=name.Contains("TwoLayer")?new[]{"_TopTexture0_ST","_TopTexture6_ST","_TopTexture7_ST"}:new[]{"_TopTexture0_ST","_TopTexture1_ST","_TopTexture2_ST"};
                    foreach(var field in fields){Assert.That(material.HasProperty(field),Is.True);Assert.That(material.GetVector(field),Is.EqualTo(Vector4.zero));}
                }
                finally{Object.DestroyImmediate(material);}
            }
        }

        [UnityTest]
        public IEnumerator RenderedLodsPreserveAppearanceWithDrawerEnabled()
        {
            Directory.CreateDirectory(Output);
            var setup=EditorSceneManager.GetSceneManagerSetup();
            var originalPipeline=QualitySettings.renderPipeline;
            var pipeline=Object.Instantiate((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline);
            pipeline.hideFlags=HideFlags.HideAndDontSave;
            var originalAsync=ShaderUtil.allowAsyncCompilation;
            RenderTexture rt=null;var owned=new List<Material>();var results=new Results();
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                pipeline.useSRPBatcher=true;pipeline.gpuResidentDrawerMode=GPUResidentDrawerMode.Disabled;
                QualitySettings.renderPipeline=pipeline;ShaderUtil.allowAsyncCompilation=false;
                var camera=new GameObject("Disposable TriForge camera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.14f,.18f,.23f);camera.nearClipPlane=.01f;
                rt=new RenderTexture(960,720,24);rt.Create();camera.targetTexture=rt;
                var light=new GameObject("Disposable sun").AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;light.shadows=LightShadows.Soft;light.transform.rotation=Quaternion.Euler(45,-25,0);
                RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.35f,.35f,.35f);
                var fixtures=new[]{"P_FW01_CampProps_Sack_A_01","P_FW01_CampProp_Hook","P_FW01_Tree_B_01_Autumn","P_FW01_Tree_B_01_Winter","P_fwOF_Rock_L_01_Winter"};
                foreach(var fixture in fixtures)
                {
                    var path=AssetDatabase.FindAssets(fixture+" t:Prefab",new[]{TriForgeShaderValidation.Source}).Select(AssetDatabase.GUIDToAssetPath).First(p=>Path.GetFileNameWithoutExtension(p)==fixture);
                    var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                    var renderers=go.GetComponentsInChildren<MeshRenderer>(true);var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                    camera.transform.position=bounds.center+new Vector3(.9f,.55f,-1.4f).normalized*Mathf.Max(.3f,bounds.extents.magnitude*2.8f);camera.transform.LookAt(bounds.center);
                    var sourceMaterials=renderers.Select(r=>r.sharedMaterials).ToArray();var lodGroups=go.GetComponentsInChildren<LODGroup>();int lodCount=Math.Max(1,lodGroups.Select(l=>l.lodCount).DefaultIfEmpty(1).Max());
                    for(int lod=0;lod<lodCount;lod++)
                    {
                        foreach(var group in lodGroups)group.ForceLOD(Math.Min(lod,group.lodCount-1));
                        Color32[] original=null,correctedOff=null;
                        foreach(var mode in new[]{"original-off","corrected-off","corrected-on"})
                        {
                            pipeline.gpuResidentDrawerMode=mode=="corrected-on"?GPUResidentDrawerMode.InstancedDrawing:GPUResidentDrawerMode.Disabled;
                            for(int r=0;r<renderers.Length;r++)
                                renderers[r].sharedMaterials=sourceMaterials[r].Select(m=>{var copy=new Material(m);copy.shader=mode=="original-off"?Original(m.shader):Fixed(m.shader);owned.Add(copy);return copy;}).ToArray();
                            Assert.That(GraphicsSettings.currentRenderPipeline,Is.SameAs(pipeline));
                            typeof(GPUResidentDrawer).GetMethod("Reinitialize",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
                            for(int frame=0;frame<12;frame++){EditorApplication.QueuePlayerLoopUpdate();camera.Render();yield return null;}
                            var pixels=Capture(camera,Output+"/"+fixture+"-lod"+lod+"-"+mode+".png");
                            if(mode=="original-off")original=pixels;if(mode=="corrected-off")correctedOff=pixels;
                            var material=renderers.First(r=>r.enabled).sharedMaterial;
                            var row=new Row{fixture=fixture,mode=mode,lod=lod,drawerInitialized=DrawerInitialized(),compatibility=TriForgeShaderValidation.Compatibility(material.shader),reason=TriForgeShaderValidation.Reason(material.shader),meanDifference=Difference(mode=="corrected-on"?correctedOff:original,pixels),magentaPixels=pixels.Count(c=>c.r>220&&c.b>220&&c.g<40)};
                            results.rows.Add(row);File.WriteAllText(Output+"/render-results.json",JsonUtility.ToJson(results,true));
                            Assert.That(row.drawerInitialized,Is.EqualTo(mode=="corrected-on"),"Diagnostic drawer mode differs from requested mode");
                            Assert.That(row.magentaPixels,Is.Zero,fixture+" "+mode);
                            Assert.That(row.meanDifference,Is.LessThan(.01f),fixture+" appearance changed: "+mode);
                            if(mode=="corrected-on"){Assert.That(row.drawerInitialized,Is.True,"GPU Resident Drawer did not actually initialize");Assert.That(row.compatibility,Is.Zero,row.reason);}
                        }
                    }
                    Object.DestroyImmediate(go);
                }
            }
            finally
            {
                QualitySettings.renderPipeline=originalPipeline;ShaderUtil.allowAsyncCompilation=originalAsync;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                foreach(var material in owned)if(material)Object.DestroyImmediate(material);
                if(rt){rt.Release();Object.DestroyImmediate(rt);}Object.DestroyImmediate(pipeline);
                if(setup.Any(s=>s.isLoaded&&s.isActive))EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        [UnityTest]
        public IEnumerator ImportedShaderKeywordGroupsRenderWithDrawer()
        {
            var setup=EditorSceneManager.GetSceneManagerSetup();var originalPipeline=QualitySettings.renderPipeline;
            var pipeline=Object.Instantiate((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline);pipeline.hideFlags=HideFlags.HideAndDontSave;
            var oldAsync=ShaderUtil.allowAsyncCompilation;RenderTexture rt=null;Material sample=null;
            var results=new Results();
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                pipeline.gpuResidentDrawerMode=GPUResidentDrawerMode.InstancedDrawing;pipeline.useSRPBatcher=true;QualitySettings.renderPipeline=pipeline;
                ShaderUtil.allowAsyncCompilation=false;
                var camera=new GameObject("Disposable shader audit camera").AddComponent<Camera>();camera.transform.position=new Vector3(0,0,-4);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.gray;
                rt=new RenderTexture(256,256,24);rt.Create();camera.targetTexture=rt;
                var light=new GameObject("Disposable shader audit light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;
                var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);var renderer=sphere.GetComponent<Renderer>();
                var materials=AssetDatabase.FindAssets("t:Material",new[]{TriForgeShaderValidation.Source}).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>).Where(m=>m&&Original(m.shader).name.StartsWith("TriForge/")).GroupBy(m=>Original(m.shader).name+"|"+string.Join(";",m.shaderKeywords.OrderBy(k=>k))).Select(g=>g.First()).ToArray();
                foreach(var source in materials)
                {
                    if(sample)Object.DestroyImmediate(sample);sample=new Material(source);sample.shader=Fixed(source.shader);renderer.sharedMaterial=sample;
                    typeof(GPUResidentDrawer).GetMethod("Reinitialize",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
                    for(int frame=0;frame<8;frame++){EditorApplication.QueuePlayerLoopUpdate();camera.Render();yield return null;}
                    var row=new Row{fixture=source.name+" / "+sample.shader.name,mode="drawer-on",drawerInitialized=DrawerInitialized(),compatibility=TriForgeShaderValidation.Compatibility(sample.shader),reason=TriForgeShaderValidation.Reason(sample.shader)};
                    results.rows.Add(row);File.WriteAllText(Output+"/keyword-audit.json",JsonUtility.ToJson(results,true));
                    Assert.That(row.drawerInitialized,Is.True);Assert.That(row.compatibility,Is.Zero,row.fixture+": "+row.reason);
                    Assert.That(ShaderUtil.GetShaderMessages(sample.shader).Any(m=>m.severity.ToString()=="Error"),Is.False,row.fixture);
                }
            }
            finally
            {
                QualitySettings.renderPipeline=originalPipeline;ShaderUtil.allowAsyncCompilation=oldAsync;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                if(sample)Object.DestroyImmediate(sample);if(rt){rt.Release();Object.DestroyImmediate(rt);}Object.DestroyImmediate(pipeline);
                if(setup.Any(s=>s.isLoaded&&s.isActive))EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }
    }
}
