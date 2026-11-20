#if UNITY_EDITOR
using UnityEngine;
namespace Windrunner.Developer
{
    // Same camera-relative, normalized direction and MoveTowards acceleration as LabFlightRig.
    public sealed class DeveloperFlightState
    {
        public Vector3 Velocity { get; private set; }
        public Vector3 Step(Quaternion view,Vector2 axes,float vertical,float speed,float boost,float acceleration,float dt)
        {
            var desired=Vector3.ClampMagnitude(view*new Vector3(axes.x,0,axes.y)+Vector3.up*vertical,1)*Mathf.Max(0,speed)*Mathf.Max(1,boost);
            Velocity=acceleration>0?Vector3.MoveTowards(Velocity,desired,Mathf.Max(0,speed)*acceleration*dt):desired;
            return Velocity*dt;
        }
        public void Reset()=>Velocity=Vector3.zero;
    }
}
#endif
