#if UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;

namespace AirflowPrototype
{
    // This partial only participates when an artist explicitly selects a study.
    // The main renderer still handles every launch, projectile and impact.
    public sealed partial class WindFlow
    {
        WindStudyProfile study;
        WindStrips studyStrips;
        readonly struct Curve
        {
            readonly Vector3 a, b, c, d;
            public Curve(Vector3 start, Vector3 handleA, Vector3 handleB, Vector3 end)
            { a=start; b=handleA; c=handleB; d=end; }
            public Vector3 At(float t)
            {
                float u=1-t;
                return a*(u*u*u)+b*(3*u*u*t)+c*(3*u*t*t)+d*(t*t*t);
            }
        }

        struct Seed
        {
            public float age, life, width, opacity, spin;
            public Vector3 start, drift, lift;
        }
        Seed[] seeds;
        float beat, shed, strength, travel;
        int spawn;
        Vector3 slip;
        public WindStudyProfile Study => study;
        public int StudyVertices => studyStrips?.Vertices ?? 0;
        public bool IsDisposed { get; private set; }

        public void SetStudy(WindStudyProfile next)
        {
            if(IsDisposed)return;
            layer?.Dispose();
            layer=null;
            trails?.Dispose();
            trails=null;
            HideTrails=false;
            RegionView=false;
            PreviewLift=null;
            studyStrips?.Dispose();
            studyStrips=null;
            study=next;
            System.Array.Clear(wisps,0,wisps.Length);
            Particles=0;
            emission=0;
            if(study && study.material)
            {
                studyStrips=new WindStrips(hips,study.material);
                seeds ??= new Seed[32];
                ResetStudy();
            }
        }

        void ResetStudy()
        {
            layer?.Reset();
            trails?.Reset();
            if(studyStrips==null)return;
            beat=shed=0;
            spawn=0;
            slip=Vector3.zero;
            System.Array.Clear(seeds,0,seeds.Length);
            studyStrips.Clear();
            studyStrips.Upload();
        }

        void StudyBody(float dt, Vector3 velocity, bool grounded, bool charging, bool left, bool emit)
        {
            studyStrips.Clear();
            Particles=0;
            strength=Clamp01(study.strength.Evaluate(Power))*study.intensity;
            travel=Clamp01(velocity.magnitude/15f);
            float stretch=(fast?1.12f:.91f)+surge*.32f;
            slip=Vector3.Lerp(slip,-velocity.normalized*(travel*stretch*study.trailing),1-Exp(-dt*17));
            float pace=study.direction==WindDirectionStudy.StormThreads ? .51f+Power*1.12f : .65f+Power*.54f;
            beat+=dt*study.tempo*pace*(1+travel*.32f);
            if(Power>0 && strength>0)
            {
                if(belt!=null)Sample();
                for(int i=0;i<2;i++)
                {
                    bool casting=charging && (left==(i==1) || p.castingHands==WindHands.Both);
                    var arm=arms[i];
                    var palm=Palm(i==1);
                    var side=i==0?right:-right;
                    var shoulder=arm.shoulder.position;
                    var elbow=arm.elbow.position;
                    var flank=belt!=null?Surface(i==0?.09f:PI-.09f):chest.position+side*.17f;
                    var breeze=up*(grounded?.07f:.17f)*study.lift-forward*.12f;
                    switch(study.direction)
                    {
                        case WindDirectionStudy.WhisperingCurrents:
                            Whisper(i,palm,elbow,shoulder,flank,side,breeze,casting);
                            break;
                        case WindDirectionStudy.StormThreads:
                            Storm(i,palm,elbow,shoulder,flank,side,breeze,casting);
                            break;
                        case WindDirectionStudy.TempestEnergy:
                            Tempest(i,palm,elbow,shoulder,flank,side,breeze,casting);
                            break;
                    }
                }
                if(emit)Detach(dt,velocity);
            }
            FloatFree(dt);
            studyStrips.Upload();
        }

        // Strokes have separate life windows. Shorten both ends on birth/death, then
        // move a tapered highlight along the curve without rotating the curve around a bone.
        static float Envelope(float phase)
        {
            float t=Repeat(phase,1);
            return SmoothStep(0,1,t*4.4f)*SmoothStep(0,1,(1-t)*2.65f);
        }

        void Paint(in Curve path,float phase,float halfWidth,float alpha,float tint,
                   float reach=1,float erosion=0,int steps=18)
        {
            alpha*=strength;
            if(alpha<.006f)return;
            Color color=Color.Lerp(study.air,study.edge,tint);
            color.a*=alpha;
            studyStrips.Start(color,phase,erosion);
            float start=(1-reach)*(.5f-.5f*Cos(phase*2*PI));
            for(int j=0;j<=steps;j++)
            {
                float t=j/(float)steps;
                float cross=Leaf(t)*(.63f+.54f*t);
                float size=cross*halfWidth*study.width;
                studyStrips.Point(path.At(start+t*reach),t,size);
            }
        }

        void Whisper(int i,Vector3 hand,Vector3 elbow,Vector3 shoulder,Vector3 root,Vector3 side,Vector3 breeze,bool casting)
        {
            float t=beat*(i==0?.46f:.39f)+i*.47f+.12f;
            float sway=Sin(t*5.7f+1.6f*Sin(t*2.15f))*study.turbulence;
            var curl=side*(.154f+sway*.079f);
            var coast=breeze*1.54f+slip*.79f+curl;
            var arm=new Curve(hand-forward*.04f,elbow+curl*1.58f,shoulder+curl*.65f+breeze,shoulder+coast);
            float life=Envelope(t);
            Paint(arm,t,.032f,.16f+.57f*life,.74f,.56f+.38f*life);
            var lift=new Curve(root,shoulder+side*.046f-forward*.13f,
                shoulder+up*.16f+curl*.32f,shoulder+coast+up*(.07f+sway*.078f));
            Paint(lift,t*.8f+.44f,.032f,.64f*Envelope(t*.8f+.44f),.42f,.83f);
            float passing=t*1.45f+.26f;
            var loose=new Curve(elbow+side*.075f,hand+curl*.93f,hand+coast*.77f,
                hand+coast*1.32f+up*.12f);
            Paint(loose,passing,.026f,.77f*Envelope(passing),.94f,.78f);
            var peel=new Curve(root-forward*.045f,shoulder+curl*.86f+up*.13f,
                shoulder+coast*.69f+up*(.13f+sway*.16f),shoulder+coast*1.52f+side*.26f-up*(.16f+.15f*sway));
            Paint(peel,t+.41f,.021f,.7f*Envelope(t+.41f),.84f,.82f);
            if(casting)Paint(new Curve(shoulder,elbow+curl,hand+curl,hand),t*2,.021f,.7f,1);
        }

        void Storm(int i,Vector3 hand,Vector3 elbow,Vector3 shoulder,Vector3 root,Vector3 side,Vector3 breeze,bool casting)
        {
            float t=beat*(i==0?.69f:.58f)+i*.53f+.07f;
            float snap=Envelope(t);
            float whip=Sin(t*5.4f+Sin(t*3.1f))*study.turbulence;
            var kick=side*(.19f+whip*.052f);
            var stream=slip*(.86f+.41f*snap)+breeze*(1.35f+whip*.49f);
            var leading=hand+side*.042f;
            var outer=elbow+kick+forward*.10f;
            var crest=shoulder+side*.16f+breeze;
            var tail=Vector3.Lerp(crest,elbow+side*.21f,travel*.85f)+stream+
                up*(.14f*whip)+side*((1-travel)*.1f*whip);
            // Flat knife sweeps rake away from the wrist. The return thread is
            // deliberately shorter and sits on the other edge of the arm.
            var blade=new Curve(leading,outer,elbow+kick+stream*.64f,tail);
            Paint(blade,t,.06f,.23f+.58f*snap+.13f*travel,.29f,.61f+.26f*snap+.12f*travel);
            // Stagger a low, reverse-facing slipstream so one hand always leads.
            float pulse=Envelope(t*.79f+.23f);
            Vector3 flickTip=hand+side*(.18f+.13f*pulse)+stream*(.49f+.55f*travel);
            var rake=new Curve(elbow+side*.028f,hand+forward*.18f+side*.07f,
                leading+side*.2f+stream*.36f-up*(.11f+.075f*whip),flickTip);
            Paint(rake,t+.5f,.046f,.16f+.64f*pulse,.63f,.9f);
            var glint=new Curve(leading+forward*.055f,outer+side*.04f,
                elbow+kick*.72f+stream*.51f,tail+side*.078f+up*(.099f*whip));
            Paint(glint,t,.021f,.93f*snap,.96f,.86f);
            float cut=t*1.31f+.38f;
            var flick=new Curve(elbow+side*.055f,hand+kick*.83f,hand+kick*1.33f+breeze,
                hand+kick*.9f+stream*.81f);
            Paint(flick,cut,.033f,.83f*Envelope(cut),.79f,.75f);
            var split=new Curve(leading+forward*.04f,hand+kick*.74f-up*.11f,
                elbow+side*.11f+stream*.74f,tail+stream*.23f-up*(.08f+.14f*pulse));
            Paint(split,t*.97f,.018f,(.44f+.51f*travel)*Envelope(t*.97f)*Power,.84f,.9f);
            float gust=t*.79f+.22f;
            var shoulderCut=new Curve(root-forward*.06f,shoulder+side*.04f-forward*.1f,
                crest+up*.072f,crest+stream*.75f+side*.16f);
            Paint(shoulderCut,gust,.045f,(.2f+.62f*Envelope(gust))*Power,.55f,.94f);
            if(casting)Paint(new Curve(root,shoulder+kick,elbow+kick,hand),t*2,.038f,.85f,.88f);
        }

        void Tempest(int i,Vector3 hand,Vector3 elbow,Vector3 shoulder,Vector3 root,Vector3 side,Vector3 breeze,bool casting)
        {
            float t=beat*(i==0?.56f:.49f)+i*.45f+.15f;
            float life=Envelope(t);
            float turn=.5f-.5f*Cos(t*2*PI);
            float roll=Sin(t*6.28f+.47f*Sin(t*9.2f))*study.turbulence;
            var loft=up*(.08f+.32f*turn)*study.lift;
            var swell=side*(.26f+.22f*life+.085f*roll);
            var falloff=slip*(.86f+.23f*life)+breeze;
            var pinch=root-up*(.28f-.20f*turn)-forward*.071f;
            var lip=shoulder+swell*(.34f+.66f*turn)+loft*.81f+falloff;
            // A broad, concave pressure vane lifts off one flank and sheds a narrower crest.
            var billow=new Curve(pinch,root+swell-forward*.24f,shoulder+swell+loft*.82f+falloff*.52f,lip);
            Paint(billow,t,.144f,(.07f+.76f*life)*(.55f+.45f*Power),.16f,.87f,.095f);
            var curl=new Curve(root-up*.1f,root+swell*1.12f-forward*.28f,
                shoulder+swell*1.06f+loft*.96f+falloff*.38f,lip+loft*.12f);
            Paint(curl,t,.036f,.88f*life,.89f,.86f);
            var jet=new Curve(hand+side*.025f,hand+swell*.65f+forward*.16f,
                elbow+side*.095f+falloff*.4f,elbow+swell*.46f+falloff*.92f);
            Paint(jet,t+.37f,.085f,.32f+.57f*Envelope(t+.37f),.58f);
            var pressure=new Curve(shoulder+side*.06f,elbow+side*.21f-up*.06f,
                hand+swell*.62f+falloff*.79f,hand+swell*.97f+falloff*1.14f-up*.13f);
            Paint(pressure,t+.24f,.069f,Envelope(t+.24f)*.84f,.58f,.92f);
            float burst=t*.8f+.21f;
            float crest=Envelope(burst);
            // Peel along the outside of the swell and break away once per gust.
            var feather=new Curve(root+swell*.35f-forward*.13f,
                root+swell*1.66f+up*.18f+falloff*.34f,
                lip+side*(.18f+.13f*crest)+loft*.56f,lip+loft*.82f+falloff*.45f-side*.15f);
            Paint(feather,burst,.073f,.88f*crest*crest*Power,.72f,.76f);
            if(casting)Paint(new Curve(root,shoulder+swell*.7f,elbow+side*.21f,hand),t*2,.079f,.7f,.73f);
        }

        void Detach(float dt,Vector3 velocity)
        {
            shed+=dt*study.detachPerSecond*Power*(.69f+.58f*travel);
            while(shed>=1)
            {
                shed--;
                int n=spawn++;
                int i=n%seeds.Length;
                float phase=n*2.399963f;
                bool left=(n&1)!=0;
                var side=left?-right:right;
                var arm=arms[left?1:0];
                var start=n%3==0?arm.shoulder.position:Vector3.Lerp(arm.elbow.position,Palm(left),.5f+.45f*Sin(phase));
                float life=study.direction==WindDirectionStudy.WhisperingCurrents?.68f:.42f;
                life*=1-travel*.43f;
                // Positions stay in world space after birth. Inherit just enough momentum
                // to keep a short curved wake during the fastest traversal.
                var drift=side*(.54f+.35f*Sin(phase))-forward*.78f+velocity*.71f;
                seeds[i]=new Seed{
                    life=life, start=start+side*.089f, drift=drift, spin=phase,
                    opacity=.54f+.27f*Cos(phase), width=.012f+.011f*Power,
                    lift=up*(.42f+.18f*Cos(phase*.47f))*study.lift
                };
            }
        }

        void FloatFree(float dt)
        {
            for(int i=0;i<seeds.Length;i++)
            {
                ref Seed s=ref seeds[i];
                if(s.age>=s.life)continue;
                s.age+=dt;
                if(s.age>=s.life)continue;
                Particles++;
                float f=s.age/s.life;
                var current=s.start+s.drift*s.age+s.lift*(f*f*.38f);
                var tangent=(s.drift.normalized+s.lift*f)*(.083f+.046f*Sin(s.spin));
                var bow=s.lift*(.056f*study.turbulence);
                Paint(new Curve(current-tangent,current-tangent*.26f+bow,current+tangent*.54f+bow,current+tangent),
                    f+s.spin,s.width,s.opacity*Leaf(f),.71f,1,.1f,8);
            }
        }
    }
}
#endif
