using UnityEngine;
using static UnityEngine.Mathf;

namespace AirflowPrototype
{
    public sealed partial class WindFlow
    {
        struct Shot
        {
            public Transform pulse;
            public bool dagger, drawn, left;
            public Vector3 origin, hand, other, direction, hit;
            public float age, impactAge, strength;
            public bool active, perfect, both, impacted;
        }
        readonly Shot[] shots=new Shot[12];
        public int ActiveShots { get; private set; }
        public Vector3 LastMuzzle { get; private set; }
        public int Impacts { get; private set; }
        public bool LastPerfect { get; private set; }

        public bool Launch(Transform pulse,Vector3 direction,bool animatedLeft,bool perfect,float charge)
            =>LaunchCast(pulse,direction,animatedLeft,perfect,charge,null);

        internal bool LaunchCast(Transform pulse,Vector3 direction,bool animatedLeft,bool perfect,float charge,bool? bladeLeft)
        {
            if(!pulse || !Ready)return false;
            for(int i=0;i<shots.Length;i++)
            {
                if(shots[i].active)continue;
                bool left=bladeLeft??Left(animatedLeft);
                LastMuzzle=Palm(left);
                LastPerfect=perfect;
                shots[i]=new Shot{
                    pulse=pulse,origin=pulse.position,hand=LastMuzzle,other=Palm(!left),
                    dagger=bladeLeft.HasValue,left=left,both=!bladeLeft.HasValue && p.castingHands==WindHands.Both,active=true,direction=direction.normalized,
                    perfect=perfect,strength=(perfect?p.perfectAccent:1)*Lerp(.84f,1,charge)
                };
                return true;
            }
            return false;
        }

        internal void BladeDeparted(Transform pulse,bool left)
        {
            for(int i=0;i<shots.Length;i++)
            {
                ref var shot=ref shots[i];
                if(!shot.active || !shot.dagger || shot.pulse!=pulse)continue;
                shot.hand=LastMuzzle=Palm(left);
                shot.drawn=true;
                return;
            }
        }

        // Match the exact projectile handle, never the latest shot or target.
        public void Finish(Transform pulse,bool hit,Vector3 position)
        {
            for(int i=0;i<shots.Length;i++)
            {
                ref var shot=ref shots[i];
                if(!shot.active || shot.impacted || shot.pulse!=pulse)continue;
                if(!hit){shot=default;return;}
                shot.impacted=true;
                shot.hit=position;
                shot.pulse=null;
                Impacts++;
                return;
            }
        }

        static Vector3 Radial(Vector3 axis,float angle)
        {
            var a=Vector3.Cross(axis,Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized;
            return a*Cos(angle)+Vector3.Cross(axis,a)*Sin(angle);
        }

        void Gather(bool left,float charge,Vector3 aim)
        {
            var hand=Palm(left);
            Vector3 axis=Aim(left,aim.normalized);
            if(axis.sqrMagnitude<.1f)axis=forward;
            float radius=p.chargeRadius*(1.2f-.39f*charge+.055f*Sin(time*17));
            int count=p.quality==WindDetail.Low?2:4;
            for(int i=0;i<count;i++)
            {
                strips.Start(Ink(i==0?.95f:.38f,.94f,p.chargeStrength*(1.14f+charge)),time*2+i);
                for(int j=0;j<=segments;j++)
                {
                    float t=j/(float)segments;
                    float a=i*2.39f+t*4.9f+time*(i==3?-5:7);
                    var arc=Radial(axis,a);
                    var v=hand+axis*(t-.68f)*radius*2.25f+arc*radius*(1.45f-t);
                    strips.Point(v,t,(.041f+charge*.014f)*Leaf(t));
                }
            }
            Flare(hand+axis*.05f,axis,radius*.67f,p.chargeStrength*(.55f+charge),.68f);
        }

        void AnimateShots(float dt)
        {
            ActiveShots=0;
            for(int i=0;i<shots.Length;i++)
            {
                ref var s=ref shots[i];
                if(!s.active)continue;
                if(!s.impacted && !s.pulse){s=default;continue;}
                if(s.dagger && !s.drawn && !s.impacted)
                {
                    Flare(Palm(s.left),s.direction,.064f,p.chargeStrength,s.strength);
                    ActiveShots++;
                    continue;
                }
                if(s.age<p.releaseSeconds)
                {
                    float f=s.age/p.releaseSeconds;
                    Burst(s.hand,s.direction,f,.42f,p.releaseStrength*s.strength,false,s.perfect);
                    if(s.both)Burst(s.other,s.direction,f,.36f,p.releaseStrength*s.strength,false,false);
                }
                if(s.impacted)
                {
                    float f=s.impactAge/p.impactSeconds;
                    if(f>=1){s=default;continue;}
                    Burst(s.hit,s.direction,f,p.impactRadius*s.strength,p.impactStrength*s.strength,true,s.perfect);
                    s.impactAge+=dt;
                }
                else if(!s.dagger)Flight(in s);
                s.age+=dt;
                ActiveShots++;
            }
        }

        void Flight(in Shot s)
        {
            Vector3 point=s.pulse.position;
            float distance=Vector3.Distance(point,s.origin);
            float length=Min(distance,p.trailLength*s.strength);
            float radius=p.projectileRadius*s.strength;
            var axis=s.direction;
            float energy=s.strength*p.projectileStrength;
            float converge=Clamp01(s.age/Max(.01f,p.convergeSeconds));
            int count=p.quality==WindDetail.Low?3:p.quality==WindDetail.Medium?4:6;
            for(int i=0;i<count;i++)
            {
                bool core=i==0;
                strips.Start(Ink(core?.84f:.12f+i*.074f,core?.87f:.83f,energy*(core?1.38f:1.24f)),time*4+i);
                for(int j=0;j<=segments;j++)
                {
                    float t=j/(float)segments;
                    float behind=length*(1-t);
                    float offset=1-SmoothStep(0,1,converge*(1-behind/Max(distance,.001f)));
                    if(distance>p.trailLength)offset*=1-Clamp01((distance-p.trailLength)/p.trailLength);
                    var path=point-axis*behind;
                    var pos=path+(s.hand-s.origin)*offset;
                    if(!core)
                    {
                        float angle=i*2.4f+time*13+t*(i>3?1.8f:7.7f);
                        pos+=Radial(axis,angle)*radius*(i>3?1.95f:1.36f)*(1-t*t+.15f*Sin(t*12));
                    }
                    float w=radius*(core?.74f:i>3?.12f:.31f)*Leaf(t)*(.24f+t);
                    strips.Point(pos,t,w);
                }
            }
            if(s.both && converge<1)
                Sweep(s.other,s.other+axis*.36f,Vector3.Lerp(s.hand,point,converge),.058f,1-converge,energy*2);
            var head=Vector3.Lerp(s.hand,point,SmoothStep(0,1,converge));
            // A hooked pressure front bridges the tip and spirals, even looking straight along the shot.
            float span=Min(distance,radius*6);
            Sweep(head-axis*span,head-axis*(.12f*span),head+axis*radius,radius*1.17f,.96f,energy*2.15f);
            for(int i=0;i<3;i++)
            {
                strips.Start(Ink(i==0?.9f:.33f,.92f,energy*1.52f),time*2+i);
                for(int j=0;j<=12;j++)
                {
                    float t=j/12f;
                    float theta=i*2.0944f+time*14+t*2.09f;
                    var v=head+Radial(axis,theta)*radius*(1-t*t)*1.67f-axis*span*(1-t)*(1-t)*.78f;
                    strips.Point(v,t,radius*.55f*Leaf(t));
                }
            }
            Flare(head-axis*(radius*.6f),axis,radius*.73f,energy*1.32f,.92f);
        }

        void Flare(Vector3 point,Vector3 axis,float radius,float light,float alpha)
        {
            for(int i=0;i<3;i++)
            {
                Vector3 v=Radial(axis,i*PI/3)*radius*(i==0?1.25f:.68f);
                strips.Start(Ink(1,alpha,light*2),time);
                for(int j=0;j<=6;j++)
                {
                    float t=j/6f;
                    strips.Point(point+v*(2*t-1),t,radius*.33f*Leaf(t));
                }
            }
        }

        void Burst(Vector3 point,Vector3 axis,float f,float radius,float light,bool impact,bool perfect)
        {
            float fade=(1-f)*(1-f);
            float r=radius*(1-.87f*fade);
            if(f<.5f)Flare(point,axis,radius*(.5f-f),light,1-2*f);
            int arcs=perfect?5:3;
            for(int i=0;i<arcs;i++)
            {
                float angle=i*2.09f+f*1.8f;
                strips.Start(Ink(i<3?.38f:.86f,1-f,light*1.44f),time+i,f*f);
                for(int j=0;j<=segments;j++)
                {
                    float t=j/(float)segments;
                    var v=Radial(axis,angle+t*2.44f);
                    var pos=point+v*r*(i<3?1:.67f)+axis*r*(t-.55f)*.38f;
                    strips.Point(pos,t,(impact?.098f:.06f)*Leaf(t)*(1-f));
                }
            }
            int rays=p.quality==WindDetail.Low?5:impact?14:8;
            for(int i=0;i<rays;i++)
            {
                var v=Radial(axis,i*2.39996f);
                var dir=(v+axis*(impact?-.56f:1.18f)).normalized;
                var tip=point+dir*r*(1.25f+.54f*Cos(i*7f));
                Sweep(Vector3.Lerp(point,tip,.23f+f*.7f),tip-v*.11f,tip,.041f,1-f,light*2);
            }
        }
    }
}
