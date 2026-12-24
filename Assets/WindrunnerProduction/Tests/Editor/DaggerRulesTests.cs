using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;
using Windrunner.Production.Progression;
using Object = UnityEngine.Object;

namespace Windrunner.Production.Tests
{
    public sealed class DaggerRulesTests
    {
        const string Folder="Assets/WindrunnerFrontend/Daggers/Defaults/";
        static Type Runtime(string name)=>Type.GetType(name+", Assembly-CSharp",true);
        static object Call(object target,string method,params object[] args)=>target.GetType().GetMethod(method).Invoke(target,args);
        static void Pairs(Object catalog,string field,params Object[] pairs)
        {
            var f=catalog.GetType().GetField(field);
            var array=Array.CreateInstance(f.FieldType.GetElementType(),pairs.Length);
            for(int i=0;i<pairs.Length;i++)array.SetValue(pairs[i],i);
            f.SetValue(catalog,array);
        }

        [Test] public void SerializedZoneTargetsShareOneContractAndEquipValidBladeAssets()
        {
            var catalog = AssetDatabase.LoadMainAssetAtPath(Folder+"Arsenal.asset");
            Assert.IsNull(Call(catalog,"ValidateSetup",false));
            foreach (string id in new[]{"training","carnage","farseer"})
            {
                var definition = (Object)Call(catalog,"Find",id);
                Assert.IsTrue(definition,id);
                using var pair = new SerializedObject(definition);
                Assert.AreEqual(id=="carnage"?1:0,pair.FindProperty("nodeAbility").intValue);
                Assert.IsTrue(pair.FindProperty("icon").objectReferenceValue,id);
                foreach (string field in new[]{"leftModel","rightModel"})
                {
                    var model = (GameObject)pair.FindProperty(field).objectReferenceValue;
                    Assert.IsTrue(model,id+" "+field);
                    var meshes = model.GetComponentsInChildren<MeshFilter>(true);
                    Assert.IsNotEmpty(meshes,id);
                    foreach(var mesh in meshes) Assert.IsTrue(mesh.sharedMesh,id);
                    var renderers = model.GetComponentsInChildren<Renderer>(true);
                    Assert.IsNotEmpty(renderers,id);
                    foreach(var renderer in renderers)
                        foreach(var material in renderer.sharedMaterials)
                            Assert.IsTrue(material && material.shader,id);
                }
            }

            const string path="Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity";
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if(opened) scene = EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            try
            {
                var nodeType = Runtime("AirflowPrototype.AirNode");
                var adapter = Runtime("AirflowPrototype.AirSlingNode");
                var nodes = scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren(nodeType,true)).ToArray();
                Assert.IsTrue(nodes.Any(n=>n.GetType()==nodeType));
                Assert.IsTrue(nodes.Any(n=>n.GetType()==adapter));
                foreach(var node in nodes)
                {
                    Assert.AreEqual(1,node.GetComponents(nodeType).Length,node.name);
                    using var data = new SerializedObject(node);
                    foreach(string property in new[]{"targetPoint","rewardMultiplier","landingPoint","health","impactVFX"})
                        Assert.IsNotNull(data.FindProperty(property),node.name+" "+property);
                    var field = data.GetIterator();
                    while(field.Next(true))
                        if(field.propertyType==SerializedPropertyType.ObjectReference && field.objectReferenceEntityIdValue!=default)
                            Assert.IsTrue(field.objectReferenceValue,node.name+" "+field.propertyPath);
                }
            }
            finally { if(opened)EditorSceneManager.CloseScene(scene,true); }
        }

        [Test] public void PairSaveMigratesOnceAndIndependentHandsKeepOneSharedReserve()
        {
            var original = new ProgressionState { playerId="hands" };
            original.daggers = new DaggerLoadout { initialized=true, equipped="farseer", sheathed=true };
            original.daggers.owned.Add("farseer");
            original.daggers.SetStored("farseer",13);
            var store = new MemoryProgressionStore();
            store.Commit(original);
            var catalog = AssetDatabase.LoadMainAssetAtPath(Folder+"Arsenal.asset");
            var rules = Runtime("Windrunner.Daggers.DaggerEquipment");
            var hand = Runtime("Windrunner.Daggers.DaggerHand");
            var left = Enum.Parse(hand,"LeftHand");
            var right = Enum.Parse(hand,"RightHand");
            var carnage = Call(catalog,"Find","carnage");
            Assert.IsNotNull(carnage);
            using (var service = new ProgressionService(new ProgressionDefinitions(),"hands",store))
            {
                var gear = Activator.CreateInstance(rules,catalog,service,null);
                Assert.AreEqual("farseer",service.LeftDagger);
                Assert.AreEqual("farseer",service.RightDagger);
                Assert.IsTrue(service.DaggersSheathed);
                CollectionAssert.AreEquivalent(new[]{"farseer","carnage"},service.ReadDaggers().owned);
                Assert.IsFalse((bool)Call(gear,"EquipHand",right,Call(catalog,"Find","training")));
                Assert.IsTrue((bool)Call(gear,"EquipHand",left,carnage));
                Assert.IsEmpty(service.EquippedDagger);
                service.OpenReserveFrame(123);
                service.CollectReserve("farseer",14,123);
                service.FlushPendingReserve();
            }
            using var loaded=new ProgressionService(new ProgressionDefinitions(),"hands",store);
            var restored=Activator.CreateInstance(rules,catalog,loaded,null);
            Assert.AreEqual("carnage",loaded.LeftDagger);
            Assert.AreEqual("farseer",loaded.RightDagger);
            Assert.AreEqual(14,loaded.StoredDaggerReserve("farseer"));
            Assert.IsTrue((bool)Call(restored,"EquipHand",right,carnage));
            Assert.AreEqual("carnage",loaded.EquippedDagger);
            Assert.IsTrue((bool)Call(restored,"EquipHand",left,null));
            Assert.IsEmpty(loaded.LeftDagger);
            Assert.AreEqual("carnage",loaded.RightDagger);
            Assert.AreEqual(1,loaded.ReadDaggers().owned.Count(x=>x=="carnage"));
        }

        [Test] public void SlingDrawTracksLastLaunchAndRespectsManualTransferAndReset()
        {
            var carry=Activator.CreateInstance(Runtime("Windrunner.Daggers.DaggerPlacement"),true);
            bool Due(float time)=>(bool)Call(carry,"DueToSheathe",time);
            bool Back(float progress)=>(bool)Call(carry,"Resolve",true,false,false,24f,.22f,
                "SheatheDaggers",progress,.6f,false);
            Assert.IsFalse(Due(100f));
            Call(carry,"Launched",10f,8f);
            Call(carry,"Launched",16f,8f);
            Call(carry,"CancelSling");
            Assert.IsFalse(Due(18f));
            Assert.IsFalse(Due(23.99f));
            Assert.IsTrue(Due(24f));
            Assert.IsFalse(Back(1),"Wait for the owner to finish an active throw before beginning the transfer.");
            Call(carry,"Begin","SheatheDaggers");
            Assert.IsFalse(Back(.59f));
            Assert.IsTrue(Back(.6f));
            Assert.IsFalse(Due(25f));

            Call(carry,"Launched",30f,2f);
            Assert.IsTrue(Due(32f));
            Call(carry,"Launched",33f,8f);
            Call(carry,"Begin","SheatheDaggers");
            Assert.IsTrue(Back(1));
            Assert.IsFalse(Due(42f));
            Call(carry,"Launched",40f,8f);
            Call(carry,"Reset");
            Assert.IsFalse(Due(50f));
            Assert.IsTrue(Back(1));
            Call(carry,"Launched",60f,0f);
            Assert.IsTrue(Back(1));
            Assert.IsFalse(Due(60f));
        }

        [Test] public void MissingDefinitionRetainsOwnershipAndCooldownAndRewardsGrantOnce()
        {
            var store=new MemoryProgressionStore();
            var prior=new ProgressionState{playerId="player"};
            prior.rewards.Add(new RewardClaim{id="example-grant",rewardId="example",kind="unlock",contentId="reward.wind",amount=1});
            store.Commit(prior);
            var catalog=Object.Instantiate(AssetDatabase.LoadMainAssetAtPath(Folder+"Arsenal.asset"));
            var pair=Object.Instantiate(AssetDatabase.LoadMainAssetAtPath(Folder+"Farseer's Daggers.asset"));
            var training=AssetDatabase.LoadMainAssetAtPath(Folder+"Training Daggers.asset");
            try
            {
                pair.GetType().GetField("unlockContentId").SetValue(pair,"reward.wind");
                Pairs(catalog,"pairs",training,pair);Pairs(catalog,"startingPairs",training);
                using var service=new ProgressionService(new ProgressionDefinitions(),"player",store);
                var rules=Activator.CreateInstance(Runtime("Windrunner.Daggers.DaggerEquipment"),catalog,service,null);
                int changes=0;service.Changed+=()=>changes++;
                Call(rules,"Synchronize");Assert.Zero(changes);
                Assert.AreEqual(1,service.ReadDaggers().owned.Count(id=>id=="farseer"));
                Assert.IsTrue((bool)Call(rules,"Equip",pair));
                var state=service.ReadDaggers();state.cooldowns.Add(new DaggerCooldown{effectId="second-wind",remaining=17});
                service.SaveDaggers(state);
                Pairs(catalog,"pairs",training,null);
                Assert.IsNull(Call(catalog,"ValidateSetup",true));
                Assert.IsNotNull(Call(catalog,"ValidateSetup",false));
                using var reopened=new ProgressionService(new ProgressionDefinitions(),"player",store);
                var recovered=Activator.CreateInstance(Runtime("Windrunner.Daggers.DaggerEquipment"),catalog,reopened,null);
                Assert.IsEmpty(reopened.EquippedDagger);Assert.IsTrue(reopened.OwnsDagger("farseer"));
                Assert.AreEqual(17,reopened.DaggerCooldownRemaining("second-wind"));
                Assert.IsFalse((bool)Call(recovered,"Equip",pair));
                Pairs(catalog,"pairs",training,pair);Call(recovered,"Synchronize");
                Assert.IsTrue((bool)Call(recovered,"Equip",pair));
                Assert.Zero(reopened.DaggerCooldownRemaining("second-wind"));
                Assert.Zero(reopened.StoredDaggerReserve("farseer"));
            }
            finally{Object.DestroyImmediate(catalog);Object.DestroyImmediate(pair);}
        }

        [Test] public void BonusCompletionUnlocksExistingDaggerExactlyOnceAcrossReload()
        {
            var store = new MemoryProgressionStore(); var definitions = BonusObjectiveTests.Definitions();
            var catalog = Object.Instantiate(AssetDatabase.LoadMainAssetAtPath(Folder + "Arsenal.asset"));
            var pair = Object.Instantiate(AssetDatabase.LoadMainAssetAtPath(Folder + "Farseer's Daggers.asset"));
            var training = AssetDatabase.LoadMainAssetAtPath(Folder + "Training Daggers.asset");
            try
            {
                pair.GetType().GetField("unlockContentId").SetValue(pair, "dagger-entitlement");
                Pairs(catalog, "pairs", training, pair); Pairs(catalog, "startingPairs", training);
                using (var service = new ProgressionService(definitions, "p", store))
                {
                    var equipment = Activator.CreateInstance(Runtime("Windrunner.Daggers.DaggerEquipment"), catalog, service, null);
                    Assert.IsFalse(service.OwnsDagger("farseer")); service.SetBonusPresence("bonus", this, true);
                    for (int i = 0; i < 2; i++) service.Observe(new GameplayFact { playerId = "p", occurrenceId = "bonus-death-" + i, targetId = "enemy-" + i, definitionId = "wolf", kind = FactKind.EnemyDefeated, verified = true });
                    Call(equipment, "Synchronize"); Call(equipment, "Synchronize");
                    Assert.AreEqual(1, service.ReadDaggers().owned.Count(id => id == "farseer")); Assert.IsEmpty(service.Snapshot().relationships);
                }
                using var loaded = new ProgressionService(definitions, "p", store);
                Activator.CreateInstance(Runtime("Windrunner.Daggers.DaggerEquipment"), catalog, loaded, null);
                Assert.AreEqual(1, loaded.ReadDaggers().owned.Count(id => id == "farseer")); Assert.AreEqual(1, loaded.Snapshot().rewards.Count);
            }
            finally { Object.DestroyImmediate(catalog); Object.DestroyImmediate(pair); }
        }

        [Test] public void OnlySelectedRewardSourceChargesAtConfiguredRatio()
        {
            var catalog=Object.Instantiate(AssetDatabase.LoadMainAssetAtPath(Folder+"Arsenal.asset"));
            var pair=Object.Instantiate(AssetDatabase.LoadMainAssetAtPath(Folder+"Farseer's Daggers.asset"));
            var effect=Object.Instantiate(AssetDatabase.LoadMainAssetAtPath(Folder+"Second Wind.asset"));
            var root=new GameObject("Resource test");
            var settings=ScriptableObject.CreateInstance(Runtime("AirflowPrototype.AirflowMovementSettings"));
            try
            {
                var source=Runtime("AirflowPrototype.AirPowerRewardSource");
                effect.GetType().GetField("eligibleSources").SetValue(effect,Enum.Parse(source,"SlingNode"));
                effect.GetType().GetField("storageRatio").SetValue(effect,.5f);
                pair.GetType().GetField("active").SetValue(pair,effect);
                Pairs(catalog,"pairs",pair);Pairs(catalog,"startingPairs",pair);
                catalog.GetType().GetField("initialPair").SetValue(catalog,pair);
                using var service=new ProgressionService(new ProgressionDefinitions(),"player",new MemoryProgressionStore());
                var power=root.AddComponent(Runtime("AirflowPrototype.AirPower"));
                Call(power,"Configure",settings,true);
                var rules=Activator.CreateInstance(Runtime("Windrunner.Daggers.DaggerEquipment"),catalog,service,power);
                Call(rules,"Listen",true);
                void Return(string kind)=>Call(power,"GrantReward",Activator.CreateInstance(Runtime("AirflowPrototype.AirPowerReward"),Enum.Parse(source,kind)),40f);
                Return("AirNode");Assert.Zero(service.StoredDaggerReserve("farseer"));
                Return("SlingNode");Assert.AreEqual(20,service.StoredDaggerReserve("farseer"));
                effect.GetType().GetField("capacity").SetValue(effect,8f);Call(rules,"Synchronize");
                Assert.AreEqual(8,service.StoredDaggerReserve("farseer"));
                Call(rules,"Listen",false);Return("SlingNode");Assert.AreEqual(8,service.StoredDaggerReserve("farseer"));
            }
            finally
            {
                Object.DestroyImmediate(root);Object.DestroyImmediate(settings);Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(pair);Object.DestroyImmediate(effect);
            }
        }

        [Test] public void OldSlotWithOnlyCooldownLoadsEmptyAndPreservesEquippedPair()
        {
            var loadout=new DaggerLoadout{initialized=true,equipped="farseer"};
            loadout.owned.Add("farseer");
            loadout.cooldowns.Add(new DaggerCooldown{effectId="second-wind",remaining=28f});
            string legacy=ProgressionCodec.Encode(new ProgressionState{playerId="player",daggers=loadout})
                .Replace(",\"reserves\":[]","");
            Assert.That(legacy,Does.Not.Contain("\"reserves\""));
            var store=new MemoryProgressionStore();store.Commit(ProgressionCodec.Decode(legacy));
            using var service=new ProgressionService(new ProgressionDefinitions(),"player",store);
            var catalog=AssetDatabase.LoadMainAssetAtPath(Folder+"Arsenal.asset");
            Activator.CreateInstance(Runtime("Windrunner.Daggers.DaggerEquipment"),catalog,service,null);
            Assert.AreEqual("farseer",store.Load().daggers.equipped);
            Assert.Zero(service.StoredDaggerReserve("farseer"));Assert.Zero(store.Load().daggers.Remaining("second-wind"));
        }

        [Test] public void RewardOverflowAndReleaseConserveEnergyAtLiveCapacity()
        {
            var root=new GameObject("Rule test player");
            var settings=ScriptableObject.CreateInstance(Runtime("AirflowPrototype.AirflowMovementSettings"));
            try
            {
                var power=root.AddComponent(Runtime("AirflowPrototype.AirPower"));
                var max=settings.GetType().GetField("maxAirPower");max.SetValue(settings,41f);
                Call(power,"Configure",settings,true);
                using var service=new ProgressionService(new ProgressionDefinitions(),"player",new MemoryProgressionStore());
                var catalog=AssetDatabase.LoadMainAssetAtPath(Folder+"Arsenal.asset");
                var rules=Activator.CreateInstance(Runtime("Windrunner.Daggers.DaggerEquipment"),catalog,service,power);
                Call(rules,"Equip",AssetDatabase.LoadMainAssetAtPath(Folder+"Farseer's Daggers.asset"));
                Call(rules,"Listen",true);Call(rules,"Listen",true);
                float Stored()=>service.StoredDaggerReserve("farseer");
                bool Press(bool allowed,int frame)=>(bool)Call(rules,"TryActivate",allowed,frame);
                object Reward(string source)=>Activator.CreateInstance(Runtime("AirflowPrototype.AirPowerReward"),
                    Enum.Parse(Runtime("AirflowPrototype.AirPowerRewardSource"),source));
                void Grant(object reward,float amount)=>Call(power,"GrantReward",reward,amount);
                Assert.IsFalse(Press(true,1));
                Call(power,"Spend",20f);
                var ticket=Reward("AirNode");
                Action<float,float> replay=(current,maximum)=>Grant(ticket,50);
                var changed=power.GetType().GetEvent("Changed");
                changed.AddEventHandler(power,replay);
                try { Grant(ticket,50); } finally { changed.RemoveEventHandler(power,replay); }
                Assert.AreEqual(30,Stored());Grant(ticket,50);Assert.AreEqual(30,Stored());
                Assert.IsFalse(Press(true,1));Assert.AreEqual(30,Stored());
                max.SetValue(settings,79f);
                Assert.IsFalse(Press(false,2));Assert.IsTrue(Press(true,2));
                Assert.AreEqual(71f,power.GetType().GetProperty("Current").GetValue(power));
                Assert.Zero(Stored());Call(power,"Refill");Call(power,"Restore",100f);Assert.Zero(Stored());
                Grant(Reward("SlingNode"),120);Assert.AreEqual(50,Stored());
                Call(power,"Spend",10f);Assert.IsFalse(Press(true,2));Assert.IsTrue(Press(true,3));
                Assert.AreEqual(79f,power.GetType().GetProperty("Current").GetValue(power));Assert.Zero(Stored());
                Call(rules,"Equip",AssetDatabase.LoadMainAssetAtPath(Folder+"Training Daggers.asset"));
                Grant(Reward("AirNode"),100);Assert.Zero(Stored());
                var far=AssetDatabase.LoadMainAssetAtPath(Folder+"Farseer's Daggers.asset");Call(rules,"Equip",far);
                Grant(Reward("AirNode"),33);Assert.AreEqual(33,Stored());
                var oversized=service.ReadDaggers();oversized.SetStored("farseer",88);service.SaveDaggers(oversized);
                Call(rules,"Synchronize");Assert.AreEqual(50,Stored());
                Call(rules,"Listen",false);
            }
            finally{Object.DestroyImmediate(root);Object.DestroyImmediate(settings);}
        }
    }
}
