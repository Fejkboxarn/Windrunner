using UnityEngine;
namespace Windrunner.Foliage
{
    public enum FoliageVolumeShape { Box,Sphere }
    [ExecuteAlways,DisallowMultipleComponent,AddComponentMenu("Windrunner/Environment/Foliage Environment Volume")]
    public sealed class FoliageEnvironmentVolume : MonoBehaviour
    {
        public FoliageEnvironmentProfile profile;
        FoliageEnvironmentProfile live,liveSource;
        public FoliageEnvironmentProfile Settings
        {
            get
            {
                if(!Application.isPlaying)return profile;
                if(liveSource!=profile){if(live)Destroy(live);live=profile?Instantiate(profile):null;liveSource=profile;if(live)live.hideFlags=HideFlags.DontSave;}
                return live;
            }
        }
        public FoliageVolumeShape shape;
        public Vector3 size=new Vector3(30,20,30);
        [Min(.01f)] public float radius=15;
        public int priority;
        [Tooltip("Equal priorities use this order. Make priority/order pairs unique for overlapping volumes.")]
        public int order;
        [Min(.01f)] public float blendDistance=5;
        [Range(0,1)] public float blendStrength=1;
        [Range(.25f,4)] public float falloff=1;
        [Range(-180,180)] public float windYaw;
        public Color displayColor=new Color(.1f,.8f,.5f,.5f);
        internal double clockOffset,gustPhase,lastTime;
        internal bool clockStarted;
        public Vector3 Direction=>Quaternion.Euler(0,windYaw,0)*Vector3.forward;
        public Vector3 Extents=>Vector3.Scale(size*.5f,Abs(transform.lossyScale));
        public float WorldRadius=>radius*Mathf.Max(Abs(transform.lossyScale).x,Mathf.Max(Abs(transform.lossyScale).y,Abs(transform.lossyScale).z));
        static Vector3 Abs(Vector3 v)=>new Vector3(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z));
        public Matrix4x4 WorldToRegion=>Matrix4x4.TRS(transform.position,transform.rotation,Vector3.one).inverse;
        public float Weight(Vector3 world)
        {
            var p=WorldToRegion.MultiplyPoint3x4(world);var e=Extents;
            float distance=shape==FoliageVolumeShape.Sphere?p.magnitude-WorldRadius:Mathf.Max(Mathf.Abs(p.x)-e.x,Mathf.Max(Mathf.Abs(p.y)-e.y,Mathf.Abs(p.z)-e.z));
            // Full influence inside; smooth exterior shell. The box shell uses the L-infinity distance.
            float t=Mathf.Clamp01(1-Mathf.Max(0,distance)/Mathf.Max(.01f,blendDistance));
            return Mathf.Pow(t*t*(3-2*t),Mathf.Max(.25f,falloff))*Mathf.Clamp01(blendStrength);
        }
        public void AdvanceClock(double now)
        {
            if(!clockStarted){lastTime=now;clockStarted=true;}
            double dt=System.Math.Max(0,now-lastTime);lastTime=now;
            var settings=Settings;
            if(settings){if((settings.overrides&FoliageOverrides.AnimationSpeed)!=0)clockOffset+=dt*(settings.animationSpeed-1);if((settings.overrides&FoliageOverrides.Gust)!=0)gustPhase+=dt*settings.gustFrequency*System.Math.PI*2;}
        }
        public double ClockOffset=>clockOffset;
        public double GustPhase=>gustPhase;
        void OnEnable(){clockStarted=false;FoliageEnvironment.Register(this);}
        void OnDisable(){clockStarted=false;FoliageEnvironment.Unregister(this);if(live){if(Application.isPlaying)Destroy(live);else DestroyImmediate(live);}live=null;liveSource=null;}
        void OnValidate(){size=Vector3.Max(Vector3.one*.02f,size);radius=Mathf.Max(.01f,radius);blendDistance=Mathf.Max(.01f,blendDistance);}
        void OnDrawGizmos()
        {
            Gizmos.color=displayColor;Gizmos.matrix=Matrix4x4.TRS(transform.position,transform.rotation,Vector3.one);
            if(shape==FoliageVolumeShape.Box){Gizmos.DrawWireCube(Vector3.zero,Extents*2);Gizmos.color=new Color(displayColor.r,displayColor.g,displayColor.b,.2f);Gizmos.DrawWireCube(Vector3.zero,Extents*2+Vector3.one*blendDistance*2);}
            else{Gizmos.DrawWireSphere(Vector3.zero,WorldRadius);Gizmos.DrawWireSphere(Vector3.zero,WorldRadius+blendDistance);}
            Gizmos.matrix=Matrix4x4.identity;Gizmos.color=displayColor;Gizmos.DrawRay(transform.position,Direction*5);
        }
    }
}
