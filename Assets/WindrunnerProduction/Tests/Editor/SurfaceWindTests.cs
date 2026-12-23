using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Windrunner.Production.Tests
{
    public sealed class SurfaceWindTests
    {
        const string Root="Assets/AirflowPrototype/Editor/SurfaceWind/";
        readonly Type type=Type.GetType("AirflowPrototype.WindFlow, Assembly-CSharp",true);
        Object draft,profile;
        GameObject actor;
        Animator rig;
        object flow;
        object Call(string method,params object[] args)=>type.GetMethod(method).Invoke(flow,args);
        T Read<T>(string property)=>(T)type.GetProperty(property).GetValue(flow);
        void Tick(float power,float dt=1f/60)=>Call("Step",dt,power,Vector3.forward*8,true,false,false,false,false,0f,Vector3.forward);
        SkinnedMeshRenderer[] Copies()=>rig.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .Where(s=>s.name.StartsWith("Surface wind")).ToArray();

        [SetUp]
        public void SetUp()
        {
            draft=Object.Instantiate(Resources.Load("WindPresentation"));
            actor=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Thief/Thief.prefab"));
            rig=actor.GetComponent<Animator>();
            profile=Object.Instantiate(AssetDatabase.LoadMainAssetAtPath(Root+"SurfaceWind.asset"));
            flow=Activator.CreateInstance(type,rig,draft);
            Assert.IsEmpty(Copies());
            Call("SetSurface",profile);
        }
        [TearDown]
        public void TearDown()
        {
            (flow as IDisposable)?.Dispose();
            Object.DestroyImmediate(profile);
            Object.DestroyImmediate(draft);
            Object.DestroyImmediate(actor);
        }

        [Test]
        public void AuthoringDataCoversBothHoodsAndMultiMaterialSkin()
        {
            var m=AssetDatabase.LoadAssetAtPath<Material>(Root+"SurfaceWind.mat");
            Assert.IsTrue(m.shader.isSupported);
            Assert.IsFalse(ShaderUtil.ShaderHasError(m.shader));
            foreach(string t in new[]{"_FlowMap","_Stroke","_Noise","_Fibres","_Eddy","_Leather"})
                Assert.IsTrue(m.GetTexture(t),t);
            using var config=new SerializedObject(profile);
            var maps=config.FindProperty("bindings");
            Assert.AreEqual(7,maps.arraySize);
            for(int i=0;i<maps.arraySize;i++)
            {
                var item=maps.GetArrayElementAtIndex(i);
                var mesh=(Mesh)item.FindPropertyRelative("source").objectReferenceValue;
                var chart=(Texture2D)item.FindPropertyRelative("coordinates").objectReferenceValue;
                Assert.AreEqual(TextureFormat.RGBAHalf,chart.format);
                Assert.AreEqual(256,chart.width);
                Assert.AreEqual((mesh.vertexCount*2+255)/256,chart.height);
            }
            Assert.AreEqual(7,Copies().Length);
            var outfit=actor.GetComponent<ThiefAppearance>();
            foreach(var variant in new[]{ThiefAppearance.Outfit.HoodDown,ThiefAppearance.Outfit.HoodUp,ThiefAppearance.Outfit.Unclothed})
            {
                outfit.SetOutfit(variant);
                Tick(1);
                var active=Copies().Where(c=>c.enabled && c.gameObject.activeInHierarchy).ToArray();
                Assert.AreEqual(variant==ThiefAppearance.Outfit.Unclothed?1:5,active.Length);
                if(variant==ThiefAppearance.Outfit.Unclothed)
                {
                    Assert.AreEqual(2,active.Single().sharedMaterials.Length);
                    var source=active.Single().transform.parent.GetComponent<SkinnedMeshRenderer>();
                    source.SetBlendShapeWeight(3,41);
                    Tick(1);
                    Assert.AreEqual(41,active.Single().GetBlendShapeWeight(3));
                }
                else Assert.IsTrue(active.Any(r=>r.name.EndsWith(variant==ThiefAppearance.Outfit.HoodUp?"CapeON":"CapeOFF")));
                foreach(var copy in active)
                {
                    var src=copy.transform.parent.GetComponent<SkinnedMeshRenderer>();
                    Assert.AreSame(src.sharedMesh,copy.sharedMesh);
                    Assert.AreSame(src.rootBone,copy.rootBone);
                    CollectionAssert.AreEqual(src.bones,copy.bones);
                    Assert.AreEqual(src.sharedMesh.subMeshCount,copy.sharedMaterials.Length);
                    Assert.IsTrue(copy.sharedMaterials.All(mat=>mat==m));
                    Assert.IsFalse(src.sharedMaterials.Contains(m));
                }
            }
        }

        [Test]
        public void VertexParityHoldsForTwistFlexAndMovingCloth()
        {
            var a=new Mesh();
            var b=new Mesh();
            try
            {
                var elbow=rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
                var chest=rig.GetBoneTransform(HumanBodyBones.Chest);
                var collar=Copies().Single(c=>c.name.EndsWith("CapeOFF")).bones.First(t=>t.name.Contains("Hood_Back_OFF"));
                for(int step=0;step<6;step++)
                {
                    elbow.localRotation*=Quaternion.Euler(0,0,9);
                    chest.localRotation*=Quaternion.Euler(0,6,0);
                    collar.localRotation*=Quaternion.Euler(3,0,0);
                    Tick(1);
                    var visible=Copies().Where(c=>c.enabled).ToArray();
                    Assert.AreEqual(5,visible.Length);
                    foreach(var c in visible)
                    {
                        var src=c.transform.parent.GetComponent<SkinnedMeshRenderer>();
                        src.BakeMesh(a);c.BakeMesh(b);
                        Assert.AreEqual(a.vertexCount,b.vertexCount);
                        Assert.Less(a.vertices.Zip(b.vertices,Vector3.Distance).Max(),.00001f,c.name);
                        Assert.AreEqual(src.localToWorldMatrix,c.localToWorldMatrix);
                    }
                }
            }
            finally{Object.DestroyImmediate(a);Object.DestroyImmediate(b);}
        }

        [Test]
        public void CurvesAdvanceOnlyWithScaledTimeAndEmptyPowerHidesEverySurface()
        {
            var block=new MaterialPropertyBlock();
            var main=Copies().Single(c=>c.name.EndsWith("Thief_Main"));
            var prior=Vector3.zero;
            float lastSpeed=0;
            foreach(float power in new[]{.25f,.5f,.75f,1f})
            {
                for(int j=0;j<60;j++)Tick(power);
                main.GetPropertyBlock(block);
                var levels=block.GetVector("_Controls");
                Assert.Greater(levels.x,prior.x);
                Assert.Greater(levels.y,prior.y);
                Assert.Greater(levels.z,prior.z);
                prior=levels;
                float clock=Read<float>("SurfaceClock");
                Tick(power,0);
                Assert.AreEqual(clock,Read<float>("SurfaceClock"));
                Tick(power);
                float rate=Read<float>("SurfaceClock")-clock;
                Assert.Greater(rate,lastSpeed);
                lastSpeed=rate;
                Assert.Zero(Read<int>("Particles"));
                Assert.Zero(Read<int>("Vertices"));
            }
            Tick(0);
            Assert.Zero(Read<int>("SurfaceCount"));
            Assert.IsTrue(Copies().All(c=>!c.enabled));
            Tick(1);
            Assert.AreEqual(5,Read<int>("SurfaceCount"));
            Call("Reset");
            Assert.Zero(Read<float>("SurfaceClock"));
            Assert.Zero(Read<int>("SurfaceCount"));
        }

        [Test]
        public void SkinOnlyIslandsExcludeSleevesGlovesAndClothAcrossOutfits()
        {
            var skin=AssetDatabase.LoadMainAssetAtPath(Root+"SkinWind.asset");
            Assert.IsNotNull(skin);
            Call("SetSurface",skin);
            Assert.AreEqual(5,Copies().Length);
            var block=new MaterialPropertyBlock();
            var outfit=actor.GetComponent<ThiefAppearance>();
            foreach(var variant in new[]{ThiefAppearance.Outfit.HoodDown,ThiefAppearance.Outfit.HoodUp,ThiefAppearance.Outfit.Unclothed})
            {
                outfit.SetOutfit(variant);
                Tick(1);
                bool bare=variant==ThiefAppearance.Outfit.Unclothed;
                var active=Copies().Where(c=>c.enabled && c.gameObject.activeInHierarchy).ToArray();
                Assert.AreEqual(bare?2:3,active.Length);
                var locks=active.Single(r=>r.name.Contains("Thief_Hair"));
                Assert.IsTrue(locks.name.EndsWith(variant==ThiefAppearance.Outfit.HoodUp?"Thief_HairForCape":"Thief_Hair"));
                var source=locks.transform.parent.GetComponent<SkinnedMeshRenderer>();
                Assert.AreSame(source.sharedMesh,locks.sharedMesh);
                CollectionAssert.AreEqual(source.bones,locks.bones);
                locks.GetPropertyBlock(block);
                var hairMap=(Texture2D)block.GetTexture("_Coordinates");
                var pixels=hairMap.GetPixels();
                var weights=source.sharedMesh.boneWeights;
                var bones=source.bones;
                var covered=new System.Collections.Generic.HashSet<string>();
                for(int i=0;i<weights.Length;i++)
                {
                    var rest=pixels[2*i];
                    if(rest.a<=0)continue;
                    Assert.Less(rest.g,1.66f,"Hair crown");
                    Assert.Less(rest.b,.025f,"Back of head");
                    var w=weights[i];
                    bool Lock(int index,float weight)=>weight>0 && bones[index].name.StartsWith("Hair_");
                    Assert.IsTrue(Lock(w.boneIndex0,w.weight0) || Lock(w.boneIndex1,w.weight1) ||
                                  Lock(w.boneIndex2,w.weight2) || Lock(w.boneIndex3,w.weight3));
                    if(rest.a>.5f)covered.Add(bones[w.boneIndex0].name);
                }
                foreach(string tip in new[]{"Hair_Front.001","Hair_Front.003","Hair_Side.001","Hair_Side.003"})
                    Assert.IsTrue(covered.Contains(tip),tip);
                foreach(var copy in active.Where(r=>r!=locks))
                {
                    var src=copy.transform.parent.GetComponent<SkinnedMeshRenderer>();
                    bool main=src.name=="Thief_Main";
                    Assert.AreEqual(bare?"Thief_BodyNude":main?"Thief_Main":"Thief_Head (NON-NUDE BODY)",src.name);
                    Assert.AreSame(src.sharedMesh,copy.sharedMesh);
                    CollectionAssert.AreEqual(src.bones,copy.bones);
                    var material=copy.sharedMaterial;
                    Assert.IsTrue(material.IsKeywordEnabled("_EXPOSED_SKIN"));
                    Assert.IsFalse(ShaderUtil.ShaderHasError(material.shader));
                    Assert.AreEqual(4,material.GetFloat("_WindDepth"));
                    Assert.AreEqual(2,material.GetFloat("_WindCull"));
                    copy.GetPropertyBlock(block);
                    var chart=(Texture2D)block.GetTexture("_Coordinates");
                    var data=chart.GetPixels();
                    var tags=Enumerable.Range(0,src.sharedMesh.vertexCount).Select(i=>(int)data[2*i].a).ToArray();
                    int[] counts=Enumerable.Range(1,4).Select(k=>tags.Count(t=>t==k)).ToArray();
                    CollectionAssert.AreEqual(bare?new[]{514,0,340,1196}:main?new[]{232,730,0,0}:new[]{0,0,331,0},counts);
                    var triangles=src.sharedMesh.triangles;
                    for(int i=0;i<triangles.Length;i+=3)
                        if(tags[triangles[i]]!=tags[triangles[i+1]] || tags[triangles[i]]!=tags[triangles[i+2]])
                            Assert.Fail($"Mixed region triangle on {src.name} at {i}");
                }
            }
        }

        [Test]
        public void LiftIsBoundedPowerScaledAndTemporaryWithFlatDiagnosticAndBackup()
        {
            var skin=AssetDatabase.LoadMainAssetAtPath(Root+"SkinWind.asset");
            Call("SetSurface",skin);
            var arm=Copies().Single(c=>c.name.EndsWith("Thief_Main"));
            var block=new MaterialPropertyBlock();
            float Lift(float power)
            {
                Tick(power,2);
                arm.GetPropertyBlock(block);
                return block.GetVector("_Lift").x;
            }
            float initial=Lift(1);
            using var config=new SerializedObject(skin);
            Assert.AreEqual(config.FindProperty("liftMillimetres").floatValue*.001f,initial,.00001f);
            Assert.AreEqual(initial*.5f,Lift(.5f),.00001f);
            var slider=type.GetProperty("PreviewLift");
            slider.SetValue(flow,99f);
            Assert.AreEqual(.025f,Lift(1),.00001f);
            type.GetProperty("RegionView").SetValue(flow,true);
            Assert.Zero(Lift(1));
            type.GetProperty("RegionView").SetValue(flow,false);
            slider.SetValue(flow,-1f);
            Assert.Zero(Lift(1));
            slider.SetValue(flow,null);
            Assert.AreEqual(initial,Lift(1));
            Tick(0);
            Assert.Zero(Read<int>("SurfaceCount"));
            slider.SetValue(flow,21f);
            Call("SetSurface",profile);
            Assert.IsNull(slider.GetValue(flow));
            Tick(1);
            var backup=Copies().First().sharedMaterial;
            Assert.IsFalse(backup.IsKeywordEnabled("_EXPOSED_SKIN"));
            Assert.AreEqual(3,backup.GetFloat("_WindDepth"));
            Assert.AreEqual(5,Read<int>("SurfaceCount"));
        }

        [Test]
        public void TrailsRequireMotionAndClearOnPowerLossTeleportAndProfileChange()
        {
            var skin=AssetDatabase.LoadMainAssetAtPath(Root+"SkinWind.asset");
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+"Slipstream.mat");
            Assert.IsTrue(mat && mat.shader.isSupported && !ShaderUtil.ShaderHasError(mat.shader));
            foreach(var texture in new[]{"_Eddy","_Stroke","_Fibres"})Assert.IsNotNull(mat.GetTexture(texture));
            Call("SetSurface",skin);
            int Count()=>Read<int>("TrailVertices");
            void Run()
            {
                for(int i=0;i<20;i++)
                {
                    actor.transform.position+=Vector3.forward*(8f/60);
                    Tick(1);
                }
                Assert.That(Count(),Is.InRange(4,512));
            }
            for(int i=0;i<30;i++)Tick(1);
            Assert.Zero(Count(),"Idle pose");
            Run();
            int vertices=Count();
            Tick(1,0);
            Assert.AreEqual(vertices,Count());
            foreach(string toggle in new[]{"RegionView","HideTrails"})
            {
                type.GetProperty(toggle).SetValue(flow,true);
                Tick(1,0);
                Assert.Zero(Count());
                type.GetProperty(toggle).SetValue(flow,false);
                Tick(1,0);
                Assert.AreEqual(vertices,Count());
            }
            for(int i=0;i<30;i++)Tick(1);
            Assert.Zero(Count(),"The wake must settle after stopping");
            Run();
            actor.transform.position+=Vector3.right*50;
            Tick(1);
            Assert.Zero(Count(),"No streak across a teleport");
            Run();
            Tick(0);
            Assert.Zero(Count());
            Run();
            Call("Reset");
            Assert.Zero(Count());
            Run();
            Call("SetSurface",profile);
            Tick(1);
            Assert.Zero(Count());
        }

        [Test]
        public void RepeatedSwitchingDoesNotReplaceMaterialsOrAccumulateOverlays()
        {
            var src=rig.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name=="Thief_Main");
            var materials=src.sharedMaterials;
            for(int k=0;k<4;k++)
            {
                Call("SetSurface",profile);
                Tick(1);
                Assert.AreEqual(7,Copies().Length);
                src.forceRenderingOff=true;
                Tick(1);
                Assert.AreEqual(4,Read<int>("SurfaceCount"));
                src.forceRenderingOff=false;
                Call("SetSurface",(object)null);
                Tick(1);
                Assert.IsEmpty(Copies());
                CollectionAssert.AreEqual(materials,src.sharedMaterials);
                Assert.Greater(Read<int>("Vertices"),0);
            }
        }
    }
}
