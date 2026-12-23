using System;
using System.IO;
using System.Linq;
using PortableAnimation;
using Windrunner.Production.Animation;
using PortableAnimation.Authoring;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace AirflowPrototype.Editor
{
    public sealed partial class DaggerMotionPreview
    {
        float previewStep=1f/60;
        bool draftDirty;
        CastUpperBodyPose previewPose;
        bool strokeLeft,strokeRelease,strokeCast;
        float strokeTime;
        void BuildPreview()
        {
            rebuild=false;DisposeComposition();RefreshUsed();
            draftDirty=draft.Entries.Any(e=>CharacterTuningSession.Content(e.Draft)!=CharacterTuningSession.Content(e.Baseline));
            hasUnsavedChanges=draftDirty;saveChangesMessage="Save the staged animation profile changes?";
            previewGround=Instantiate(timingComparison == 1 ? draftProfile.standaloneGroundProfile : draftGround);
            previewActions=Instantiate(timingComparison == 1 ? draftProfile.standaloneActionProfile : Actions);
            previewGround.hideFlags=previewActions.hideFlags=HideFlags.HideAndDontSave;
            isolatedOutput.SetTarget(composed?null:previewRig);
            try
            {
                if(candidate && clip)
                {
                    using var so=new SerializedObject(action<0?(ScriptableObject)previewGround:previewActions);
                    var dest=slots[slot].path;
                    so.FindProperty(dest).objectReferenceValue=clip;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    if(action>=0 && activeContext!=1)
                    {
                        var v=activeContext==0?previewActions.Action(action).stationary:previewActions.Action(action).airborne;
                        v.enabled=true;v.inheritClip=false;
                    }
                }
                if(noMask && action>=0)
                {
                    var a=previewActions.Action(action);
                    a.mask=null;a.regions.enabled=false;
                    foreach(var v in new[]{a.stationary,a.airborne})
                    {v.mask=null;v.regions.enabled=false;}
                }
                if (!composed)
                {
                    AnimationClip chosen;
                    if (action >= 0)
                    {
                        var a = previewActions.Action(action);
                        var v = activeContext == 0 ? a.stationary : activeContext == 2 ? a.airborne : null;
                        chosen = v != null && v.enabled && v.Available && !v.inheritClip ? v.clip : a.clip;
                    }
                    else
                    {
                        using var so = new SerializedObject(previewGround);
                        chosen = so.FindProperty(slots[slot].path).objectReferenceValue as AnimationClip;
                    }
                    var libraryClip=clip;var elapsed=playhead;
                    if(chosen && selected.GetAnimationClip()!=chosen)SetPreviewClip(chosen);
                    mixer.SetInputWeight(1,chosen?1:0);clip=libraryClip;playhead=elapsed;
                }
                bool blends=PreviewBlends && composed;
                previewLeft?.Reset(blends && blendSheathed);
                previewRight?.Reset(blends && blendSheathed);
                previewPose=blends ? new CastUpperBodyPose(previewRig,draftProfile) : null;
                string id=action>=0 ? previewActions.Action(action).id : "";
                strokeCast=id=="CastCharge" || id=="CastChargeLeft" || id=="CastRelease" || id=="CastReleaseLeft";
                strokeLeft=id.EndsWith("Left",StringComparison.Ordinal);
                strokeRelease=id.StartsWith("CastRelease",StringComparison.Ordinal);
                strokeTime=0;
                composition=new GroundOnlyPipelineRuntime(previewRig,previewGround,previewActions,timingComparison == 2,composed,
                    composeFinalPose:previewPose!=null ? previewPose.Connect : null,runArmSource:blends?"AirDash":null);
                if(blends)
                {
                    composition.RunArmStrength=blendSheathed?0:1;
                    composition.RunOverlayStrength=blendSheathed?0:1;
                }
                previewFrame=0;
                bool stop=action<0 && slots[slot].label.IndexOf("Stop",StringComparison.OrdinalIgnoreCase)>=0;
                bool starting=action<0 && slots[slot].label.Contains("Start");
                bool jump=action<0 && slot==(int)GroundPose.JumpStart;
                bool land=action<0 && slot==(int)GroundPose.Land;
                for(int i=0;i<75;i++)
                {
                    if(blends && strokeRelease && i==48)
                        for(int j=0;j<previewActions.Count;j++)
                            if(previewActions.Action(j).id==(strokeLeft?"CastChargeLeft":"CastCharge"))
                                composition.RequestAction(j);
                    PreviewTick(starting?0:stop?8.5f:PreviewSpeed(),jump || (!land && activeContext!=2),true);
                }
                if(blends && strokeRelease)composition.CancelGroup("Cast");
                if(action>=0)composition.RequestAction(action);
                else
                {
                    composition.ResetGroundPlayback();
                    PreviewTick(PreviewSpeed(),activeContext!=2,false,0);
                }
                evaluated=0;
            }
            catch(Exception ex){DisposeComposition();issue=ex.Message;}
        }
        float PreviewSpeed()
        {
            if(PreviewBlends)
            {
                float full=draftProfile.fullRunSpeed/Mathf.Max(.01f,draftProfile.motionSpeedMultiplier);
                return blendGait switch
                {
                    ActionGait.Idle=>0,
                    ActionGait.Walk=>full*draftGround.WalkToRunStart*.65f,
                    ActionGait.Sprint=>full*1.76f,
                    _=>full*Mathf.Lerp(draftGround.WalkToRunStart,1,.77f)
                };
            }
            if(action>=0)return activeContext==0?0:6;
            if (simulateGroundSpeed && GroundMotionProfile.IsDirectionalSlot(slots[slot].path)) return simulatedGroundSpeed;
            string name=slots[slot].label;
            if(activeContext==0 || name.Contains("Stop") || name.Contains("Turn"))return 0;
            if(name.Contains("Walk"))return 8.5f*(draftGround.IdleToWalkEnd+draftGround.WalkToRunStart)*.5f;
            return 8.5f;
        }
        void PreviewTick(float metres,bool grounded,bool warmup=false,float delta=-1)
        {
            string direction=action>=0?"Forward":slots[slot].label;
            float x=direction.IndexOf("Right",StringComparison.OrdinalIgnoreCase)>=0?1:
                direction.IndexOf("Left",StringComparison.OrdinalIgnoreCase)>=0?-1:0;
            float z=direction.IndexOf("Back",StringComparison.OrdinalIgnoreCase)>=0?-1:
                direction.IndexOf("Forward",StringComparison.OrdinalIgnoreCase)>=0||x==0?1:0;
            bool pivot=direction.Contains("Pivot");
            bool turn=direction.Contains("Turn");
            if(pivot){x=warmup?0:x*.1f;z=warmup?1:-1;}
            float yaw=!warmup && (pivot||turn)?(direction.Contains("Left")?-1:1)*(draftGround.TurnRateThreshold+1):0;
            bool jump=action<0 && slot==(int)GroundPose.JumpStart;
            var velocity=new Vector3(x,0,z).normalized*metres;
            float dt=delta<0?previewStep:delta;
            float vertical=direction.Contains("Rise") || jump || (PreviewBlends && blendGait==ActionGait.Rising)?3:-2;
            float full=PreviewBlends?draftProfile.fullRunSpeed/Mathf.Max(.01f,draftProfile.motionSpeedMultiplier):8.5f;
            if(previewPose!=null)
            {
                DaggerArmPose pose=default;
                if(!warmup)strokeTime+=dt;
                if(strokeCast && (!warmup || strokeRelease && previewFrame>=48))
                {
                    float sample=warmup?(previewFrame-75)*previewStep:strokeTime;
                    var weapon=strokeLeft?previewLeft:previewRight;
                    if(weapon!=null)pose=weapon.Sample(sample,blendSheathed,strokeRelease);
                }
                if(pose.finishRelease && composition.ActiveAction==previewActions.Action(action).id)
                    composition.CancelAction();
                var frame=new WindrunnerMotionFrame(previewFrame,dt,velocity,metres,vertical,yaw,0,0,
                    grounded,false,false,velocity,Vector3.forward);
                previewPose.Update(in frame,composition,blendSheathed,strokeLeft?pose:default,strokeLeft?default:pose);
            }
            var motion=new AnimationFrameState(previewFrame++,dt,previewPose!=null?velocity/full:velocity,
                Mathf.Clamp01(metres/full),grounded?LocomotionMode.Grounded:LocomotionMode.Airborne);
            composition.Evaluate(new GroundMotionFrame(motion,grounded,vertical,yaw,jump && !warmup && previewFrame==76,metres),metres);
        }
        void AdvancePreview()
        {
            while(evaluated+previewStep<=playhead+.00001f)
            {PreviewTick(PreviewSpeed(),activeContext!=2);evaluated+=previewStep;}
            timingSample = action >= 0 ? composition.ReadActionTiming(action,Mode) :
                composition.ReadGroundTiming(slots[slot].path);
        }
        HumanBodyBones Representative(AuthoringBodyRegion region)
        {
            for(int i=0;i<(int)HumanBodyBones.LastBone;i++)
            {
                var bone=(HumanBodyBones)i;
                if(RegionMaskSettings.Region(bone)==region && previewRig.GetBoneTransform(bone))return bone;
            }
            return HumanBodyBones.LastBone;
        }
        ActionMotionContext EffectiveContext
        {
            get
            {
                var v=Variant;
                return v!=null && v.enabled && (v.inheritClip||v.Available||v.muteWhenMissing)?Mode:ActionMotionContext.GroundedMoving;
            }
        }
        void DrawBones(Rect rect)
        {
            Vector2 ScreenPoint(Vector3 world)
            {
                var uv=studio.camera.WorldToViewportPoint(world);
                return new Vector2(rect.x+uv.x*rect.width,rect.y+(1-uv.y)*rect.height);
            }
            Handles.BeginGUI();
            GUI.BeginClip(rect);
            for(int i=0;i<(int)HumanBodyBones.LastBone;i++)
            {
                var b=(HumanBodyBones)i;var bone=previewRig.GetBoneTransform(b);
                if(!bone || !bone.parent)continue;
                float w=composed && composition!=null && action>=0?composition.FinalRotationContribution(contributionView==2?-1:action,contributionView==0?EffectiveContext:(ActionMotionContext)(-1),b):0;
                Handles.color=Color.Lerp(new Color(.40f,.53f,.62f),new Color(1,.65f,.08f),w);
                Vector2 point=ScreenPoint(bone.position)-rect.position;
                Handles.DrawLine(ScreenPoint(bone.parent.position)-rect.position,point);
                Handles.DrawSolidDisc(point,Vector3.forward,2);
            }
            GUI.EndClip();Handles.EndGUI();
        }
        void LaunchDraft()
        {
            try
            {
                var errors=draft.Validate();
                if(errors.Count>0)throw new InvalidOperationException(string.Join("\n",errors));
                AnimationLaneDraft.Store(draftProfile,draftGround,Actions);
                SessionState.SetBool("Windrunner.AnimationStudio.SavedTiming",timingComparison == 1);
                SessionState.SetBool("Windrunner.AnimationStudio.OriginalTiming",timingComparison == 2);
                EditorApplication.ExecuteMenuItem("Tools/Windrunner/Acceptance/Play traversal and rewards lane");
            }
            catch(Exception ex){issue=ex.Message;}
        }
    }
}
