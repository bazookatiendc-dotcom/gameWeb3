using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Bản đồ thế giới (phím T): khu nào để làm gì, quái cấp mấy, rơi gì, và dịch chuyển tới khu đã mở.</summary>
public class WorldMapWindow : MonoBehaviour
{
    [SerializeField, Tooltip("Vùng thế giới mà ảnh bản đồ bao phủ")] private Rect world;
    [SerializeField] private RectTransform map;
    [SerializeField] private MapPin pin;
    [SerializeField] private RectTransform playerMark;

    [Header("Chi tiết")]
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI levels;
    [SerializeField] private TextMeshProUGUI purpose;
    [SerializeField] private TextMeshProUGUI dropsTitle;
    [SerializeField] private ItemCell dropCell;
    [SerializeField] private Button travel;
    [SerializeField] private TextMeshProUGUI travelText;

    private UIWindow window;
    private CellPool<ItemCell> drops;
    private readonly Dictionary<AreaData, MapPin> pins = new Dictionary<AreaData, MapPin>();
    private AreaData selected;

    private void Awake()
    {
        window = GetComponent<UIWindow>();
        drops = new CellPool<ItemCell>(dropCell);
        pin.gameObject.SetActive(false);
        foreach (var area in GameData.Instance.areas)
        {
            var target = area;
            var copy = Instantiate(pin, map);
            copy.gameObject.SetActive(true);
            copy.Place(ToMap(area.bounds.min), ToMap(area.bounds.max), () => { selected = target; Refresh(); });
            pins[area] = copy;
        }
        playerMark.SetAsLastSibling();
        window.Opened += () =>
        {
            selected = PlayerStats.Instance != null ? Story.AreaAt(PlayerStats.Instance.transform.position) : null;
            Refresh();
        };
        QuestManager.Changed += RefreshIfOpen;
    }

    private void OnDestroy() => QuestManager.Changed -= RefreshIfOpen;

    private void RefreshIfOpen()
    {
        if (window.IsOpen) Refresh();
    }

    private Vector2 ToMap(Vector2 position) => new Vector2(Mathf.InverseLerp(world.xMin, world.xMax, position.x), Mathf.InverseLerp(world.yMin, world.yMax, position.y));

    private void Update()
    {
        if (!window.IsOpen || PlayerStats.Instance == null) return;
        playerMark.anchorMin = playerMark.anchorMax = ToMap(PlayerStats.Instance.transform.position);
        playerMark.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(Time.unscaledTime * 6f));
    }

    private void Refresh()
    {
        selected ??= GameData.Instance.areas[0];
        foreach (var (area, mark) in pins) mark.Show(area.name, Story.IsOpen(area), Story.ChapterOf(area.unlockQuest), area == selected);

        bool open = Story.IsOpen(selected);
        title.text = selected.name;
        levels.text = selected.levels;
        purpose.text = selected.purpose;

        var items = selected.drops.Select(GameData.Instance.Item).Where(i => i != null).ToList();
        dropsTitle.text = items.Count > 0 ? "Rơi ra:" : "";
        drops.Begin();
        foreach (var item in items) drops.Next().Show(item.icon, item.rarity, name: item.name);
        drops.End();

        bool here = PlayerStats.Instance != null && Story.AreaAt(PlayerStats.Instance.transform.position) == selected && selected.travelCost > 0;
        travel.interactable = open && !here;
        travelText.text = !open ? $"Mở ở chương {Story.ChapterOf(selected.unlockQuest)}"
            : here ? "Bạn đang ở đây" : selected.travelCost > 0 ? $"Dịch chuyển - {selected.travelCost} xu" : "Dịch chuyển - miễn phí";
        travel.onClick.RemoveAllListeners();
        travel.onClick.AddListener(Travel);
    }

    private void Travel()
    {
        if (LoadingScreen.IsBusy || PlayerHealth.instance == null || PlayerHealth.instance.IsDead) return;
        if (selected.travelCost > 0 && !PlayerStats.Instance.TrySpend(selected.travelCost)) return;

        var target = selected;
        window.Close();
        LoadingScreen.Transition(target.name, () =>
        {
            var player = PlayerStats.Instance.transform;
            Vector3 moved = (Vector3)target.arrival - player.position;
            moved.z = 0f;
            player.position += moved;
            if (player.TryGetComponent(out Rigidbody2D body)) body.position = player.position;
            CinemachineCore.OnTargetObjectWarped(player, moved);
        });
    }
}
