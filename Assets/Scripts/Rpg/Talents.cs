using UnityEngine;

/// <summary>
/// Thiên phú: mỗi cấp nhân vật được 1 điểm, cộng vào sáu nhánh, mỗi nhánh tối đa 10 điểm.
/// Điểm đã cộng nằm trong RpgSave.talents, số điểm còn lại tính từ cấp nên không cần lưu.
/// </summary>
public static class Talents
{
    public enum Kind { Attack, Health, Crit, Haste, Rage, Luck }

    public const int Count = 6;
    public const int MaxPoints = 10;

    public static readonly string[] Names = { "Sức mạnh", "Bền bỉ", "Chí mạng", "Nhanh tay", "Cuồng nộ", "May mắn" };
    public static readonly string[] Notes =
    {
        "+2% sức đánh", "+3% máu tối đa", "+1,5% tỉ lệ chí mạng", "+2% tốc độ ra đòn", "+6% nộ nhận được", "+1% cường hóa, +4% rơi đồ"
    };
    private static readonly float[] perPoint = { 0.02f, 0.03f, 0.015f, 0.02f, 0.06f, 0.01f };

    private static int[] Points => PlayerGear.Instance != null ? PlayerGear.Instance.Data.talents : null;

    public static int Level(Kind kind) => Points != null ? Points[(int)kind] : 0;
    /// <summary>Tổng phần cộng thêm: điểm thiên phú và dòng phụ của đồ đang mặc.</summary>
    public static float Bonus(Kind kind) => (Level(kind) + Affixes.Points(kind)) * perPoint[(int)kind];

    public static string Describe(Kind kind, int points)
    {
        string percent = $"+{points * perPoint[(int)kind] * 100f:0.#}%";
        return kind switch
        {
            Kind.Attack => percent + " sức đánh", Kind.Health => percent + " máu tối đa", Kind.Crit => percent + " tỉ lệ chí mạng",
            Kind.Haste => percent + " tốc độ ra đòn", Kind.Rage => percent + " nộ nhận được",
            _ => $"{percent} cường hóa, +{points * perPoint[(int)kind] * 400f:0.#}% rơi đồ"
        };
    }

    public static int Free
    {
        get
        {
            if (Points == null || PlayerStats.Instance == null) return 0;
            int spent = 0;
            foreach (int p in Points) spent += p;
            return Mathf.Max(0, PlayerStats.Instance.level - spent);
        }
    }

    public static bool Add(Kind kind)
    {
        if (Free <= 0 || Level(kind) >= MaxPoints) return false;
        Points[(int)kind]++;
        PlayerGear.Instance.TalentsChanged();
        return true;
    }

    public static int ResetCost => PlayerStats.Instance != null ? 50 * PlayerStats.Instance.level : 0;

    public static bool Reset()
    {
        if (Points == null || !PlayerStats.Instance.TrySpend(ResetCost)) return false;
        System.Array.Clear(Points, 0, Points.Length);
        PlayerGear.Instance.TalentsChanged();
        return true;
    }
}

/// <summary>
/// Dòng phụ ngẫu nhiên của trang bị nhặt được (đồ mua ở shop không có). Sáu dòng đầu cộng thẳng vào thiên phú cùng tên,
/// roll tính bằng điểm thiên phú, nên mọi chỗ đang dùng Talents.Bonus tự được hưởng. Dòng thứ bảy là hút máu.
/// </summary>
public static class Affixes
{
    private const int Leech = Talents.Count;
    private const float LeechPerPoint = 0.003f;

    private static readonly string[] names = { "Sắc Bén", "Bền Bỉ", "Chí Tử", "Thần Tốc", "Cuồng Nộ", "May Mắn", "Khát Máu" };

    /// <summary>Quay dòng phụ cho món vừa rơi. Đồ càng hiếm càng dễ có và càng mạnh.</summary>
    public static void Roll(OwnedGear gear, int rarity, bool always = false)
    {
        if (!always && Random.value > 0.45f + 0.12f * rarity) return;
        gear.affix = Random.Range(0, names.Length) + 1; // 0 trong save cũ nghĩa là không có
        gear.roll = Random.Range(2, 5 + 2 * rarity);
    }

    public static bool Has(OwnedGear gear) => gear != null && gear.affix > 0 && gear.affix <= names.Length;
    public static string Name(OwnedGear gear) => Has(gear) ? names[gear.affix - 1] : "";

    public static string Describe(OwnedGear gear)
    {
        if (!Has(gear)) return "";
        int kind = gear.affix - 1;
        return $"{names[kind]}: " + (kind == Leech ? $"hút {gear.roll * LeechPerPoint * 100f:0.#}% sát thương thành máu" : Talents.Describe((Talents.Kind)kind, gear.roll));
    }

    private static int Worn(int kind)
    {
        var gear = PlayerGear.Instance;
        return gear != null ? gear.AffixPoints[kind] : 0;
    }

    public static int Points(Talents.Kind kind) => Worn((int)kind);
    public static float LeechRate => Worn(Leech) * LeechPerPoint;
    public static int Count => names.Length;
}
