using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using MagicaCloth2;
using Windrunner.Production;
using Object=UnityEngine.Object;

namespace AirflowPrototype.Editor
{
    public static class HairWindReview
    {
        static SurfaceBinding Chart(SkinnedMeshRenderer skin,Transform rig,MagicaCloth hair)
        {
            var mesh=skin.sharedMesh;
            var weights=mesh.boneWeights;
            var bones=skin.bones;
            var chains=hair.SerializeData.rootBones.ToArray();
            var indices=bones.Select(b=>Array.FindIndex(chains,r=>b==r || b.parent==r)).ToArray();
            if(indices.Count(i=>i>=0)!=8)throw new InvalidOperationException("Review Thief hair weights");
            Vector3 Rest(Transform t)=>rig.InverseTransformPoint(t.position);
            var positions=new Mesh();
            skin.BakeMesh(positions);
            var pts=positions.vertices;
            Object.DestroyImmediate(positions);
            var tex=SurfaceAuthoring.Data(skin.name+" Locks",256,(mesh.vertexCount*2+255)/256,TextureFormat.RGBAHalf,false);
            var pixels=new Color[tex.width*tex.height];
            for(int i=0;i<pts.Length;i++)
            {
                var p=rig.InverseTransformPoint(skin.transform.TransformPoint(pts[i]));
                float mask=0;
                void Weight(int slot,float weight)
                {
                    if(weight<=0 || indices[slot]<0)return;
                    var root=chains[indices[slot]];
                    var start=Rest(root);
                    var axis=Rest(root.GetChild(0).GetChild(0))-start;
                    var nearest=start+axis*Mathf.Clamp01(Vector3.Dot(p-start,axis)/axis.sqrMagnitude);
                    // Exclude incidental weights from the back and crown.
                    mask+=weight*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.027f,.051f,(p-nearest).magnitude)));
                }
                var w=weights[i];
                Weight(w.boneIndex0,w.weight0);Weight(w.boneIndex1,w.weight1);
                Weight(w.boneIndex2,w.weight2);Weight(w.boneIndex3,w.weight3);
                mask=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,.83f,mask));
                // Unwrap across the fringe and around the temple, sloping with the locks.
                float down=1.635f-p.y;
                float arc=Mathf.Atan2(p.x,-p.z-.013f)*.105f;
                pixels[2*i]=new Color(p.x,p.y,p.z,mask);
                pixels[2*i+1]=new Color(down*13+arc*2,(arc-.31f*down)*29,0,0);
            }
            tex.SetPixels(pixels);
            tex.Apply(false);
            EditorUtility.SetDirty(tex);
            AssetDatabase.SaveAssetIfDirty(tex);
            return new SurfaceBinding{source=mesh,coordinates=tex,region=SurfaceBinding.Region.Hair};
        }

        public static void Install()
        {
            var profile=SkinWindReview.Profile;
            if(profile.bindings.Any(b=>b.region==SurfaceBinding.Region.Hair))return;
            var studio=new PreviewRenderUtility();
            try
            {
                var actor=studio.InstantiatePrefabInScene(AssetDatabase.LoadAssetAtPath<GameObject>(WindSurface.Hero));
                var hair=actor.GetComponentsInChildren<MagicaCloth>(true).Single(c=>c.name=="MC Hair");
                var skins=actor.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Where(s=>s.name=="Thief_Hair" || s.name=="Thief_HairForCape").ToArray();
                if(skins.Length!=2)throw new InvalidOperationException("Review Thief hair variants");
                profile.bindings=profile.bindings.Concat(skins.Select(r=>Chart(r,actor.transform,hair))).ToArray();
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssetIfDirty(profile);
            }
            finally{studio.Cleanup();}
        }

        internal static void Frame(WindStage stage,bool side=false)
        {
            stage.FrameCamera=cam=>{
                var head=stage.Rig.GetBoneTransform(HumanBodyBones.Head);
                var point=head.position+Vector3.up*.121f+Vector3.forward*.044f;
                var dir=side?new Vector3(-1,.11f,.41f):new Vector3(-.29f,.08f,1);
                cam.fieldOfView=38;
                cam.transform.position=point+dir.normalized*.50f;
                cam.transform.LookAt(point);
            };
        }

        public static void Proof()
        {
            Install();
            Directory.CreateDirectory("Logs/HairWind");
            using var s=new WindStage(true);
            s.flow.SetSurface(SkinWindReview.Profile);
            s.power=1;
            var outfit=s.Actor.GetComponent<ThiefAppearance>();
            for(int i=0;i<72;i++)s.Tick(1f/60);
            Object.DestroyImmediate(s.Snapshot());
            foreach(bool hood in new[]{false,true})
            {
                if(hood)outfit.ShowHoodUp();else outfit.ShowHoodDown();
                foreach(bool side in new[]{false,true})
                {
                    Frame(s,side);
                    foreach(float power in new[]{0,.5f,1,-1})
                    {
                        s.flow.RegionView=power<0;
                        s.power=Mathf.Abs(power);
                        for(int i=0;i<60;i++)s.Tick(1f/60);
                        var image=s.Snapshot(864,648);
                        try{File.WriteAllBytes($"Logs/HairWind/{(hood?"Hood":"Full")}{(side?"Side":"Front")}{(int)(100*power)}.png",image.EncodeToPNG());}
                        finally{Object.DestroyImmediate(image);}
                    }
                }
            }
        }
    }
}
