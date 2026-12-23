using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Cửa sổ nhân vật (phím B): ô trang bị, chỉ số, túi đồ, cường hóa, NFT và trang phục.</summary>
public class CharacterWindow : MonoBehaviour
{
    public enum Tab { Gear, Potions, Materials, Nft, Skins }

    [Header("Nhân vật")]
    [SerializeField] private ItemCell[] slots; // theo thứ tự GearKind
    [SerializeField] private Image hero;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private TextMeshProUGUI statNames;
    [SerializeField] private TextMeshProUGUI statValues;

    [Header("Túi")]
    [SerializeField] private Button[] tabs; // theo thứ tự Tab
    [SerializeField] private Sprite tabOn;
    [SerializeField] private Sprite tabOff;
    [SerializeField] private GameObject bagView;
    [SerializeField] private ItemCell bagCell;
    [SerializeField] private TextMeshProUGUI emptyText;
    [SerializeField] private GameObject nftView;

    [Header("Chi tiết")]
    [SerializeField] private GameObject detailsPanel;
    [SerializeField] private ItemDetails details;
    [SerializeField] private Button primary;
    [SerializeField] private TextMeshProUGUI primaryText;
    [SerializeField] private Button sell;
    [SerializeField] private TextMeshProUGUI sellText;
    [SerializeField] private Button reforge;
    [SerializeField] private TextMeshProUGUI reforgeText;

    [Header("Cường hóa")]
    [SerializeField] private GameObject upgradeBox;
    [SerializeField] private TextMeshProUGUI upgradeText;
    [SerializeField] private ItemCell[] upgradeMaterials;
    [SerializeField] private Button upgrade;
    [SerializeField] private TextMeshProUGUI upgradeButtonText;
    [SerializeField] private Image durabilityFill;
    [SerializeField] private TextMeshProUGUI durabilityText;
    [SerializeField] private Button stone;
    [SerializeField] private TextMeshProUGUI stoneText;
    [SerializeField] private Button charm;
    [SerializeField] private TextMeshProUGUI charmText;
    [SerializeField] private Button repair;
    [SerializeField] private TextMeshProUGUI repairText;
    [SerializeField, Tooltip("Chữ kết quả to bật lên sau khi đập")] private TextMeshProUGUI verdict;

    private bool useStone, useCharm, forging;

    public static CharacterWindow Instance { get; private set; }

    private OwnedGear reforgeAsked; // món đang có dòng phụ, chờ bấm lần hai để thay
    private OwnedGear sellAsked; // món đang chờ bấm lần hai để bán

    private UIWindow window;
    private CellPool<ItemCell> cells;
    private Tab tab;
    private OwnedGear gear;     // món đang chọn ở tab Trang bị
    private string stack;       // món đang chọn ở tab Thuốc, Nguyên liệu
    private SkinData skin;      // món đang chọn ở tab Trang phục
    private float heroTime;
    private const float HeroScale = 5f;

    private static PlayerGear Gear => PlayerGear.Instance;

    private void Awake()
    {
        Instance = this;
        window = GetComponent<UIWindow>();
        cells = new CellPool<ItemCell>(bagCell);
        for (int i = 0; i < tabs.Length; i++)
        {
            var target = (Tab)i;
            tabs[i].onClick.AddListener(() => { AudioManager.Instance?.PlaySFX(Sfx.Click); Select(target); });
        }
        window.Opened += () => { sellAsked = reforgeAsked = null; Select(tab); };
        PlayerGear.Changed += RefreshIfOpen;
        QuestManager.Changed += RefreshIfOpen;
    }

    private void OnDestroy()
    {
        PlayerGear.Changed -= RefreshIfOpen;
        QuestManager.Changed -= RefreshIfOpen;
    }

    private void RefreshIfOpen()
    {
        if (window.IsOpen) Refresh();
    }

    public void Open(Tab target)
    {
        if (window.IsOpen) Select(target);
        else
        {
            tab = target;
            window.Open();
        }
    }

    private void Update()
    {
        if (!window.IsOpen || Gear == null) return;
        // 10 hình đầu của mỗi bộ là dáng đứng thở
        var current = tab == Tab.Skins && skin != null ? skin : GameData.Instance.Skin(Gear.Data.skin);
        if (current == null || current.sprites.Length < 10) return;
        heroTime += Time.unscaledDeltaTime;
        var frame = current.sprites[(int)(heroTime * 10f) % 10];
        if (hero.sprite == frame) return;
        hero.sprite = frame;
        // Hình cắt sát nên to nhỏ khác nhau: đặt cỡ và tâm theo chính sprite để nhân vật không nhảy tưng tưng
        hero.rectTransform.pivot = frame.pivot / frame.rect.size;
        hero.rectTransform.sizeDelta = frame.rect.size * HeroScale;
    }

    private void Select(Tab target)
    {
        bool changed = tab != target;
        tab = target;
        if (changed) gear = null;
        if (tab == Tab.Nft) InventoryManager.Instance?.Refresh();
        Refresh();
    }

    // ════════════════════════════════════════════════════════
    //  Vẽ lại
    // ════════════════════════════════════════════════════════

    private void Refresh()
    {
        if (Gear == null) return;
        DrawCharacter();
        reforge.gameObject.SetActive(false);

        for (int i = 0; i < tabs.Length; i++) tabs[i].image.sprite = (int)tab == i ? tabOn : tabOff;
        bagView.SetActive(tab != Tab.Nft);
        nftView.SetActive(tab == Tab.Nft);
        detailsPanel.SetActive(tab != Tab.Nft);

        cells.Begin();
        switch (tab)
        {
            case Tab.Gear: DrawGear(); break;
            case Tab.Potions: DrawStacks(GearKind.Potion, "Chưa có thuốc. Mua ở cửa hàng (phím N)."); break;
            case Tab.Materials: DrawStacks(GearKind.Material, "Chưa có nguyên liệu. Mỗi khu có loại riêng, xem bản đồ (phím T)."); break;
            case Tab.Skins: DrawSkins(); break;
        }
        cells.End();
    }

    private void DrawCharacter()
    {
        var stats = PlayerStats.Instance;
        for (int i = 0; i < slots.Length; i++)
        {
            var kind = (GearKind)i;
            var worn = Gear.Worn(kind);
            if (kind == GearKind.Armor && Gear.WearsNft)
            {
                var database = InventoryManager.Instance != null ? InventoryManager.Instance.database : null;
                var nft = database != null ? database.GetItemById(Gear.Data.nft.itemId) : null;
                slots[i].Show(nft != null ? nft.itemIcon : null, 4, "NFT");
                slots[i].OnClick(() => Select(Tab.Nft));
                continue;
            }
            if (worn == null)
            {
                slots[i].Show(null, -1);
                slots[i].OnClick(null);
                continue;
            }
            var item = GameData.Instance.Item(worn.id);
            slots[i].Show(item.icon, item.rarity, Upgraded(worn), selected: tab == Tab.Gear && gear == worn, dim: worn.Broken);
            slots[i].OnClick(() => { tab = Tab.Gear; gear = worn; Refresh(); });
        }

        levelText.text = $"Cấp {stats.level}";
        statNames.text = "Máu\nMana\nTấn công\nGiáp\nTốc độ";
        static string Bonus(float total, float basis) =>
            Mathf.Round(total - basis) > 0 ? $"{total:0} <color=#2F8F3A>(+{total - basis:0})</color>" : $"{total:0}";
        statValues.text = $"{Bonus(stats.MaxHp, stats.maxHp)}\n{Bonus(stats.MaxMana, stats.maxMana)}\n{Bonus(stats.Attack, stats.strength)}\n" +
                          $"{Bonus(stats.Defense, stats.defense)}\n{stats.MoveSpeed * 100f:0}%";
    }

    private static string Upgraded(OwnedGear g) => g.level > 0 ? "+" + g.level : "";

    private void DrawGear()
    {
        var list = Gear.Data.gear.OrderByDescending(Gear.IsWorn).ThenBy(g => GameData.Instance.Item(g.id).kind)
            .ThenByDescending(g => GameData.Instance.Item(g.id).level).ToList();
        if (gear == null || !list.Contains(gear)) gear = list.FirstOrDefault();

        foreach (var entry in list)
        {
            var item = GameData.Instance.Item(entry.id);
            var cell = cells.Next();
            cell.Show(item.icon, item.rarity, Upgraded(entry), worn: Gear.IsWorn(entry), selected: entry == gear, dim: PlayerStats.Instance.level < item.level);
            cell.OnClick(() => { gear = entry; sellAsked = reforgeAsked = null; Refresh(); });
        }
        emptyText.text = list.Count == 0 ? "Chưa có trang bị nào. Mua ở cửa hàng (phím N) hoặc săn quái tinh anh." : "";

        if (gear == null)
        {
            ShowNothing("Chọn một món để xem");
            return;
        }

        var selected = GameData.Instance.Item(gear.id);
        bool worn = Gear.IsWorn(gear);
        details.Show(selected, gear.level, worn ? null : Gear.Worn(selected.kind), !worn, gear);
        SetButton(primary, primaryText, worn ? "Tháo ra" : "Mặc", true, () =>
        {
            if (worn) Gear.Unequip(selected.kind);
            else Gear.Equip(gear);
        });
        // Đồ hiếm hoặc đã cường hóa thì phải bấm hai lần, tránh lỡ tay bán mất
        bool precious = gear.level > 0 || selected.rarity >= 2 || Affixes.Has(gear);
        bool confirmed = !precious || sellAsked == gear;
        SetButton(sell, sellText, precious && confirmed ? "Bán thật?" : $"Bán {selected.SellPrice} xu", !worn, () =>
        {
            if (confirmed) Gear.Sell(gear);
            else
            {
                sellAsked = gear;
                Refresh();
            }
        });
        DrawReforge();
        DrawUpgrade();
    }

    private void DrawReforge()
    {
        int cost = PlayerGear.ReforgeCost(gear);
        bool ask = Affixes.Has(gear) && reforgeAsked != gear; // đang có dòng tốt thì bấm hai lần mới mất
        reforge.gameObject.SetActive(true);
        SetButton(reforge, reforgeText, Affixes.Has(gear) && !ask ? "Thay dòng?" : $"Khắc {cost} xu", PlayerStats.Instance.coin >= cost, () =>
        {
            reforgeAsked = ask ? gear : null;
            if (ask) Refresh();
            else Gear.Reforge(gear);
        });
    }

    private void DrawUpgrade()
    {
        upgradeBox.SetActive(true);
        int target = gear.level + 1;
        bool max = gear.level >= GearRules.MaxUpgrade;
        var needs = max ? new List<(string id, int count)>() : GearRules.UpgradeMaterials(target);
        for (int i = 0; i < upgradeMaterials.Length; i++)
        {
            upgradeMaterials[i].gameObject.SetActive(i < needs.Count);
            if (i >= needs.Count) continue;
            var item = GameData.Instance.Item(needs[i].id);
            int have = Gear.Count(item.id);
            string color = have >= needs[i].count ? "#A6F07A" : "#FF9A86";
            upgradeMaterials[i].Show(item.icon, item.rarity, name: $"<color=#FFECD0>{item.name}</color>\n<color={color}>{have}/{needs[i].count}</color>");
        }
        DrawDurability();
        stone.gameObject.SetActive(!max);
        charm.gameObject.SetActive(!max);
        if (max)
        {
            upgradeText.text = "Đã cường hóa tối đa +10";
            SetButton(upgrade, upgradeButtonText, "Tối đa", false, null);
            return;
        }
        useStone &= Gear.Count(GearRules.LuckStone) > 0;
        useCharm &= Gear.Count(GearRules.GuardCharm) > 0;
        DrawAid(stone, stoneText, "Đá may", GearRules.LuckStone, useStone, () => useStone = !useStone);
        DrawAid(charm, charmText, "Bùa hộ", GearRules.GuardCharm, useCharm, () => useCharm = !useCharm);

        int coins = GearRules.UpgradeCoins(GameData.Instance.Item(gear.id).Value, target);
        float chance = PlayerGear.UpgradeChance(target, useStone);
        string tone = chance >= 0.8f ? "#A6F07A" : chance >= 0.45f ? "#FFD66E" : "#FF9A86";
        // Nói thẳng cái giá của lần xịt này, để người chơi tự quyết có đập tiếp hay không
        string risk = useCharm ? "xịt chỉ mất bùa" : gear.Broken ? "<color=#FF6B55>xịt là VỠ ĐỒ</color>" : $"xịt mất {GearRules.FailWear(target)} bền";
        upgradeText.text = $"+{gear.level} lên +{target}  <color={tone}>{chance * 100f:0}%</color>, {risk}";
        SetButton(upgrade, upgradeButtonText, forging ? "Đang rèn..." : $"Đập - {coins} xu", !forging && Gear.UpgradeProblem(gear) == null, () => StartCoroutine(Forge(gear)));
    }

    private void DrawDurability()
    {
        int now = gear.Durability, full = gear.MaxDurability;
        durabilityFill.fillAmount = now / 100f;
        durabilityFill.color = now > 50 ? new Color32(110, 190, 230, 255) : now > 20 ? new Color32(240, 178, 62, 255) : new Color32(224, 74, 58, 255);
        durabilityText.text = gear.Broken ? "HỎNG - chỉ còn nửa sức" : $"Độ bền {now}/{full}";
        bool hurt = gear.wear > 0;
        SetButton(repair, repairText, hurt ? $"Sửa\n{PlayerGear.RepairCost(gear)} xu" : "Còn tốt", hurt && !forging, () => Gear.Repair(gear));
    }

    private void DrawAid(Button button, TextMeshProUGUI label, string name, string id, bool on, Action toggle)
    {
        int have = Gear.Count(id);
        SetButton(button, label, on ? $"<color=#A6F07A>{name}: BẬT</color>" : $"{name} ({have})", have > 0 && !forging, () =>
        {
            toggle();
            AudioManager.Instance?.PlaySFX(Sfx.Click);
            Refresh();
        });
    }

    // Ba nhát búa rồi mới lộ kết quả, để lần đập nào cũng hồi hộp
    private System.Collections.IEnumerator Forge(OwnedGear target)
    {
        forging = true;
        Refresh();
        var box = (RectTransform)upgradeBox.transform;
        for (int i = 0; i < 3; i++)
        {
            AudioManager.Instance?.PlaySFX(Sfx.Hit);
            box.DOKill(true);
            box.DOShakeAnchorPos(0.2f, 8f + 5f * i, 30).SetUpdate(true).SetLink(gameObject);
            yield return new WaitForSecondsRealtime(0.24f + 0.06f * i);
        }
        forging = false;
        string name = GameData.Instance.Item(target.id).name;
        var result = Gear.Upgrade(target, useStone, useCharm);
        switch (result)
        {
            case UpgradeResult.Great: Announce($"ĐẠI THÀNH CÔNG!\n<size=60%>{name} +{target.level}</size>", new Color(1f, 0.82f, 0.25f), Sfx.Unlock); break;
            case UpgradeResult.Success: Announce($"THÀNH CÔNG!\n<size=60%>{name} +{target.level}</size>", new Color(0.65f, 1f, 0.5f), Sfx.Upgrade); break;
            case UpgradeResult.Failed: Announce(useCharm ? "XỊT!\n<size=60%>Bùa đã đỡ thay</size>" : $"XỊT!\n<size=60%>Độ bền còn {target.Durability}</size>", new Color(1f, 0.6f, 0.4f), Sfx.NoMana); break;
            case UpgradeResult.Destroyed: Announce($"VỠ ĐỒ!\n<size=60%>{name} đã tan thành mảnh</size>", new Color(1f, 0.25f, 0.2f), Sfx.Explosion); break;
        }
        Refresh();
    }

    private void Announce(string text, Color color, int sfx)
    {
        AudioManager.Instance?.PlaySFX(sfx);
        verdict.DOKill();
        verdict.rectTransform.DOKill();
        verdict.gameObject.SetActive(true);
        verdict.text = text;
        verdict.color = color;
        verdict.rectTransform.localScale = Vector3.one * 1.8f;
        verdict.rectTransform.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        verdict.DOFade(0f, 0.4f).SetDelay(1.1f).SetUpdate(true).SetLink(gameObject).OnComplete(() => verdict.gameObject.SetActive(false));
    }

    private void OnDisable() => forging = false;

    private void DrawStacks(GearKind kind, string emptyMessage)
    {
        upgradeBox.SetActive(false);
        var list = Gear.Data.items.Where(s => GameData.Instance.Item(s.id).kind == kind).ToList();
        if (!list.Exists(s => s.id == stack)) stack = list.FirstOrDefault()?.id;

        foreach (var entry in list)
        {
            var item = GameData.Instance.Item(entry.id);
            var cell = cells.Next();
            cell.Show(item.icon, item.rarity, entry.count.ToString(), selected: entry.id == stack);
            cell.OnClick(() => { stack = item.id; Refresh(); });
        }
        emptyText.text = list.Count == 0 ? emptyMessage : "";

        if (stack == null)
        {
            ShowNothing("Chọn một món để xem");
            return;
        }
        var selected = GameData.Instance.Item(stack);
        details.Show(selected);
        SetButton(primary, primaryText, "Dùng", true, () => Gear.Use(selected.id));
        primary.gameObject.SetActive(kind == GearKind.Potion);
        SetButton(sell, sellText, $"Bán {selected.SellPrice} xu", true, () => Gear.SellStack(selected.id, 1));
    }

    private void DrawSkins()
    {
        upgradeBox.SetActive(false);
        emptyText.text = "";
        skin ??= GameData.Instance.Skin(Gear.Data.skin);
        foreach (var entry in GameData.Instance.skins)
        {
            var cell = cells.Next();
            cell.Show(entry.icon, -1, worn: Gear.Data.skin == entry.id, selected: entry == skin, dim: !Gear.OwnsSkin(entry));
            cell.OnClick(() => { skin = entry; Refresh(); });
        }

        bool owned = Gear.OwnsSkin(skin), wearing = Gear.Data.skin == skin.id;
        details.Show(skin, owned);
        sell.gameObject.SetActive(false);
        if (owned) SetButton(primary, primaryText, wearing ? "Đang mặc" : "Mặc", !wearing, () => Gear.WearSkin(skin));
        else if (skin.price > 0) SetButton(primary, primaryText, $"Mua {skin.price} xu", true, () => Gear.BuySkin(skin));
        else SetButton(primary, primaryText, $"Mở ở chương {Story.ChapterOf(skin.unlockQuest)}", false, null);
    }

    private void ShowNothing(string message)
    {
        details.Clear(message);
        primary.gameObject.SetActive(false);
        sell.gameObject.SetActive(false);
        upgradeBox.SetActive(false);
    }

    private static void SetButton(Button button, TextMeshProUGUI label, string text, bool enabled, Action action)
    {
        button.gameObject.SetActive(true);
        label.text = text;
        button.interactable = enabled;
        button.onClick.RemoveAllListeners();
        if (action != null) button.onClick.AddListener(() => action());
    }
}
