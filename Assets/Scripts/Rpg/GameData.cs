using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public enum GearKind { Weapon, Shield, Armor, Helmet, Boots, Ring, Necklace, Potion, Material }

/// <summary>Một món trong game mua bằng xu hoặc rơi từ quái (không phải NFT, NFT dùng ItemData).</summary>
[Serializable]
public class GearItem
{
    public string id;
    public string name;
    [TextArea] public string note;
    public Sprite icon;
    public GearKind kind;
    [Tooltip("Cấp nhân vật cần có để mặc")] public int level = 1;
    [Range(0, 4)] public int rarity;
    [Tooltip("Giá mua bằng xu, 0 = shop không bán")] public int price;

    [Header("Chỉ số cộng thêm khi mặc")]
    public float hp;
    public float mana;
    public float attack;
    public float defense;
    [Tooltip("% tốc độ chạy")] public float speed;

    [Header("Tác dụng khi dùng (thuốc)")]
    [Tooltip("% máu tối đa")] public float healPercent;
    public float manaAmount;
    public int exp;
    public float buffAttack;
    public float buffDefense;
    public float buffSpeed;
    public float buffSeconds;

    public bool IsGear => kind <= GearKind.Necklace;
    /// <summary>Giá trị dùng để tính tiền cường hóa và bán lại, có cả với món shop không bán.</summary>
    public int Value => price > 0 ? price : Mathf.Max(20, level * level * 35);
    public int SellPrice => Mathf.Max(1, Mathf.RoundToInt(Value * 0.4f));
}

[Serializable]
public class SkinData
{
    public string id;
    public string name;
    [TextArea] public string note;
    public Sprite icon;
    public Sprite[] sprites; // 56 hình, thứ tự ở HeroAnimator
    [Tooltip("Màu vệt chém và chiêu")] public Color fx = Color.white;
    [Tooltip("Hoàn thành quest này thì có skin, để trống nếu mua bằng xu")] public string unlockQuest;
    public int price;
    public float hp;
    public float attack;
    public float defense;
}

/// <summary>Một khu trên bản đồ: phục vụ việc gì, quái cấp mấy, rơi gì, mở khóa khi nào.</summary>
[Serializable]
public class AreaData
{
    public string id;
    public string name;
    [TextArea] public string purpose;
    public string levels;
    public string[] drops;
    [Tooltip("Hoàn thành quest này thì mở, để trống = luôn mở")] public string unlockQuest;
    public Rect bounds;
    public Vector2 arrival;
    [Tooltip("Tiền dịch chuyển, 0 = miễn phí")] public int travelCost;
}

/// <summary>Toàn bộ dữ liệu RPG: đồ, skin, khu vực và thứ tự các chương. Nằm trong Resources/GameData.</summary>
public class GameData : ScriptableObject
{
    public List<GearItem> items = new List<GearItem>();
    public List<SkinData> skins = new List<SkinData>();
    public List<AreaData> areas = new List<AreaData>();
    [Tooltip("Các quest cốt truyện theo thứ tự chương")] public List<QuestSO> chapters = new List<QuestSO>();
    public TMP_FontAsset font;
    [Tooltip("Cùng font nhưng có viền tối, dùng cho chữ nằm trên cảnh vật")] public Material outline;
    public Sprite promptPlate;
    public Sprite shadow;

    private static GameData instance;
    private Dictionary<string, GearItem> byId;

    public static GameData Instance => instance != null ? instance : instance = Resources.Load<GameData>("GameData");

    public GearItem Item(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (byId == null)
        {
            byId = new Dictionary<string, GearItem>();
            foreach (var item in items) byId[item.id] = item;
        }
        return byId.TryGetValue(id, out var found) ? found : null;
    }

    public SkinData Skin(string id) => skins.Find(s => s.id == id);
    public AreaData Area(string id) => areas.Find(a => a.id == id);

    private void OnDisable() => byId = null;
}

/// <summary>Công thức và nhãn chung của đồ.</summary>
public static class GearRules
{
    public const int MaxUpgrade = 10;
    public const int SlotCount = (int)GearKind.Necklace + 1;

    private static readonly string[] rarityNames = { "Thường", "Tốt", "Hiếm", "Sử thi", "Huyền thoại" };
    private static readonly Color[] rarityColors =
    {
        new Color32(196, 186, 172, 255), new Color32(116, 198, 92, 255), new Color32(84, 164, 232, 255),
        new Color32(186, 110, 232, 255), new Color32(255, 170, 52, 255)
    };
    private static readonly string[] kindNames = { "Vũ khí", "Khiên", "Áo giáp", "Mũ", "Giày", "Nhẫn", "Dây chuyền", "Thuốc", "Nguyên liệu" };

    public static string RarityName(int rarity) => rarityNames[Mathf.Clamp(rarity, 0, 4)];
    public static Color RarityColor(int rarity) => rarityColors[Mathf.Clamp(rarity, 0, 4)];
    public static string KindName(GearKind kind) => kindNames[(int)kind];

    /// <summary>Mỗi cấp cường hóa cộng 12% chỉ số gốc, +10 là gấp 2,2 lần.</summary>
    public static float UpgradeMultiplier(int upgrade) => 1f + 0.12f * upgrade;

    public static int UpgradeCoins(int value, int target) => Mathf.Max(10, Mathf.RoundToInt(value * (0.06f + 0.05f * target) / 5f) * 5);

    /// <summary>Hai cấp cường hóa dùng một loại nguyên liệu, mỗi loại rơi ở một khu.</summary>
    public static readonly string[] Materials = { "mat_slime", "mat_fang", "mat_crystal", "mat_iron", "mat_bone" };

    public static List<(string id, int count)> UpgradeMaterials(int target)
    {
        var need = new List<(string, int)> { (Materials[Mathf.Clamp((target - 1) / 2, 0, 4)], target % 2 == 1 ? 2 : 4) };
        if (target == MaxUpgrade) need.Add(("mat_core", 1));
        return need;
    }

    // Càng lên cao càng may rủi, +10 chỉ còn 15%
    private static readonly float[] successRates = { 1f, 1f, 0.95f, 0.85f, 0.75f, 0.6f, 0.5f, 0.4f, 0.3f, 0.22f, 0.15f };
    public static float SuccessRate(int target) => successRates[Mathf.Clamp(target, 0, MaxUpgrade)];

    /// <summary>Độ bền mất đi khi đập xịt.</summary>
    public static int FailWear(int target) => 10 + 4 * target;

    public const string LuckStone = "stone_luck", GuardCharm = "charm_guard";
    public const float StoneBonus = 0.15f;
    public const float GreatChance = 0.12f; // thành công lớn: nhảy hai cấp
    public const float BrokenPower = 0.5f;  // đồ hỏng chỉ còn nửa chỉ số
}
