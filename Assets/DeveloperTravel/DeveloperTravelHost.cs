#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using AirflowPrototype;
using UnityEngine;
using UnityEngine.InputSystem;
using Windrunner.Frontend;

namespace Windrunner.Developer
{
    [DefaultExecutionOrder(-100),DisallowMultipleComponent,AddComponentMenu("")]
    public sealed class DeveloperTravelHost : MonoBehaviour
    {
        public PlayerSession Session { get; private set; }
        public PlayerMotor Motor { get; private set; }
        public bool Flying { get; private set; }
        public bool Noclip { get; private set; }
        public bool ShowOverlay=true;
        public float Speed=18,Boost=3,Acceleration=6;
        public string Status { get; private set; }="Ready — in-memory Scene Play";
        public bool Allowed=>Session && !Session.Busy && Session.SlotId==null && !Session.IsTitle && Session.Error==null;
        public AirPower Power { get; private set; }
        readonly DeveloperFlightState flight=new DeveloperFlightState();
        readonly Dictionary<Behaviour,bool> suspended=new Dictionary<Behaviour,bool>();
        readonly Collider[] overlaps=new Collider[64];
        CharacterController controller;
        InputAction toggle;
        bool previousController;
        Vector3 safePosition;
        bool hasSafe;
        public void Bind(PlayerSession session)
        {
            hideFlags=HideFlags.DontSaveInEditor|HideFlags.DontSaveInBuild;
            Session=session;controller=session.character;Motor=controller.GetComponent<PlayerMotor>();Power=controller.GetComponent<AirPower>();
            SetToggleBinding("<Keyboard>/f11");
        }
        public void SetToggleBinding(string path)
        {
            var replacement=new InputAction("Developer flight",InputActionType.Button,path);
            try{replacement.Enable();}catch{replacement.Dispose();throw;}
            toggle?.Dispose();toggle=replacement;
        }
        bool Permit()
        {
            if(!Allowed){Status="Developer overrides require direct Scene Play; saved playthroughs are protected.";return false;}
            Session.MarkDeveloperSession();return true;
        }
        public bool SetUnlimitedAirPower(bool enabled)
        {
            if(enabled&&!Permit())return false;
            Power.DeveloperUnlimited=enabled;return true;
        }
        public bool SetGodMode(bool enabled)
        {
            if(enabled&&!Permit())return false;
            Power.DeveloperUnlimited=enabled;
            if(!enabled&&Session.daggers?.Equipment!=null)Session.daggers.Equipment.DeveloperUnlimitedReserve=false;
            Status=enabled?"Unlimited AirPower; player health/fall damage is not implemented.":"Normal AirPower restored.";
            return true;
        }
        public bool SetUnlimitedReserve(bool enabled)
        {
            if(enabled&&!Permit())return false;
            if(Session.daggers?.Equipment==null){Status="Dagger equipment is not ready.";return false;}
            Session.daggers.Equipment.DeveloperUnlimitedReserve=enabled;return true;
        }
        void Suspend()
        {
            var sling=controller.GetComponent<AirSlingController>();if(sling)sling.CancelSling();
            var dash=controller.GetComponent<AirDash>();if(dash)dash.CancelAutoDash();
            foreach(var type in new[]{typeof(AirDash),typeof(AirSlingController),typeof(AirCaster),typeof(PlayerWaterSwim)})
            {
                var behaviour=controller.GetComponent(type) as Behaviour;
                if(behaviour&&!suspended.ContainsKey(behaviour)){suspended.Add(behaviour,behaviour.enabled);behaviour.enabled=false;}
            }
            Motor.StopForTraversalImpact();flight.Reset();
        }
        void Restore()
        {
            foreach(var pair in suspended)if(pair.Key)pair.Key.enabled=pair.Value;
            suspended.Clear();Motor.StopForTraversalImpact();flight.Reset();
        }
        public bool IsSafe(Vector3 position)
        {
            if(!controller || !float.IsFinite(position.x)||!float.IsFinite(position.y)||!float.IsFinite(position.z))return false;
            var scale=controller.transform.lossyScale;
            float radius=Mathf.Max(.01f,controller.radius*Mathf.Max(Mathf.Abs(scale.x),Mathf.Abs(scale.z))-controller.skinWidth);
            float half=Mathf.Max(0,controller.height*Mathf.Abs(scale.y)*.5f-radius-controller.skinWidth);
            var center=position+controller.transform.TransformVector(controller.center);
            int count=Physics.OverlapCapsuleNonAlloc(center+Vector3.up*half,center-Vector3.up*half,radius,overlaps,~0,QueryTriggerInteraction.Ignore);
            if(count==overlaps.Length)return false;
            for(int i=0;i<count;i++)if(overlaps[i]&&!overlaps[i].transform.IsChildOf(controller.transform)&&!Physics.GetIgnoreLayerCollision(controller.gameObject.layer,overlaps[i].gameObject.layer))return false;
            foreach(var terrain in Terrain.activeTerrains)
            {
                var local=position-terrain.transform.position;var size=terrain.terrainData.size;
                if(local.x>=0&&local.z>=0&&local.x<=size.x&&local.z<=size.z&&center.y-half-radius<terrain.SampleHeight(position)+terrain.transform.position.y-.05f)return false;
            }
            return true;
        }
        public bool SetFlight(bool enabled,bool noclip=false)
        {
            if(enabled&&Motor.Input.IsGameplaySuspended){Status="Flight activation is blocked by a menu or cinematic.";return false;}
            if(enabled&&!Permit())return false;
            if(!enabled&&Flying&&Noclip&&!IsSafe(controller.transform.position)){Status="Unsafe flight exit. Move clear or use Return to safe position.";return false;}
            if(enabled&&!Flying)
            {
                previousController=controller.enabled;safePosition=controller.transform.position;hasSafe=IsSafe(safePosition);
                Suspend();Flying=true;Motor.DeveloperStep=Step;
            }
            if(enabled)
            {
                if(!noclip&&Noclip&&!IsSafe(controller.transform.position)){Status="Inside geometry: collision cannot be restored here.";return false;}
                Noclip=noclip;controller.enabled=!noclip;Status=noclip?"Flight: noclip":"Flight: collision enabled";
            }
            else if(Flying)
            {
                Flying=false;Noclip=false;Motor.DeveloperStep=null;controller.enabled=previousController;Restore();Status="Normal movement restored.";
            }
            return true;
        }
        public bool ReturnToSafePosition()
        {
            if(!hasSafe||!IsSafe(safePosition)){Status="No clear safe position recorded.";return false;}
            bool active=controller.enabled;controller.enabled=false;controller.transform.position=safePosition;controller.enabled=active;
            Motor.StopForTraversalImpact();Session.orbit.ResetAfterTeleport(controller.transform.eulerAngles.y);return SetFlight(false);
        }
        public bool Teleport(Vector3 requested,Quaternion rotation,float offset,bool force=false)
        {
            if(!Permit())return false;
            if(Motor.Input.IsGameplaySuspended){Status="Teleport blocked by a menu or cinematic.";return false;}
            if(!float.IsFinite(offset)||!float.IsFinite(requested.x)||!float.IsFinite(requested.y)||!float.IsFinite(requested.z)||!float.IsFinite(rotation.x)||!float.IsFinite(rotation.y)||!float.IsFinite(rotation.z)||!float.IsFinite(rotation.w)){Status="Invalid destination.";return false;}
            var destination=requested+Vector3.up*Mathf.Clamp(offset,0,10);Physics.SyncTransforms();
            if(!IsSafe(destination))
            {
                if(!force){Status="Unsafe destination; teleport refused. Raise the Scene View or explicitly use force/noclip.";return false;}
                if(!SetFlight(true,true))return false;
            }
            bool wasFlying=Flying;if(!wasFlying)Suspend();
            bool active=controller.enabled;controller.enabled=false;
            controller.transform.SetPositionAndRotation(destination,Quaternion.Euler(0,rotation.eulerAngles.y,0));controller.enabled=active;
            Motor.StopForTraversalImpact();flight.Reset();Session.orbit.DeveloperAlignView(rotation);
            if(!wasFlying)Restore();
            if(IsSafe(destination)){safePosition=destination;hasSafe=true;}
            Status=force&&Noclip?"Forced teleport: noclip active; exit safety checks remain enabled.":"Temporary teleport applied; no spawn marker or save position changed.";return true;
        }
        bool Step(float dt)
        {
            if(!Flying)return false;
            if(!Allowed || Motor.Input.IsGameplaySuspended){flight.Reset();return true;}
            var input=Motor.Input;
            var delta=flight.Step(Motor.ViewTransform.rotation,input.Move,(input.SwimUpHeld?1:0)-(input.SwimDownHeld?1:0),Speed,input.DashHeld?Boost:1,Acceleration,dt);
            var before=controller.transform.position;Motor.ApplyDisplacement(delta,PlayerMovementPhase.DeveloperFlight);
            Motor.ReportExternalTraversalVelocity((controller.transform.position-before)/dt);
            if(IsSafe(controller.transform.position)){safePosition=controller.transform.position;hasSafe=true;}
            return true;
        }
        void Update()
        {
            if(!Session)return;
            if(!Allowed){Cleanup();return;}
            if(Motor.Input.IsGameplaySuspended){if(Flying){flight.Reset();Motor.StopForTraversalImpact();}return;}
            if(toggle?.WasPressedThisFrame()==true)SetFlight(!Flying,Noclip);
        }
        void Cleanup()
        {
            if(Power)Power.DeveloperUnlimited=false;
            if(Session&&Session.daggers?.Equipment!=null)Session.daggers.Equipment.DeveloperUnlimitedReserve=false;
            if(Flying&&Motor&&controller)
            {
                if(Noclip&&!IsSafe(controller.transform.position)&&hasSafe)controller.transform.position=safePosition;
                Flying=false;Noclip=false;Motor.DeveloperStep=null;controller.enabled=previousController;Restore();
            }
        }
        void OnEnable()=>toggle?.Enable();
        void OnDisable(){Cleanup();toggle?.Disable();}
        void OnDestroy(){Cleanup();toggle?.Dispose();}
        void OnGUI()
        {
            if(!ShowOverlay||!Session||!Session.DeveloperSession||Motor.Input.IsGameplaySuspended)return;
            GUI.Box(new Rect(12,Screen.height-72,340,60),$"DEV — UNSAVED TEST SESSION\nAirPower: {(Power.DeveloperUnlimited?"unlimited":"normal")}  Flight: {Flying}  Noclip: {Noclip}");
        }
    }
}
#endif
