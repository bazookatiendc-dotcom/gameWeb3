using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Một món đồ đang có. wear và scars đếm từ 0 để đồ trong save cũ được coi là còn nguyên.</summary>
[Serializable]
public class OwnedGear
{
    public string uid;
    public string id;
    public int level;
    /// <summary>Độ bền đã mất.</summary>
    public int wear;
    /// <summary>Số lần đã sửa, mỗi lần sửa độ bền tối đa giảm 10.</summary>
    public int scars;
    /// <summary>Dòng phụ, 0 = không có. Xem Affixes.</summary>
    public int affix;
    public int roll;

    public int MaxDurability => Mathf.Max(40, 100 - 10 * scars);
    public int Durability => Mathf.Max(0, MaxDurability - wear);
    public bool Broken => Durability <= 0;
}

public enum UpgradeResult { Blocked, Failed, Success, Great, Destroyed }

[Serializable] public class ItemStack { public string id; public int count; }

/// <summary>NFT đang mặc. Document gốc vẫn nằm trong Inventory, chỉ bị ẩn khỏi túi để không bán được khi đang mặc.</summary>
[Serializable]
public class EquippedNft
{
    public string docId;
    public string itemId;
    public float hp, mana, attack, defense;
}

/// <summary>Phần dữ liệu RPG của người chơi, lưu thành một chuỗi JSON trong Users/{wallet}.rpg.</summary>
[Serializable]
public class RpgSave
{
    public List<OwnedGear> gear = new List<OwnedGear>();
    public List<ItemStack> items = new List<ItemStack>();
    public string[] equipped = new string[GearRules.SlotCount]; // uid theo GearKind
    public EquippedNft nft = new EquippedNft();
    public string skin = "red";
    public List<string> skins = new List<string>();   // skin mua bằng xu, skin cốt truyện suy ra từ quest
    public List<string> opened = new List<string>();  // rương đã mở, vật phẩm trên map đã nhặt
    public int[] talents = new int[Talents.Count];
    public List<Bounty> bounties = new List<Bounty>();
    public int bountiesDone;
    public int bestWave; // đợt cao nhất đã qua ở đấu trường
}

/// <summary>Túi đồ, trang bị, cường hóa và thuốc của nhân vật. Chỉ số cộng thêm nằm riêng, không trộn vào chỉ số gốc.</summary>
public class PlayerGear : MonoBehaviour
{
    public static PlayerGear Instance { get; private set; }

    /// <summary>Túi, trang bị hoặc skin vừa đổi.</summary>
    public static event Action Changed;

    public RpgSave Data { get; private set; } = new RpgSave();

    public float Hp { get; private set; }
    public float Mana { get; private set; }
    public float Attack { get; private set; }
    public float Defense { get; private set; }
    public float Speed { get; private set; }
    /// <summary>Tổng điểm dòng phụ của đồ đang mặc, theo thứ tự trong Affixes.</summary>
    public int[] AffixPoints { get; } = new int[Affixes.Count];

    private const float PotionCooldown = 1.5f;
    private float potionReadyAt;

    private class Buff { public GearItem source; public float until; }
    private readonly List<Buff> buffs = new List<Buff>();

    public float PotionRemaining => Mathf.Max(0f, potionReadyAt - Time.time);

    private void Awake() => Instance = this;

    private void Update()
    {
        if (buffs.Count > 0 && buffs.RemoveAll(b => Time.time >= b.until) > 0) Refresh();
    }

    // ════════════════════════════════════════════════════════
    //  Lưu / tải
    // ════════════════════════════════════════════════════════

    public string ToJson() => JsonUtility.ToJson(Data);

    public void Load(string json)
    {
        Data = new RpgSave();
        if (!string.IsNullOrEmpty(json))
        {
            try { JsonUtility.FromJsonOverwrite(json, Data); }
            catch (Exception e) { Debug.LogError("Dữ liệu đồ bị hỏng, dùng túi trống: " + e.Message); Data = new RpgSave(); }
        }
        if (Data.equipped == null || Data.equipped.Length != GearRules.SlotCount) Array.Resize(ref Data.equipped, GearRules.SlotCount);
        if (Data.talents == null || Data.talents.Length != Talents.Count) Array.Resize(ref Data.talents, Talents.Count);
        Data.bounties ??= new List<Bounty>();
        Data.gear.RemoveAll(g => GameData.Instance.Item(g.id) == null);
        Data.items.RemoveAll(s => GameData.Instance.Item(s.id) == null || s.count <= 0);
        Refresh();
    }

    public void TalentsChanged()
    {
        AudioManager.Instance?.PlaySFX(Sfx.Unlock);
        Commit();
    }

    /// <summary>Lưu lại sau khi truy nã đổi (nhận mới, đếm thêm, trả thưởng).</summary>
    public void BountiesChanged()
    {
        Changed?.Invoke();
        PlayerStats.Instance?.MarkDirty();
    }

    private void Commit()
    {
        Refresh();
        PlayerStats.Instance?.SaveSoon();
    }

    private void Refresh()
    {
        Hp = Mana = Attack = Defense = Speed = 0f;
        Array.Clear(AffixPoints, 0, AffixPoints.Length);
        for (int i = 0; i < GearRules.SlotCount; i++)
        {
            var worn = Worn((GearKind)i);
            if (worn == null) continue;
            var item = GameData.Instance.Item(worn.id);
            float k = GearRules.UpgradeMultiplier(worn.level) * (worn.Broken ? GearRules.BrokenPower : 1f);
            Hp += Mathf.Round(item.hp * k);
            Mana += Mathf.Round(item.mana * k);
            Attack += Mathf.Round(item.attack * k);
            Defense += Mathf.Round(item.defense * k);
            if (worn.Broken) continue;
            Speed += item.speed;
            if (Affixes.Has(worn)) AffixPoints[worn.affix - 1] += worn.roll;
        }
        if (WearsNft)
        {
            Hp += Data.nft.hp;
            Mana += Data.nft.mana;
            Attack += Data.nft.attack;
            Defense += Data.nft.defense;
        }
        var skin = GameData.Instance.Skin(Data.skin);
        if (skin != null)
        {
            Hp += skin.hp;
            Attack += skin.attack;
            Defense += skin.defense;
        }
        PlayerStats.Instance?.OnGearChanged();
        Changed?.Invoke();
    }

    /// <summary>Tổng phần trăm đang được thuốc tăng thêm.</summary>
    public float BuffAttack => Total(b => b.buffAttack);
    public float BuffDefense => Total(b => b.buffDefense);
    public float BuffSpeed => Total(b => b.buffSpeed);

    private float Total(Func<GearItem, float> pick)
    {
        float sum = 0f;
        foreach (var b in buffs) sum += pick(b.source);
        return sum;
    }

    /// <summary>Các thuốc đang có tác dụng và số giây còn lại, cho HUD.</summary>
    public IEnumerable<(GearItem item, float seconds)> ActiveBuffs()
    {
        foreach (var b in buffs) yield return (b.source, b.until - Time.time);
    }

    // ════════════════════════════════════════════════════════
    //  Túi
    // ════════════════════════════════════════════════════════

    public int Count(string id) => Data.items.Find(s => s.id == id)?.count ?? 0;

    public void Add(string id, int count = 1)
    {
        var item = GameData.Instance.Item(id);
        if (item == null || count <= 0) return;

        if (item.IsGear)
            for (int i = 0; i < count; i++) Data.gear.Add(new OwnedGear { uid = Guid.NewGuid().ToString("N").Substring(0, 10), id = id });
        else AddStack(id, count);
        Commit();
    }

    /// <summary>Nhặt đồ rơi. Trang bị có thể kèm dòng phụ. Trả về tên để báo cho người chơi.</summary>
    public string PickUp(GearItem item, int count)
    {
        int before = Data.gear.Count;
        Add(item.id, count);
        string name = item.name;
        for (int i = before; i < Data.gear.Count; i++)
        {
            Affixes.Roll(Data.gear[i], item.rarity);
            if (Affixes.Has(Data.gear[i])) name = $"{item.name} [{Affixes.Name(Data.gear[i])}]";
        }
        if (Data.gear.Count > before) Commit();
        return name;
    }

    public static int ReforgeCost(OwnedGear gear)
    {
        var item = GameData.Instance.Item(gear.id);
        return (30 + 15 * item.level) * (1 + item.rarity);
    }

    /// <summary>Trả xu để quay dòng phụ mới đè lên dòng cũ. Luôn ra một dòng, nhưng có thể dở hơn dòng đang có.</summary>
    public bool Reforge(OwnedGear gear)
    {
        if (!Data.gear.Contains(gear) || !PlayerStats.Instance.TrySpend(ReforgeCost(gear))) return false;
        Affixes.Roll(gear, GameData.Instance.Item(gear.id).rarity, true);
        AudioManager.Instance?.PlaySFX(Sfx.Upgrade);
        Toast.Show(Affixes.Describe(gear), Toast.Good, GameData.Instance.Item(gear.id).icon);
        Commit();
        return true;
    }

    public void RecordWave(int wave)
    {
        Data.bestWave = wave;
        Commit();
    }

    private void AddStack(string id, int count)
    {
        var stack = Data.items.Find(s => s.id == id);
        if (stack == null) Data.items.Add(new ItemStack { id = id, count = count });
        else stack.count += count;
    }

    private bool Take(string id, int count)
    {
        var stack = Data.items.Find(s => s.id == id);
        if (stack == null || stack.count < count) return false;
        stack.count -= count;
        if (stack.count == 0) Data.items.Remove(stack);
        return true;
    }

    /// <summary>Đánh dấu rương đã mở hoặc vật phẩm đã nhặt. Trả về false nếu đã lấy từ trước.</summary>
    public bool TryOpen(string id)
    {
        if (Data.opened.Contains(id)) return false;
        Data.opened.Add(id);
        Commit();
        return true;
    }

    public bool WasOpened(string id) => Data.opened.Contains(id);

    // ════════════════════════════════════════════════════════
    //  Trang bị
    // ════════════════════════════════════════════════════════

    public bool WearsNft => Data.nft != null && !string.IsNullOrEmpty(Data.nft.docId);

    public OwnedGear Worn(GearKind slot)
    {
        string uid = Data.equipped[(int)slot];
        return string.IsNullOrEmpty(uid) ? null : Data.gear.Find(g => g.uid == uid);
    }

    public bool IsWorn(OwnedGear gear) => Array.IndexOf(Data.equipped, gear.uid) >= 0;

    public bool Equip(OwnedGear gear)
    {
        var item = GameData.Instance.Item(gear.id);
        if (PlayerStats.Instance.level < item.level)
        {
            Toast.Show($"Cần cấp {item.level} để dùng {item.name}", Toast.Bad);
            AudioManager.Instance?.PlaySFX(Sfx.NoMana);
            return false;
        }
        Data.equipped[(int)item.kind] = gear.uid;
        if (item.kind == GearKind.Armor) Data.nft = new EquippedNft();
        AudioManager.Instance?.PlaySFX(Sfx.Equip);
        Commit();
        return true;
    }

    public void Unequip(GearKind slot)
    {
        Data.equipped[(int)slot] = "";
        if (slot == GearKind.Armor) Data.nft = new EquippedNft();
        AudioManager.Instance?.PlaySFX(Sfx.Equip);
        Commit();
    }

    /// <summary>Mặc giáp NFT vào ô giáp. Vật phẩm không mất đi, tháo ra là bán được lại.</summary>
    public void EquipNft(string docId, ItemData item)
    {
        Data.equipped[(int)GearKind.Armor] = "";
        Data.nft = new EquippedNft
        {
            docId = docId,
            itemId = item.itemId,
            hp = Firestore.ParseFloat(item.hp),
            mana = Firestore.ParseFloat(item.mana),
            attack = Firestore.ParseFloat(item.attack),
            defense = Firestore.ParseFloat(item.armor)
        };
        AudioManager.Instance?.PlaySFX(Sfx.Equip);
        Commit();
    }

    // ════════════════════════════════════════════════════════
    //  Mua, bán, cường hóa
    // ════════════════════════════════════════════════════════

    /// <summary>Đứng cạnh thương nhân được bớt 10%.</summary>
    public static int PriceOf(GearItem item) => Mathf.CeilToInt(item.price * (Merchant.Near(Merchant.Service.Shop) ? 0.9f : 1f));

    public bool Buy(GearItem item, int count = 1)
    {
        if (item.price <= 0 || !PlayerStats.Instance.TrySpend(PriceOf(item) * count)) return false;
        Add(item.id, count);
        AudioManager.Instance?.PlaySFX(Sfx.Coin);
        Toast.Show($"Đã mua {item.name}" + (count > 1 ? $" x{count}" : ""), Toast.Good, item.icon);
        return true;
    }

    public void Sell(OwnedGear gear)
    {
        if (IsWorn(gear) || !Data.gear.Remove(gear)) return;
        var item = GameData.Instance.Item(gear.id);
        Paid(item, item.SellPrice);
    }

    public void SellStack(string id, int count)
    {
        var item = GameData.Instance.Item(id);
        if (Take(id, count)) Paid(item, item.SellPrice * count);
    }

    private void Paid(GearItem item, int coins)
    {
        PlayerStats.Instance.AddCoin(coins);
        AudioManager.Instance?.PlaySFX(Sfx.Coin);
        Toast.Show($"Bán {item.name}: +{coins} xu", Toast.Good, item.icon);
        Commit();
    }

    /// <summary>Tỉ lệ thành công của lần đập tới, tính cả thợ rèn, thiên phú và đá may mắn.</summary>
    public static float UpgradeChance(int target, bool stone = false) =>
        Mathf.Min(1f, GearRules.SuccessRate(target) + (Merchant.Near(Merchant.Service.Smith) ? 0.1f : 0f) + Talents.Bonus(Talents.Kind.Luck) + (stone ? GearRules.StoneBonus : 0f));

    /// <summary>Lý do chưa cường hóa được, null nếu đủ điều kiện.</summary>
    public string UpgradeProblem(OwnedGear gear)
    {
        if (gear.level >= GearRules.MaxUpgrade) return "Đã đạt cấp tối đa";
        int target = gear.level + 1;
        foreach (var (id, count) in GearRules.UpgradeMaterials(target))
            if (Count(id) < count) return "Thiếu " + GameData.Instance.Item(id).name;
        return PlayerStats.Instance.coin < GearRules.UpgradeCoins(GameData.Instance.Item(gear.id).Value, target) ? "Thiếu xu" : null;
    }

    /// <summary>
    /// Đập đồ. Xịt thì mất độ bền, độ bền đã cạn mà còn xịt thì vỡ luôn món đồ.
    /// Bùa hộ khí chặn được một lần xịt, chỉ mất bùa khi thật sự xịt.
    /// </summary>
    public UpgradeResult Upgrade(OwnedGear gear, bool stone = false, bool charm = false)
    {
        string problem = UpgradeProblem(gear);
        if (problem != null)
        {
            Toast.Show(problem, Toast.Bad);
            AudioManager.Instance?.PlaySFX(Sfx.NoMana);
            return UpgradeResult.Blocked;
        }

        int target = gear.level + 1;
        var item = GameData.Instance.Item(gear.id);
        float chance = UpgradeChance(target, stone && Take(GearRules.LuckStone, 1));
        PlayerStats.Instance.TrySpend(GearRules.UpgradeCoins(item.Value, target));
        foreach (var (id, count) in GearRules.UpgradeMaterials(target)) Take(id, count);

        UpgradeResult result;
        if (UnityEngine.Random.value < chance)
        {
            bool great = target < GearRules.MaxUpgrade && UnityEngine.Random.value < GearRules.GreatChance;
            gear.level = great ? target + 1 : target;
            result = great ? UpgradeResult.Great : UpgradeResult.Success;
        }
        else if (charm && Take(GearRules.GuardCharm, 1)) result = UpgradeResult.Failed;
        else if (gear.Broken)
        {
            for (int i = 0; i < Data.equipped.Length; i++)
                if (Data.equipped[i] == gear.uid) Data.equipped[i] = "";
            Data.gear.Remove(gear);
            var (scrap, amount) = GearRules.UpgradeMaterials(target)[0];
            AddStack(scrap, Mathf.Max(1, amount / 2)); // vớt lại được chút nguyên liệu
            result = UpgradeResult.Destroyed;
        }
        else
        {
            gear.wear = Mathf.Min(gear.MaxDurability, gear.wear + GearRules.FailWear(target));
            result = UpgradeResult.Failed;
        }
        Commit();
        return result;
    }

    public static int RepairCost(OwnedGear gear)
    {
        float cost = GameData.Instance.Item(gear.id).Value * 0.3f * gear.wear / 100f * (Merchant.Near(Merchant.Service.Smith) ? 1f : 1.5f);
        return Mathf.Max(5, Mathf.CeilToInt(cost));
    }

    /// <summary>Sửa đầy độ bền, nhưng độ bền tối đa giảm dần sau mỗi lần sửa.</summary>
    public bool Repair(OwnedGear gear)
    {
        if (gear.wear <= 0 || !PlayerStats.Instance.TrySpend(RepairCost(gear))) return false;
        gear.wear = 0;
        gear.scars++;
        AudioManager.Instance?.PlaySFX(Sfx.Equip);
        Toast.Show($"Đã sửa {GameData.Instance.Item(gear.id).name}, độ bền tối đa còn {gear.MaxDurability}", Toast.Good, GameData.Instance.Item(gear.id).icon);
        Commit();
        return true;
    }

    /// <summary>Hao mòn khi dùng. Chỉ tính lại chỉ số và báo lúc món đồ vừa hỏng.</summary>
    public void WearDown(bool weapon, int amount)
    {
        bool broke = false;
        for (int i = 0; i < GearRules.SlotCount; i++)
        {
            if (((GearKind)i == GearKind.Weapon) != weapon) continue;
            var worn = Worn((GearKind)i);
            if (worn == null || worn.Broken) continue;
            worn.wear += amount;
            if (!worn.Broken) continue;
            broke = true;
            Toast.Show($"{GameData.Instance.Item(worn.id).name} đã hỏng, chỉ còn nửa sức. Đi sửa thôi!", Toast.Bad, GameData.Instance.Item(worn.id).icon);
        }
        if (broke) Commit();
        else PlayerStats.Instance?.MarkDirty();
    }

    // ════════════════════════════════════════════════════════
    //  Thuốc
    // ════════════════════════════════════════════════════════

    public bool Use(string id)
    {
        var item = GameData.Instance.Item(id);
        var stats = PlayerStats.Instance;
        if (item == null || item.kind != GearKind.Potion || PlayerHealth.instance == null || PlayerHealth.instance.IsDead) return false;
        if (PotionRemaining > 0f) return false;

        string problem = Count(id) <= 0 ? $"Hết {item.name}, mua thêm ở cửa hàng"
            : item.healPercent > 0f && item.manaAmount <= 0f && stats.currentHp >= stats.MaxHp ? "Máu đang đầy" : null;
        if (problem != null)
        {
            Toast.Show(problem, Toast.Bad, item.icon);
            AudioManager.Instance?.PlaySFX(Sfx.NoMana);
            return false;
        }

        Take(id, 1);
        potionReadyAt = Time.time + PotionCooldown;
        if (item.healPercent > 0f)
        {
            float heal = Mathf.Min(stats.MaxHp - stats.currentHp, Mathf.Ceil(stats.MaxHp * item.healPercent / 100f));
            stats.currentHp += heal;
            DamagePopupPool.Instance?.ShowText("+" + heal.ToString("0"), transform.position + Vector3.up * 0.6f, DamagePopup.Heal);
        }
        if (item.manaAmount > 0f)
        {
            // Bình mana cho phép vượt mức tối đa, nhân vật cấp thấp cần vậy mới đủ 40 mana để gọi boss
            stats.currentMana += Mathf.Max(item.manaAmount, stats.MaxMana * 0.4f);
            DamagePopupPool.Instance?.ShowText("+Mana", transform.position + Vector3.up * 0.6f, DamagePopup.Mana);
        }
        if (item.buffSeconds > 0f)
        {
            buffs.RemoveAll(b => b.source == item); // uống lại thì tính giờ lại, không cộng dồn
            buffs.Add(new Buff { source = item, until = Time.time + item.buffSeconds });
        }
        if (item.exp > 0) stats.AddExp(item.exp);

        AudioManager.Instance?.PlaySFX(Sfx.Pickup);
        Commit();
        return true;
    }

    // ════════════════════════════════════════════════════════
    //  Skin
    // ════════════════════════════════════════════════════════

    public bool OwnsSkin(SkinData skin) =>
        (skin.price <= 0 && string.IsNullOrEmpty(skin.unlockQuest)) || Data.skins.Contains(skin.id) || Story.Reached(skin.unlockQuest);

    public void BuySkin(SkinData skin)
    {
        if (OwnsSkin(skin) || skin.price <= 0 || !PlayerStats.Instance.TrySpend(skin.price)) return;
        Data.skins.Add(skin.id);
        AudioManager.Instance?.PlaySFX(Sfx.Coin);
        WearSkin(skin);
    }

    public void WearSkin(SkinData skin)
    {
        if (!OwnsSkin(skin)) return;
        Data.skin = skin.id;
        AudioManager.Instance?.PlaySFX(Sfx.Equip);
        Commit();
    }
}
