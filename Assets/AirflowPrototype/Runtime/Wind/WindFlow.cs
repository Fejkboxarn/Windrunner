using UnityEngine;
using static UnityEngine.Mathf;

namespace AirflowPrototype
{
    // Camera-independent, scaled-time presentation shared by the player and the isolated preview.
    public sealed partial class WindFlow : System.IDisposable
    {
        readonly WindPresentation p;
        readonly WindStrips strips;
        readonly Transform chest, hips;
        readonly Transform[] bones;
        readonly Vector3[] belt;
        readonly Arm[] arms;
        readonly Wisp[] wisps = new Wisp[96];
        int segments, serial;
        float clock, time, emission, rush, surge;
        bool fast;
        Vector3 right, up, forward, wake;
        public float Power { get; private set; }
        public int Particles { get; private set; }
        public int Vertices => strips.Vertices;
        public int SurfaceSamples => belt?.Length ?? 0;
        public bool Ready => chest && hips && arms[0].hand && arms[1].hand && p && p.effectsEnabled && p.material && p.material.shader.isSupported;
        public bool Left(bool animatedLeft) => p.castingHands==WindHands.Left ||
            (p.castingHands!=WindHands.Right && animatedLeft);

        sealed class Arm
        {
            public readonly Transform shoulder, elbow, hand, fingers, foot;
            public Arm(Animator rig,bool left)
            {
                shoulder=rig.GetBoneTransform(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
                elbow=rig.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
                hand=rig.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
                fingers=rig.GetBoneTransform(left?HumanBodyBones.LeftMiddleProximal:HumanBodyBones.RightMiddleProximal);
                foot=rig.GetBoneTransform(left?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);
            }
        }

        public WindFlow(Animator rig, WindPresentation settings)
        {
#if UNITY_EDITOR
            surfaceRig=rig;
#endif
            p=settings;
            chest=rig.GetBoneTransform(HumanBodyBones.Chest) ?? rig.GetBoneTransform(HumanBodyBones.Spine);
            hips=rig.GetBoneTransform(HumanBodyBones.Hips);
            arms=new[]{new Arm(rig,false),new Arm(rig,true)};
            strips=new WindStrips(rig.transform,p.material);
            foreach(var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if(skin.name!="Thief_Main" || skin.sharedMesh!=p.source || p.surface==null || p.surface.Length<8)continue;
                bones=skin.bones;
                foreach(var s in p.surface)
                    if((uint)s.first>=bones.Length || (uint)s.second>=bones.Length || !bones[s.first] || !bones[s.second])return;
                belt=new Vector3[p.surface.Length];
                break;
            }
        }

        public Vector3 Palm(bool left)
        {
            Arm arm=arms[left?1:0];
            var palm=arm.fingers?Vector3.Lerp(arm.hand.position,arm.fingers.position,.77f):arm.hand.position;
            return palm+arm.hand.TransformVector(left?p.leftOffset:p.rightOffset);
        }
        Vector3 Aim(bool left,Vector3 direction)
        {
            Quaternion basis=arms[left?1:0].hand.rotation;
            return basis*Quaternion.Euler(left?p.leftRotation:p.rightRotation)*Quaternion.Inverse(basis)*direction;
        }

        // Two largest bind-pose weights at each sampled vertex. No runtime mesh reads.
        void Sample()
        {
            for(int i=0;i<belt.Length;i++)
            {
                var s=p.surface[i];
                belt[i]=Vector3.Lerp(bones[s.first].TransformPoint(s.a),bones[s.second].TransformPoint(s.b),s.share);
            }
        }
        Vector3 Surface(float phase)
        {
            float x=Repeat(phase/(2*PI),1)*belt.Length;
            int i=(int)x%belt.Length;
            int n=belt.Length;
            Vector3 a=belt[(i+n-1)%n]+2*belt[i]+belt[(i+1)%n];
            Vector3 b=belt[i]+2*belt[(i+1)%n]+belt[(i+2)%n];
            return Vector3.Lerp(a,b,x-Floor(x))*.25f;
        }

        public void Step(float dt,float power,Vector3 velocity,bool grounded,bool dash,bool sling,
            bool charging,bool animatedLeft,float charge,Vector3 aim)
        {
            if(!Ready){ Reset();return; }
            dt=Max(0,dt);
            segments=p.quality==WindDetail.Low?10:p.quality==WindDetail.Medium?16:24;
            strips.Clear();
            time+=dt;
            float target=Clamp01(power);
            Power=MoveTowards(Power,target,dt/Max(.01f,target>Power?p.riseSeconds:p.fallSeconds));
            clock+=dt*p.animationSpeed*Max(0,p.speed.Evaluate(Power));
            bool boosted=dash || sling;
            if(boosted && !fast)surge=1;
            fast=boosted;
            surge=Max(0,surge-dt*3);
            // Use this frame's velocity, not historical world points, for turn-safe tails.
            rush=Clamp01(velocity.magnitude/15*p.movementResponse);
            wake=-velocity.normalized*(rush*(fast?1.32f:.89f)+surge*.32f);
            right=(arms[0].shoulder.position-arms[1].shoulder.position).normalized;
            up=(chest.position-hips.position).normalized;
            forward=Vector3.Cross(right,up).normalized;
#if UNITY_EDITOR
            if(layer!=null)
            {
                layer.Step(dt,target<=0?0:Power,RegionView,PreviewLift);
                trails?.Step(this,dt,target<=0?0:Power,velocity,boosted);
            }
            else if(studyStrips!=null && study && study.material && study.material.shader.isSupported)
                StudyBody(dt,velocity,grounded,charging,Left(animatedLeft),target>0);
            else
#endif
            {
#if UNITY_EDITOR
                if(studyStrips!=null)SetStudy(null);
#endif
                if(Power>0)
                    Body(grounded,charging,Left(animatedLeft),target>0,dt);
                Drift(dt);
            }
            if(charging)
            {
                Gather(Left(animatedLeft),charge,aim);
                if(p.castingHands==WindHands.Both)Gather(!Left(animatedLeft),charge,aim);
            }
            AnimateShots(dt);
            strips.Upload();
        }

        Color Ink(float light,float alpha,float intensity=1)
        {
            var c=Color.Lerp(p.air,p.highlight,light*light);
            float a=c.a;
            c*=intensity;
            // Hold a cool edge even when a strong core reaches the HDR shoulder.
            c.r*=.86f;
            c.a=Clamp01(alpha*a);
            return c;
        }
        static float Leaf(float u) => 4*u*(1-u);

        void Body(bool grounded,bool charging,bool left,bool emit,float dt)
        {
            float opacity=p.opacity.Evaluate(Power)*p.ribbonStrength;
            float coverage=Clamp01(p.coverage.Evaluate(Power));
            float length=p.length.Evaluate(Power);
            float noise=p.turbulence.Evaluate(Power)*p.flutter;
            float motion=p.motionTrail.Evaluate(Power)*rush;
            float light=p.brightness.Evaluate(Power);
            var center=Vector3.Lerp(hips.position,chest.position,.7f);
            bool surface=belt!=null && p.quality==WindDetail.High;
            if(surface)Sample();
            int arcs=p.quality==WindDetail.High?3:p.quality==WindDetail.Low?1:2;
            for(int i=0;i<arcs;i++)
            {
                float phase=clock*(i==1?3.7f:2.6f)+i*2.35f;
                float alpha=opacity*Clamp01(coverage*3.4f-i)*p.torso;
                if(alpha<=0)continue;
                int ribbons=p.quality==WindDetail.High?2:1;
                for(int line=0;line<ribbons;line++)
                {
                    strips.Start(Ink(line==0?.58f:.12f,alpha*(line==0?.85f:.66f),light),clock+i);
                    for(int j=0;j<=segments;j++)
                    {
                        float t=j/(float)segments;
                        float a=phase-(1-t)*length*(3.25f+i*.29f);
                        Vector3 radial=right*Cos(a)+forward*Sin(a);
                        float flutter=.037f*noise*Sin(a*3+clock);
                        Vector3 anchor=surface?Surface(a):center+radial*.19f;
                        float h=(t-.5f)*(grounded?.36f:.57f)+.115f*(i-1)+.055f*Sin(a*2+clock);
                        Vector3 pos=anchor+radial*(.115f+.105f*Leaf(t)+flutter+.04f*line)+up*(h+line*.035f*Leaf(t))
                            +wake*((1-t)*(1-t)*motion);
                        if(charging && i==0)pos=Vector3.Lerp(pos,Palm(left),t*t*.91f);
                        strips.Point(pos,t,(line==0?.061f:.021f)*Leaf(t)*(.68f+.45f*t));
                    }
                }
            }

            for(int i=0;i<arms.Length;i++)
            {
                Arm arm=arms[i];
                var wrist=Palm(i==1);
                var elbow=arm.elbow.position;
                var side=right*(i==0?1:-1);
                float spin=clock*5.7f+i*PI;
                var axis=(wrist-elbow).normalized;
                var back=Vector3.Cross(axis,side).normalized;
                var outer=Vector3.Cross(back,axis);
                float forearm=opacity*Clamp01(coverage*2.2f)*p.forearms;
                if(forearm>0)
                {
                    strips.Start(Ink(.69f,forearm,light),clock);
                    for(int j=0;j<=segments;j++)
                    {
                        float t=j/(float)segments,a=spin+(1-t)*length*6.8f;
                        var coil=(Cos(a)*outer+Sin(a)*back)*(.089f+.037f*Leaf(t));
                        var position=Vector3.Lerp(elbow,wrist,t)+coil+wake*(.48f*(1-t)*motion);
                        strips.Point(position,t,.033f*Leaf(t));
                    }
                }
                float stream=opacity*Clamp01(coverage*2-.38f);
                var shoulder=arm.shoulder.position;
                Vector3 bend=side*(.14f+Sin(spin)*.055f)+up*.082f;
                Sweep(shoulder+side*.032f,shoulder+bend,elbow+bend+wake*motion-forward*.19f,
                    .043f,stream*p.shoulders,light);
                Sweep(wrist,wrist+side*.14f,wrist+up*.17f-forward*.1f+wake*motion,
                    .032f,stream*p.hands,light);
                if(motion>.04f)
                {
                    var ankle=arm.foot.position+up*.1f;
                    Sweep(ankle,ankle+wake*.4f+side*.11f,ankle+wake*1.1f+up*(.21f+.14f*Sin(spin)),
                        .055f,opacity*motion*p.legs,light);
                }
            }
            if(!emit)return;
            emission+=dt*Clamp(p.emission.Evaluate(Power),0,3)*p.wispsPerSecond*(1+motion*.35f)*
                (p.quality==WindDetail.Low?.27f:p.quality==WindDetail.Medium?.58f:1);
            while(emission>=1)
            {
                emission--;
                float a=serial++*2.39996f;
                var dir=right*Cos(a)+forward*Sin(a);
                var origin=center+dir*.32f+up*(.29f*Sin(a*3));
                Emit(origin,Vector3.Cross(dir,up)*.83f+up*(.4f+.32f*Cos(a))+wake*.44f,
                    p.lifetime.Evaluate(Power),opacity);
            }
        }

        void Sweep(Vector3 a,Vector3 b,Vector3 c,float radius,float opacity,float light)
        {
            if(opacity<=0)return;
            strips.Start(Ink(.43f,opacity,light),clock);
            for(int j=0;j<=8;j++)
            {
                float t=j/8f;
                strips.Point(Vector3.Lerp(Vector3.Lerp(a,b,t),Vector3.Lerp(b,c,t),t),t,radius*Leaf(t));
            }
        }

        struct Wisp { public Vector3 origin, velocity; public float age, life, alpha; }
        void Emit(Vector3 origin,Vector3 velocity,float lifetime,float alpha)
        {
            for(int i=0;i<Min(wisps.Length,p.maxParticles);i++)
            {
                if(wisps[i].age<wisps[i].life)continue;
                wisps[i]=new Wisp{origin=origin,velocity=velocity,life=Clamp(lifetime,.04f,2),alpha=alpha};
                break;
            }
        }
        void Drift(float dt)
        {
            Particles=0;
            for(int i=0;i<wisps.Length;i++)
            {
                ref var w=ref wisps[i];
                if(w.age>=w.life)continue;
                w.age+=dt;
                if(w.age>=w.life)continue;
                Particles++;
                float f=w.age/w.life;
                var center=w.origin+w.velocity*w.age+Vector3.up*(f*f*.12f);
                var delta=w.velocity*.075f;
                Sweep(center-delta,center+Vector3.up*.015f,center+delta,p.particleSize*Leaf(f),w.alpha*Leaf(f),1.6f);
            }
        }

        public void Reset()
        {
#if UNITY_EDITOR
            ResetStudy();
#endif
            Power=emission=surge=0;
            ActiveShots=0;
            Particles=0;
            fast=false;
            System.Array.Clear(wisps,0,wisps.Length);
            System.Array.Clear(shots,0,shots.Length);
            strips.Clear();
            strips.Upload();
        }
        public void Dispose()
        {
#if UNITY_EDITOR
            SetStudy(null);
            IsDisposed=true;
#endif
            strips.Dispose();
        }
    }
}
