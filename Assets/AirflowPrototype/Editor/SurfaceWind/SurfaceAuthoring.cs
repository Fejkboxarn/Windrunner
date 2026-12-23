using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace AirflowPrototype.Editor
{
    // One-time authoring in the disposable preview. Positions live in the neutral rig's
    // metre space. Unlike rendered positions they never move relative to a vertex.
    internal static class SurfaceAuthoring
    {
        public const string RuntimeRoot="Assets/AirflowPrototype/Runtime/Wind/SurfaceWind/";
        public const string Root="Assets/AirflowPrototype/Editor/SurfaceWind/";
        public static SurfaceWindProfile Profile=>AssetDatabase.LoadAssetAtPath<SurfaceWindProfile>(Root+"SurfaceWind.asset");

        internal static Texture2D Data(string name,int width,int height,TextureFormat format,bool tiled)
        {
            var t=new Texture2D(width,height,format,tiled,true){
                name=name,wrapMode=tiled?TextureWrapMode.Repeat:TextureWrapMode.Clamp,
                filterMode=tiled?FilterMode.Trilinear:FilterMode.Point,anisoLevel=tiled?4:0};
            string path=(tiled || name.EndsWith(" Skin") || name.EndsWith(" Locks")?RuntimeRoot:Root)+name+".asset";
            if(AssetDatabase.LoadMainAssetAtPath(path))throw new InvalidOperationException("Already authored "+path);
            AssetDatabase.CreateAsset(t,path);
            return t;
        }

        internal static SurfaceBinding Chart(Animator rig,SkinnedMeshRenderer skin,SurfaceBinding.Region region,byte[] regions=null)
        {
            var mesh=skin.sharedMesh;
            var data=Data(skin.name+(regions==null?" Field":" Skin"),256,(mesh.vertexCount*2+255)/256,TextureFormat.RGBAHalf,false);
            var positions=new Mesh();
            skin.BakeMesh(positions);
            var points=positions.vertices;
            Object.DestroyImmediate(positions);
            var weights=mesh.boneWeights;
            var bones=skin.bones;
            var pixels=new Color[data.width*data.height];
            Vector3 Joint(HumanBodyBones b)=>rig.transform.InverseTransformPoint(rig.GetBoneTransform(b).position);
            Vector3 Mirror(Vector3 p)=>new Vector3(Abs(p.x),p.y,p.z);
            Vector3 shoulder=Mirror(Joint(HumanBodyBones.LeftUpperArm));
            Vector3 elbow=Mirror(Joint(HumanBodyBones.LeftLowerArm));
            Vector3 wrist=Mirror(Joint(HumanBodyBones.LeftHand));
            Vector3 axis=(shoulder-wrist).normalized;
            Vector3 across=Vector3.Cross(axis,Vector3.forward).normalized;
            float line=Vector3.Distance(wrist,shoulder);
            float joint=Vector3.Dot(elbow-wrist,axis)/line;
            float Arm(int i)
            {
                string name=bones[i].name;
                return name.Contains("forearm") || name.Contains("upper_arm") || name.Contains("hand") ? 1:0;
            }
            for(int i=0;i<points.Length;i++)
            {
                var world=skin.transform.TransformPoint(points[i]);
                var p=rig.transform.InverseTransformPoint(world);
                var w=weights[i];
                float arm=Arm(w.boneIndex0)*w.weight0+Arm(w.boneIndex1)*w.weight1+
                    Arm(w.boneIndex2)*w.weight2+Arm(w.boneIndex3)*w.weight3;
                Vector3 v=Mirror(p);
                float t=Vector3.Dot(v-wrist,axis)/line;
                var center=t<joint?Vector3.LerpUnclamped(wrist,elbow,t/joint):
                    Vector3.LerpUnclamped(elbow,shoulder,(t-joint)/(1-joint));
                var radial=v-center;
                var longitudinal=t*line;
                pixels[i*2]=new Color(p.x,p.y,p.z,regions==null?Clamp01(arm):regions[i]);
                pixels[i*2+1]=new Color(longitudinal,Vector3.Dot(radial,across),radial.z,v.x);
            }
            data.SetPixels(pixels);
            data.Apply(false);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
            return new SurfaceBinding{source=mesh,region=region,coordinates=data};
        }

        // Two forked, tapering brush strokes, a lifted dry edge and a short answering flick.
        // RGB stores body, edge, feather. The second texture is a signed two-axis flow field.
        static void Brushes(Material m)
        {
            var brush=Data("Gust",512,256,TextureFormat.RGBA32,true);
            var field=Data("Advection",256,256,TextureFormat.RGBA32,true);
            var colors=new Color[brush.width*brush.height];
            var vectors=new Color[field.width*field.height];
            for(int y=0;y<256;y++)
            for(int x=0;x<512;x++)
            {
                float u=(x+.5f)/512, v=(y+.5f)/256;
                float wash=0,edge=0,haze=0;
                void Stroke(float start,float span,float mid,float curve,float lift,float width,float value)
                {
                    float t=Repeat(u-start,1)/span;
                    if(t>=1)return;
                    float bell=Sin(PI*t);
                    float profile=Pow(bell,.72f)*(.38f+1.02f*t);
                    float center=mid+curve*bell+lift*(t-.5f)+.008f*Sin(4*PI*t);
                    float d=(Repeat(v-center+.5f,1)-.5f)/Max(.001f,width*profile);
                    wash=Max(wash,value*Clamp01(1-Abs(d))*Pow(bell,.34f));
                    edge=Max(edge,value*Exp(-14*(d-.31f)*(d-.31f))*bell*(.25f+t));
                    haze=Max(haze,value*Exp(-d*d*.46f)*bell);
                }
                Stroke(.03f,.82f,.16f,.056f,.09f,.087f,1);
                Stroke(.19f,.46f,.28f,.032f,-.05f,.023f,.9f);
                Stroke(.54f,.72f,.58f,-.055f,.16f,.062f,.94f);
                Stroke(.42f,.42f,.48f,-.055f,-.05f,.021f,.65f);
                Stroke(.86f,.41f,.84f,.055f,-.12f,.034f,.8f);
                colors[y*512+x]=new Color(wash,edge,haze,1);
                if(x>=256)continue;
                float a=u*4*PI,b=v*2*PI;
                vectors[y*256+x]=new Color(.72f+.19f*Cos(b+Sin(a))+.076f*Sin(2*a-b),
                    .5f+.27f*Sin(a+.68f*Cos(b))+.135f*Cos(a*2+b),.5f,1);
            }
            brush.SetPixels(colors);
            field.SetPixels(vectors);
            foreach(var tex in new[]{brush,field}){tex.Apply();EditorUtility.SetDirty(tex);AssetDatabase.SaveAssetIfDirty(tex);}
            m.SetTexture("_Stroke",brush);
            m.SetTexture("_FlowMap",field);
        }

        public static void Install()
        {
            if(Profile)return;
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(RuntimeRoot+"SurfaceWind.shader");
            if(!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))throw new Exception("Invalid surface shader");
            var p=ScriptableObject.CreateInstance<SurfaceWindProfile>();
            var m=new Material(shader);
            Brushes(m);
            Texture2D Mask(string name)=>AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Spells Pack 2/Particles/Textures/"+name+".png");
            m.SetTexture("_Fibres",Mask("Wind_Trail"));
            m.SetTexture("_Eddy",Mask("Noise 9"));
            m.SetTexture("_Noise",Mask("Noise 3"));
            m.SetTexture("_Leather",AssetDatabase.LoadAssetAtPath<Material>("Assets/Thief/Main.mat").GetTexture("_BaseMap"));
            AssetDatabase.CreateAsset(m,Root+"SurfaceWind.mat");
            p.material=m;
            AnimationCurve Ramp(float a,float b,float c,float d)=>new AnimationCurve(
                new Keyframe(0,0),new Keyframe(.25f,a),new Keyframe(.5f,b),new Keyframe(.75f,c),new Keyframe(1,d));
            p.coverage=Ramp(.25f,.53f,.78f,1);
            p.opacity=Ramp(.45f,.68f,.84f,.95f);
            p.speed=Ramp(.29f,.42f,.57f,.73f);
            p.brightness=Ramp(.64f,.82f,.98f,1.15f);
            var scene=new PreviewRenderUtility();
            try
            {
                var actor=scene.InstantiatePrefabInScene(AssetDatabase.LoadAssetAtPath<GameObject>(WindSurface.Hero));
                var rig=actor.GetComponent<Animator>();
                var maps=new List<SurfaceBinding>();
                foreach(var r in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if(r.name=="Thief_Main")maps.Add(Chart(rig,r,SurfaceBinding.Region.Body));
                    if(r.name=="Thief_CapeOFF")maps.Add(Chart(rig,r,SurfaceBinding.Region.Scarf));
                    if(r.name=="Thief_CapeON")maps.Add(Chart(rig,r,SurfaceBinding.Region.Hood));
                    if(r.name=="Thief_BodyNude")maps.Add(Chart(rig,r,SurfaceBinding.Region.ArmsOnly));
                    if(r.name.StartsWith("Thief_Cloth"))maps.Add(Chart(rig,r,SurfaceBinding.Region.Sash));
                }
                if(maps.Count!=7)throw new Exception("Check Thief mesh mappings");
                p.bindings=maps.ToArray();
                AssetDatabase.CreateAsset(p,Root+"SurfaceWind.asset");
            }
            finally{scene.Cleanup();}
        }
    }
}
