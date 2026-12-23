using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Một lệnh truy nã: hạ đủ số quái của một loài (hoặc một con tinh anh) để nhận thưởng.</summary>
[Serializable]
public class Bounty
{
    public string species;
    public bool elite;
    public int need;
    public int have;
    public int coins;
    public string itemId;
    public int itemCount;
    public string title;

    public bool Done => have >= need;
}

/// <summary>Bảng truy nã: luôn có ba lệnh, lấy từ các khu đã mở. Nhận thưởng xong thì có lệnh mới thay vào.</summary>
public static class Bounties
{
    public const int Slots = 3;

    private struct Target { public string species, name, elite, area, material; public int level; }

    private static readonly Target[] targets =
    {
        new Target { species = "slime", name = "Slime", elite = "Slime Chúa", area = "meadow", material = "mat_slime", level = 2 },
        new Target { species = "goblin", name = "Goblin", elite = "Goblin Cướp Đường", area = "goblin", material = "mat_fang", level = 5 },
        new Target { species = "mushroom", name = "Nấm Độc", elite = "Nấm Độc Vương", area = "forest", material = "mat_crystal", level = 8 },
        new Target { species = "eye", name = "Mắt Bay", area = "forest", material = "mat_crystal", level = 8 },
        new Target { species = "tnt", name = "Goblin Thuốc Nổ", elite = "Tù Trưởng Goblin", area = "camp", material = "mat_iron", level = 10 },
        new Target { species = "barrel", name = "Goblin Ôm Thùng", area = "camp", material = "mat_iron", level = 10 },
        new Target { species = "skeleton", name = "Bộ Xương", elite = "Kỵ Sĩ Xương", area = "south", material = "mat_bone", level = 13 },
    };

    private static List<Bounty> List => PlayerGear.Instance != null ? PlayerGear.Instance.Data.bounties : null;

    /// <summary>Ba lệnh hiện có. Thiếu thì tạo thêm, nhưng chỉ khi đã tải xong dữ liệu.</summary>
    public static List<Bounty> Current()
    {
        var list = List;
        if (list == null || PlayerStats.Instance == null || !PlayerStats.Instance.IsLoaded) return list;
        bool added = false;
        while (list.Count < Slots)
        {
            var next = Create(list);
            if (next == null) break;
            list.Add(next);
            added = true;
        }
        if (added) PlayerGear.Instance.BountiesChanged();
        return list;
    }

    private static Bounty Create(List<Bounty> have)
    {
        var open = new List<Target>();
        foreach (var t in targets)
            if (Story.IsOpen(GameData.Instance.Area(t.area))) open.Add(t);
        if (open.Count == 0) return null;

        // Ưu tiên loài chưa có trong bảng
        var fresh = open.FindAll(t => !have.Exists(b => b.species == t.species));
        var pick = fresh.Count > 0 ? fresh[UnityEngine.Random.Range(0, fresh.Count)] : open[UnityEngine.Random.Range(0, open.Count)];
        bool elite = pick.elite != null && UnityEngine.Random.value < 0.35f;
        int need = elite ? 1 : UnityEngine.Random.Range(5, 11);
        int perKill = 6 + pick.level * 5;

        float roll = UnityEngine.Random.value;
        bool rare = roll < (elite ? 0.6f : 0.25f);
        return new Bounty
        {
            species = pick.species, elite = elite, need = need,
            title = elite ? $"Truy nã {pick.elite}" : $"Săn {need} {pick.name}",
            coins = elite ? perKill * 8 : perKill * need,
            itemId = rare ? (UnityEngine.Random.value < 0.5f ? GearRules.LuckStone : GearRules.GuardCharm) : pick.material,
            itemCount = rare ? 1 : elite ? 5 : 3
        };
    }

    public static void OnKill(BaseEnemy enemy)
    {
        var list = List;
        if (list == null) return;
        bool changed = false;
        foreach (var b in list)
        {
            if (b.Done || b.species != enemy.Species || b.elite && !enemy.IsElite) continue;
            b.have++;
            changed = true;
            if (b.Done) Toast.Show($"{b.title}: xong! Bấm K để nhận thưởng", Toast.Good);
        }
        if (changed) PlayerGear.Instance.BountiesChanged();
    }

    public static void Claim(Bounty bounty)
    {
        if (List == null || !bounty.Done || !List.Remove(bounty)) return;
        PlayerGear.Instance.Data.bountiesDone++;
        PlayerStats.Instance.AddCoin(bounty.coins);
        AudioManager.Instance?.PlaySFX(Sfx.Coin);
        var item = GameData.Instance.Item(bounty.itemId);
        Toast.Show($"Thưởng truy nã: +{bounty.coins} xu, {item?.name} x{bounty.itemCount}", Toast.Good, item?.icon);
        PlayerGear.Instance.Add(bounty.itemId, bounty.itemCount);
        Current();
    }

    /// <summary>Đổi lệnh khó chịu lấy lệnh khác, tốn chút xu.</summary>
    public static int RerollCost => PlayerStats.Instance != null ? 20 + 5 * PlayerStats.Instance.level : 0;

    public static void Reroll(Bounty bounty)
    {
        if (List == null || !List.Contains(bounty) || !PlayerStats.Instance.TrySpend(RerollCost)) return;
        List.Remove(bounty);
        Current();
        PlayerGear.Instance.BountiesChanged();
    }
}
