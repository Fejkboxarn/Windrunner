using System;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Windrunner.Foliage.Editor;
using Object=UnityEngine.Object;
namespace Windrunner.Foliage.Tests
{
    public class FoliageRulesTests
    {
        SceneSetup[] sceneSetup;
        GameObject go;FoliageEnvironmentVolume v;FoliageEnvironmentProfile p;
        [SetUp] public void Setup(){sceneSetup=EditorSceneManager.GetSceneManagerSetup();EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);go=new GameObject("Disposable region");v=go.AddComponent<FoliageEnvironmentVolume>();p=ScriptableObject.CreateInstance<FoliageEnvironmentProfile>();v.profile=p;v.size=Vector3.one*10;v.blendDistance=10;}
        [TearDown] public void Cleanup(){Object.DestroyImmediate(go);Object.DestroyImmediate(p);if(sceneSetup.Length>0)EditorSceneManager.RestoreSceneManagerSetup(sceneSetup);}
        [Test] public void BoxAndSphereFalloffAndTransformsAreSpatial()
        {
            Assert.AreEqual(1,v.Weight(Vector3.zero));Assert.AreEqual(.5f,v.Weight(Vector3.right*10),.0001);Assert.AreEqual(0,v.Weight(Vector3.right*15));
            go.transform.SetPositionAndRotation(new Vector3(100,5,50),Quaternion.Euler(0,45,0));Assert.AreEqual(.5f,v.Weight(go.transform.position+go.transform.right*10),.0001);
            v.shape=FoliageVolumeShape.Sphere;v.radius=5;Assert.AreEqual(.5f,v.Weight(go.transform.position+Vector3.one.normalized*10),.0001);
            v.blendStrength=.4f;Assert.AreEqual(.4f,v.Weight(go.transform.position));
        }
        [Test] public void OppositeDirectionsRemainUnitLengthAndTakeDeterministicArc()
        {
            var d=FoliageEnvironment.BlendDirection(Vector3.forward,Vector3.back,.5f);Assert.AreEqual(1,d.magnitude,.0001);Assert.Less(d.x,-.99f);
            for(int i=0;i<=100;i++)Assert.AreEqual(1,FoliageEnvironment.BlendDirection(Vector3.forward,Vector3.back,i/100f).magnitude,.0001);
        }
        [Test] public void SpeedAndGustEditsPreserveIntegratedPhase()
        {
            p.overrides=FoliageOverrides.AnimationSpeed|FoliageOverrides.Gust;p.animationSpeed=2;p.gustFrequency=.5f;v.AdvanceClock(100);v.AdvanceClock(102);Assert.AreEqual(2,v.ClockOffset);
            double before=v.GustPhase;p.animationSpeed=.5f;p.gustFrequency=2;v.AdvanceClock(102);Assert.AreEqual(2,v.ClockOffset);Assert.AreEqual(before,v.GustPhase);v.AdvanceClock(104);Assert.AreEqual(1,v.ClockOffset);
        }
        [Test] public void UndoRestoresAuthoredVolumeWithoutTouchingProfile()
        {
            Undo.RecordObject(v,"Region test");v.radius=99;Undo.FlushUndoRecordObjects();Undo.PerformUndo();Assert.AreEqual(15,v.radius);Assert.AreEqual(.3f,p.windStrength);
        }
        [Test] public void OwnershipLimitsAndDisabledRegionsClearGpuState()
        {
            var legacyType=AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/TriForge Assets/Fantasy Worlds - Common Files/Scripts/TFFWFoliageController.cs").GetClass();
            var owner=new GameObject("Disposable owner");var defaults=new GameObject("Disposable globals");var extra=new GameObject("Duplicate owner");
            try
            {
                var env=owner.AddComponent<FoliageEnvironment>();env.globalController=(MonoBehaviour)defaults.AddComponent(legacyType);env.RefreshControllers();env.Publish();Assert.AreEqual(1,env.ActiveCount);
                v.enabled=false;env.Publish();Assert.Zero(Shader.GetGlobalInt("WR_FoliageCount"));v.enabled=true;
                extra.AddComponent<FoliageEnvironment>();env.Publish();Assert.Zero(Shader.GetGlobalInt("WR_FoliageCount"));
                Object.DestroyImmediate(extra);env.Publish();Assert.AreEqual(1,env.ActiveCount);
                env.enabled=false;Assert.Zero(Shader.GetGlobalInt("WR_FoliageCount"));
            }
            finally{Object.DestroyImmediate(owner);Object.DestroyImmediate(defaults);if(extra)Object.DestroyImmediate(extra);}
        }
        [Test] public void MaterialBufferLayoutsRemainIdenticalToAuditedSources()
        {
            foreach(var name in new[]{"TF_TreeBark","TF_TreeLeaf","TF_FWGrass"})
            {
                var source=(name=="TF_TreeBark"?"Assets/WindrunnerCompatibility/TriForge/Shaders/":"Assets/TriForge Assets/Fantasy Worlds - Common Files/Shaders/")+name+".shader";
                var original=System.IO.File.ReadAllText(source);var regional=System.IO.File.ReadAllText("Assets/FoliageRegions/Shaders/"+name+".shader");
                var pattern=@"CBUFFER_START\(UnityPerMaterial\)(.*?)CBUFFER_END";
                var a=System.Text.RegularExpressions.Regex.Matches(original,pattern,System.Text.RegularExpressions.RegexOptions.Singleline);
                var b=System.Text.RegularExpressions.Regex.Matches(regional,pattern,System.Text.RegularExpressions.RegexOptions.Singleline);
                Assert.AreEqual(a.Count,b.Count);for(int i=0;i<a.Count;i++)Assert.AreEqual(a[i].Value.Replace("\r", ""),b[i].Value.Replace("\r", ""));
            }
        }
        [Test] public void OverflowAndAmbiguousPriorityFailClosedAndRecover()
        {
            var legacyType=AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/TriForge Assets/Fantasy Worlds - Common Files/Scripts/TFFWFoliageController.cs").GetClass();
            var defaults=new GameObject("Disposable globals");var owner=new GameObject("Disposable owner");var others=new System.Collections.Generic.List<GameObject>();
            try
            {
                var env=owner.AddComponent<FoliageEnvironment>();env.globalController=(MonoBehaviour)defaults.AddComponent(legacyType);env.RefreshControllers();
                for(int i=1;i<9;i++){var obj=new GameObject("Region "+i);others.Add(obj);var region=obj.AddComponent<FoliageEnvironmentVolume>();region.profile=p;region.order=i;}
                env.Publish();Assert.Zero(env.ActiveCount);Object.DestroyImmediate(others[7]);env.Publish();Assert.AreEqual(8,env.ActiveCount);
                others[0].GetComponent<FoliageEnvironmentVolume>().order=0;env.Publish();Assert.Zero(env.ActiveCount);
                others[0].GetComponent<FoliageEnvironmentVolume>().order=1;env.Publish();Assert.AreEqual(8,env.ActiveCount);
                env.preview=false;env.Publish();Assert.Zero(Shader.GetGlobalInt("WR_FoliageCount"));
            }
            finally{foreach(var obj in others)if(obj)Object.DestroyImmediate(obj);Object.DestroyImmediate(owner);Object.DestroyImmediate(defaults);}
        }
        [Test] public void SourcePassesWithoutWindKeepTheirOriginalUniformDependencies()
        {
            foreach(var name in new[]{"TF_TreeBark","TF_TreeLeaf","TF_FWGrass"})
            {
                var source=(name=="TF_TreeBark"?"Assets/WindrunnerCompatibility/TriForge/Shaders/":"Assets/TriForge Assets/Fantasy Worlds - Common Files/Shaders/")+name+".shader";
                var a=System.IO.File.ReadAllText(source).Split(new[]{"HLSLPROGRAM"},StringSplitOptions.None);
                var b=System.IO.File.ReadAllText("Assets/FoliageRegions/Shaders/"+name+".shader").Split(new[]{"HLSLPROGRAM"},StringSplitOptions.None);
                Assert.AreEqual(a.Length,b.Length);
                for(int i=1;i<a.Length;i++)if(!a[i].Split(new[]{"ENDHLSL"},StringSplitOptions.None)[0].Contains("TF_WIND_DIRECTION"))
                    StringAssert.DoesNotContain("WR_LegacyDirection(TF_WIND_DIRECTION)",b[i].Split(new[]{"ENDHLSL"},StringSplitOptions.None)[0],name+" pass "+i);
            }
        }
    }
}
