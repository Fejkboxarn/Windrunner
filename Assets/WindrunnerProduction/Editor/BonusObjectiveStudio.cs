using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using Windrunner.Production.Progression;

namespace Windrunner.Production.Editor
{
    public sealed class BonusObjectiveStudio : EditorWindow
    {
        ProgressionCatalog catalog;
        ProgressionActor actor;
        int selected, template;
        UnityEngine.Object rewardEquipment;
        GameObject collectiblePrefab;
        int collectibleRequirement;
        Vector2 scroll;
        readonly string[] templates = { "Kill X Creatures", "Collect X Objects", "Catch X Moving Targets", "Kill + Collect", "Kill + Catch" };
        [MenuItem("Tools/Windrunner/Quest Authoring/Bonus Objectives")]
        public static void Open() => GetWindow<BonusObjectiveStudio>("Bonus Objectives");
        void OnEnable() => catalog = AssetDatabase.LoadAssetAtPath<ProgressionCatalog>("Assets/WindrunnerProduction/World/Zone01Catalog.asset");
        void OnGUI()
        {
            EditorGUILayout.HelpBox("Optional area quests use the production catalog and save ledger. XP / numeric reputation and repeatability are unavailable. Editing does not alter terrain. Save validates the complete catalog.", MessageType.Info);
            catalog = (ProgressionCatalog)EditorGUILayout.ObjectField("Production catalog", catalog, typeof(ProgressionCatalog), false);
            actor = (ProgressionActor)EditorGUILayout.ObjectField("Region's player", actor, typeof(ProgressionActor), true);
            if (!catalog) return;
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                template = EditorGUILayout.Popup("Starter template", template, templates);
                if (GUILayout.Button("Create Bonus Objective"))
                {
                    Undo.RecordObject(catalog, "Create bonus objective");
                    catalog.definitions.quests.Add(CreateTemplate(template)); EditorUtility.SetDirty(catalog);
                    selected = catalog.definitions.quests.Count(q => q.bonusObjective) - 1;
                }
                var bonuses = catalog.definitions.quests.Where(q => q.bonusObjective).ToArray();
                if (bonuses.Length == 0) return;
                selected = EditorGUILayout.Popup("Activity", Mathf.Clamp(selected, 0, bonuses.Length - 1), bonuses.Select(q => q.displayName).ToArray());
                var quest = bonuses[selected];
                if (GUILayout.Button("Duplicate activity with new identity"))
                {
                    Undo.RecordObject(catalog, "Duplicate bonus objective");
                    var copy = JsonUtility.FromJson<QuestDefinition>(JsonUtility.ToJson(quest));
                    copy.id = "bonus-" + Guid.NewGuid().ToString("N"); copy.displayName += " Copy";
                    catalog.definitions.quests.Add(copy); EditorUtility.SetDirty(catalog);
                }
                var serialized = new SerializedObject(catalog); serialized.Update();
                var q = serialized.FindProperty("definitions.quests").GetArrayElementAtIndex(catalog.definitions.quests.IndexOf(quest));
                scroll = EditorGUILayout.BeginScrollView(scroll);
                EditorGUILayout.LabelField("Stable save identity", quest.id);
                foreach (string field in new[] { "displayName", "description", "bonusExitPolicy", "requiresQuests" })
                    EditorGUILayout.PropertyField(q.FindPropertyRelative(field), true);
                var groups = q.FindPropertyRelative("groups");
                for (int g = 0; g < groups.arraySize; g++)
                {
                    var group = groups.GetArrayElementAtIndex(g);
                    EditorGUILayout.Space(); EditorGUILayout.LabelField("Stage " + (g + 1), EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(group.FindPropertyRelative("requiresGroups"), new GUIContent("Required earlier stage IDs"), true);
                    EditorGUILayout.PropertyField(group.FindPropertyRelative("anyObjective"), new GUIContent("Any requirement (otherwise all)"));
                    EditorGUILayout.LabelField("Stage ID", group.FindPropertyRelative("id").stringValue);
                    var objectives = group.FindPropertyRelative("objectives");
                    for (int i = 0; i < objectives.arraySize; i++)
                    {
                        var objective = objectives.GetArrayElementAtIndex(i);
                        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                        foreach (string field in new[] { "description", "kind", "definitionId", "alternativeDefinitionIds", "regionId", "count", "uniqueTargets", "guidance" })
                            EditorGUILayout.PropertyField(objective.FindPropertyRelative(field), true);
                        bool remove = GUILayout.Button("Remove requirement");
                        EditorGUILayout.EndVertical();
                        if (remove) { objectives.DeleteArrayElementAtIndex(i); break; }
                    }
                    if (GUILayout.Button("Add requirement to stage " + (g + 1)))
                    {
                        serialized.ApplyModifiedProperties(); Undo.RecordObject(catalog, "Add requirement");
                        quest.groups[g].objectives.Add(new ObjectiveDefinition { id = Guid.NewGuid().ToString("N"), definitionId = "assign-definition", description = "New requirement" });
                        EditorUtility.SetDirty(catalog); GUIUtility.ExitGUI();
                    }
                }
                if (GUILayout.Button("Add sequential stage"))
                {
                    serialized.ApplyModifiedProperties(); Undo.RecordObject(catalog, "Add stage");
                    quest.groups.Add(new ObjectiveGroup { id = "stage-" + Guid.NewGuid().ToString("N"), requiresGroups = new List<string> { quest.groups.Last().id },
                        objectives = new List<ObjectiveDefinition> { new ObjectiveDefinition { id = Guid.NewGuid().ToString("N"), definitionId = "assign-definition", description = "New requirement" } } });
                    EditorUtility.SetDirty(catalog); GUIUtility.ExitGUI();
                }
                EditorGUILayout.PropertyField(q.FindPropertyRelative("rewards"), new GUIContent("Existing reward IDs"), true);
                rewardEquipment = EditorGUILayout.ObjectField("Dagger unlock asset", rewardEquipment, typeof(ScriptableObject), false);
                using (new EditorGUI.DisabledScope(!rewardEquipment))
                    if (GUILayout.Button("Add dagger ownership reward"))
                    {
                        var content = new SerializedObject(rewardEquipment).FindProperty("unlockContentId");
                        if (content == null || string.IsNullOrWhiteSpace(content.stringValue))
                            EditorUtility.DisplayDialog("Unsupported equipment", "Select an existing dagger pair with a configured unlockContentId.", "OK");
                        else
                        {
                            serialized.ApplyModifiedProperties(); Undo.RecordObject(catalog, "Add dagger unlock reward");
                            var reward = new RewardDefinition { id = "bonus-reward-" + Guid.NewGuid().ToString("N"), kind = "unlock", contentId = content.stringValue };
                            catalog.definitions.rewards.Add(reward); quest.rewards.Add(reward.id); EditorUtility.SetDirty(catalog); GUIUtility.ExitGUI();
                        }
                    }
                foreach (string reward in quest.rewards)
                {
                    var r = catalog.definitions.rewards.Find(x => x.id == reward);
                    EditorGUILayout.HelpBox(r == null ? "Missing reward: " + reward : r.kind + " → " + r.contentId + " × " + r.amount + (r.kind == "unlock" ? " (durable entitlement)" : " — UNSUPPORTED"), r?.kind == "unlock" ? MessageType.Info : MessageType.Error);
                }
                EditorGUILayout.HelpBox("Dagger rewards use the existing pair's unlockContentId and an unlock reward. Already-owned pairs remain owned once. XP and numeric reputation are unsupported. Author other shared unlock rewards in Progression Studio.", MessageType.Info);
                EditorGUILayout.EndScrollView(); serialized.ApplyModifiedProperties();
                if (GUILayout.Button("Validate and Save"))
                {
                    var errors = ProgressionValidation.Validate(catalog.definitions);
                    errors.AddRange(ValidateScene(quest));
                    if (errors.Count != 0) EditorUtility.DisplayDialog("Configuration needs attention", string.Join("\n", errors), "OK");
                    else AssetDatabase.SaveAssetIfDirty(catalog);
                }
                using (new EditorGUI.DisabledScope(!actor))
                    if (GUILayout.Button("Create editable activation region for selected activity"))
                    {
                        var go = new GameObject("Bonus — " + quest.displayName); Undo.RegisterCreatedObjectUndo(go, "Create bonus region");
                        var region = go.AddComponent<BonusObjectiveRegion>(); region.actor = actor; region.questId = quest.id;
                        var hud = actor.GetComponent<BonusObjectiveHud>();
                        if (!hud) hud = Undo.AddComponent<BonusObjectiveHud>(actor.gameObject);
                        Undo.RecordObject(hud, "Bind bonus HUD"); hud.actor = actor; hud.catalog = catalog;
                        hud.regions = hud.regions.Concat(new[] { region }).ToArray(); EditorUtility.SetDirty(hud);
                        var journal = actor.GetComponent<ProgressionJournal>();
                        if (journal) { Undo.RecordObject(journal, "Bind bonus HUD layout"); journal.bonusHud = hud; EditorUtility.SetDirty(journal); }
                        go.transform.position = actor.Position; Selection.activeGameObject = go;
                    }
                var collectibles = quest.groups.SelectMany(g => g.objectives).Where(o => o.kind == FactKind.ItemCollected).ToArray();
                if (collectibles.Length > 0)
                {
                    collectibleRequirement = EditorGUILayout.Popup("Collection requirement", Mathf.Clamp(collectibleRequirement, 0, collectibles.Length - 1), collectibles.Select(o => o.description).ToArray());
                    collectiblePrefab = (GameObject)EditorGUILayout.ObjectField("Pickup prefab (optional)", collectiblePrefab, typeof(GameObject), false);
                    using (new EditorGUI.DisabledScope(!actor))
                        if (GUILayout.Button("Place bound collectible at player (Undo supported)"))
                            PlaceCollectible(actor, quest.id, collectibles[collectibleRequirement], collectiblePrefab);
                }
            }
        }
        public static List<string> ValidateScene(QuestDefinition quest)
        {
            var warnings = new List<string>();
            var regions = UnityEngine.Object.FindObjectsByType<BonusObjectiveRegion>(FindObjectsInactive.Include).Where(r => r.questId == quest.id).ToArray();
            if (regions.Length == 0) warnings.Add("No activation region for this activity in the loaded scenes.");
            if (regions.Any(r => !r.actor)) warnings.Add("An activation region has no production player binding.");
            var behaviours = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include);
            foreach (var objective in quest.groups.SelectMany(g => g.objectives))
            {
                var definitions = new HashSet<string>(objective.alternativeDefinitionIds ?? new List<string>()) { objective.definitionId };
                bool found = false;
                foreach (var behaviour in behaviours)
                {
                    if (!behaviour) continue;
                    if (objective.kind == FactKind.ItemCollected && behaviour is ProgressionInteraction interaction && interaction.factKind == FactKind.ItemCollected && definitions.Contains(interaction.definitionId)) found = true;
                    if (objective.kind == FactKind.EnemyDefeated)
                    {
                        var id = new SerializedObject(behaviour).FindProperty("enemyDefinitionId");
                        if (id != null && id.propertyType == SerializedPropertyType.String && definitions.Contains(id.stringValue)) found = true;
                    }
                    if (objective.kind == FactKind.TraversalCompleted)
                    {
                        var profile = new SerializedObject(behaviour).FindProperty("profile");
                        if (profile != null && profile.propertyType == SerializedPropertyType.ObjectReference && profile.objectReferenceValue)
                        {
                            var challenge = new SerializedObject(profile.objectReferenceValue).FindProperty("definition.challengeId");
                            if (challenge != null && definitions.Contains(challenge.stringValue)) found = true;
                        }
                    }
                }
                if (!found) warnings.Add(objective.description + ": no matching configured target in the loaded scenes. Assign targets before testing.");
            }
            return warnings;
        }
        public static GameObject PlaceCollectible(ProgressionActor actor, string questId, ObjectiveDefinition objective, GameObject prefab)
        {
            if (!actor || objective.kind != FactKind.ItemCollected || string.IsNullOrWhiteSpace(objective.definitionId) || objective.definitionId == "assign-definition")
                throw new InvalidOperationException("Assign a player and a valid collection definition before placement.");
            var root = new GameObject("Bonus pickup — " + objective.description); Undo.RegisterCreatedObjectUndo(root, "Place bonus collectible");
            root.transform.position = actor.Position + actor.transform.forward * 2;
            var item = prefab ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
            if (!prefab) { item.name = "Development pickup placeholder"; item.transform.SetParent(root.transform, false); item.transform.localScale = Vector3.one * .6f; item.GetComponent<Collider>().isTrigger = true; }
            if (item.GetComponentsInChildren<ProgressionInteraction>(true).Length != 0)
            { Undo.DestroyObjectImmediate(root); throw new InvalidOperationException("Prefab already owns an interaction. Configure that existing interaction instead of adding a duplicate."); }
            if (item.GetComponentsInChildren<Collider>(true).Length == 0) item.AddComponent<SphereCollider>();
            var interaction = item.AddComponent<BonusObjectiveCollectible>();
            interaction.questId = questId; interaction.objectiveId = objective.id;
            interaction.definitionId = objective.definitionId; interaction.regionId = objective.regionId;
            interaction.stableId = "bonus-item-" + Guid.NewGuid().ToString("N"); interaction.factKind = FactKind.ItemCollected;
            interaction.persistent = true; interaction.prompt = "Collect";
            var view = root.AddComponent<ProgressionFactView>(); view.actor = actor; view.stableObjectId = interaction.stableId; view.presentation = item;
            Selection.activeGameObject = root; return root;
        }
        public static QuestDefinition CreateTemplate(int index)
        {
            var q = new QuestDefinition { id = "bonus-" + Guid.NewGuid().ToString("N"), displayName = "New bonus activity", kind = QuestKind.Optional, bonusObjective = true, automaticTurnIn = true };
            var group = new ObjectiveGroup { id = "stage-1" }; q.groups.Add(group);
            void Add(FactKind kind) => group.objectives.Add(new ObjectiveDefinition { id = Guid.NewGuid().ToString("N"), kind = kind, definitionId = "assign-definition", description = kind == FactKind.EnemyDefeated ? "Defeat creatures" : kind == FactKind.ItemCollected ? "Collect objects" : "Catch moving targets", count = 3, uniqueTargets = kind == FactKind.ItemCollected });
            Add(index == 1 ? FactKind.ItemCollected : index == 2 ? FactKind.TraversalCompleted : FactKind.EnemyDefeated);
            if (index >= 3) Add(index == 3 ? FactKind.ItemCollected : FactKind.TraversalCompleted);
            return q;
        }
    }
    [CustomEditor(typeof(BonusObjectiveRegion))]
    public sealed class BonusObjectiveRegionEditor : UnityEditor.Editor
    {
        readonly BoxBoundsHandle box = new BoxBoundsHandle();
        readonly SphereBoundsHandle sphere = new SphereBoundsHandle();
        void OnSceneGUI()
        {
            var region = (BonusObjectiveRegion)target;
            using (new Handles.DrawingScope(region.transform.localToWorldMatrix))
            {
                EditorGUI.BeginChangeCheck();
                if (region.sphere) { sphere.center = region.center; sphere.radius = region.radius; sphere.DrawHandle(); }
                else { box.center = region.center; box.size = region.size; box.DrawHandle(); }
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(region, "Resize bonus activation region");
                    region.center = region.sphere ? sphere.center : box.center;
                    if (region.sphere) region.radius = Mathf.Max(.1f, sphere.radius); else region.size = Vector3.Max(Vector3.one * .1f, box.size);
                    EditorUtility.SetDirty(region);
                }
            }
        }
    }
}
