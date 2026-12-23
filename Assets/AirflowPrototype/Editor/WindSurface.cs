using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AirflowPrototype.Editor
{
    // One-time authoring helper. Refuses to replace a tuned profile.
    public static class WindSurface
    {
        public const string Hero="Assets/Thief/Thief.prefab";
        public const string Folder="Assets/AirflowPrototype/Runtime/Wind/";
        public static void Install()
        {
            const string asset=Folder+"Resources/WindPresentation.asset";
            if(AssetDatabase.LoadMainAssetAtPath(asset))throw new System.Exception("Wind presentation already configured");
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Folder+"SilkAir.shader");
            if(!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))throw new System.Exception("Invalid air shader");
            var material=new Material(shader);
            Texture TextureAt(string id)=>AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath(id));
            material.SetTexture("_Stroke",TextureAt("e1b971e31605df64ba08b2c160653e2d"));
            material.SetTexture("_Flow",TextureAt("f43381c168657c442abb4187be54f988"));
            if(!material.GetTexture("_Flow") || !material.GetTexture("_Stroke"))throw new System.Exception("Pack dependencies missing");
            var profile=ScriptableObject.CreateInstance<WindPresentation>();
            Bake(profile);
            AssetDatabase.CreateAsset(material,Folder+"SilkAir.mat");
            profile.material=material;
            AssetDatabase.CreateAsset(profile,asset);
            AssetDatabase.SaveAssetIfDirty(profile);
        }

        public static void Bake(WindPresentation profile)
        {
            var actor=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Hero));
            try
            {
                var rig=actor.GetComponent<Animator>();
                var skin=actor.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(x=>x.name=="Thief_Main");
                var mesh=skin.sharedMesh;
                Debug.Log($"WIND SOURCE {mesh.name}, {mesh.vertexCount} vertices, runtime readable={mesh.isReadable}, "+string.Join(", ",mesh.GetVertexAttributes()));
                var bones=skin.bones;
                var bind=mesh.bindposes;
                var v=mesh.vertices;
                var weights=mesh.boneWeights;
                var center=Vector3.Lerp(rig.GetBoneTransform(HumanBodyBones.Hips).position,
                    rig.GetBoneTransform(HumanBodyBones.Chest).position,.7f);
                Vector3 right=(rig.GetBoneTransform(HumanBodyBones.RightUpperArm).position-
                    rig.GetBoneTransform(HumanBodyBones.LeftUpperArm).position).normalized;
                var front=Vector3.Cross(right,Vector3.up).normalized;
                var samples=new WindSample[32];
                var vertices=new Vector3[v.Length];
                for(int j=0;j<v.Length;j++)
                {
                    var w=weights[j];
                    var a=bones[w.boneIndex0].TransformPoint(bind[w.boneIndex0].MultiplyPoint3x4(v[j]));
                    var b=bones[w.boneIndex1].TransformPoint(bind[w.boneIndex1].MultiplyPoint3x4(v[j]));
                    vertices[j]=Vector3.Lerp(a,b,w.weight1/Mathf.Max(.001f,w.weight0+w.weight1));
                }
                float worst=0;
                for(int i=0;i<samples.Length;i++)
                {
                    float angle=2*Mathf.PI*i/samples.Length;
                    var point=center+right*(.19f*Mathf.Cos(angle))+front*(.145f*Mathf.Sin(angle));
                    float closest=float.MaxValue;
                    int best=0;
                    for(int j=0;j<v.Length;j++)
                    {
                        float d=(vertices[j]-point).sqrMagnitude;
                        if(d<closest){best=j;closest=d;}
                    }
                    worst=Mathf.Max(worst,Mathf.Sqrt(closest));
                    var w=weights[best];
                    samples[i]=new WindSample{first=w.boneIndex0,second=w.boneIndex1,
                        a=bind[w.boneIndex0].MultiplyPoint3x4(v[best]),
                        b=bind[w.boneIndex1].MultiplyPoint3x4(v[best]),
                        share=w.weight1/Mathf.Max(.001f,w.weight0+w.weight1)};
                }
                Debug.Log($"WIND BAKE {samples.Length} samples, worst vertex distance {worst:F4} m");
                if(worst>.17f)throw new System.Exception("Torso template no longer fits rig");
                profile.source=mesh;
                profile.surface=samples;
            }
            finally{ Object.DestroyImmediate(actor); }
        }
    }
}
