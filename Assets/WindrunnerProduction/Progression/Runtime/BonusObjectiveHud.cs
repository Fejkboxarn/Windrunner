using System.Linq;
using UnityEngine;

namespace Windrunner.Production.Progression
{
    public sealed class BonusObjectiveHud : MonoBehaviour
    {
        public ProgressionActor actor;
        public ProgressionCatalog catalog;
        public BonusObjectiveRegion[] regions = System.Array.Empty<BonusObjectiveRegion>();
        ProgressionService owner;
        ProgressionState snapshot;
        string completed = "";
        float completedUntil;
        Vector2 contentScroll;
        public string DisplayedQuestId { get; private set; }
        public bool Visible => actor && actor.Input != null && !actor.Input.IsGameplayBlocked && !string.IsNullOrEmpty(DisplayedQuestId);
        public bool OccupiesHud => actor && actor.Input != null && !actor.Input.IsGameplayBlocked &&
            (!string.IsNullOrEmpty(DisplayedQuestId) || (!string.IsNullOrEmpty(completed) && Time.unscaledTime < completedUntil));
        public static Rect ScreenRect => UILayoutRuntime.Resolve(UIArtScreen.Hud,"bonus",new Rect(28,170,310,260));
        void Update()
        {
            if (owner != actor?.Service)
            {
                Unbind(); owner = actor?.Service;
                if (owner != null) { snapshot = owner.Snapshot(); owner.Changed += Refresh; }
            }
            DisplayedQuestId = regions.Where(r => r && r.isActiveAndEnabled && r.Inside && owner != null && owner.Status(r.questId) == QuestStatus.Active)
                .OrderByDescending(r => r.questId == snapshot?.trackedQuestId).ThenByDescending(r => r.displayPriority).ThenBy(r => r.questId, System.StringComparer.Ordinal).Select(r => r.questId).FirstOrDefault();
        }
        void Refresh()
        {
            var next = owner.Snapshot();
            foreach (var q in catalog.definitions.quests.Where(q => q.bonusObjective))
                if (next.quests.Any(r => r.id == q.id && r.status == QuestStatus.Completed) && !snapshot.quests.Any(r => r.id == q.id && r.status == QuestStatus.Completed))
                { completed = q.displayName; completedUntil = Time.unscaledTime + 4; }
            snapshot = next;
        }
        void Unbind() { if (owner != null) owner.Changed -= Refresh; owner = null; snapshot = null; completed = ""; DisplayedQuestId = null; }
        void OnDisable() => Unbind();
        void OnGUI()
        {
            if (!UILayoutRuntime.Visible(UIArtScreen.Hud,"bonus") || !catalog || !actor || actor.Input == null || actor.Input.IsGameplayBlocked || snapshot == null) return;
            var q = catalog.definitions.quests.Find(x => x.id == DisplayedQuestId);
            if (q == null && Time.unscaledTime >= completedUntil) return;
            var matrix = ProgressionUiTheme.BeginCanvas(UIArtScreen.BonusObjective);
            UIArtDrawing.Draw(ScreenRect,UIArtScreen.BonusObjective,UIArtPart.Panel);
            GUILayout.BeginArea(ScreenRect);
            contentScroll=GUILayout.BeginScrollView(contentScroll);
            UIArtDrawing.Label("BONUS OBJECTIVE",UIArtScreen.BonusObjective,UIArtPart.Icon,q==null?UIArtState.Completed:UIArtState.Normal,ProgressionUiTheme.Muted);
            if (q != null)
            {
                GUILayout.Label(q.displayName, ProgressionUiTheme.Heading);
                var record = snapshot.quests.Find(r => r.id == q.id);
                foreach (var group in q.groups)
                {
                    if (group.anyObjective) GUILayout.Label("Complete any one", ProgressionUiTheme.Muted);
                    foreach (var objective in group.objectives)
                        {
                        int count=record?.objectives.Find(o => o.id == objective.id)?.count ?? 0;
                        UIArtDrawing.Label(objective.description + ": " + count + "/" + objective.count, UIArtScreen.BonusObjective, UIArtPart.Objective, count>=objective.count?UIArtState.Completed:UIArtState.Normal, ProgressionUiTheme.Body);
                        }
                }
            }
            else GUILayout.Label(completed + " — Complete", ProgressionUiTheme.Heading);
            GUILayout.EndScrollView();GUILayout.EndArea(); GUI.matrix = matrix;
        }
    }
}
