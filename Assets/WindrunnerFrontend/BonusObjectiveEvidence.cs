using System;
using System.Collections;
using System.IO;
using System.Linq;
using AirflowPrototype;
using UnityEngine;
using UnityEngine.SceneManagement;
using Windrunner.Production.Progression;
using Windrunner.Production.Progression.Activities;
using Windrunner.Activities;
using System.Collections.Generic;

namespace Windrunner.Frontend
{
    /// <summary>Explicit command-line-only disposable evidence run. Never opens or saves a playthrough slot.</summary>
    [AddComponentMenu("")]
    public sealed class BonusObjectiveEvidence : MonoBehaviour
    {
        string folder;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartRequested()
        {
            if (!Debug.isDebugBuild || Application.isEditor) return;
            const string prefix = "--bonus-objective-evidence=";
            string argument = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith(prefix, StringComparison.Ordinal));
            if (argument == null) return;
            var go = new GameObject("Disposable bonus evidence"); DontDestroyOnLoad(go);
            go.AddComponent<BonusObjectiveEvidence>().folder = argument.Substring(prefix.Length);
        }
        IEnumerator Start()
        {
            if (!Debug.isDebugBuild || Application.isEditor || string.IsNullOrEmpty(folder)) yield break;
            Directory.CreateDirectory(folder);
            var title = FindObjectsByType<PlayerSession>().Single();
            if (!title.IsTitle || title.Progression != null) throw new InvalidOperationException("Start evidence from the title scene with no playthrough.");
            // Standalone memory only: exercise capture/reward presentation without adding a third production example.
            var definitions = JsonUtility.FromJson<ProgressionDefinitions>(JsonUtility.ToJson(title.catalog.definitions));
            definitions.challenges.Add(new ChallengeDefinition { id = "evidence-capture", resultKind = FactKind.TraversalCompleted });
            definitions.rewards.Add(new RewardDefinition { id = "evidence-reward", contentId = "evidence-disposable-entitlement" });
            definitions.quests.Add(new QuestDefinition { id = "evidence-bonus", displayName = "Capture validation (disposable)", kind = QuestKind.Optional, bonusObjective = true, automaticTurnIn = true,
                rewards = new List<string> { "evidence-reward" }, groups = new List<ObjectiveGroup> { new ObjectiveGroup { id = "capture", objectives = new List<ObjectiveDefinition> {
                    new ObjectiveDefinition { id = "catch", description = "Catch moving targets", kind = FactKind.TraversalCompleted, definitionId = "evidence-capture", count = 2 } } } } });
            title.catalog.definitions = definitions;
            yield return SceneManager.LoadSceneAsync(PlayerSession.ZoneScene);
            yield return null;
            var actor = FindObjectsByType<ProgressionActor>().Single();
            var session = FindObjectsByType<PlayerSession>().Single();
            if (session.SlotId != null) throw new InvalidOperationException("Evidence requires an unsaved memory session.");
            var motor = actor.GetComponent<PlayerMotor>(); if (motor) motor.enabled = false;
            var regions = FindObjectsByType<BonusObjectiveRegion>();
            var hunt = regions.Single(r => r.questId == "zone01-bonus-hunt");
            var collect = regions.Single(r => r.questId == "zone01-bonus-supplies");
            void Move(Vector3 position)
            {
                var controller = actor.GetComponent<CharacterController>(); if (controller) controller.enabled = false;
                actor.transform.position = position; if (controller) controller.enabled = true;
                foreach (var r in regions) r.Sample();
            }
            IEnumerator Capture(string name)
            {
                for (int i = 0; i < 30; i++) yield return null;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
                for (int i = 0; i < 10; i++) yield return null;
            }
            Move(hunt.transform.position); actor.Service.Accept("basin-hunt"); actor.Service.Track("basin-hunt");
            yield return Capture("01-entry");
            actor.Service.Observe(new GameplayFact { occurrenceId = "evidence-kill-1", playerId = actor.Service.PlayerId, targetId = "evidence-1", definitionId = "basin-creature", regionId = "North Basin", kind = FactKind.EnemyDefeated, verified = true });
            yield return Capture("02-shared-story-and-bonus-progress");
            Move(hunt.transform.position + Vector3.right * (hunt.size.x + 20)); yield return Capture("03-outside");
            Move(hunt.transform.position); yield return Capture("04-reentry-preserves-progress");
            Move(collect.transform.position);
            var items = FindObjectsByType<BonusObjectiveCollectible>().OrderBy(i => i.stableId).ToArray();
            for (int i = 0; i < items.Length; i++)
            {
                Move(items[i].transform.position);
                if (!items[i].TryUse(actor, InteractionChannel.Input)) throw new InvalidOperationException("Evidence pickup rejected.");
                yield return Capture(i == items.Length - 1 ? "06-collection-complete" : "05-collection-progress-" + i);
            }
            var evidenceRegion = new GameObject("Disposable capture region").AddComponent<BonusObjectiveRegion>();
            evidenceRegion.transform.position = actor.Position; evidenceRegion.actor = actor; evidenceRegion.questId = "evidence-bonus"; evidenceRegion.Sample();
            var hud = actor.GetComponent<BonusObjectiveHud>(); hud.regions = hud.regions.Concat(new[] { evidenceRegion }).ToArray();
            var hostObject = new GameObject("Disposable production pursuit"); hostObject.SetActive(false); hostObject.transform.position = actor.Position;
            var target = GameObject.CreatePrimitive(PrimitiveType.Sphere); target.name = "Capture placeholder"; target.transform.SetParent(hostObject.transform, false);
            var profile = ScriptableObject.CreateInstance<PursuitProfile>(); profile.definition.challengeId = "evidence-capture";
            profile.definition.mode = PursuitMode.Air; profile.definition.capture = ActivationMethod.Interact; profile.definition.captureRadius = 5;
            profile.definition.speed = 1; profile.definition.startDistance = 2; profile.definition.nearMiss = false; profile.definition.maxSeconds = 0;
            profile.definition.points.Add(new PursuitWaypoint()); profile.definition.points.Add(new PursuitWaypoint { position = Vector3.forward * 10 });
            var host = hostObject.AddComponent<PursuitHost>(); host.profile = profile; host.actor = actor; host.target = target.transform;
            host.requiredActiveQuest = "evidence-bonus"; host.requiredObjectiveId = "catch"; hostObject.SetActive(true);
            yield return Capture("07-moving-target-active");
            for (int i = 0; i < 2; i++)
            {
                if (i != 0 && !host.Begin()) throw new InvalidOperationException("Capture retry could not start.");
                if (!host.TryUse(actor, InteractionChannel.Input)) throw new InvalidOperationException("Real pursuit interaction rejected.");
                yield return Capture(i == 0 ? "08-moving-target-progress" : "09-capture-complete-and-reward");
            }
            if (!actor.Service.HasUnlock("evidence-disposable-entitlement")) throw new InvalidOperationException("Missing disposable reward transaction.");
            File.WriteAllText(Path.Combine(folder, "result.txt"), "Rendered production Zone01 HUD. Unsaved memory session. Kill progress uses injected verified facts; collections and moving captures use actual TryUse. Capture definition and unlock are standalone-memory fixtures, not production content or a real save. No manual gameplay acceptance implied.\n" + JsonUtility.ToJson(actor.Service.Snapshot(), true));
            Application.Quit(0);
        }
    }
}
