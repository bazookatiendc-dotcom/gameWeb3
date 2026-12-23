using System.Linq;
using TMPro;
using UnityEngine;

/// <summary>Bảng nhiệm vụ đang làm ở mép màn hình, kèm mũi tên và khoảng cách tới chỗ cần đến.</summary>
public class QuestTracker : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI objective;
    [SerializeField] private RectTransform arrow;
    [SerializeField] private TextMeshProUGUI distance;

    private QuestObjective current;
    private string giverId;       // NPC giao chương kế tiếp khi chưa nhận
    private Transform cached;
    private float retargetAt;

    private void Awake() => QuestManager.Changed += Refresh;
    private void Start() => Refresh();
    private void OnDestroy() => QuestManager.Changed -= Refresh;

    private void Refresh()
    {
        current = null;
        giverId = null;
        cached = null;
        retargetAt = 0f;

        var quest = Story.Current;
        panel.SetActive(QuestManager.Instance != null);
        if (QuestManager.Instance == null) return;
        if (quest == null)
        {
            title.text = "Cốt truyện đã hoàn thành";
            objective.text = "Gọi lại boss để săn Lõi Lửa và giáp NFT.";
            return;
        }

        title.text = $"Chương {Story.ChapterOf(quest.questID)}: {quest.title}";
        var active = QuestManager.Instance.activeQuests.Find(q => q.questID == quest.questID);
        if (active != null)
        {
            current = active.Current;
            objective.text = current != null ? current.Text : "";
        }
        else if (quest.objectives.Count > 0 && quest.objectives[0] is TalkObjective talk)
        {
            giverId = talk.npcID;
            objective.text = talk.Text;
        }
    }

    private void Update()
    {
        var player = PlayerStats.Instance;
        bool found = TryGetTarget(player != null ? player.transform.position : Vector3.zero, out Vector2 target);
        if (arrow.gameObject.activeSelf != found)
        {
            arrow.gameObject.SetActive(found);
            distance.gameObject.SetActive(found);
        }
        if (!found || player == null) return;

        Vector2 to = target - (Vector2)player.transform.position;
        arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg - 90f);
        string text = $"{to.magnitude:0}m";
        if (distance.text != text) distance.text = text;
    }

    private bool TryGetTarget(Vector2 from, out Vector2 target)
    {
        target = default;
        if (current is ReachLocationObjective reach)
        {
            target = reach.targetPosition;
            return true;
        }

        if (cached == null || Time.time >= retargetAt)
        {
            retargetAt = Time.time + 1f;
            cached = FindTarget(from);
        }
        if (cached != null)
        {
            target = cached.position;
            return true;
        }
        if (current is KillSpeciesObjective kill && GameData.Instance.Area(kill.areaId) is AreaData area)
        {
            target = area.arrival;
            return true;
        }
        return false;
    }

    private Transform FindTarget(Vector2 from)
    {
        string npc = giverId ?? (current as TalkObjective)?.npcID;
        if (npc != null)
            return FindObjectsByType<NPC_QuestGiver>(FindObjectsSortMode.None).FirstOrDefault(n => n.npcID == npc)?.transform;

        if (current is KillObjective kill)
            return FindObjectsByType<QuestEnemy>(FindObjectsSortMode.None).FirstOrDefault(e => e.enemyID == kill.targetEnemyInstanceID)?.transform;

        if (current is KillSpeciesObjective duel)
        {
            var spot = FindObjectsByType<DuelSpot>(FindObjectsSortMode.None).FirstOrDefault(d => d.Species == duel.species);
            if (spot != null) return spot.transform;
        }

        if (current is KillSpeciesObjective species)
            return FindObjectsByType<BaseEnemy>(FindObjectsSortMode.None).Where(e => e.Species == species.species && !e.IsDead)
                .OrderBy(e => ((Vector2)e.transform.position - from).sqrMagnitude).FirstOrDefault()?.transform;

        if (current is GearObjective gear && gear.goal == GearObjective.Goal.UpgradeTo)
            return FindObjectsByType<Merchant>(FindObjectsSortMode.None).OrderBy(m => ((Vector2)m.transform.position - from).sqrMagnitude).FirstOrDefault(m => m.name.StartsWith("Thợ rèn"))?.transform;
        return null;
    }
}
