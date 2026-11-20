using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Windrunner.Production.Progression;
using Object=UnityEngine.Object;
namespace Windrunner.Production.Tests
{
    public sealed class DeveloperTravelRulesTests
    {
        static Type T(string n)=>Type.GetType(n+", Assembly-CSharp",true);
        static object Call(object o,string m,params object[] a)=>o.GetType().GetMethod(m).Invoke(o,a);
        static void Set(object o,string p,object v)=>o.GetType().GetProperty(p).SetValue(o,v);
        static float Current(object p)=>(float)p.GetType().GetProperty("Current").GetValue(p);
        [Test] public void FlightNormalizesDiagonalBoostsAndResetsSmoothedMomentum()
        {
            var state=Activator.CreateInstance(T("Windrunner.Developer.DeveloperFlightState"));
            Vector3 Step(Quaternion q,Vector2 axes,float up,float speed,float boost,float accel,float dt)=>(Vector3)Call(state,"Step",q,axes,up,speed,boost,accel,dt);
            Assert.That(Step(Quaternion.identity,Vector2.one,1,10,3,0,.1f).magnitude,Is.EqualTo(3).Within(.0001));
            Call(state,"Reset");
            Assert.That(Step(Quaternion.Euler(0,90,0),Vector2.up,0,10,1,0,1).x,Is.EqualTo(10).Within(.0001));
            Call(state,"Reset");
            Assert.That(Step(Quaternion.identity,Vector2.up,0,10,1,2,.1f).z,Is.EqualTo(.2).Within(.0001));
            Call(state,"Reset");Assert.AreEqual(Vector3.zero,Step(Quaternion.identity,Vector2.zero,0,10,1,2,.1f));
        }
        [Test] public void UnlimitedPowerIsReversibleAndClaimsRewardsWithoutCreatingOverflow()
        {
            var root=new GameObject("Disposable power");var settings=ScriptableObject.CreateInstance(T("AirflowPrototype.AirflowMovementSettings"));
            try
            {
                settings.GetType().GetField("maxAirPower").SetValue(settings,100f);
                var power=root.AddComponent(T("AirflowPrototype.AirPower"));Call(power,"Configure",settings,true);Call(power,"Spend",100f);
                int changed=0;Action<float,float> listener=(a,b)=>changed++;power.GetType().GetEvent("Changed").AddEventHandler(power,listener);
                Set(power,"DeveloperUnlimited",true);Assert.AreEqual(100,Current(power));Assert.IsTrue((bool)Call(power,"Spend",1000f));
                var ticket=Activator.CreateInstance(T("AirflowPrototype.AirPowerReward"),Enum.Parse(T("AirflowPrototype.AirPowerRewardSource"),"AirNode"));
                Call(power,"GrantReward",ticket,500f);Call(power,"Restore",20f);Call(power,"Refill");
                Set(power,"DeveloperUnlimited",false);Assert.Zero(Current(power));Assert.AreEqual(2,changed);
                Call(power,"GrantReward",ticket,500f);Assert.Zero(Current(power),"developer reward cannot replay after override ends");
                Assert.IsTrue((bool)power.GetType().GetProperty("IsDepletedLocked").GetValue(power));
                power.GetType().GetEvent("Changed").RemoveEventHandler(power,listener);
            }
            finally{Object.DestroyImmediate(root);Object.DestroyImmediate(settings);}
        }
        [Test] public void UnlimitedReserveDoesNotSpendOrRefillPersistedReserve()
        {
            var root=new GameObject("Disposable reserve");var settings=ScriptableObject.CreateInstance(T("AirflowPrototype.AirflowMovementSettings"));
            using var service=new ProgressionService(new ProgressionDefinitions(),"player",new MemoryProgressionStore());
            try
            {
                var power=root.AddComponent(T("AirflowPrototype.AirPower"));Call(power,"Configure",settings,true);
                const string folder="Assets/WindrunnerFrontend/Daggers/Defaults/";
                var catalog=AssetDatabase.LoadMainAssetAtPath(folder+"Arsenal.asset");var pair=AssetDatabase.LoadMainAssetAtPath(folder+"Farseer's Daggers.asset");
                var rules=Activator.CreateInstance(T("Windrunner.Daggers.DaggerEquipment"),catalog,service,power);
                Assert.IsTrue((bool)Call(rules,"Equip",pair));service.SetDaggerReserve("farseer",7);
                Set(rules,"DeveloperUnlimitedReserve",true);Call(rules,"Listen",true);
                for(int i=0;i<3;i++)
                {
                    Call(power,"Spend",20f);Assert.IsTrue((bool)Call(rules,"TryActivate",true,i));
                    Assert.IsFalse((bool)Call(rules,"TryActivate",true,i));Assert.AreEqual(7,service.StoredDaggerReserve("farseer"));
                }
                var ticket=Activator.CreateInstance(T("AirflowPrototype.AirPowerReward"),Enum.Parse(T("AirflowPrototype.AirPowerRewardSource"),"SlingNode"));
                Call(power,"GrantReward",ticket,200f);Assert.AreEqual(7,service.StoredDaggerReserve("farseer"));
                Set(rules,"DeveloperUnlimitedReserve",false);Assert.AreEqual(7,Call(rules,"Stored",pair));Call(rules,"Listen",false);
            }
            finally{Object.DestroyImmediate(root);Object.DestroyImmediate(settings);}
        }
    }
}
