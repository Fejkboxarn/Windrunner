using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Windrunner.Production.Tests
{
    // Tests live in an asmdef. Resolve the default game assembly at its existing boundary.
    public sealed class WindPresentationTests
    {
        static readonly Type Flow=Type.GetType("AirflowPrototype.WindFlow, Assembly-CSharp",true);
        Object draft;
        GameObject actor,pulse;
        Animator rig;
        object flow;
        T Read<T>(string name)=>(T)Flow.GetProperty(name).GetValue(flow);
        object Invoke(string method,params object[] args)=>Flow.GetMethod(method).Invoke(flow,args);
        void Set(string field,string value)
        {
            var f=draft.GetType().GetField(field);
            f.SetValue(draft,Enum.Parse(f.FieldType,value));
        }
        void Step(float power,bool charging=false,float dt=1f/60) =>
            Invoke("Step",dt,power,Vector3.forward*14,true,true,false,charging,false,.6f,Vector3.forward);
        [SetUp]
        public void SetUp()
        {
            draft=Object.Instantiate(Resources.Load("WindPresentation"));
            actor=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Thief/Thief.prefab"));
            rig=actor.GetComponent<Animator>();
            pulse=new GameObject("Test pulse");
            flow=Activator.CreateInstance(Flow,rig,draft);
        }

        [TearDown]
        public void TearDown()
        {
            (flow as IDisposable)?.Dispose();
            Object.DestroyImmediate(actor);
            Object.DestroyImmediate(pulse);
            Object.DestroyImmediate(draft);
        }

        [Test]
        public void SourceSkinAndPackDependenciesResolveWithoutImporterChanges()
        {
            var material=(Material)draft.GetType().GetField("material").GetValue(draft);
            Assert.AreEqual("Windrunner/Silk Air",material.shader.name);
            Assert.IsFalse(ShaderUtil.ShaderHasError(material.shader));
            foreach(string slot in new[]{"_Flow","_Stroke"})
                StringAssert.StartsWith("Assets/Spells Pack 2/",AssetDatabase.GetAssetPath(material.GetTexture(slot)));
            Assert.AreEqual(32,Read<int>("SurfaceSamples"));
            var meshes=actor.GetComponentsInChildren<MeshFilter>(true).Where(x=>x.name=="Wind currents").ToArray();
            Assert.AreEqual(1,meshes.Length);
            for(int i=0;i<20;i++)Step(1);
            var vertices=meshes[0].sharedMesh.vertices;
            rig.GetBoneTransform(HumanBodyBones.Chest).localRotation*=Quaternion.Euler(0,20,0);
            Step(1,false,0);
            Assert.Greater(Vector3.Distance(vertices[12],meshes[0].sharedMesh.vertices[12]),.005f);
        }

        [TestCase("High")]
        [TestCase("Medium")]
        [TestCase("Low")]
        public void EmptyPowerStopsAllAmbientGeometryButAllowsCastAndImpact(string quality)
        {
            Set("quality",quality);
            Step(0);
            Assert.Zero(Read<int>("Vertices"));
            Step(1);
            Assert.That(Read<float>("Power"),Is.InRange(.001f,.25f));
            for(int i=0;i<120;i++)Step(1);
            int full=Read<int>("Vertices");
            Assert.Greater(full,50);
            Assert.That(Read<int>("Particles"),Is.InRange(1,40));
            Step(0);
            Assert.Greater(Read<float>("Power"),0);
            for(int i=0;i<130;i++)Step(0);
            Assert.Zero(Read<int>("Particles"));
            Assert.Zero(Read<int>("Vertices"));
            Step(0,true);
            Assert.Greater(Read<int>("Vertices"),0);
            Step(0);
            Assert.Zero(Read<int>("Vertices"));
            for(int i=0;i<32;i++)
            {
                pulse.transform.position=Vector3.right*i;
                Assert.IsTrue((bool)Invoke("Launch",pulse.transform,Vector3.forward,i%2==0,i%3==0,.75f));
                pulse.transform.position+=Vector3.forward*2;
                Step(0);
                Assert.AreEqual(1,Read<int>("ActiveShots"));
                Assert.AreEqual(i%3==0,Read<bool>("LastPerfect"));
                Invoke("Finish",pulse.transform,true,pulse.transform.position);
                Invoke("Finish",pulse.transform,true,pulse.transform.position);
                Step(0);
                Assert.Greater(Read<int>("Vertices"),0);
                Assert.AreEqual(i+1,Read<int>("Impacts"));
                for(int j=0;j<35;j++)Step(0);
                Assert.Zero(Read<int>("ActiveShots"));
                Assert.Zero(Read<int>("Vertices"));
            }
        }

        [Test]
        public void SimultaneousShotsResolveIndependentlyAndFollowTheirOwnTransforms()
        {
            var other=new GameObject("Companion pulse");
            try
            {
                pulse.transform.position=other.transform.position=Vector3.up;
                Invoke("Launch",pulse.transform,Vector3.forward,true,true,1f);
                Invoke("Launch",other.transform,Vector3.right,false,false,.35f);
                pulse.transform.position+=Vector3.forward*9;
                other.transform.position+=Vector3.right*12;
                for(int i=0;i<18;i++)Step(0);
                var mesh=actor.GetComponentsInChildren<MeshFilter>(true).Single(m=>m.name=="Wind currents");
                Vector3[] Points()=>mesh.sharedMesh.vertices.Select(mesh.transform.TransformPoint).ToArray();
                Assert.AreEqual(2,Read<int>("ActiveShots"));
                Assert.Less(Points().Min(x=>Vector3.Distance(x,pulse.transform.position)),.03f);
                Assert.Less(Points().Min(x=>Vector3.Distance(x,other.transform.position)),.03f);
                Invoke("Finish",pulse.transform,false,default);
                Step(0);
                Assert.AreEqual(1,Read<int>("ActiveShots"));
                Assert.IsTrue(Points().All(x=>x.x>8),"World-space trail must not connect different shots.");
                Invoke("Finish",other.transform,true,other.transform.position);
                Step(0);
                Assert.AreEqual(1,Read<int>("Impacts"));
            }
            finally{ Object.DestroyImmediate(other); }
        }

        [TestCase("Left",false,true)]
        [TestCase("Right",true,false)]
        [TestCase("Animation",true,true)]
        [TestCase("Animation",false,false)]
        [TestCase("Both",true,true)]
        public void OneHandOriginPerShotAndNoGhostsAfterCancellation(string mode,bool animated,bool expected)
        {
            Set("castingHands",mode);
            var hand=rig.GetBoneTransform(expected?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
            Invoke("Launch",pulse.transform,Vector3.forward,animated,true,1f);
            Assert.Less(Vector3.Distance(Read<Vector3>("LastMuzzle"),hand.position),.15f);
            Step(0);
            Assert.AreEqual(1,Read<int>("ActiveShots"));
            Invoke("Finish",pulse.transform,false,Vector3.zero);
            Step(0);
            Assert.Zero(Read<int>("Impacts"));
            Assert.Zero(Read<int>("Vertices"));
            Invoke("Launch",pulse.transform,Vector3.forward,animated,false,1f);
            Object.DestroyImmediate(pulse);
            Step(0);
            Assert.Zero(Read<int>("ActiveShots"));
            Assert.Zero(Read<int>("Vertices"));
        }
    }
}
