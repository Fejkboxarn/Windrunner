using UnityEngine;

namespace AirflowPrototype
{
    // Attach once through the existing presentation owner. Read the evaluated pose late.
    [DefaultExecutionOrder(11000), DisallowMultipleComponent]
    public sealed class WindPlayer : MonoBehaviour
    {
        WindPresentation settings;
        AirCaster caster;
        PlayerMotor motor;
        AirPower power;
        AirflowPortableAnimationBridge animationBridge;
        AirSlingController sling;
        WindFlow flow;
        bool live;
        public WindFlow Flow => flow;
        public bool Active => live && isActiveAndEnabled && caster && power && motor && animationBridge &&
            animationBridge.isActiveAndEnabled && animationBridge.HumanoidAnimator &&
            animationBridge.HumanoidAnimator.gameObject.activeInHierarchy && flow!=null && flow.Ready;

        internal void Bind(AirCaster owner)
        {
            if(caster && caster!=owner)StopFlow();
            caster=owner;
            motor=owner.GetComponent<PlayerMotor>();
            power=owner.GetComponent<AirPower>();
            sling=owner.GetComponent<AirSlingController>();
            animationBridge=owner.GetComponent<AirflowPortableAnimationBridge>();
            settings=Resources.Load<WindPresentation>("WindPresentation");
            Connect();
        }

        void Connect()
        {
            if(!isActiveAndEnabled || !settings || !settings.effectsEnabled || !settings.material ||
                !settings.material.shader.isSupported || !animationBridge || !animationBridge.isActiveAndEnabled ||
                !power || !motor)return;
            var rig=animationBridge.HumanoidAnimator;
            if(!rig || !rig.isHuman || !rig.gameObject.activeInHierarchy)return;
            if(flow==null)
            {
                flow=new WindFlow(rig,settings);
                flow.RestoreDefault();
            }
            if(!flow.Ready){StopFlow();return;}
            caster.Wind=this;
            live=true;
            animationBridge.PreferCastLeft=settings.castingHands==WindHands.Left?true:
                settings.castingHands==WindHands.Right?false:(bool?)null;
        }

        void LateUpdate()
        {
            if(!live && caster)Connect();
            if(!Active){if(live)StopFlow();return;}
            // Equipped casts gather on the target indicator only. Keep ambient surface wind.
            bool gather=caster.IsCharging && !caster.Blades;
            var node=gather?caster.ChargingTarget:null;
            Vector3 aim=node?(node.TargetPosition-flow.Palm(animationBridge.CastLeft)).normalized:transform.forward;
            flow.Step(Time.deltaTime,power.Normalized,motor.Velocity,motor.IsGrounded,motor.IsDashActive,
                sling && sling.IsDashingToNode,gather,animationBridge.CastLeft,caster.Charge01,aim);
        }

        internal WindFlow Launch(Transform pulse,Vector3 direction,bool perfect,float charge,bool? bladeLeft)
        {
            return Active && flow.LaunchCast(pulse,direction,animationBridge.CastLeft,perfect,charge,bladeLeft)?flow:null;
        }

        void StopFlow()
        {
            if(animationBridge)animationBridge.PreferCastLeft=null;
            if(caster && caster.Wind==this)caster.Wind=null;
            live=false;
            flow?.Dispose();
            flow=null;
        }
        void OnDisable() => StopFlow();
    }
}
