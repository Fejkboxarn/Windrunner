using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Windrunner.Foliage
{
    // Owns only WR_Foliage uniforms. The single legacy controller remains the sole TF_* default writer.
    [ExecuteAlways,DisallowMultipleComponent,DefaultExecutionOrder(10000)]
    public sealed class FoliageEnvironment : MonoBehaviour
    {
        public const int MaximumVolumes=8;
        public MonoBehaviour globalController;
        public bool preview=true;
        public string Diagnostic {get;private set;}="";
        public int ActiveCount {get;private set;}
        static readonly List<FoliageEnvironmentVolume> regions=new List<FoliageEnvironmentVolume>();
        static readonly List<FoliageEnvironment> owners=new List<FoliageEnvironment>();

        MonoBehaviour[] controllers=Array.Empty<MonoBehaviour>();
        readonly Matrix4x4[] matrices=new Matrix4x4[MaximumVolumes];
        readonly Vector4[] bounds=new Vector4[MaximumVolumes],blend=new Vector4[MaximumVolumes],wind=new Vector4[MaximumVolumes],clock=new Vector4[MaximumVolumes],tint=new Vector4[MaximumVolumes],extra=new Vector4[MaximumVolumes];
        static readonly int Count=Shader.PropertyToID("WR_FoliageCount"),Matrices=Shader.PropertyToID("WR_FoliageMatrices"),Bounds=Shader.PropertyToID("WR_FoliageBounds"),Blend=Shader.PropertyToID("WR_FoliageBlend"),Wind=Shader.PropertyToID("WR_FoliageWind"),Clock=Shader.PropertyToID("WR_FoliageClock"),Tint=Shader.PropertyToID("WR_FoliageTint"),Extra=Shader.PropertyToID("WR_FoliageExtra");
        internal static void Register(FoliageEnvironmentVolume v){if(!regions.Contains(v))regions.Add(v);}
        internal static void Unregister(FoliageEnvironmentVolume v){regions.Remove(v);}
        void OnEnable(){owners.Add(this);SceneManager.sceneLoaded+=Loaded;RefreshControllers();
#if UNITY_EDITOR
 UnityEditor.EditorApplication.hierarchyChanged+=RefreshControllers;
#endif
}
        void OnDisable(){
#if UNITY_EDITOR
 UnityEditor.EditorApplication.hierarchyChanged-=RefreshControllers;
#endif
 owners.Remove(this);SceneManager.sceneLoaded-=Loaded;Shader.SetGlobalInt(Count,0);ActiveCount=0;}
        void Loaded(Scene scene,LoadSceneMode mode)=>RefreshControllers();
        public void RefreshControllers()
        {
            var list=new List<MonoBehaviour>();foreach(var m in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))if(m&&m.GetType().FullName=="TriForge.TFFWFoliageController")list.Add(m);controllers=list.ToArray();
        }
        void LateUpdate()=>Publish();
        public void Publish()
        {
            ActiveCount=0;
            if(owners.Count!=1){Diagnostic="Exactly one global foliage environment is required; regional overrides disabled.";Shader.SetGlobalInt(Count,0);return;}
            int active=0;foreach(var c in controllers)if(c&&c.isActiveAndEnabled)active++;
            if(!globalController||!globalController.isActiveAndEnabled||globalController.GetType().FullName!="TriForge.TFFWFoliageController"||active!=1){Diagnostic="Assign the sole enabled TFFWFoliageController. Duplicate/default writers must be resolved; regional overrides disabled.";Shader.SetGlobalInt(Count,0);return;}
            if(!preview){Diagnostic="Regional preview disabled; original global behavior.";Shader.SetGlobalInt(Count,0);return;}
            // Re-sort the small registered set so script-driven priority edits also propagate.
            regions.Sort((a,b)=>{int p=a.priority.CompareTo(b.priority);return p!=0?p:a.order.CompareTo(b.order);});
            int count=0;FoliageEnvironmentVolume previous=null;
            foreach(var v in regions)
            {
                if(!v||!v.isActiveAndEnabled||!v.profile)continue;
                if(count==MaximumVolumes||(previous&&previous.priority==v.priority&&previous.order==v.order)){Diagnostic="Maximum eight active regions; each priority/order pair must be unique. Regional overrides disabled.";Shader.SetGlobalInt(Count,0);return;}
                previous=v;count++;
            }
            double now=Application.isPlaying?Time.timeAsDouble:Time.realtimeSinceStartupAsDouble;
            count=0;
            foreach(var v in regions)
            {
                if(!v||!v.isActiveAndEnabled||!v.profile)continue;
                v.AdvanceClock(now);var p=v.Settings;matrices[count]=v.WorldToRegion;
                var e=v.shape==FoliageVolumeShape.Box?v.Extents:Vector3.one*v.WorldRadius;
                bounds[count]=new Vector4(e.x,e.y,e.z,(int)v.shape);
                blend[count]=new Vector4(v.blendDistance,v.blendStrength,v.falloff,(int)p.overrides);
                var d=v.Direction;wind[count]=new Vector4(d.x,d.y,d.z,p.windStrength);
                clock[count]=new Vector4((float)v.ClockOffset,p.gustStrength,(float)(v.GustPhase%(Math.PI*2)),p.gustVariation);
                tint[count]=new Vector4(p.tint.r,p.tint.g,p.tint.b,p.tintStrength);
                extra[count]=new Vector4(p.turbulence,p.hueBias,p.colorIntensity,p.brightness);count++;
            }
            Shader.SetGlobalMatrixArray(Matrices,matrices);Shader.SetGlobalVectorArray(Bounds,bounds);Shader.SetGlobalVectorArray(Blend,blend);Shader.SetGlobalVectorArray(Wind,wind);Shader.SetGlobalVectorArray(Clock,clock);Shader.SetGlobalVectorArray(Tint,tint);Shader.SetGlobalVectorArray(Extra,extra);Shader.SetGlobalInt(Count,count);
            ActiveCount=count;Diagnostic="Regional data active. Global defaults remain owned by the assigned TriForge controller.";
        }
        public static Vector3 BlendDirection(Vector3 a,Vector3 b,float weight)
        {
            float from=Mathf.Atan2(a.x,a.z)*Mathf.Rad2Deg,to=Mathf.Atan2(b.x,b.z)*Mathf.Rad2Deg;
            float delta=Mathf.Repeat(to-from+180,360)-180; // Exact antipodes choose the same negative arc as HLSL.
            return Quaternion.Euler(0,from+delta*Mathf.Clamp01(weight),0)*Vector3.forward;
        }
    }
}
