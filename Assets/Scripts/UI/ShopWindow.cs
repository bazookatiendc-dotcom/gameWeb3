using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Cửa hàng xu (phím N): vũ khí, giáp, thuốc, nguyên liệu. Tách hẳn khỏi chợ NFT dùng ETH (phím M).</summary>
public class ShopWindow : MonoBehaviour
{
    [SerializeField] private Button[] categories; // theo thứ tự GearKind
    [SerializeField] private Sprite categoryOn;
    [SerializeField] private Sprite categoryOff;
    [SerializeField] private ItemCell card;
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private TextMeshProUGUI coinText;
    [SerializeField] private TextMeshProUGUI hint;
    [SerializeField] private ItemDetails details;
    [SerializeField] private Button buy;
    [SerializeField] private TextMeshProUGUI buyText;
    [SerializeField] private Button buyMany;
    [SerializeField] private TextMeshProUGUI buyManyText;

    public static ShopWindow Instance { get; private set; }

    private const int Many = 5;
    private UIWindow window;
    private CellPool<ItemCell> cells;
    private GearKind category = GearKind.Weapon;
    private GearItem selected;

    private void Awake()
    {
        Instance = this;
        window = GetComponent<UIWindow>();
        cells = new CellPool<ItemCell>(card);
        for (int i = 0; i < categories.Length; i++)
        {
            var target = (GearKind)i;
            categories[i].onClick.AddListener(() => { AudioManager.Instance?.PlaySFX(Sfx.Click); Show(target); });
        }
        window.Opened += Refresh;
        PlayerGear.Changed += RefreshIfOpen;
    }

    private void OnDestroy() => PlayerGear.Changed -= RefreshIfOpen;

    private void RefreshIfOpen()
    {
        if (window.IsOpen) Refresh();
    }

    public void Open() => window.Open();

    public void Open(GearKind target)
    {
        if (window.IsOpen) Show(target);
        else
        {
            category = target;
            selected = null;
            window.Open();
        }
    }

    private void Show(GearKind target)
    {
        category = target;
        selected = null;
        scroll.verticalNormalizedPosition = 1f;
        Refresh();
    }

    private void Refresh()
    {
        var gear = PlayerGear.Instance;
        var stats = PlayerStats.Instance;
        if (gear == null || stats == null) return;

        coinText.text = stats.coin.ToString("N0");
        hint.text = Merchant.Near(Merchant.Service.Shop) ? "Thương nhân bớt cho bạn 10%" : "Tới gặp thương nhân trong làng để được bớt 10%";
        for (int i = 0; i < categories.Length; i++) categories[i].image.sprite = (int)category == i ? categoryOn : categoryOff;

        var list = GameData.Instance.items.Where(i => i.kind == category && i.price > 0).OrderBy(i => i.level).ThenBy(i => i.price).ToList();
        if (selected == null || !list.Contains(selected))
            selected = list.LastOrDefault(i => i.level <= stats.level) ?? list.FirstOrDefault(); // gợi ý món tốt nhất đang mặc được

        cells.Begin();
        foreach (var item in list)
        {
            int price = PlayerGear.PriceOf(item);
            string color = stats.coin >= price ? "#8A5A12" : "#C23B32";
            bool owned = item.IsGear && gear.Data.gear.Exists(g => g.id == item.id);
            string corner = item.IsGear ? $"Lv{item.level}" : gear.Count(item.id) > 0 ? "x" + gear.Count(item.id) : "";
            var cell = cells.Next();
            cell.Show(item.icon, item.rarity, corner, item.name, $"<color={color}>{price:N0} xu</color>", owned, item == selected, item.IsGear && stats.level < item.level);
            cell.OnClick(() => { selected = item; Refresh(); });
        }
        cells.End();

        if (selected == null)
        {
            details.Clear("Chưa bán gì ở mục này");
            buy.gameObject.SetActive(false);
            buyMany.gameObject.SetActive(false);
            return;
        }

        details.Show(selected, 0, selected.IsGear ? gear.Worn(selected.kind) : null, selected.IsGear);
        int cost = PlayerGear.PriceOf(selected);
        Set(buy, buyText, $"Mua - {cost:N0} xu", stats.coin >= cost, 1);
        buyMany.gameObject.SetActive(!selected.IsGear);
        if (!selected.IsGear) Set(buyMany, buyManyText, $"Mua {Many} - {cost * Many:N0} xu", stats.coin >= cost * Many, Many);
    }

    private void Set(Button button, TextMeshProUGUI label, string text, bool enabled, int count)
    {
        button.gameObject.SetActive(true);
        label.text = text;
        button.interactable = enabled;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => PlayerGear.Instance.Buy(selected, count));
    }
}
