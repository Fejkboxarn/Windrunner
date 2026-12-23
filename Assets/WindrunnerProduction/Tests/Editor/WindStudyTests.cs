using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Windrunner.Production.Tests
{
    public sealed class WindStudyTests
    {
        const string Root="Assets/AirflowPrototype/Editor/WindStudies/";
        static readonly string[] Names={"WhisperingCurrents","StormThreads","TempestEnergy"};
        static readonly Type Flow=Type.GetType("AirflowPrototype.WindFlow, Assembly-CSharp",true);
        static Object Asset(string name)=>AssetDatabase.LoadMainAssetAtPath(Root+name+".asset");
        GameObject actor;
        Object draft;
        object flow;

        T Read<T>(string property)=>(T)Flow.GetProperty(property).GetValue(flow);
        object Invoke(string method,params object[] args)=>Flow.GetMethod(method).Invoke(flow,args);
        void Step(float power,int frames,bool charging=false)
        {
            for(int i=0;i<frames;i++)
                Invoke("Step",1f/60,power,Vector3.forward*15,true,true,false,charging,false,.6f,Vector3.forward);
        }
        MeshRenderer[] Visible()=>actor.GetComponentsInChildren<MeshRenderer>(true)
            .Where(x=>x.name=="Wind currents" && x.enabled).ToArray();

        [SetUp]
        public void SetUp()
        {
            draft=Object.Instantiate(Resources.Load("WindPresentation"));
            actor=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Thief/Thief.prefab"));
            flow=Activator.CreateInstance(Flow,actor.GetComponent<Animator>(),draft);
        }
        [TearDown]
        public void TearDown()
        {
            (flow as IDisposable)?.Dispose();
            Object.DestroyImmediate(actor);
            Object.DestroyImmediate(draft);
        }

        [Test]
        public void SeparateProfilesAndMaterialsResolvePackTexturesAndRemainOptIn()
        {
            Assert.IsNull(Read<Object>("Study"));
            Assert.AreEqual(32,Read<int>("SurfaceSamples"));
            var live=Resources.Load("WindPresentation");
            string before=EditorJsonUtility.ToJson(live);
            foreach(string name in Names)
            {
                var asset=Asset(name);
                Assert.IsNotNull(asset);
                using var so=new SerializedObject(asset);
                Assert.AreEqual(Array.IndexOf(Names,name),so.FindProperty("direction").enumValueIndex);
                var m=(Material)so.FindProperty("material").objectReferenceValue;
                Assert.AreEqual(Root+name+".mat",AssetDatabase.GetAssetPath(m));
                Assert.AreEqual("Windrunner/Studies/Passing Air",m.shader.name);
                Assert.IsTrue(m.shader.isSupported);
                Assert.IsFalse(ShaderUtil.ShaderHasError(m.shader));
                foreach(string slot in new[]{"_Field","_Fibres"})
                    StringAssert.StartsWith("Assets/Spells Pack 2/",AssetDatabase.GetAssetPath(m.GetTexture(slot)));
                var copy=Object.Instantiate(asset);
                try
                {
                    Invoke("SetStudy",copy);
                    Step(1,60);
                    Assert.AreSame(m,Visible().Single().sharedMaterial);
                    copy.GetType().GetField("intensity").SetValue(copy,0f);
                    Step(1,60);
                    Assert.IsEmpty(Visible());
                    Assert.Greater(so.FindProperty("intensity").floatValue,0);
                }
                finally{Object.DestroyImmediate(copy);}
                Step(1,1);
                Assert.AreEqual("Windrunner/Silk Air",Visible().Single().sharedMaterial.shader.name);
            }
            Assert.AreEqual(before,EditorJsonUtility.ToJson(live));
        }

        [TestCase("WhisperingCurrents")]
        [TestCase("StormThreads")]
        [TestCase("TempestEnergy")]
        public void BodyFollowsPowerAndMotionWithoutInheritingTheCastRenderer(string name)
        {
            Invoke("SetStudy",Asset(name));
            Step(0,1);
            Assert.IsEmpty(Visible());
            foreach(float power in new[]{.25f,.5f,1f})
            {
                Step(power,60);
                Assert.AreEqual(power,Read<float>("Power"),.001f);
                Assert.Zero(Read<int>("Vertices"));
                Assert.Greater(Read<int>("StudyVertices"),80);
                Assert.That(Read<int>("Particles"),Is.InRange(0,32));
                var mesh=Visible().Single().GetComponent<MeshFilter>().sharedMesh;
                var before=mesh.vertices;
                Invoke("Step",0f,power,Vector3.forward*15,true,true,false,false,false,0f,Vector3.forward);
                CollectionAssert.AreEqual(before,mesh.vertices);
                var rig=actor.GetComponent<Animator>();
                rig.GetBoneTransform(HumanBodyBones.RightLowerArm).localRotation*=Quaternion.Euler(0,30,20);
                Invoke("Step",0f,power,Vector3.forward*15,true,true,false,false,false,0f,Vector3.forward);
                Assert.Greater(before.Zip(mesh.vertices,Vector3.Distance).Max(),.01f);
            }
            Assert.Greater(Read<int>("Particles"),0);
            Step(0,1);
            Assert.Greater(Read<float>("Power"),0);
            Step(0,90);
            Assert.IsEmpty(Visible());
            Assert.Zero(Read<int>("StudyVertices"));
            Assert.Zero(Read<int>("Particles"));
            Step(0,1,true);
            Assert.AreEqual("Windrunner/Silk Air",Visible().Single().sharedMaterial.shader.name);
            Step(0,1);
            Assert.IsEmpty(Visible());
            Step(1,60);
            Invoke("Reset");
            Assert.IsEmpty(Visible());
            Assert.Zero(Read<int>("Particles"));
        }

        [TestCase("WhisperingCurrents")]
        [TestCase("StormThreads")]
        [TestCase("TempestEnergy")]
        public void ReversingVelocityMovesTheWakeWithoutMovingTheRig(string name)
        {
            Invoke("SetStudy",Asset(name));
            Vector3 Center(Vector3 velocity)
            {
                Invoke("Reset");
                for(int i=0;i<60;i++)
                    Invoke("Step",1f/60,1f,velocity,false,true,false,false,false,0f,Vector3.forward);
                var r=Visible().Single();
                var vertices=r.GetComponent<MeshFilter>().sharedMesh.vertices;
                return r.transform.TransformPoint(vertices.Aggregate(Vector3.zero,(a,b)=>a+b)/vertices.Length);
            }
            var origin=actor.transform.position;
            var east=Center(Vector3.right*15);
            var west=Center(Vector3.left*15);
            Assert.Greater(west.x-east.x,.10f);
            Assert.AreEqual(west.z,east.z,.002f);
            Assert.AreEqual(origin,actor.transform.position);
        }

        [Test]
        public void ComparisonSwitchKeepsOneShotAndOneImpactThenRestoresOriginal()
        {
            var pulse=new GameObject("Disposable shot");
            try
            {
                Step(1,60);
                Assert.IsTrue((bool)Invoke("Launch",pulse.transform,Vector3.forward,true,true,1f));
                foreach(string name in Names)
                {
                    Invoke("SetStudy",Asset(name));
                    pulse.transform.position+=Vector3.forward;
                    Step(1,1);
                    Assert.AreEqual(1,Read<int>("ActiveShots"));
                    Assert.AreEqual(2,Visible().Length);
                    Assert.AreEqual(1,Visible().Count(r=>r.sharedMaterial.shader.name=="Windrunner/Silk Air"));
                }
                Invoke("Finish",pulse.transform,true,pulse.transform.position);
                Invoke("Finish",pulse.transform,true,pulse.transform.position);
                Step(1,1);
                Assert.AreEqual(1,Read<int>("Impacts"));
                Invoke("SetStudy",(object)null);
                Step(1,60);
                Assert.AreEqual(1,Read<int>("Impacts"));
                Assert.Zero(Read<int>("ActiveShots"));
                Assert.Zero(Read<int>("StudyVertices"));
                Assert.AreEqual("Windrunner/Silk Air",Visible().Single().sharedMaterial.shader.name);
                Assert.AreEqual(1,actor.GetComponentsInChildren<MeshRenderer>(true).Count(r=>r.name=="Wind currents"));
            }
            finally{Object.DestroyImmediate(pulse);}
        }
    }
}
