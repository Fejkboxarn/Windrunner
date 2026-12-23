#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Windrunner.Production.Animation;

namespace Windrunner.Production.Tests
{
    public sealed class FootPlacementTests
    {
        [UnityTest]
        public IEnumerator ProductionBootsFollowSupportedStridesAndReleaseAtDrops()
        {
            var profile=AssetDatabase.LoadAssetAtPath<WindrunnerAnimationProfile>(
                "Assets/WindrunnerProduction/Animation/Generated/WindrunnerAnimationProfile.asset");
            var avatar=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Thief/Thief.prefab"));
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var rig=avatar.GetComponentInChildren<Animator>();
            rig.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            Vector3 start=new Vector3(0,120,0);
            avatar.transform.position=start;
            var peer=Object.Instantiate(avatar);
            var peerRig=peer.GetComponentInChildren<Animator>();
            var baseline=Object.Instantiate(profile);
            baseline.footGrounding=null;
            floor.transform.localScale=new Vector3(12,.2f,12);
            void Surface(float height,float slope=0)
            {
                floor.transform.rotation=Quaternion.Euler(slope,0,0);
                floor.transform.position=start+Vector3.up*height-floor.transform.up*.1f;
                Physics.SyncTransforms();
            }
            try
            {
                using var session=new WindrunnerAnimationSession(rig,profile,null);
                using var comparison=new WindrunnerAnimationSession(peerRig,baseline,null);
                Assert.IsTrue(comparison.TryStartPortable(),comparison.LastError);
                Assert.IsTrue(session.TryStartPortable(),session.LastError);
                var feet=session.Grounding;
                Assert.NotNull(feet);
                var settings=profile.footGrounding;
                var l=rig.GetBoneTransform(HumanBodyBones.LeftFoot);
                var r=rig.GetBoneTransform(HumanBodyBones.RightFoot);
                var shin=rig.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                var thigh=rig.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                var refFoot=peerRig.GetBoneTransform(HumanBodyBones.LeftFoot);
                var refShin=peerRig.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                var refThigh=peerRig.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                int frame=0;
                void Step(float speed,bool grounded=true,bool allowed=true)
                {
                    var state=new WindrunnerMotionFrame(frame++,1f/60,Vector3.forward*speed,
                        speed,grounded?0:4,0,0,0,grounded,!grounded,false);
                    session.Evaluate(in state,allowed);
                    comparison.Evaluate(in state,allowed);
                    Assert.IsTrue(session.PortableActive,session.LastError);
                    Assert.Less(Vector3.Distance(start,avatar.transform.position),.0001f);
                    Assert.LessOrEqual(Mathf.Abs(feet.PelvisOffset),settings.MaxPelvisDrop+.0001f);
                }
                float Gap(Transform foot)
                {
                    var c=foot==l?settings.LeftSupportCalibration:settings.RightSupportCalibration;
                    var normal=floor.transform.up;
                    var top=floor.transform.position+normal*.1f;
                    float Height(Vector3 p)=>Vector3.Dot(foot.position+foot.rotation*p-top,normal);
                    return Mathf.Min(Height(c.ToeLocal),Height(c.HeelLocal));
                }
                Surface(-.065f);
                for(int i=0;i<60;i++)Step(0);
                foreach(float speed in new[]{0f,2f,7.5f,15f})
                {
                    int contacts=0,swings=0;
                    float raw=0,actual=0;
                    for(int i=0;i<180;i++)
                    {
                        Step(speed);
                        Assert.AreEqual(Vector3.Distance(refThigh.position,refShin.position),Vector3.Distance(thigh.position,shin.position),.0002f);
                        Assert.AreEqual(Vector3.Distance(refShin.position,refFoot.position),Vector3.Distance(shin.position,l.position),.0002f);
                        if(i<45)continue;
                        if(l.position.y-start.y>.20f && feet.LeftWeight==0)swings++;
                        void Sample(Transform foot,float weight,Vector3 toe,Vector3 heel)
                        {
                            if(weight<.85f)return;
                            contacts++;
                            raw+=Mathf.Abs(Mathf.Min(toe.y,heel.y)-start.y+.065f);
                            actual+=Mathf.Abs(Gap(foot));
                        }
                        Sample(l,feet.LeftWeight,feet.LeftToeSupport,feet.LeftHeelSupport);
                        Sample(r,feet.RightWeight,feet.RightToeSupport,feet.RightHeelSupport);
                    }
                    Debug.Log($"BOOT speed={speed} contacts={contacts} swings={swings} raw={raw/contacts:F4} corrected={actual/contacts:F4}");
                    Assert.Greater(contacts,8);
                    Assert.Less(actual,raw*.65f);
                    Assert.Less(actual/contacts,.038f);
                    if(speed>0)Assert.Greater(swings,5);
                }
                Surface(-.045f,13);
                for(int i=0;i<80;i++)Step(0);
                Debug.Log($"BOOT slope {Gap(l):F4} {Gap(r):F4}");
                Assert.Less(Mathf.Abs(Gap(l)),.035f);
                Assert.Less(Mathf.Abs(Gap(r)),.035f);
                // Only the left boot has a shelf. A trigger below the right boot must not support it.
                floor.transform.localScale=new Vector3(1,.2f,12);
                Surface(-.05f);
                floor.transform.position+=Vector3.left*.5f;
                var trigger=GameObject.CreatePrimitive(PrimitiveType.Cube);
                trigger.transform.SetParent(floor.transform);
                trigger.transform.position=start+Vector3.right*.5f-Vector3.up*.55f;
                trigger.GetComponent<Collider>().isTrigger=true;
                Physics.SyncTransforms();
                for(int i=0;i<40;i++)Step(0);
                Assert.IsTrue(feet.LeftPlanted);
                Assert.Zero(feet.RightWeight);
                floor.transform.localScale=new Vector3(12,.2f,12);
                Surface(0,64);
                for(int i=0;i<30;i++)Step(0);
                Assert.Zero(feet.LeftWeight+feet.RightWeight);
                Surface(-.65f);
                for(int i=0;i<30;i++)Step(0);
                Assert.Zero(feet.LeftWeight+feet.RightWeight);
                Assert.Zero(feet.PelvisOffset);
                Surface(0);
                for(int i=0;i<30;i++)Step(0);
                Assert.IsTrue(feet.LeftPlanted && feet.RightPlanted);
                Step(0,false);
                Assert.Zero(feet.LeftWeight+feet.RightWeight);
                Step(0,true,false);
                Assert.Zero(feet.LeftWeight+feet.RightWeight);
            }
            finally { Object.Destroy(avatar);Object.Destroy(floor);Object.Destroy(peer);Object.Destroy(baseline); }
            yield return null;
        }
    }
}
#endif
