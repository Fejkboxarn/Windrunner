using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using MagicaCloth2;
using Object=UnityEngine.Object;

namespace AirflowPrototype
{
    public sealed partial class WindFlow
    {
        readonly Animator surfaceRig;
        SurfaceLayer layer;
        public SurfaceWindProfile SurfaceProfile=>layer?.Profile;
        public bool RegionView { get; set; }
        public float SurfaceClock=>layer?.Clock??0;
        public int SurfaceCount=>layer?.Visible??0;
        public float? PreviewLift { get; set; }
        public bool IsDisposed { get; private set; }

        void ClearPresentation()
        {
#if UNITY_EDITOR
            studyStrips?.Dispose();
            studyStrips=null;
            study=null;
#endif
            layer?.Dispose();
            layer=null;
            RegionView=false;
            PreviewLift=null;
            Array.Clear(wisps,0,wisps.Length);
            Particles=0;
            emission=0;
        }

        public void RestoreDefault()=>SetSurface(p.defaultSurface);

        public void SetSurface(SurfaceWindProfile profile)
        {
            if(IsDisposed)return;
            ClearPresentation();
            if(!profile || !profile.material || !profile.material.shader.isSupported)return;
            var candidate=new SurfaceLayer(surfaceRig,profile);
            if(candidate.HasBindings)layer=candidate;
            else candidate.Dispose();
        }

        // Mesh and bone palettes are shared. Do not write to original material slots or
        // read posed vertices. Only clone the renderer state needed for a second skin pass.
        sealed class SurfaceLayer : IDisposable
        {
            public readonly SurfaceWindProfile Profile;
            public bool HasBindings=>pairs.Count>0;
            public float Clock { get; private set; }
            public int Visible { get; private set; }

            sealed class Pair
            {
                public SkinnedMeshRenderer original,copy;
                public SurfaceBinding binding;
                public int shapes;
            }
            readonly List<Pair> pairs=new List<Pair>();
            readonly MagicaCloth hair;
            readonly Transform head;
            Material current;
            readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
            static readonly int Coordinates=Shader.PropertyToID("_Coordinates");
            static readonly int PaintMask=Shader.PropertyToID("_PaintMask");
            static readonly int Weights=Shader.PropertyToID("_Weights");
            static readonly int Controls=Shader.PropertyToID("_Controls");
            static readonly int Travel=Shader.PropertyToID("_Travel");
            static readonly int Map=Shader.PropertyToID("_Map");
            static readonly int Lift=Shader.PropertyToID("_Lift");

            public SurfaceLayer(Animator rig,SurfaceWindProfile profile)
            {
                Profile=profile;
                current=profile.material;
                if(!rig || profile.bindings==null)return;
                try
                {
                    if(Array.Exists(profile.bindings,b=>b!=null && b.region==SurfaceBinding.Region.Hair))
                    {
                        head=rig.GetBoneTransform(HumanBodyBones.Head);
                        hair=Array.Find(rig.GetComponentsInChildren<MagicaCloth>(true),c=>c.name=="MC Hair");
                    }
                    foreach(var source in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        var mesh=source.sharedMesh;
                        if(!mesh)continue;
                        var map=Array.Find(profile.bindings,b=>b!=null && b.source==mesh);
                        if(map==null || !map.coordinates || map.coordinates.width!=256 ||
                           map.coordinates.height*256<mesh.vertexCount*2)continue;
                        var go=new GameObject("Surface wind • "+source.name){hideFlags=HideFlags.HideAndDontSave,layer=source.gameObject.layer};
                        go.transform.SetParent(source.transform,false);
                        var copy=go.AddComponent<SkinnedMeshRenderer>();
                        copy.enabled=false;
                        pairs.Add(new Pair{original=source,copy=copy,binding=map,shapes=mesh.blendShapeCount});
                        copy.sharedMesh=mesh;
                        copy.bones=source.bones;
                        copy.rootBone=source.rootBone;
                        copy.quality=source.quality;
                        copy.updateWhenOffscreen=source.updateWhenOffscreen;
                        copy.forceMatrixRecalculationPerRender=source.forceMatrixRecalculationPerRender;
                        copy.localBounds=source.localBounds;
                        if(map.region==SurfaceBinding.Region.Exposed || map.region==SurfaceBinding.Region.Hair)
                        {
                            var bounds=copy.localBounds;
                            bounds.Expand(.05f/Mathf.Max(.001f,Mathf.Abs(copy.transform.lossyScale.x)));
                            copy.localBounds=bounds;
                        }
                        copy.renderingLayerMask=source.renderingLayerMask;
                        copy.shadowCastingMode=ShadowCastingMode.Off;
                        copy.receiveShadows=false;
                        copy.lightProbeUsage=LightProbeUsage.Off;
                        copy.reflectionProbeUsage=ReflectionProbeUsage.Off;
                        copy.skinnedMotionVectors=false;
                        copy.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
                        SetMaterial(copy,current);
                    }
                }
                catch { Dispose();throw; }
            }

            static void SetMaterial(SkinnedMeshRenderer r,Material material)
            {
                var slots=new Material[r.sharedMesh.subMeshCount];
                Array.Fill(slots,material);
                r.sharedMaterials=slots;
            }

            public void Reset()
            {
                Clock=0;
                Visible=0;
                foreach(var pair in pairs)if(pair.copy)pair.copy.enabled=false;
            }

            public void Step(float dt,float power,bool diagnostic,float? previewLift)
            {
                Visible=0;
                var profile=Profile;
                if(!profile || !profile.material || !profile.material.shader.isSupported){Reset();return;}
                if(current!=profile.material)
                {
                    current=profile.material;
                    foreach(var pair in pairs)if(pair.copy)SetMaterial(pair.copy,current);
                }
                Clock+=dt*Mathf.Max(0,profile.speed.Evaluate(power));
                var controls=new Vector4(profile.coverage.Evaluate(power),profile.opacity.Evaluate(power),
                    profile.brightness.Evaluate(power),diagnostic?1:0);
                block.SetVector(Controls,controls);
                block.SetVector(Lift,new Vector4(diagnostic?0:Mathf.Clamp(previewLift??profile.liftMillimetres,0,25)*.001f*power,
                    profile.alongFingers*Clock,profile.upNeck*Clock,profile.alongHair*Clock));
                block.SetVector(Travel,new Vector4(profile.wristToShoulder,profile.aroundScarf,
                    profile.acrossLeather,profile.downCloth)*Clock);
                bool hairActive=false;
                foreach(var pair in pairs)
                {
                    var r=pair.copy;
                    var s=pair.original;
                    var map=pair.binding;
                    if(!r)continue;
                    bool on=power>0 && s && s.enabled && s.gameObject.activeInHierarchy && !s.forceRenderingOff &&
                        s.sharedMesh==map.source && map.coordinates;
                    if(r.enabled!=on)r.enabled=on;
                    if(!on)continue;
                    Visible++;
                    if(map.region==SurfaceBinding.Region.Hair)hairActive=true;
                    for(int i=0;i<pair.shapes;i++)r.SetBlendShapeWeight(i,s.GetBlendShapeWeight(i));
                    block.SetTexture(Coordinates,map.coordinates);
                    block.SetTexture(PaintMask,map.paint?map.paint:Texture2D.whiteTexture);
                    float cloth=map.region==SurfaceBinding.Region.Sash?profile.sash:
                        map.region==SurfaceBinding.Region.Hood?profile.hood:profile.scarf;
                    block.SetVector(Weights,map.region==SurfaceBinding.Region.Exposed || map.region==SurfaceBinding.Region.Hair?
                        new Vector4(profile.arms,profile.fingers,profile.neck,profile.hairIntensity):
                        new Vector4(profile.arms,profile.shoulders,profile.chest,cloth));
                    block.SetVector(Map,new Vector4((int)map.region,profile.deflection,profile.scale,Clock));
                    r.SetPropertyBlock(block);
                }
                // Both fitted meshes use one BoneCloth team. A single additional
                // force preserves the team's own wind, inertia and collision limits.
                if(hairActive && dt>0 && Application.isPlaying && profile.hairGust>0 &&
                   head && hair && hair.isActiveAndEnabled && hair.IsValid())
                {
                    var gust=HairCurrent(Clock,power,profile.hairGust);
                    hair.AddForce(head.TransformDirection(gust),gust.magnitude*3.8f);
                }
            }

            public void Dispose()
            {
                Reset();
                foreach(var pair in pairs)
                {
                    if(!pair.copy)continue;
                    pair.copy.sharedMesh=null;
                    if(Application.isPlaying)Object.Destroy(pair.copy.gameObject);
                    else Object.DestroyImmediate(pair.copy.gameObject);
                }
                pairs.Clear();
            }
        }

        // The Thief's head-local +Z points out past the forehead. Keep a small
        // outward bias so the side sweep carries the fringe away from the face.
        public static Vector3 HairCurrent(float clock,float power,float strength)
        {
            float t=clock*2*Mathf.PI;
            return new Vector3(.84f*Mathf.Sin(2.3f*t)+.24f*Mathf.Sin(4.7f*t),
                .25f+.18f*Mathf.Sin(2.6f*t),.6f+.28f*Mathf.Cos(1.7f*t))*
                (power*Mathf.Lerp(.15f,1,power)*strength);
        }
    }
}
