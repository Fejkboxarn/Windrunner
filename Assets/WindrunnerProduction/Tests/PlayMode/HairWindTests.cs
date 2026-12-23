#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MagicaCloth2;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Windrunner.Production.Tests
{
    public sealed class HairWindTests
    {
        const string Dir="Logs/HairWind/";
        [UnityTest]
        public IEnumerator MovingLocksRespondToPowerAndSettleForBothMeshes()
        {
            float previous=Time.captureDeltaTime;
            Time.captureDeltaTime=1f/60;
            var actor=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Thief/Thief.prefab"));
            var draft=Object.Instantiate(AssetDatabase.LoadMainAssetAtPath("Assets/AirflowPrototype/Runtime/Wind/SurfaceWind/SkinWind.asset"));
            var baked=new Mesh();
            var vertices=new List<Vector3>();
            IDisposable flow=null;
            bool render=Environment.GetEnvironmentVariable("WINDRUNNER_HAIR_REEL")=="1";
            try
            {
                var rig=actor.GetComponent<Animator>();
                var outfit=actor.GetComponent<ThiefAppearance>();
                var hair=actor.GetComponentsInChildren<MagicaCloth>(true).Single(c=>c.name=="MC Hair");
                var tips=hair.SerializeData.rootBones.Select(t=>t.GetChild(0).GetChild(0)).ToArray();
                Assert.AreEqual(4,tips.Length);
                var type=Type.GetType("AirflowPrototype.WindFlow, Assembly-CSharp",true);
                flow=(IDisposable)Activator.CreateInstance(type,rig,Resources.Load("WindPresentation"));
                var step=type.GetMethod("Step");
                var set=type.GetMethod("SetSurface");
                var gust=draft.GetType().GetField("hairGust");
                gust.SetValue(draft,1f);
                set.Invoke(flow,new object[]{draft});
                float deadline=Time.realtimeSinceStartup+20;
                while((!hair.IsValid() || !hair.Process.IsRunning()) && Time.realtimeSinceStartup<deadline)yield return null;
                Assert.IsTrue(hair.IsValid() && hair.Process.IsRunning());
                float original=hair.SerializeData.wind.influence;
                var cam=render?CameraFor(actor.transform):null;
                foreach(bool hood in new[]{false,true})
                {
                    if(hood)outfit.ShowHoodUp();else outfit.ShowHoodDown();
                    string label=hood?"Hood":"Full";
                    if(render)Directory.CreateDirectory(Dir+label);
                    var skin=actor.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s=>s.name==(hood?"Thief_HairForCape":"Thief_Hair"));
                    var spans=new List<float>();
                    foreach(float power in new[]{0f,.25f,.5f,.75f,1f,0f})
                    {
                        object[] args={1f/60,power,Vector3.zero,true,false,false,false,false,0f,Vector3.forward};
                        for(int i=0;i<42;i++){step.Invoke(flow,args);yield return null;}
                        var layers=actor.GetComponentsInChildren<SkinnedMeshRenderer>()
                            .Where(r=>r.enabled && r.name.StartsWith("Surface wind • Thief_Hair")).ToArray();
                        Assert.AreEqual(power>0?1:0,layers.Length);
                        if(power>0)Assert.AreSame(skin.sharedMesh,layers.Single().sharedMesh);
                        var boxes=new Bounds[tips.Length];
                        Vector3[] start=null;
                        float peak=0;
                        int count=0;
                        void Sample()
                        {
                            for(int j=0;j<tips.Length;j++)
                            {
                                if(count==0)boxes[j]=new Bounds(tips[j].position,Vector3.zero);
                                else boxes[j].Encapsulate(tips[j].position);
                            }
                            if(count%3==0)
                            {
                                skin.BakeMesh(baked);
                                baked.GetVertices(vertices);
                                if(start==null)start=vertices.ToArray();
                                for(int j=0;j<vertices.Count;j++)
                                    peak=Mathf.Max(peak,skin.transform.TransformVector(vertices[j]-start[j]).magnitude*1000);
                            }
                            if(render && power==1 && count%2==0)Capture(cam,$"{Dir}{label}/{count/2:000}.png");
                            if(render && count==0)Capture(cam,$"{Dir}{label}At{(int)(100*power)}.png");
                            count++;
                        }
                        MagicaManager.OnPostSimulation+=Sample;
                        try
                        {
                            for(int i=0;i<120;i++){step.Invoke(flow,args);yield return null;}
                        }
                        finally{MagicaManager.OnPostSimulation-=Sample;}
                        Assert.Greater(count,100);
                        float mean=boxes.Average(b=>b.size.magnitude)*1000;
                        Debug.Log($"LOCK-MOTION {label} {power:P0} mean tip span {mean:F3} mm, peak mesh {peak:F3} mm, min tip {boxes.Min(b=>b.size.magnitude)*1000:F3} mm");
                        spans.Add(mean);
                        Assert.AreEqual(original,hair.SerializeData.wind.influence);
                        if(power==1)
                        {
                            Assert.That(peak,Is.InRange(10f,40f));
                            foreach(var box in boxes)Assert.Greater(box.size.magnitude,.012f);
                        }
                    }
                    for(int i=1;i<=4;i++)Assert.Greater(spans[i],spans[i-1]+.5f,label+" power step "+i);
                    Assert.Less(spans[5],1.5f);
                }
            }
            finally
            {
                flow?.Dispose();
                Time.captureDeltaTime=previous;
                Object.Destroy(actor);
                Object.Destroy(draft);
                Object.Destroy(baked);
            }
            yield return null;
        }

        static Camera CameraFor(Transform actor)
        {
            var cam=new GameObject("Hair review").AddComponent<Camera>();
            cam.enabled=false;
            cam.transform.SetParent(actor,false);
            cam.fieldOfView=38;
            cam.nearClipPlane=.04f;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.13f,.176f,.23f);
            var point=actor.TransformPoint(0,1.58f,-.044f);
            cam.transform.position=point+new Vector3(.21f,.01f,-.46f);
            cam.transform.LookAt(point);
            var key=new GameObject("Hair key").AddComponent<Light>();
            key.transform.SetParent(actor,false);
            key.type=LightType.Directional;
            key.intensity=2.3f;
            key.transform.rotation=Quaternion.Euler(32,-30,0);
            return cam;
        }

        static void Capture(Camera cam,string path)
        {
            var prior=RenderTexture.active;
            var texture=RenderTexture.GetTemporary(720,540,24);
            var image=new Texture2D(720,540,TextureFormat.RGB24,false);
            try
            {
                cam.targetTexture=texture;
                cam.Render();
                RenderTexture.active=texture;
                image.ReadPixels(new Rect(0,0,720,540),0,0);
                image.Apply();
                File.WriteAllBytes(path,image.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture=null;
                RenderTexture.active=prior;
                RenderTexture.ReleaseTemporary(texture);
                Object.Destroy(image);
            }
        }
    }
}
#endif
