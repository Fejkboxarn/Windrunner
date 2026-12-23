#if UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;

namespace AirflowPrototype
{
    public sealed partial class WindFlow
    {
        // Sample only the recent path of this player. Keep it in world space so
        // a turn bends the wake and a stop leaves the end behind for a few frames.
        sealed class MovementTrails : System.IDisposable
        {
            struct Pose
            {
                public Vector3 root,axis,left,right,first,second;
                public static Pose Between(in Pose a,in Pose b,float t)=>new Pose {
                    root=Vector3.LerpUnclamped(a.root,b.root,t),axis=Vector3.LerpUnclamped(a.axis,b.axis,t),
                    left=Vector3.LerpUnclamped(a.left,b.left,t),right=Vector3.LerpUnclamped(a.right,b.right,t),
                    first=Vector3.LerpUnclamped(a.first,b.first,t),second=Vector3.LerpUnclamped(a.second,b.second,t)
                };
            }

            const float Interval=.01f;
            readonly Pose[] history=new Pose[64];
            readonly Transform root;
            readonly SurfaceWindProfile profile;
            readonly WindStrips ink;
            Pose current;
            int newest,count;
            float remainder,travel,speed;
            public int Vertices=>ink.Vertices;

            public MovementTrails(Transform root,SurfaceWindProfile profile)
            {
                this.root=root;
                this.profile=profile;
                ink=new WindStrips(root,profile.trailMaterial);
            }

            public void Reset()
            {
                count=newest=0;
                remainder=travel=speed=0;
                ink.Clear();
                ink.Upload();
            }
            public void Dispose()=>ink.Dispose();

            void Push(Pose pose)
            {
                newest=(newest+1)%history.Length;
                history[newest]=pose;
                count=Min(count+1,history.Length);
            }

            Pose At(float age)
            {
                if(age<=remainder)return Pose.Between(current,history[newest],age/Max(.000001f,remainder));
                float back=(age-remainder)/Interval;
                int index=Min((int)back,count-1);
                int a=(newest-index+history.Length)%history.Length;
                if(index==count-1)return history[a];
                return Pose.Between(history[a],history[(a+history.Length-1)%history.Length],back-index);
            }

            static Vector3 ArmPoint(Arm arm)=>Vector3.Lerp(arm.elbow.position,arm.shoulder.position,.16f);
            static Vector3 HandPoint(Arm arm)=>arm.fingers?arm.fingers.position:arm.hand.position;

            public void Step(WindFlow flow,float dt,float power,Vector3 velocity,bool boosted)
            {
                if(power<=0 || !root || !profile || !profile.trailMaterial || flow.layer.Visible==0)
                {
                    if(count>0)Reset();
                    return;
                }
                ink.Clear();
                var pos=root.position;
                float distance=Vector3.Distance(current.root,pos);
                float rate=velocity.magnitude;
                if(count==0 || dt>.125f || distance>Max(.65f,rate*dt*1.75f+.15f))
                {
                    Reset();
                    current=Sample(flow,pos);
                    Push(current);
                    return;
                }
                if(dt>0)
                {
                    var next=Sample(flow,pos);
                    float step=Interval-remainder;
                    for(;step<=dt;step+=Interval)Push(Pose.Between(current,next,step/dt));
                    remainder=Clamp(dt+Interval-step,0,Interval);
                    current=next;
                    // Motion of animated hands alone must never start a trail.
                    float actual=Min(rate,distance/dt);
                    speed=Lerp(speed,actual,1-Exp(-dt*(actual>speed?22:14)));
                    travel=Repeat(travel+dt*(1.3f+Min(22,speed)*.066f),256);
                }
                if(!flow.HideTrails && !flow.RegionView && speed>1.3f && count>1 && profile.trailIntensity>0)
                {
                    float pace=InverseLerp(3,16,speed);
                    float life=Min(.212f,2.77f/speed)*Lerp(.6f,1,power)*profile.trailLength;
                    life=Min(life,(count-1)*Interval+remainder);
                    float alpha=SmoothStep(0,1,InverseLerp(1.3f,6,speed))*power*profile.trailIntensity*
                        SmoothStep(0,1,Min(1,life*speed/.72f));
                    float size=(.103f+.038f*pace)*Lerp(.55f,1,power)*profile.trailWidth;
                    for(int i=0;i<2;i++)
                    {
                        float side=i==0?-1:1;
                        float phase=travel+i*.37f;
                        float duration=life*(.93f+.07f*Sin(phase*PI));
                        Stroke(side,phase,duration,size,alpha*(boosted?.85f:.72f),pace,false);
                        if(power>.27f)Stroke(side,phase+.22f,duration*.7f,size*.42f,
                            alpha*InverseLerp(.27f,.85f,power)*.57f,pace,true);
                    }
                }
                ink.Upload();
            }

            static Pose Sample(WindFlow flow,Vector3 pos)
            {
                var axis=flow.surfaceRig.transform.right;
                if(Vector3.Dot(flow.right,axis)<0)axis=-axis;
                return new Pose {
                    root=pos,axis=Vector3.ProjectOnPlane(axis,Vector3.up).normalized,
                    left=ArmPoint(flow.arms[1]),right=ArmPoint(flow.arms[0]),
                    first=HandPoint(flow.arms[1]),second=HandPoint(flow.arms[0])
                };
            }

            void Stroke(float side,float phase,float life,float size,float alpha,float pace,bool fine)
            {
                const int steps=36;
                ink.Start(new Color(1,1,1,alpha),phase,fine?1:0);
                for(int i=0;i<=steps;i++)
                {
                    float t=(float)i/steps;
                    var pose=At(t*life);
                    var start=side>0?pose.right:pose.left;
                    if(fine)start=side>0?pose.second:pose.first;
                    // Soften the wrist reversal at the extremes of the running cycle.
                    var armNow=side>0?current.right:current.left;
                    if(fine)armNow=side>0?current.second:current.first;
                    start=Vector3.Lerp(armNow-current.root+pose.root,start,.46f);
                    var outside=side*pose.axis;
                    // Progressively let go of the arm swing and open into the slipstream.
                    float release=SmoothStep(0,1,Min(1,t*1.46f));
                    var center=pose.root+Vector3.up*(fine?.97f:1.18f)+outside*.34f;
                    Vector3 point=Vector3.Lerp(start,center,release*.77f);
                    float a=2*PI*(t*1.08f-phase*.5f);
                    float roll=profile.trailCurl*(.095f+.093f*pace)*t;
                    float fan=(1-(1-t)*(1-t))*(.35f+pace*.17f);
                    point+=outside*((fine?.012f:.038f)+fan+roll*.68f*Cos(a));
                    point+=Vector3.up*(roll*Sin(a)+t*(fine?-.13f:.21f)+.07f*Sin(t*2*PI));
                    float width=size*Pow(Max(0,Sin(PI*t)),.55f)*(1.48f-1.08f*t)*(.95f+.24f*Sin(a));
                    ink.Point(point,t,width);
                }
            }
        }
    }
}
#endif
