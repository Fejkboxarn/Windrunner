using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace AirflowPrototype.Editor
{
    public static partial class SurfaceCapture
    {
        const string Output="Logs/SurfaceWind";
        public static void Review()
        {
            Render();
            Inspect();
        }
        public static void Inspect()
        {
            Directory.CreateDirectory(Output);
            var scene=new PreviewRenderUtility();
            try
            {
                var actor=scene.InstantiatePrefabInScene(AssetDatabase.LoadAssetAtPath<GameObject>(WindSurface.Hero));
                var rig=actor.GetComponent<Animator>();
                foreach(var b in new[]{HumanBodyBones.Hips,HumanBodyBones.Chest,HumanBodyBones.Neck,HumanBodyBones.Head,HumanBodyBones.RightShoulder,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,HumanBodyBones.LeftHand})
                    Debug.Log($"SW BONE {b} {rig.GetBoneTransform(b)?.position:F4}");
                foreach(var r in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var m=r.sharedMesh;
                    Debug.Log($"SW SKIN {r.name} {r.gameObject.activeSelf} {m.vertexCount} shapes {m.blendShapeCount} sub {m.subMeshCount} mat {string.Join(",",r.sharedMaterials.Select(x=>x.name))} at {r.transform.position} scale {r.transform.lossyScale} weights {m.boneWeights.Length}");
                    var baked=new Mesh();
                    r.BakeMesh(baked);
                    var v=baked.vertices.Select(x=>r.transform.TransformPoint(x)).ToArray();
                    var w=m.boneWeights;
                    var bones=r.bones;
                    foreach(var g in Enumerable.Range(0,v.Length).GroupBy(k=>bones[w[k].boneIndex0].name).OrderByDescending(g=>g.Count()).Take(14))
                    {
                        var bounds=new Bounds(v[g.First()],Vector3.zero);
                        foreach(var k in g) bounds.Encapsulate(v[k]);
                        Debug.Log($"SW PART {r.name} {g.Key} {g.Count()} {bounds.min:F3} {bounds.max:F3}");
                    }
                    Object.DestroyImmediate(baked);
                }
                Vendor(actor,scene);
            }
            finally {scene.Cleanup();}
        }

        static void Vendor(GameObject actor,PreviewRenderUtility scene)
        {
            var type=Type.GetType("OverlayFX, Assembly-CSharp");
            if(type==null){Debug.Log("SW No optional vendor package");return;}
            var skin=actor.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name=="Thief_Main");
            var original=skin.sharedMaterials;
            var vendor=new GameObject("Disposable overlay check");
            vendor.SetActive(false);
            scene.AddSingleGO(vendor);
            var fx=vendor.AddComponent(type);
            foreach(string name in new[]{"Wind","Water","Mist"})
            {
                var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/Piloto Studio/Materials/MeshFXOverlays/OverlayFX_"+name+".mat");
                type.GetField("overlayMaterial").SetValue(fx,m);
                type.GetMethod("BindTargetRenderer").Invoke(fx,new object[]{skin});
                vendor.SetActive(true);
                Debug.Log($"SW VENDOR {name} shader={m.shader.name} ok={m.shader.isSupported} slots={skin.sharedMaterials.Length} skins={skin.GetComponentsInChildren<SkinnedMeshRenderer>().Length}");
                var cam=scene.camera;
                cam.transform.position=new Vector3(1.05f,1.5f,-1.23f);
                cam.transform.LookAt(new Vector3(0,1.35f,0));
                cam.nearClipPlane=.04f;
                cam.fieldOfView=38;
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=new Color(.13f,.176f,.23f);
                scene.lights[0].intensity=2.2f;
                scene.lights[0].transform.rotation=Quaternion.Euler(38,142,0);
                scene.BeginStaticPreview(new Rect(0,0,640,480));
                scene.Render(true);
                Object.DestroyImmediate(scene.EndStaticPreview());
                scene.BeginStaticPreview(new Rect(0,0,640,480));
                scene.Render(true);
                var t=scene.EndStaticPreview();
                File.WriteAllBytes(Output+"/pack-"+name+".png",t.EncodeToPNG());
                Object.DestroyImmediate(t);
                vendor.SetActive(false);
                if(!original.SequenceEqual(skin.sharedMaterials))throw new Exception("Vendor did not restore original slots");
            }
            // Exercise the non-displayed two-submesh variant in memory only.
            var multi=actor.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Thief_BodyNude");
            var old=multi.sharedMaterials;
            type.GetMethod("BindTargetRenderer").Invoke(fx,new object[]{multi});
            vendor.SetActive(true);
            var overlay=multi.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r!=multi);
            if(overlay.sharedMaterials.Length!=multi.sharedMesh.subMeshCount || overlay.sharedMesh!=multi.sharedMesh ||
                !multi.bones.SequenceEqual(overlay.bones) || !old.SequenceEqual(multi.sharedMaterials))
                throw new Exception("Incompatible multi-submesh setup");
            Debug.Log($"SW VENDOR shared multi-submesh slots={overlay.sharedMaterials.Length} bones={overlay.bones.Length}");
            vendor.SetActive(false);
        }
    }
}
