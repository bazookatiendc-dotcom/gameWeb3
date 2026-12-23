using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Sổ nhiệm vụ (phím J): các chương cốt truyện, mục tiêu, phần thưởng và thứ sẽ mở khóa.</summary>
public class QuestUI : MonoBehaviour
{
    [SerializeField] private Button row;
    [SerializeField] private Sprite rowOn;
    [SerializeField] private Sprite rowOff;
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI state;
    [SerializeField] private TextMeshProUGUI story;
    [SerializeField] private TextMeshProUGUI objectives;
    [SerializeField] private TextMeshProUGUI rewards;
    [SerializeField] private ItemCell rewardCell;

    private UIWindow window;
    private CellPool<Button> rows;
    private CellPool<ItemCell> cells;
    private QuestSO selected;

    private void Awake()
    {
        window = GetComponent<UIWindow>();
        rows = new CellPool<Button>(row);
        cells = new CellPool<ItemCell>(rewardCell);
        window.Opened += () => { selected = Story.Current; Refresh(); };
        QuestManager.Changed += RefreshIfOpen;
    }

    private void OnDestroy() => QuestManager.Changed -= RefreshIfOpen;

    private void RefreshIfOpen()
    {
        if (window.IsOpen) Refresh();
    }

    private void Refresh()
    {
        var manager = QuestManager.Instance;
        var chapters = GameData.Instance.chapters;
        if (selected == null) selected = chapters.LastOrDefault();
        QuestSO next = Story.Current;

        rows.Begin();
        for (int i = 0; i < chapters.Count; i++)
        {
            var quest = chapters[i];
            bool done = manager != null && manager.completedQuests.Contains(quest.questID);
            bool open = done || quest == next;
            var button = rows.Next();
            button.image.sprite = quest == selected ? rowOn : rowOff;
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            label.text = $"{i + 1}. " + (open ? quest.title : "???");
            label.color = quest == selected ? new Color32(58, 40, 44, 255) : done ? new Color32(178, 214, 140, 255) : open ? new Color32(255, 226, 140, 255) : new Color32(176, 150, 134, 255);
            button.interactable = open;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => { AudioManager.Instance?.PlaySFX(Sfx.Click); selected = quest; Refresh(); });
        }
        rows.End();
        if (selected == null) return;

        var active = manager?.activeQuests.Find(q => q.questID == selected.questID);
        bool finished = manager != null && manager.completedQuests.Contains(selected.questID);
        title.text = selected.title;
        state.text = finished ? "<color=#2F8F3A>Đã hoàn thành</color>" : active != null ? "<color=#B8741A>Đang làm</color>" : "<color=#7A5B4A>Chưa nhận</color>";
        story.text = selected.description;

        var text = new StringBuilder();
        var list = active != null ? active.objectives : selected.objectives;
        foreach (var o in list)
        {
            bool done = finished || (active != null && o.isCompleted);
            bool now = active != null && active.Current == o;
            text.AppendLine(done ? $"<color=#2F8F3A>[x] {o.Text}</color>" : now ? $"<b>[  ] {o.Text}</b>" : $"<color=#7A5B4A>[  ] {o.Text}</color>");
        }
        objectives.text = text.ToString();

        text.Clear();
        var reward = selected.reward;
        text.Append($"+{reward.gold} xu    +{reward.exp} kinh nghiệm");
        foreach (var area in GameData.Instance.areas.Where(a => a.unlockQuest == selected.questID)) text.Append($"\nMở khu: <b>{area.name}</b>");
        foreach (var skin in GameData.Instance.skins.Where(s => s.unlockQuest == selected.questID)) text.Append($"\nTrang phục: <b>{skin.name}</b>");
        rewards.text = text.ToString();

        cells.Begin();
        foreach (var stack in reward.items)
        {
            var item = GameData.Instance.Item(stack.id);
            if (item != null) cells.Next().Show(item.icon, item.rarity, stack.count > 1 ? "x" + stack.count : "");
        }
        cells.End();
    }
}
