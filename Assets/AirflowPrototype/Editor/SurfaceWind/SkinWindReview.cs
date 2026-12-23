using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace AirflowPrototype.Editor
{
    public static class SkinWindReview
    {
        const string Root=SurfaceAuthoring.RuntimeRoot;
        public static SurfaceWindProfile Profile=>AssetDatabase.LoadAssetAtPath<SurfaceWindProfile>(Root+"SkinWind.asset");

        // Author once on the current Thief mesh. Never classify by animated pose or
        // skin colour. The sleeve and the bare arm share an upper-arm bone.
        static byte[] Regions(SkinnedMeshRenderer skin)
        {
            var mesh=skin.sharedMesh;
            int[] ids=Enumerable.Range(0,mesh.vertexCount).ToArray();
            int RootOf(int a)=>ids[a]==a?a:ids[a]=RootOf(ids[a]);
            var triangles=mesh.triangles;
            for(int i=0;i<triangles.Length;i+=3)
            {
                ids[RootOf(triangles[i+1])]=RootOf(triangles[i]);
                ids[RootOf(triangles[i+2])]=RootOf(triangles[i]);
            }
            var uv=mesh.uv;
            var weights=mesh.boneWeights;
            var bones=skin.bones;
            var regions=new byte[ids.Length];
            bool main=skin.name=="Thief_Main";
            bool bare=skin.name=="Thief_BodyNude";
            foreach(var island in Enumerable.Range(0,ids.Length).GroupBy(RootOf))
            {
                var bounds=new Bounds(uv[island.First()],Vector3.zero);
                foreach(int j in island)bounds.Encapsulate(uv[j]);
                string bone=island.GroupBy(i=>bones[weights[i].boneIndex0].name).OrderByDescending(group=>group.Count()).First().Key;
                byte kind=0;
                if(main)
                {
                    if(bone.StartsWith("DEF-upper_arm") && bounds.min.x>.41f && bounds.max.x<.60f && bounds.min.y>.87f)kind=1;
                    if((bone.StartsWith("DEF-f_") || bone.StartsWith("DEF-thumb")) && bounds.center.x>.62f && bounds.center.y>.79f)kind=2;
                }
                else
                {
                    if(bone=="DEF-spine.005" && bounds.min.x>1 && bounds.min.y>.72f)kind=3;
                    if(bare && bone.StartsWith("DEF-forearm"))kind=1;
                    if(bare && bone.StartsWith("DEF-palm"))kind=4;
                }
                foreach(int i in island)regions[i]=kind;
            }
            int[] counts=Enumerable.Range(1,4).Select(n=>regions.Count(r=>r==n)).ToArray();
            int[] expected=main?new[]{232,730,0,0}:bare?new[]{514,0,340,1196}:new[]{0,0,331,0};
            if(!counts.SequenceEqual(expected))throw new InvalidOperationException($"Review {skin.name} mesh islands ({string.Join(",",counts)})");
            return regions;
        }

        static void Install()
        {
            if(Profile)return;
            var scene=new PreviewRenderUtility();
            try
            {
                var actor=scene.InstantiatePrefabInScene(AssetDatabase.LoadAssetAtPath<GameObject>(WindSurface.Hero));
                var rig=actor.GetComponent<Animator>();
                var skins=actor.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Where(s=>s.name=="Thief_Main" || s.name=="Thief_Head (NON-NUDE BODY)" || s.name=="Thief_BodyNude")
                    .Select(s=>(skin:s,regions:Regions(s))).ToArray();
                if(skins.Length!=3)throw new InvalidOperationException("Review Thief skin bindings");
                var profile=Object.Instantiate(SurfaceAuthoring.Profile);
                var material=new Material(profile.material);
                material.SetFloat("_WindDepth",(float)UnityEngine.Rendering.CompareFunction.LessEqual);
                material.SetFloat("_WindCull",(float)UnityEngine.Rendering.CullMode.Back);
                material.EnableKeyword("_EXPOSED_SKIN");
                profile.liftMillimetres=10;
                profile.bindings=skins.Select(s=>SurfaceAuthoring.Chart(rig,s.skin,SurfaceBinding.Region.Exposed,s.regions)).ToArray();
                AssetDatabase.CreateAsset(material,Root+"SkinWind.mat");
                profile.material=material;
                AssetDatabase.CreateAsset(profile,Root+"SkinWind.asset");
            }
            finally{scene.Cleanup();}
        }

        internal static void Frame(WindStage stage,string shot)
        {
            Vector3 Bone(HumanBodyBones b)=>stage.Rig.GetBoneTransform(b).position;
            stage.FrameCamera=cam=>{
                var point=Vector3.Lerp(Bone(HumanBodyBones.RightLowerArm),Bone(HumanBodyBones.RightUpperArm),.13f);
                var dir=new Vector3(1,.14f,.72f);
                float distance=.56f;
                if(shot=="Neck")
                {
                    point=Bone(HumanBodyBones.Neck)+Vector3.up*.034f;
                    dir=new Vector3(1,.15f,.60f);
                    distance=.46f;
                }
                if(shot=="Fingers")
                {
                    point=Vector3.Lerp(Bone(HumanBodyBones.RightMiddleDistal),Bone(HumanBodyBones.RightHand),.18f);
                    dir=new Vector3(1,-.28f,.42f);
                    distance=.365f;
                }
                cam.fieldOfView=38;
                cam.transform.position=point+dir.normalized*distance;
                cam.transform.LookAt(point);
            };
        }

        static void Save(WindStage stage,string name)
        {
            var image=stage.Snapshot(864,648);
            try{File.WriteAllBytes("Logs/SkinWind/"+name+".png",image.EncodeToPNG());}
            finally{Object.DestroyImmediate(image);}
        }

        public static void Render()
        {
            Proof();
            using var s=new WindStage(true);
            s.flow.SetSurface(Profile);
            s.power=1;
            string[] shots={"Arm","Fingers","Neck"};
            foreach(var shot in shots)Directory.CreateDirectory("Logs/SkinWind/"+shot);
            for(int i=0;i<72;i++)s.Tick(1f/60);
            Object.DestroyImmediate(s.Snapshot());
            for(int i=0;i<72;i++)
            {
                if(i==20)s.Bend(true);
                if(i==50)s.Bend(false);
                s.Tick(1f/60);
                s.Tick(1f/60);
                foreach(var shot in shots)
                {
                    Frame(s,shot);
                    Save(s,$"{shot}/{i:000}");
                }
            }
        }

        public static void Proof()
        {
            Install();
            Directory.CreateDirectory("Logs/SkinWind");
            using var s=new WindStage(true);
            s.flow.SetSurface(Profile);
            s.power=1;
            for(int i=0;i<72;i++)s.Tick(1f/60);
            Object.DestroyImmediate(s.Snapshot());
            for(int i=0;i<2;i++)
            {
                if(i==1){s.Bend(true);for(int j=0;j<20;j++)s.Tick(1f/60);}
                foreach(string shot in new[]{"Arm","Fingers","Neck","Body"})
                {
                    if(shot=="Body")SurfaceCapture.Frame(s,shot);else Frame(s,shot);
                    foreach(int mm in new[]{-1,0,10,25})
                    {
                        s.flow.RegionView=mm<0;
                        s.flow.PreviewLift=mm;
                        s.Tick(0);
                        Save(s,$"{shot}-{i}-{mm}");
                    }
                }
            }
            Debug.Log($"SKIN layers {s.flow.SurfaceCount} shader errors {ShaderUtil.ShaderHasError(Profile.material.shader)}");
        }
    }
}
