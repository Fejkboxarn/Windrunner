using System;
using System.Collections.Generic;
using AirflowPrototype;
using UnityEngine;
using UnityEngine.UI;
using Windrunner.Frontend;
using Windrunner.Production.Feedback;

namespace Windrunner.Daggers
{
    [DisallowMultipleComponent,DefaultExecutionOrder(10)]
    public sealed class DaggerPlayer : MonoBehaviour
    {
        public PlayerSession session;
        public DaggerCatalog catalog;
        public Animator rig;
        public AirPower power;
        public MeshRenderer originalA,originalB;
        [SerializeField, Min(0), Tooltip("Gameplay seconds to keep sheathed Carnage daggers drawn after each successful Air Sling. Zero disables the hold.")]
        float slingDrawSeconds = 8f;
        public DaggerEquipment Equipment {get;private set;}
        public Transform LeftGrip {get;private set;}
        public Transform RightGrip {get;private set;}
        public Transform LeftBack {get;private set;}
        public Transform RightBack {get;private set;}
        // Locomotion still needs a single stance. Throws need the actual carry on their own side.
        bool leftSheathed, rightSheathed;
        public bool Sheathed => leftSheathed && rightSheathed;
        internal bool IsSheathed(bool left) => left ? leftSheathed : rightSheathed;
        DaggerPair carnage;
        bool leftCarnage, rightCarnage;
        readonly DaggerPlacement placement = new();
        AirSlingController sling;
        AirCaster caster;
        DaggerCast leftCast,rightCast,charging;
        AirNode lastCastTarget;
        bool? pendingSlingLeft;
        int pendingSlingVersion, pendingSlingThroughFrame;
        public bool LeftInFlight=>leftCast?.InFlight==true;
        public bool RightInFlight=>rightCast?.InFlight==true;
        public bool? ChargingLeft => sling && sling.IsCharging ? sling.ChargeFromLeft : charging?.Left;
        AirflowPortableAnimationBridge animationBridge;
        bool waitForToggleRelease;
        public GameObject LeftModel {get;private set;}
        public GameObject RightModel {get;private set;}
        readonly List<IDisposable> passiveHandles=new();
        Windrunner.Production.Progression.ProgressionService progression;
        GameObject hud;Image icon;Text label;
        bool refresh, waitForRelease, hidA,hidB;
        int interruption;
        float nextHud,flashUntil;
        DaggerPair shown;
        readonly Dictionary<(DaggerPair, bool), GameObject> models = new();
        RectTransform reserveMeter;
        Image reserveFill;
        Material reserveStyle;
        Text reserveCaption;
        float chargeFlashUntil;
        float lastCapacity;
        bool lastFull;

        public bool GameplayAllowed=>isActiveAndEnabled && session && !session.Busy && session.character && session.character.enabled &&
            session.character.gameObject.activeInHierarchy && session.input.Input!=null && !session.input.Input.IsGameplayBlocked && Time.timeScale>0;
        void Start()
        {
            if(!session || !catalog || !rig || !rig.isHuman || !power || !originalA || !originalB || originalA==originalB)
            {Debug.LogError("Dagger player requires a session, catalog, humanoid rig, AirPower and two distinct hand props.",this);enabled=false;return;}
            if(session.Progression==null)return;
            var error=catalog.ValidateSetup(true);
            if(error!=null){Debug.LogError(error,this);enabled=false;return;}
            var leftBone=rig.GetBoneTransform(HumanBodyBones.LeftHand);
            var leftProp=originalA.transform.IsChildOf(leftBone)?originalA:originalB;
            LeftGrip=CreateGrip(leftBone,HumanBodyBones.LeftMiddleProximal,leftProp.transform);
            RightGrip=CreateGrip(rig.GetBoneTransform(HumanBodyBones.RightHand),HumanBodyBones.RightMiddleProximal,
                (leftProp==originalA?originalB:originalA).transform);
            var chest = rig.GetBoneTransform(HumanBodyBones.Chest) ?? rig.GetBoneTransform(HumanBodyBones.Spine);
            LeftBack = new GameObject("Left back dagger socket").transform;
            RightBack = new GameObject("Right back dagger socket").transform;
            LeftBack.SetParent(chest, false);
            RightBack.SetParent(chest, false);
            sling = GetComponent<AirSlingController>();
            animationBridge = GetComponent<AirflowPortableAnimationBridge>();
            caster=GetComponent<AirCaster>();
            if(caster)caster.Blades=this;
            if(animationBridge)animationBridge.PoseEvaluated+=FollowBlades;
            if (sling)
            {
                sling.Blades = this;
                sling.SlingLaunched += OnSlingLaunched;
                sling.SlingCanceled += placement.CancelSling;
            }
            hidA=originalA.forceRenderingOff;hidB=originalB.forceRenderingOff;
            originalA.forceRenderingOff=originalB.forceRenderingOff=true;
            progression=session.Progression;
            Equipment=new DaggerEquipment(catalog,progression,power);
            interruption=session.input.Input.InterruptionVersion;
            progression.Changed+=QueueRefresh;
            Equipment.EquippedChanged+=Show;Equipment.Activated+=Pulse;
            Equipment.Listen(true);Equipment.ReserveChanged+=ReserveUpdated;
            CreateHud();CreateReserveMeter();Show(Equipment.Equipped);
        }
        void QueueRefresh()=>refresh=true;
        Transform CreateGrip(Transform hand,HumanBodyBones finger,Transform original)
            => CreateHandGrip(rig,hand,finger,original);

        public static Transform CreateHandGrip(Animator rig, Transform hand,HumanBodyBones finger,Transform original)
        {
            var grip=new GameObject(finger==HumanBodyBones.LeftMiddleProximal?"Left dagger grip":"Right dagger grip").transform;
            grip.SetParent(hand,false);
            var knuckle=rig.GetBoneTransform(finger);
            grip.position=knuckle?Vector3.Lerp(hand.position,knuckle.position,.8f):hand.position;
            // Both equipment meshes use local +Y from hilt to tip. Establish
            // the forward grip across the palm towards the thumb on each hand.
            bool left = finger == HumanBodyBones.LeftMiddleProximal;
            var index = rig.GetBoneTransform(left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
            var little = rig.GetBoneTransform(left ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal);
            Vector3 blade = index && little ? index.position - little.position : Vector3.zero;
            Vector3 alongPalm = knuckle ? knuckle.position - hand.position : Vector3.zero;
            Vector3 face = Vector3.Cross(blade, alongPalm) * (left ? -1f : 1f);
            grip.rotation = face.sqrMagnitude > 1e-12f
                ? Quaternion.LookRotation(face.normalized, blade.normalized) : original.rotation;
            return grip;
        }
        void Update()
        {
            if(Equipment==null)return;
            if (!CanSustainThrow && (charging != null || leftCast != null || rightCast != null))
                ResetThrows();
            if(refresh){refresh=false;Equipment.Synchronize();}
            Equipment.ReconcileEquippedCapacity();
            var input=session && session.input ? session.input.Input : null;
            if(input==null){hud.SetActive(false);waitForRelease=waitForToggleRelease=true;return;}
            var action=input.GetAction("Gameplay","DaggerAbility");
            bool allowed=GameplayAllowed;
            if (!allowed) pendingSlingLeft = null;
            if(interruption!=input.InterruptionVersion || !allowed)
            {waitForRelease=waitForToggleRelease=true;interruption=input.InterruptionVersion;}
            if(allowed)
            {
                if (!input.ButtonHeld("ToggleSheathe")) waitForToggleRelease = false;
                if (shown && !waitForToggleRelease && input.ButtonPressed("ToggleSheathe"))
                {
                    waitForToggleRelease = true;
                    // A temporary draw is visible but never saved. One press puts it away early.
                    if (!placement.SlingDrawn || !Equipment.PrefersSheathed) Equipment.ToggleSheathe();
                    BeginTransfer();
                }
                else if (shown && placement.DueToSheathe(Time.time) && !(sling && sling.IsSlinging) &&
                    (leftCast == null || leftCast.Done) && (rightCast == null || rightCast.Done))
                {
                    BeginTransfer();
                }

                if(!action.IsPressed())waitForRelease=false;
                if(!waitForRelease && action.WasPressedThisFrame())Equipment.TryActivate(true,Time.frameCount);
            }
            hud.SetActive(allowed && shown);
            if (reserveMeter)
            {
                var wind = shown ? shown.active as SecondWind : null;
                reserveMeter.gameObject.SetActive(allowed && wind);
                if (wind && (lastCapacity != wind.capacity || lastFull != (power.Current >= power.Max) ||
                    (chargeFlashUntil > 0 && Time.unscaledTime >= chargeFlashUntil)))
                {
                    DrawReserve();
                }
            }
            if(shown && Time.unscaledTime>=nextHud)
            {
                nextHud=Time.unscaledTime+.12f;
                label.text=Time.time<flashUntil?shown.active.displayName:Equipment.Status(shown,false);
            }
        }
        void OnSlingLaunched(AirNode node, float quality, bool perfect)
        {
            if (isActiveAndEnabled && carnage && Equipment.PrefersSheathed)
                placement.Launched(Time.time, slingDrawSeconds);
        }
        void BeginTransfer()
        {
            var slot = Equipment.PrefersSheathed ? "SheatheDaggers" : "DrawDaggers";
            placement.Begin(!Attack && animationBridge && animationBridge.TryCosmeticAction(slot) ? slot : null);
        }
        bool Attack => sling && sling.RequiresAttackWeapons;
        void LateUpdate()
        {
            if (!shown) return;
            bool preference = Equipment.PrefersSheathed;
            var timing = carnage && preference ? carnage : shown;
            bool back = placement.Resolve(preference, Attack && carnage, sling && sling.PresentationPhase == AirSlingPhase.ImpactHold,
                Time.time, timing.impactRecovery, animationBridge ? animationBridge.ActiveAnimationAction : null,
                animationBridge ? animationBridge.ActionProgress : 1, preference ? timing.sheatheAt : timing.drawAt, Sheathed);
            // Keep both existing sockets until the authored transfer marker, even in a mixed stance.
            if (!placement.TransferPending) Attach(back, preference);
            var left=leftCast?.Advance(leftSheathed)??default;
            var right=rightCast?.Advance(rightSheathed)??default;
            if(animationBridge)
            {
                animationBridge.LeftThrow=left;
                animationBridge.RightThrow=right;
            }
            if(!animationBridge || !animationBridge.PortableActive)FollowBlades();
        }

        void FollowBlades()
        {
            leftCast?.Follow();
            rightCast?.Follow();
        }

        // Cast and Sling are the persistent action IDs for left and right input.
        // Lock exactly one hand for the charge. Never borrow the other weapon.
        internal bool Requested(PlayerInputReader reader, NodeAbility ability, out bool left)
        {
            left = false;
            if (!GameplayAllowed || !shown || (sling && sling.IsSlinging)) return false;

            bool pressLeft = reader.CastPressedThisFrame;
            bool pressRight = reader.SlingPressedThisFrame;
            // Cast runs first. Do not buffer a second action from simultaneous presses.
            if (charging != null && pressLeft && pressRight) return false;
            if (ability == NodeAbility.AirSling && pendingSlingLeft is bool heldLeft)
            {
                bool held = pendingSlingVersion == reader.InterruptionVersion &&
                    Time.frameCount <= pendingSlingThroughFrame && (heldLeft ? reader.CastHeld : reader.SlingHeld);
                if (!held) pendingSlingLeft = null;
                else if (heldLeft) pressLeft = true;
                else pressRight = true;
            }

            left = pressLeft && Equipment.LeftHand && (leftCast == null || leftCast.Available);
            if (!left && (!pressRight || !Equipment.RightHand ||
                (rightCast != null && !rightCast.Available))) return false;
            var pair = left ? Equipment.LeftHand : Equipment.RightHand;
            if (pair.nodeAbility != ability) return false;

            // Sweep, flight and recall do not own traversal. Keep only a real Sling
            // press through an overlapping charge or the thrown node's cooldown.
            if (ability == NodeAbility.AirSling && (charging != null || (lastCastTarget && lastCastTarget.IsCoolingDown)))
            {
                pendingSlingLeft = left;
                pendingSlingVersion = reader.InterruptionVersion;
                // Both targeters may run before the node ticks its cooldown to zero.
                pendingSlingThroughFrame = Time.frameCount + 2;
            }
            return charging == null;
        }

        internal void ClearPendingSling() => pendingSlingLeft = null;

        internal bool PrepareThrow(bool left)
        {
            var pair = left ? Equipment.LeftHand : Equipment.RightHand;
            var previous = left ? leftCast : rightCast;
            if (!pair || pair.nodeAbility != NodeAbility.AirCast || charging != null ||
                (previous != null && !previous.Available)) return false;
            previous?.Restore(IsSheathed(left));
            charging = new DaggerCast(this, pair, left);
            if (left) leftCast = charging; else rightCast = charging;
            if (animationBridge) animationBridge.ThrowHand = left;
            return true;
        }

        internal bool Supports(NodeAbility ability) =>
            isActiveAndEnabled && Equipment != null && Equipment.Supports(ability);
        internal bool CanSustainThrow => isActiveAndEnabled && session && session.character &&
            session.character.enabled && caster && caster.isActiveAndEnabled;
        // Give both hands the same visible focus. Preserve the active lock while charging.
        internal AirNode CurrentNode
        {
            get
            {
                if (sling && sling.IsSlinging) return sling.DisplayTarget;
                var target = caster && Supports(NodeAbility.AirCast) ? caster.CurrentTarget : null;
                if (target && target.IsAvailable) return target;
                return sling && Supports(NodeAbility.AirSling) ? sling.DisplayTarget : null;
            }
        }
        internal bool ChargingCast => caster && caster.IsCharging;
        internal bool UsingSling => sling && sling.IsSlinging;

        internal DaggerCast CommitThrow(Vector3 direction, AirNode target)
        {
            var blade=charging;
            charging=null;
            lastCastTarget = target;
            blade?.Commit(direction);
            return blade;
        }

        internal void EndCharge()
        {
            charging?.Restore(IsSheathed(charging.Left));
            charging=null;
            if(animationBridge)animationBridge.ThrowHand=null;
        }

        void ResetThrows()
        {
            pendingSlingLeft = null;
            lastCastTarget = null;
            if (sling && sling.IsCharging) sling.CancelSling();
            if(charging!=null && caster)caster.CancelCharge();
            EndCharge();
            leftCast?.Restore(leftSheathed);
            rightCast?.Restore(rightSheathed);
            leftCast=rightCast=null;
            if(animationBridge)animationBridge.LeftThrow=animationBridge.RightThrow=default;
        }

        void Attach(bool back, bool preference, bool force = false)
        {
            // A manual draw moves both blades. Sling only overrides the back preference for Carnage.
            bool selective = preference && !back;
            bool nextLeft = back || !LeftModel || (selective && !leftCarnage);
            bool nextRight = back || !RightModel || (selective && !rightCarnage);
            if (!force && nextLeft == leftSheathed && nextRight == rightSheathed) return;
            if ((force || nextLeft != leftSheathed) && LeftModel && (leftCast == null || leftCast.Done))
                Place(LeftModel.transform, Equipment.LeftHand, true, nextLeft, LeftGrip, LeftBack);
            if ((force || nextRight != rightSheathed) && RightModel && (rightCast == null || rightCast.Done))
                Place(RightModel.transform, Equipment.RightHand, false, nextRight, RightGrip, RightBack);
            leftSheathed = nextLeft;
            rightSheathed = nextRight;
            if (animationBridge) animationBridge.DaggersSheathed = Sheathed;
        }

        internal static void Place(Transform model, DaggerPair pair, bool left, bool back, Transform hand, Transform socket)
        {
            model.SetParent(back ? socket : hand, false);
            model.localPosition = back ? (left ? pair.leftBackOffset : pair.rightBackOffset) : (left ? pair.leftOffset : pair.rightOffset);
            model.localRotation = Quaternion.Euler(back ? (left ? pair.leftBackEuler : pair.rightBackEuler) : (left ? pair.leftEuler : pair.rightEuler));
            var scale = back ? (left ? pair.leftBackScale : pair.rightBackScale) : (left ? pair.leftScale : pair.rightScale);
            model.localScale = Vector3.Scale((left ? pair.leftModel : pair.rightModel).transform.localScale, scale);
        }

        public static GameObject Mount(GameObject prefab,Transform grip,Vector3 offset,Vector3 euler)
        {
            var model=Instantiate(prefab,grip,false);
            model.transform.localPosition=offset;
            model.transform.localRotation=Quaternion.Euler(euler);
            return model;
        }
        void StowInactive(GameObject model)
        {
            if (!model) return;
            model.SetActive(false);
            // Unity forbids reparenting inside a hierarchy being unloaded.
            if (gameObject.activeInHierarchy) model.transform.SetParent(transform,false);
        }
        void Show(DaggerPair pair)
        {
            foreach(var item in passiveHandles)item?.Dispose();passiveHandles.Clear();
            ResetThrows();
            StowInactive(LeftModel);StowInactive(RightModel);LeftModel=RightModel=null;
            shown=pair;flashUntil=0;nextHud=0;
            DrawReserve();
            carnage = pair ? catalog.Find("carnage") : null;
            leftCarnage = carnage && Equipment.LeftHand == carnage;
            rightCarnage = carnage && Equipment.RightHand == carnage;
            if (!leftCarnage && !rightCarnage) carnage = null;
            if (!carnage) placement.Reset();
            if(!pair)
            {
                if (animationBridge) animationBridge.DaggersSheathed = null;
                return;
            }
            GameObject Model(DaggerPair definition, bool left)
            {
                if (!definition) return null;
                if (!models.TryGetValue((definition, left), out var model))
                {
                    model = left ? Mount(definition.leftModel, LeftGrip, definition.leftOffset, definition.leftEuler)
                                 : Mount(definition.rightModel, RightGrip, definition.rightOffset, definition.rightEuler);
                    models.Add((definition, left), model);
                }
                return model;
            }
            LeftModel = Model(Equipment.LeftHand, true);
            RightModel = Model(Equipment.RightHand, false);
            bool preference = Equipment.PrefersSheathed;
            Attach(preference && !Attack && !placement.SlingDrawn, preference, force:true);
            if (LeftModel) LeftModel.SetActive(true);
            if (RightModel) RightModel.SetActive(true);
            void AttachEffects(DaggerPair definition)
            {
                if (definition) foreach (var passive in definition.passives) passiveHandles.Add(passive.Attach(gameObject));
            }
            AttachEffects(Equipment.LeftHand);
            if (Equipment.RightHand != Equipment.LeftHand) AttachEffects(Equipment.RightHand);
            icon.sprite=pair.icon;icon.color=pair.accent;
        }
        void Pulse(DaggerPair pair)
        {
            flashUntil=Time.time+.65f;nextHud=0;
            if (pair.active is SecondWind && session.project.Runtime.Services.TryGet<IFeedbackService>(out var feedback))
                feedback.Publish(FeedbackKey.SecondWindActivated, FeedbackRequest.At(power.transform));
            if(!pair.activationVfx)return;
            var fx=Instantiate(pair.activationVfx,RightGrip.position,Quaternion.identity,transform);
            fx.Play();Destroy(fx.gameObject,2f);
        }
        void CreateReserveMeter()
        {
            // Both production worlds already serialize the main meter's resource binding.
            foreach (var view in FindObjectsByType<AirPowerProgressBarUI>())
            {
                if (view.Resource != power || !view.Meter || view.gameObject.scene != gameObject.scene) continue;
                var panel = new GameObject("Second Wind reserve",typeof(RectTransform),typeof(Image));
                reserveMeter = (RectTransform)panel.transform;
                reserveMeter.SetParent(view.Meter,false);
                reserveMeter.anchorMin = new Vector2(.18f,.5f);
                reserveMeter.anchorMax = new Vector2(.82f,.5f);
                reserveMeter.sizeDelta = new Vector2(0,24);
                reserveMeter.anchoredPosition = new Vector2(0,27);
                var track = panel.GetComponent<Image>();
                track.color = Windrunner.Production.WindrunnerUITheme.Current.panel; track.raycastTarget=false;
                reserveFill = new GameObject("Stored AirPower",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                reserveFill.transform.SetParent(panel.transform,false);
                reserveFill.raycastTarget=false;
                var main = view.Meter.GetComponent<Image>();
                if (main && main.material.HasProperty("_Fill_Amount"))
                {
                    reserveStyle = new Material(main.material) { name="Second Wind HUD", hideFlags=HideFlags.DontSave };
                    reserveFill.material=reserveStyle;
                    reserveFill.sprite=main.sprite;
                    track.enabled=false;
                    // The shader draws a narrow strip across the center of the source UV rectangle.
                    // Scale both dimensions together so its outline and bevel keep the main bar's proportions.
                    reserveMeter.anchorMin=new Vector2(.18f,.18f);
                    reserveMeter.anchorMax=new Vector2(.82f,.82f);
                    reserveMeter.sizeDelta=Vector2.zero;
                }
                reserveFill.rectTransform.anchorMin=Vector2.zero;
                reserveFill.rectTransform.anchorMax=Vector2.one;
                reserveFill.rectTransform.offsetMin=reserveFill.rectTransform.offsetMax=Vector2.zero;
                reserveCaption = new GameObject("Stored amount",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
                reserveCaption.transform.SetParent(panel.transform,false);
                reserveCaption.rectTransform.anchorMin=Vector2.zero; reserveCaption.rectTransform.anchorMax=Vector2.one;
                reserveCaption.rectTransform.sizeDelta=Vector2.zero; reserveCaption.rectTransform.anchoredPosition=Vector2.zero;
                reserveCaption.font=Windrunner.Production.WindrunnerUITheme.Current.Font; reserveCaption.color=Windrunner.Production.WindrunnerUITheme.Current.ink; reserveCaption.fontSize=16;
                reserveFill.gameObject.AddComponent<ResourceArtLayers>().Bind(reserveFill,Windrunner.Production.UIArtScreen.SecondWind);
                reserveCaption.alignment=TextAnchor.MiddleCenter; reserveCaption.raycastTarget=false;
                Windrunner.Production.UILayoutRectBinding.Bind(reserveMeter,Windrunner.Production.UIArtScreen.Hud,"reserve",reserveStyle?new Vector2(.75f,.04f):Vector2.one);
                return;
            }
        }
        void ReserveUpdated(float delta)
        {
            if (delta>0 && shown && shown.active is SecondWind wind)
            {
                chargeFlashUntil=Time.unscaledTime+.25f;
                if(wind.chargeVfx)
                {
                    var fx=Instantiate(wind.chargeVfx,LeftGrip.position,Quaternion.identity,transform);
                    fx.Play();Destroy(fx.gameObject,2f);
                }
            }
            nextHud=0;
            DrawReserve();
        }
        void DrawReserve()
        {
            if(!reserveMeter)return;
            var wind=shown ? shown.active as SecondWind : null;
            reserveMeter.gameObject.SetActive(wind && GameplayAllowed);
            if(!wind)return;
            float value=Equipment.Stored(shown);
            lastCapacity=wind.capacity; lastFull=power.Current>=power.Max;
            if(Time.unscaledTime>=chargeFlashUntil)chargeFlashUntil=0;
            float fraction=Mathf.Clamp01(value/wind.capacity);
            var reserveColor=Color.Lerp(Windrunner.Production.WindrunnerUITheme.Current.accent,Windrunner.Production.WindrunnerUITheme.Current.ink,.25f);
            var tint=chargeFlashUntil>0?Color.Lerp(reserveColor,Color.white,.45f):reserveColor;
            reserveFill.color=tint;
            if (reserveStyle)
            {
                reserveStyle.SetFloat("_Fill_Amount",fraction);
                reserveStyle.SetFloat("_Main_Bar_Fill_Amount",fraction+.001f);
                reserveStyle.SetColor("_Fill_Color_No_Gradient",tint);
                reserveStyle.SetColor("_Fill_Gradient_Color_Left",tint);
                reserveStyle.SetColor("_Fill_Gradient_Color_Right",Color.Lerp(tint,Color.white,.2f));
            }
            else
            {
                reserveFill.sprite=wind.meterSprite;
                reserveFill.rectTransform.anchorMax=new Vector2(fraction,1);
            }
            string status=value>=wind.capacity?" · FULL":"";
            if(value>0 && !lastFull)status+=" · READY";
            reserveCaption.text=$"SECOND WIND   {value:0.#} / {wind.capacity:0.#}{status}";
        }
        void CreateHud()
        {
            hud=new GameObject("Dagger status",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            hud.transform.SetParent(transform,false);
            var canvas=hud.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=5;
            var scaler=hud.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);
            var badge=new GameObject("Equipped pair",typeof(RectTransform),typeof(Image));badge.transform.SetParent(hud.transform,false);
            icon=badge.GetComponent<Image>();icon.raycastTarget=false;
            var r=icon.rectTransform;r.anchorMin=r.anchorMax=new Vector2(1,0);r.anchoredPosition=new Vector2(-175,56);r.sizeDelta=new Vector2(44,44);
            var caption=new GameObject("Ability status",typeof(RectTransform),typeof(Text));caption.transform.SetParent(badge.transform,false);
            label=caption.GetComponent<Text>();label.font=Windrunner.Production.WindrunnerUITheme.Current.Font;label.color=Windrunner.Production.WindrunnerUITheme.Current.ink;label.fontSize=19;label.raycastTarget=false;
            label.alignment=TextAnchor.MiddleLeft;label.rectTransform.sizeDelta=new Vector2(145,52);label.rectTransform.anchoredPosition=new Vector2(102,0);
        }
        void OnEnable()
        {
            if(Equipment==null)return;
            Equipment.EquippedChanged+=Show;Equipment.Activated+=Pulse;
            Equipment.Listen(true);
            originalA.forceRenderingOff=originalB.forceRenderingOff=true;
            Show(Equipment.Equipped);waitForRelease=true;
        }
        void OnDisable()
        {
            if(Equipment==null)return;
            placement.Reset();
            waitForToggleRelease = true;
            Equipment.EquippedChanged-=Show;Equipment.Activated-=Pulse;
            Equipment.Listen(false);
            if(hud)hud.SetActive(false);
            Show(null);
            if(originalA)originalA.forceRenderingOff=hidA;
            if(originalB)originalB.forceRenderingOff=hidB;
        }
        void OnDestroy()
        {
            foreach (var cached in models.Values)
            {
                if (cached) Destroy(cached);
            }
            if (sling)
            {
                if (sling.Blades == this) sling.Blades = null;
                sling.SlingLaunched -= OnSlingLaunched;
                sling.SlingCanceled -= placement.CancelSling;
            }
            if(animationBridge)animationBridge.PoseEvaluated-=FollowBlades;
            if(caster && caster.Blades==this)caster.Blades=null;
            if (LeftBack) Destroy(LeftBack.gameObject);
            if (RightBack) Destroy(RightBack.gameObject);
            if(Equipment==null)return;
            progression.Changed-=QueueRefresh;Equipment.EquippedChanged-=Show;Equipment.Activated-=Pulse;
            Equipment.ReserveChanged-=ReserveUpdated;
            if(reserveStyle)Destroy(reserveStyle);
            if(reserveMeter)Destroy(reserveMeter.gameObject);
            if(hud)Destroy(hud);
            if(LeftGrip)Destroy(LeftGrip.gameObject);if(RightGrip)Destroy(RightGrip.gameObject);
        }
    }
}
