using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AirflowPrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Windrunner.Production.Progression;

namespace Windrunner.Frontend.Editor
{
    /// <summary>Explicit, one-shot integration. Never generates terrain or changes existing actors.</summary>
    public static class BonusObjectiveIntegration
    {
        const string Hunt = "zone01-bonus-hunt", Collect = "zone01-bonus-supplies";
        public static void Install()
        {
            var scene = EditorSceneManager.OpenScene(PlayerSession.ZoneScene);
            var roots = scene.GetRootGameObjects();
            var actor = roots.SelectMany(g => g.GetComponentsInChildren<ProgressionActor>(true)).Single();
            var session = roots.SelectMany(g => g.GetComponentsInChildren<PlayerSession>(true)).Single();
            var enemies = roots.SelectMany(g => g.GetComponentsInChildren<EnemyProgressionAdapter>(true)).Where(e => e.actor == actor).ToArray();
            if (enemies.Length < 3) throw new InvalidOperationException("Need three existing production enemies; no enemies will be generated.");
            var catalog = session.catalog;
            if (catalog.definitions.quests.Any(q => q.id == Hunt || q.id == Collect)) throw new InvalidOperationException("Examples already installed; refusing to overwrite.");
            var definitions = JsonUtility.FromJson<ProgressionDefinitions>(JsonUtility.ToJson(catalog.definitions));
            QuestDefinition Quest(string id, string title, ObjectiveDefinition objective) => new QuestDefinition {
                id = id, displayName = title, description = "Optional development example. One completion per save; no gameplay reward configured.", kind = QuestKind.Optional,
                bonusObjective = true, automaticTurnIn = true, groups = new List<ObjectiveGroup> { new ObjectiveGroup { id = "requirements", objectives = new List<ObjectiveDefinition> { objective } } } };
            definitions.quests.Add(Quest(Hunt, "Bonus — Basin creatures", new ObjectiveDefinition { id = "defeat", description = "Defeat qualifying creatures", kind = FactKind.EnemyDefeated,
                definitionId = enemies[0].enemyDefinitionId, alternativeDefinitionIds = enemies.Select(e => e.enemyDefinitionId).Distinct().ToList(), count = 3,
                regionId = enemies[0].region ? enemies[0].region.areaId : enemies[0].regionId }));
            definitions.quests.Add(Quest(Collect, "Bonus — Practice supplies", new ObjectiveDefinition { id = "collect", description = "Collect practice objects", kind = FactKind.ItemCollected,
                definitionId = "bonus-practice-supply", count = 3, uniqueTargets = true }));
            var errors = ProgressionValidation.Validate(definitions);
            if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));
            var world = roots.Single(g => g.name == "WorldRoot").transform;
            var group = new GameObject("BonusObjectives — Optional examples"); group.transform.SetParent(world, false);
            var bounds = new Bounds(enemies[0].transform.position, Vector3.zero);
            foreach (var enemy in enemies) bounds.Encapsulate(enemy.transform.position);
            BonusObjectiveRegion Region(string name, string id, Vector3 position, Vector3 size)
            {
                var go = new GameObject(name); go.transform.SetParent(group.transform, false); go.transform.position = position;
                var r = go.AddComponent<BonusObjectiveRegion>(); r.questId = id; r.actor = actor; r.size = size; return r;
            }
            var hunt = Region("Basin creatures — uses existing encounter", Hunt, bounds.center, Vector3.Max(bounds.size + new Vector3(16, 14, 16), new Vector3(20, 14, 20)));
            var terrain = roots.SelectMany(g => g.GetComponentsInChildren<Terrain>(true)).First();
            var location = bounds.center + Vector3.right * (bounds.extents.x + 16);
            location.y = terrain.SampleHeight(location) + terrain.transform.position.y + 1;
            var collect = Region("Practice supplies — development placeholders", Collect, location, new Vector3(16, 12, 16));
            var existing = roots.SelectMany(g => g.GetComponentsInChildren<TimedRetrieval>(true)).First();
            var renderer = existing.itemModel.GetComponentInChildren<Renderer>();
            for (int i = 0; i < 3; i++)
            {
                var observer = new GameObject("Practice supply " + (i + 1)); observer.transform.SetParent(collect.transform, false);
                var item = GameObject.CreatePrimitive(PrimitiveType.Sphere); item.name = "Collectible placeholder"; item.transform.SetParent(observer.transform, false);
                var p = location + new Vector3((i - 1) * 3, 0, (i % 2) * 3);
                p.y = terrain.SampleHeight(p) + terrain.transform.position.y + .6f; item.transform.position = p; item.transform.localScale = Vector3.one * .8f;
                item.GetComponent<Renderer>().sharedMaterial = renderer.sharedMaterial;
                item.GetComponent<Collider>().isTrigger = true;
                var interaction = item.AddComponent<BonusObjectiveCollectible>(); interaction.questId = Collect; interaction.objectiveId = "collect";
                interaction.stableId = "bonus-supply-" + i; interaction.definitionId = "bonus-practice-supply";
                interaction.factKind = FactKind.ItemCollected; interaction.persistent = true; interaction.prompt = "Collect practice supply"; interaction.range = 4;
                var view = observer.AddComponent<ProgressionFactView>(); view.actor = actor; view.stableObjectId = interaction.stableId; view.presentation = item;
            }
            var hud = actor.gameObject.AddComponent<BonusObjectiveHud>(); hud.actor = actor; hud.catalog = catalog; hud.regions = new[] { hunt, collect };
            var journal = actor.GetComponent<ProgressionJournal>();
            journal.bonusHud = hud;
            journal.objectiveAnchors = journal.objectiveAnchors.Concat(new[] {
                new ObjectiveAnchor { questId = Hunt, objectiveId = "defeat", anchor = hunt.transform, label = "Basin creatures" },
                new ObjectiveAnchor { questId = Collect, objectiveId = "collect", anchor = collect.transform, label = "Practice supplies" }
            }).ToArray();
            catalog.definitions = definitions; EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssetIfDirty(catalog);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save examples.");
            Validate();
        }
        public static void Validate()
        {
            var scene = EditorSceneManager.OpenScene(PlayerSession.ZoneScene);
            var roots = scene.GetRootGameObjects();
            var session = roots.SelectMany(g => g.GetComponentsInChildren<PlayerSession>(true)).Single();
            var errors = AirflowPrototype.EditorTools.ProgressionSceneValidation.Validate(scene);
            errors.AddRange(ProgressionValidation.Validate(session.catalog.definitions, true));
            var regions = roots.SelectMany(g => g.GetComponentsInChildren<BonusObjectiveRegion>(true)).ToArray();
            if (regions.Length != 2 || regions.Any(r => !r.actor || !session.catalog.definitions.quests.Any(q => q.id == r.questId && q.bonusObjective))) errors.Add("Invalid example regions.");
            if (session.catalog.definitions.quests.Count(q => q.kind == QuestKind.Story) != 4) errors.Add("Story quest count changed.");
            foreach (var root in roots)
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) > 0) errors.Add("Missing script: " + transform.name);
            if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));
            var routes = roots.Single(g => g.name == "WorldRoot").transform.Find("Traversal/AirNodes");
            foreach (Transform route in routes)
            {
                var nodes = route.GetComponentsInChildren<AirNode>(true);
                for (int i = 1; i < nodes.Length; i++)
                {
                    float gap = Vector3.Distance(nodes[i - 1].TargetPosition, nodes[i].TargetPosition);
                    if (gap > 35) Debug.Log("EXISTING AUTHORING GAP: " + route.name + " / " + nodes[i - 1].name + " -> " + nodes[i].name + " = " + gap.ToString("F2") + "m; nodes unchanged by bonus integration.");
                }
            }
            Debug.Log("BONUS VALIDATION: two regions, original four story quests and scene references passed.");
        }
        public static void MakeExamplePickupsNonBlocking()
        {
            var scene = EditorSceneManager.OpenScene(PlayerSession.ZoneScene);
            var pickups = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BonusObjectiveCollectible>(true)).Where(p => p.questId == Collect).ToArray();
            if (pickups.Length != 3) throw new InvalidOperationException("Expected only the three example pickups.");
            foreach (var pickup in pickups) pickup.GetComponent<Collider>().isTrigger = true;
            var actor = pickups[0].transform.parent.GetComponent<ProgressionFactView>().actor;
            actor.GetComponent<ProgressionJournal>().bonusHud = actor.GetComponent<BonusObjectiveHud>();
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save pickup trigger flags.");
            Validate();
        }
        [Serializable] sealed class BuildEvidence
        {
            public string result; public int errors, warnings; public double seconds; public ulong bytes; public string[] warningDetails;
        }
        public static void Build()
        {
            Validate(); Directory.CreateDirectory("Builds/BonusObjectives");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = "Builds/BonusObjectives/Windrunner.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development });
            Debug.Log("BONUS BUILD: " + report.summary.result + " errors=" + report.summary.totalErrors + " warnings=" + report.summary.totalWarnings);
            Directory.CreateDirectory("Logs/BonusObjectives");
            File.WriteAllText("Logs/BonusObjectives/build-result.json", JsonUtility.ToJson(new BuildEvidence {
                result = report.summary.result.ToString(), errors = (int)report.summary.totalErrors, warnings = (int)report.summary.totalWarnings,
                seconds = report.summary.totalTime.TotalSeconds, bytes = report.summary.totalSize,
                warningDetails = report.steps.SelectMany(s => s.messages).Where(m => m.type == LogType.Warning).Select(m => m.content).Distinct().ToArray()
            }, true));
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new InvalidOperationException("Build failed.");
        }
    }
}
