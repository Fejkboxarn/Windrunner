using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.Universal.Internal;
using UnityEngine.TestTools;
using Windrunner.Foliage.Editor;
using Object = UnityEngine.Object;
using Debug = UnityEngine.Debug;

namespace Windrunner.Foliage.Tests
{
    public class BKFoliageTests
    {
        const string Output = "Logs/BKFoliage";
        [Test] public void VariantsPreserveSourceContractsAndRootAnchors()
        {
            foreach (var path in AssetDatabase.FindAssets("t:Prefab",BKFoliageAudit.Roots).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.Contains("/Plants/")||p.Contains("/Trees/")))
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(path); var copy = BKFoliageDemonstration.Converted(path);
                Assert.That(PrefabUtility.GetPrefabAssetType(copy), Is.EqualTo(PrefabAssetType.Variant));
                var sr = source.GetComponentsInChildren<Renderer>(true); var cr = copy.GetComponentsInChildren<Renderer>(true);
                Assert.That(cr.Length, Is.EqualTo(sr.Length));
                Assert.That(copy.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
                for(int i=0;i<sr.Length;i++)
                {
                    Assert.That(cr[i].sharedMaterials.Length, Is.EqualTo(sr[i].sharedMaterials.Length));
                    for(int j=0;j<sr[i].sharedMaterials.Length;j++)
                    {
                        var a=sr[i].sharedMaterials[j];var b=cr[i].sharedMaterials[j];
                        Assert.That(b.shader.name, Is.EqualTo(BKFoliageConversion.ShaderName(a) ?? a.shader.name));
                        foreach(var name in a.GetTexturePropertyNames()) { if(!a.HasProperty(name))continue; Assert.That(b.GetTexture(name), Is.EqualTo(a.GetTexture(name)),name); Assert.That(b.GetTextureScale(name),Is.EqualTo(a.GetTextureScale(name)),name+" scale"); Assert.That(b.GetTextureOffset(name),Is.EqualTo(a.GetTextureOffset(name)),name+" offset"); }
                    }
                    var sm=sr[i].GetComponent<MeshFilter>()?.sharedMesh;var cm=cr[i].GetComponent<MeshFilter>()?.sharedMesh;if(!sm)continue;
                    Assert.That(cm.vertices, Is.EqualTo(sm.vertices));Assert.That(cm.colors, Is.EqualTo(sm.colors));Assert.That(cm.uv, Is.EqualTo(sm.uv));Assert.That(cm.triangles, Is.EqualTo(sm.triangles));
                    Assert.That(cm.uv4.Length, Is.EqualTo(sm.vertexCount));Assert.That(sm.uv4.Length, Is.Zero);
                    var vertices=sm.vertices;var anchors=cm.uv4;for(int v=0;v<sm.vertexCount;v++)if(vertices[v].y<=sm.bounds.min.y+.00001f)Assert.That(anchors[v].x,Is.LessThan(.001f));
                }
                var sl=source.GetComponentsInChildren<LODGroup>(true);var cl=copy.GetComponentsInChildren<LODGroup>(true);Assert.That(cl.Length,Is.EqualTo(sl.Length));
                for(int i=0;i<sl.Length;i++)Assert.That(cl[i].GetLODs().Select(l=>l.screenRelativeTransitionHeight),Is.EqualTo(sl[i].GetLODs().Select(l=>l.screenRelativeTransitionHeight)));
            }
        }
        [Test] public void ConversionRejectsSceneObjectsAndPreservesExistingOutputs()
        {
            var go=new GameObject("disposable");try{Assert.Throws<InvalidOperationException>(()=>BKFoliageConversion.Preview(go));}finally{Object.DestroyImmediate(go);}
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(BKFoliageDemonstration.Examples[0]);
            var path=AssetDatabase.GetAssetPath(BKFoliageDemonstration.Converted(BKFoliageDemonstration.Examples[0]));var before=File.ReadAllBytes(path);
            Assert.Throws<IOException>(()=>BKFoliageConversion.Convert(source));Assert.That(File.ReadAllBytes(path),Is.EqualTo(before));
        }
        [Test] public void IsolatedPreviewDoesNotPersistAssetsOrSceneObjects()
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(BKFoliageDemonstration.Examples[0]);var path=AssetDatabase.GetAssetPath(source);var bytes=File.ReadAllBytes(path);
            int count=Directory.GetFiles(BKFoliageConversion.Root,"*",SearchOption.AllDirectories).Length;
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();bool dirty=scene.isDirty;var objects=scene.GetRootGameObjects().Length;
            for(int i=0;i<3;i++){using(var preview=new BKFoliagePreview(source,false)){}using(var preview=new BKFoliagePreview(source,true)){}}
            Assert.That(File.ReadAllBytes(path),Is.EqualTo(bytes));Assert.That(scene.isDirty,Is.EqualTo(dirty));Assert.That(scene.GetRootGameObjects().Length,Is.EqualTo(objects));Assert.That(Directory.GetFiles(BKFoliageConversion.Root,"*",SearchOption.AllDirectories).Length,Is.EqualTo(count));
        }
        static Color32[] Capture(Camera camera,string name)
        {
            camera.Render();var previous=RenderTexture.active;RenderTexture.active=camera.targetTexture;var t=new Texture2D(640,480,TextureFormat.RGB24,false);
            try{t.ReadPixels(new Rect(0,0,640,480),0,0);t.Apply();File.WriteAllBytes(Output+"/"+name+".png",t.EncodeToPNG());return t.GetPixels32();}
            finally{RenderTexture.active=previous;Object.DestroyImmediate(t);}
        }
        static double Delta(Color32[] a,Color32[] b)=>a.Zip(b,(x,y)=>(Math.Abs(x.r-y.r)+Math.Abs(x.g-y.g)+Math.Abs(x.b-y.b))/765d).Average();
        static void OriginalWind(float strength)
        {
            foreach(var p in new[]{"WindPower","MicroPower"})Shader.SetGlobalFloat(p,strength);
            Shader.SetGlobalFloat("WindSpeed",1);Shader.SetGlobalFloat("WindBurstsPower",1);Shader.SetGlobalFloat("WindBurstsSpeed",2);Shader.SetGlobalFloat("WindBurstsScale",3);Shader.SetGlobalFloat("MicroSpeed",1);Shader.SetGlobalFloat("MicroFrequency",2);Shader.SetGlobalFloat("GrassRenderDist",150);
        }
        [UnityTest] public IEnumerator TerrainInstancesAndComparableSubmission()
        {
            Directory.CreateDirectory(Output);var oldPath=AssetDatabase.GetAssetPath(QualitySettings.renderPipeline);
            var pipe=Object.Instantiate((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline);pipe.hideFlags=HideFlags.HideAndDontSave;
            var resources=new List<Object>{pipe};var results=new List<string>();
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);pipe.gpuResidentDrawerMode=GPUResidentDrawerMode.InstancedDrawing;QualitySettings.renderPipeline=pipe;
                var camera=new GameObject("terrain camera").AddComponent<Camera>();var rt=new RenderTexture(640,480,24);rt.Create();resources.Add(rt);camera.targetTexture=rt;camera.transform.position=new Vector3(8,7,-7);camera.transform.LookAt(new Vector3(8,0,8));
                var light=new GameObject("sun").AddComponent<Light>();light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(45,-30,0);
                var script=AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/TriForge Assets/Fantasy Worlds - Common Files/Scripts/TFFWFoliageController.cs");var global=(MonoBehaviour)new GameObject("global").AddComponent(script.GetClass());
                var env=new GameObject("environment").AddComponent<FoliageEnvironment>();env.globalController=global;env.RefreshControllers();
                var profile=ScriptableObject.CreateInstance<FoliageEnvironmentProfile>();resources.Add(profile);profile.overrides=FoliageOverrides.Tint;profile.tint=Color.red;profile.tintStrength=1;
                var region=new GameObject("region").AddComponent<FoliageEnvironmentVolume>();region.profile=profile;region.size=Vector3.one*200;
                var data=new TerrainData{heightmapResolution=33,size=new Vector3(16,2,16)};resources.Add(data);data.SetDetailResolution(32,8);data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
                var grass=BKFoliageDemonstration.Converted(BKFoliageDemonstration.Examples[2]);var tree=BKFoliageDemonstration.Converted(BKFoliageDemonstration.Examples[5]);
                data.detailPrototypes=new[]{new DetailPrototype{prototype=grass,usePrototypeMesh=true,useInstancing=true,renderMode=DetailRenderMode.VertexLit,minWidth=4,maxWidth=4,minHeight=4,maxHeight=4,healthyColor=Color.white,dryColor=Color.white}};
                data.treePrototypes=new[]{new TreePrototype{prefab=tree}};
                data.treeInstances=new[]{new TreeInstance{position=new Vector3(.5f,0,.8f),prototypeIndex=0,widthScale=.3f,heightScale=.3f,color=Color.white,lightmapColor=Color.white}};
                var density=new int[32,32];for(int y=0;y<32;y++)for(int x=0;x<32;x++)density[y,x]=(x+y)%3==0?1:0;data.SetDetailLayer(0,0,0,density);
                var terrain=Terrain.CreateTerrainGameObject(data).GetComponent<Terrain>();terrain.detailObjectDistance=100;terrain.treeDistance=100;terrain.treeBillboardDistance=100;terrain.detailObjectDensity=1;
                Assert.That(data.ComputeDetailInstanceTransforms(0,0,0,1,out var bounds).Length,Is.GreaterThan(0));
                for(int k=0;k<10;k++){camera.Render();yield return null;}
                foreach(var kind in new[]{"details","trees"})
                {
                    terrain.detailObjectDensity=kind=="details"?1:0;terrain.treeDistance=kind=="trees"?100:0;
                    // Instanced details do not reliably follow the legacy density multiplier.
                    // Isolate the actual disposable instance data so grass cannot satisfy the tree assertion.
                    if(kind=="trees"){data.SetDetailLayer(0,0,0,new int[32,32]);terrain.detailObjectDistance=0;terrain.Flush();Assert.That(data.GetDetailLayer(0,0,32,32,0).Cast<int>().Sum(),Is.Zero);}
                    for(int k=0;k<8;k++){camera.Render();yield return null;}
                    env.preview=false;env.Publish();var baseline=Capture(camera,"terrain-"+kind+"-global");env.preview=true;env.Publish();for(int k=0;k<4;k++){camera.Render();yield return null;}
                    var tinted=Capture(camera,"terrain-"+kind+"-regional");Assert.That(Delta(baseline,tinted),Is.GreaterThan(.00001),kind);Assert.That(tinted.Count(c=>c.r>220&&c.b>220&&c.g<40),Is.Zero);
                    results.Add(kind+" regional difference="+Delta(baseline,tinted));
                }
                terrain.gameObject.SetActive(false);env.preview=false;env.Publish();OriginalWind(0);
                camera.transform.position=new Vector3(6,5,-5);camera.transform.LookAt(new Vector3(6,0,5));
                foreach(var path in new[]{BKFoliageDemonstration.Examples[2],AssetDatabase.GetAssetPath(grass)})
                {
                    var group=new GameObject("128-instance comparable workload");var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    for(int n=0;n<128;n++){var go=(GameObject)PrefabUtility.InstantiatePrefab(asset);go.transform.SetParent(group.transform);go.transform.position=new Vector3(n%16*.7f,0,n/16*.7f);go.transform.localScale=Vector3.one*2;}
                    for(int k=0;k<12;k++){camera.Render();yield return null;}
                    var samples=new List<double>();var watch=new Stopwatch();for(int n=0;n<80;n++){watch.Restart();env.Publish();camera.Render();watch.Stop();samples.Add(watch.Elapsed.TotalMilliseconds);}samples.Sort();
                    results.Add(path+" 128 prefabs CPU publish+render median="+samples[40]+" p95="+samples[75]+" Editor drawCalls="+UnityStats.drawCalls);
                    Capture(camera,path==BKFoliageDemonstration.Examples[2]?"dense-original":"dense-regional");Object.DestroyImmediate(group);yield return null;
                }
                File.WriteAllLines(Output+"/terrain-and-submission.txt",results);
            }
            finally{QualitySettings.renderPipeline=string.IsNullOrEmpty(oldPath)?null:AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(oldPath);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);foreach(var resource in resources)if(resource)Object.DestroyImmediate(resource);}
        }
        [UnityTest] public IEnumerator RenderedPaletteWindAndDrawerCompatibility()
        {
            Directory.CreateDirectory(Output);var oldPath=AssetDatabase.GetAssetPath(QualitySettings.renderPipeline);var async=ShaderUtil.allowAsyncCompilation;
            var pipe=Object.Instantiate((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline);pipe.hideFlags=HideFlags.HideAndDontSave;RenderTexture rt=null;var records=new List<string>();
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);ShaderUtil.allowAsyncCompilation=false;QualitySettings.renderPipeline=pipe;pipe.useSRPBatcher=true;
                var camera=new GameObject("test camera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.16f,.19f,.23f);camera.nearClipPlane=.01f;
                rt=new RenderTexture(640,480,24);rt.Create();camera.targetTexture=rt;
                var light=new GameObject("sun").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.2f;light.transform.rotation=Quaternion.Euler(40,-35,0);light.shadows=LightShadows.Soft;
                var profile=ScriptableObject.CreateInstance<FoliageEnvironmentProfile>();profile.overrides=FoliageOverrides.Strength|FoliageOverrides.Direction|FoliageOverrides.Tint;profile.tintStrength=0;
                var volume=new GameObject("test region").AddComponent<FoliageEnvironmentVolume>();volume.profile=profile;volume.size=Vector3.one*100;volume.windYaw=90;
                var script=AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/TriForge Assets/Fantasy Worlds - Common Files/Scripts/TFFWFoliageController.cs");
                var controller=(MonoBehaviour)new GameObject("only global owner").AddComponent(script.GetClass());
                var env=new GameObject("regional owner").AddComponent<FoliageEnvironment>();env.globalController=controller;env.RefreshControllers();
                foreach(var mode in new[]{GPUResidentDrawerMode.Disabled,GPUResidentDrawerMode.InstancedDrawing})
                {
                    pipe.gpuResidentDrawerMode=mode;typeof(GPUResidentDrawer).GetMethod("Reinitialize",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
                    for(int k=0;k<8;k++){camera.Render();yield return null;}
                    Assert.That(GraphicsSettings.currentRenderPipeline,Is.SameAs(pipe));Assert.That((bool)typeof(GPUResidentDrawer).GetMethod("IsInitialized",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null),Is.EqualTo(mode==GPUResidentDrawerMode.InstancedDrawing));
                    foreach(var path in BKFoliageDemonstration.Examples)
                    {
                        var original=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));var converted=(GameObject)PrefabUtility.InstantiatePrefab(BKFoliageDemonstration.Converted(path));
                        try
                        {
                            foreach(var l in original.GetComponentsInChildren<LODGroup>())l.ForceLOD(0);foreach(var l in converted.GetComponentsInChildren<LODGroup>())l.ForceLOD(0);
                            var b=original.GetComponentsInChildren<Renderer>().First().bounds;foreach(var r in original.GetComponentsInChildren<Renderer>())b.Encapsulate(r.bounds);
                            float size=Mathf.Max(b.size.y,Mathf.Max(b.size.x,b.size.z));camera.transform.position=b.center+new Vector3(0,size*.2f,-size*1.6f);camera.transform.LookAt(b.center);camera.farClipPlane=Mathf.Max(100,size*10);
                            string label=Path.GetFileNameWithoutExtension(path)+"-"+mode;
                            OriginalWind(0);profile.windStrength=0;profile.tintStrength=0;env.Publish();converted.SetActive(false);for(int k=0;k<3;k++){camera.Render();yield return null;}
                            var before=Capture(camera,label+"-original");original.SetActive(false);converted.SetActive(true);for(int k=0;k<3;k++){camera.Render();yield return null;}
                            var after=Capture(camera,label+"-neutral");double delta=Delta(before,after);records.Add(label+" static palette delta="+delta);
                            Assert.That(after.Count(c=>c.r>220&&c.b>220&&c.g<40),Is.Zero,"magenta "+label);Assert.That(delta,Is.LessThan(.015),"static appearance changed "+label);
                            profile.windStrength=.6f;env.Publish();var first=Capture(camera,label+"-wind-00");
                            for(int frame=1;frame<=10;frame++) {var deadline=EditorApplication.timeSinceStartup+.3;while(EditorApplication.timeSinceStartup<deadline)yield return null;env.Publish();Capture(camera,label+"-wind-"+frame.ToString("00"));}
                            var last=Capture(camera,label+"-wind-last");records.Add(label+" motion delta="+Delta(first,last));
                            // Some authored rigid cactus/trunk materials intentionally disable wind.
                            if(path.Contains("/Plants/"))Assert.That(Delta(first,last),Is.GreaterThan(.000001),"No visible regional motion "+label);
                            profile.windStrength=0;profile.tint=Color.red;profile.tintStrength=.7f;env.Publish();var tint=Capture(camera,label+"-tint");Assert.That(Delta(after,tint),Is.GreaterThan(.00001),"No regional tint "+label);
                            profile.tintStrength=0;env.Publish();
                            foreach(float strength in new[]{.1f,.6f,1.5f})foreach(float yaw in new[]{0f,90f,180f})
                            {profile.windStrength=strength;volume.windYaw=yaw;env.Publish();Capture(camera,label+"-strength"+strength.ToString(System.Globalization.CultureInfo.InvariantCulture)+"-yaw"+yaw);}
                            profile.windStrength=.6f;
                            if(path.Contains("Reeds1"))
                            {
                                foreach(var id in AssetDatabase.FindAssets("t:FoliageEnvironmentProfile",new[]{"Assets/FoliageRegions/Zone01/Profiles"}))
                                {var authored=AssetDatabase.LoadAssetAtPath<FoliageEnvironmentProfile>(AssetDatabase.GUIDToAssetPath(id));volume.profile=authored;env.Publish();Assert.That(env.ActiveCount,Is.EqualTo(1));Capture(camera,label+"-"+authored.name);}
                                volume.profile=profile;env.Publish();
                            }
                            var times=new List<double>();var watch=new Stopwatch();for(int k=0;k<40;k++){watch.Restart();env.Publish();camera.Render();watch.Stop();times.Add(watch.Elapsed.TotalMilliseconds);}times.Sort();records.Add(label+" CPU publish+render submission median="+times[20]+" p95="+times[37]);
                            foreach(var l in converted.GetComponentsInChildren<LODGroup>()) {for(int lod=0;lod<l.lodCount;lod++){l.ForceLOD(lod);Capture(camera,label+"-lod"+lod);}}
                        }
                        finally{Object.DestroyImmediate(original);Object.DestroyImmediate(converted);File.WriteAllLines(Output+"/render-results.txt",records);}
                    }
                }
                foreach(var id in AssetDatabase.FindAssets("t:Shader",new[]{"Assets/FoliageRegions/BK/Shaders"}))
                {
                    var shader=AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(id));
                    var errors=ShaderUtil.GetShaderMessages(shader).Where(m=>m.severity.ToString()=="Error").Select(m=>m.message).ToArray();Assert.That(errors,Is.Empty,shader.name);
                    int code=(int)typeof(ShaderUtil).GetMethod("GetSRPBatcherCompatibilityCode",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{shader,0});Debug.Log(shader.name+" SRP="+code);Assert.That(code,Is.Zero,shader.name);
                }
                Object.DestroyImmediate(profile);
            }
            finally{OriginalWind(0);QualitySettings.renderPipeline=string.IsNullOrEmpty(oldPath)?null:AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(oldPath);ShaderUtil.allowAsyncCompilation=async;EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);if(rt){rt.Release();Object.DestroyImmediate(rt);}Object.DestroyImmediate(pipe);}
        }
    }
}
