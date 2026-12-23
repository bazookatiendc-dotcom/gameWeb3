using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Thế giới: quái theo khu và cấp, kết giới, chặn nước, NPC dịch vụ, rương và kho báu.</summary>
public static partial class GameSetup
{
    [MenuItem("Tools/Game Setup/7. World (Enemies, Gates, NPCs)")]
    public static void BuildWorld()
    {
        var scene = OpenGamePlay();
        TunePrefabs();
        PlaceEnemies();
        TuneOldEnemies();
        PlaceGates();
        PlaceNpcs();
        PlaceDuels();
        PlaceArena();
        FillChests();
        HideTreasure();
        BlockWater();
        CheckReachable();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[GameSetup] Đã xếp quái, kết giới và NPC.");
    }

    // ════════════════════════════════════════════════════════
    //  Quái theo khu
    // ════════════════════════════════════════════════════════

    private class Species
    {
        public string name;
        public float hp, attack;
        public (string id, float chance, int min, int max)[] loot;
    }

    // Hệ số so với công thức chung: máu = 18·L(L+1), sức đánh = 4·L(L+1)
    private static readonly Dictionary<string, Species> AllSpecies = new()
    {
        ["slime"] = new() { name = "Slime", hp = 0.7f, attack = 0.7f, loot = new[] { ("mat_slime", 0.6f, 1, 2), ("bread", 0.1f, 1, 1) } },
        ["goblin"] = new() { name = "Goblin", hp = 1f, attack = 1f, loot = new[] { ("mat_fang", 0.55f, 1, 2), ("potion_hp", 0.08f, 1, 1) } },
        ["mushroom"] = new() { name = "Nấm Độc", hp = 1f, attack = 0.9f, loot = new[] { ("mat_crystal", 0.5f, 1, 2), ("potion_mana", 0.1f, 1, 1) } },
        ["eye"] = new() { name = "Mắt Bay", hp = 0.75f, attack = 0.9f, loot = new[] { ("mat_crystal", 0.55f, 1, 2), ("potion_speed", 0.05f, 1, 1) } },
        ["tnt"] = new() { name = "Goblin Thuốc Nổ", hp = 0.9f, attack = 1.1f, loot = new[] { ("mat_iron", 0.55f, 1, 2), ("potion_atk", 0.05f, 1, 1) } },
        ["barrel"] = new() { name = "Goblin Ôm Thùng", hp = 0.7f, attack = 1.1f, loot = new[] { ("mat_iron", 0.6f, 1, 2), ("potion_def", 0.05f, 1, 1) } },
        ["skeleton"] = new() { name = "Bộ Xương", hp = 1.1f, attack = 1.1f, loot = new[] { ("mat_bone", 0.5f, 1, 2), ("potion_hp_big", 0.07f, 1, 1) } },
    };

    private static readonly int[] CoinsByLevel = { 0, 5, 7, 10, 14, 19, 24, 31, 38, 45, 52, 62, 72, 80, 88, 96 };

    private class Pack
    {
        public string area, prefab, species;
        public (float x, float y, int level)[] at;
    }

    private static readonly Pack[] Packs =
    {
        new() { area = "meadow", prefab = "Slime", species = "slime", at = new[] { (10f, 29f, 1), (21.5f, 28.5f, 1), (13f, 32.5f, 1), (22f, 34.5f, 1), (25f, 30f, 1), (8f, 34f, 2), (18f, 39.5f, 2), (13f, 36.5f, 2), (27f, 36f, 3) } },
        new() { area = "goblin", prefab = "Goblin", species = "goblin", at = new[] { (-37f, -10f, 3), (-36f, -14.5f, 3), (-31f, -15f, 4), (-28.4f, -15.8f, 4) } },
        new() { area = "desert", prefab = "Goblin", species = "goblin", at = new[] { (-61f, -27f, 5), (-60f, -31.5f, 5), (-54f, -26f, 6), (-53f, -31f, 6) } },
        new() { area = "forest", prefab = "Mushroom", species = "mushroom", at = new[] { (43f, 29.5f, 7), (46f, 38f, 7), (55f, 30.5f, 8), (58f, 37f, 8), (50f, 42f, 9) } },
        new() { area = "forest", prefab = "FlyingEye", species = "eye", at = new[] { (48f, 46f, 9), (63.5f, 34.5f, 8), (53f, 36f, 7), (43f, 43f, 8) } },
        new() { area = "camp", prefab = "TntGoblin", species = "tnt", at = new[] { (43f, 3f, 9), (59.5f, 4f, 10), (60f, 14.5f, 9), (42f, 13.5f, 10) } },
        new() { area = "camp", prefab = "BarrelGoblin", species = "barrel", at = new[] { (48f, 8f, 9), (55f, 8f, 10), (51f, 13f, 9) } },
        new() { area = "graveyard", prefab = "Skeleton", species = "skeleton", at = new[] { (-17f, -52f, 11), (-15f, -60f, 12), (-21f, -58f, 12) } },
    };

    private class Elite
    {
        public string area, prefab, species, name;
        public float x, y;
        public int level;
        public (string id, float chance, int min, int max)[] loot;
    }

    private static readonly Elite[] Elites =
    {
        new() { area = "meadow", prefab = "Slime", species = "slime", name = "Slime Chúa", x = 13f, y = 40f, level = 3,
            loot = new[] { ("mat_slime", 1f, 4, 6), ("silver_ring", 0.35f, 1, 1), ("leather_boots", 0.3f, 1, 1), ("potion_hp", 1f, 1, 2) } },
        new() { area = "desert", prefab = "Goblin", species = "goblin", name = "Goblin Cướp Đường", x = -49.5f, y = -28.7f, level = 7,
            loot = new[] { ("mat_fang", 1f, 4, 6), ("power_ring", 0.2f, 1, 1), ("spike_mace", 0.15f, 1, 1), ("nomad_boots", 0.3f, 1, 1) } },
        new() { area = "forest", prefab = "Mushroom", species = "mushroom", name = "Nấm Độc Vương", x = 57f, y = 43f, level = 9,
            loot = new[] { ("mat_crystal", 1f, 4, 6), ("blue_necklace", 0.35f, 1, 1), ("wolf_shield", 0.15f, 1, 1), ("ice_sword", 0.12f, 1, 1) } },
        new() { area = "camp", prefab = "TntGoblin", species = "tnt", name = "Tù Trưởng Goblin", x = 52.5f, y = 10f, level = 11,
            loot = new[] { ("mat_iron", 1f, 4, 6), ("jade_axe", 0.15f, 1, 1), ("ruby_necklace", 0.15f, 1, 1), ("steel_boots", 0.25f, 1, 1) } },
        new() { area = "graveyard", prefab = "Skeleton", species = "skeleton", name = "Kỵ Sĩ Xương", x = -31.5f, y = -56.5f, level = 14,
            loot = new[] { ("mat_bone", 1f, 4, 6), ("shadow_sword", 0.12f, 1, 1), ("star_medal", 0.15f, 1, 1), ("dragon_shield", 0.12f, 1, 1) } },
    };

    // Dịch vụ và NPC mới, dùng chung cho bước đặt cây để không trồng cây đè lên
    private static readonly (string label, Merchant.Service service, string sheet, float x, float y)[] Shops =
    {
        ("Thương nhân", Merchant.Service.Shop, "Merchant", 4.2f, 4.2f), ("Thợ rèn", Merchant.Service.Smith, "Smith", 7.2f, 4.2f), ("Thợ may", Merchant.Service.Tailor, "Tailor", -6f, 4.2f),
        ("Thương nhân", Merchant.Service.Shop, "Merchant", -33.4f, 3.6f), ("Thợ rèn", Merchant.Service.Smith, "Smith", -39f, 2.4f),
        ("Thương nhân", Merchant.Service.Shop, "Merchant", -59.6f, -12.6f), ("Thợ rèn", Merchant.Service.Smith, "Smith", -62.6f, -10.6f), ("Thợ may", Merchant.Service.Tailor, "Tailor", -65.8f, -13.2f),
        ("Thương nhân", Merchant.Service.Shop, "Merchant", 23.4f, 31.2f),
        ("Thương nhân", Merchant.Service.Shop, "Merchant", -28f, -30.6f), ("Thợ rèn", Merchant.Service.Smith, "Smith", -21.6f, -30.4f),
        ("Thương nhân", Merchant.Service.Shop, "Merchant", 6.8f, -48.6f), ("Thợ rèn", Merchant.Service.Smith, "Smith", -3.4f, -48.4f),
    };
    private static readonly Vector2 LamPosition = new(27.3f, 31.2f);

    private static readonly (string prefab, float x, float y)[] Treasures =
    {
        ("Armor", 6.5f, 36.6f), ("Armor_P", 39.6f, 3.4f), ("Armor24", -64f, -31.6f), ("Armor25", 63f, 38.2f), ("Armor27", -84f, -63.4f),
    };

    private static IEnumerable<Vector2> KeepClear => Packs.SelectMany(p => p.at).Select(a => new Vector2(a.x, a.y))
        .Concat(Elites.Select(e => new Vector2(e.x, e.y))).Concat(Shops.Select(s => new Vector2(s.x, s.y)))
        .Concat(Treasures.Select(t => new Vector2(t.x, t.y))).Append(LamPosition).Append(new Vector2(66f, 6.5f))
        .Append(new Vector2(39.6f, 33f)).Append(new Vector2(50f, 17f)).Append(new Vector2(16.9f, 27f));

    private static void Tune(BaseEnemy enemy, string species, int level, string eliteName = null, (string, float, int, int)[] loot = null)
    {
        var kind = AllSpecies[species];
        bool elite = eliteName != null;
        float power = level * (level + 1);
        float hp = 29f * power * kind.hp, attack = 4f * power * kind.attack;
        if (species == "slime" && level == 1) attack = 4f; // con đầu tiên người chơi gặp, tay không vẫn phải đánh được

        Set(enemy, ("species", species), ("displayName", elite ? eliteName : kind.name), ("level", level), ("elite", elite),
            ("maxHealth", Mathf.RoundToInt(hp * (elite ? 5f : 1f))), ("attackDamage", Mathf.Round(attack * (elite ? 1.3f : 1f))), ("defense", 0));
        if (enemy is NormalEnemy)
            Set(enemy, ("exp", Mathf.RoundToInt(2.2f * level + 3f) * (elite ? 6 : 1)), ("coin", CoinsByLevel[level] * (elite ? 6 : 1)));
        if (elite)
        {
            enemy.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
            Set(enemy, ("knockbackResistance", 0.7f));
        }
        SetLoot(enemy.gameObject, loot ?? kind.loot);
    }

    private static void SetLoot(GameObject go, (string id, float chance, int min, int max)[] loot)
    {
        var dropper = GetOrAdd<LootDropper>(go);
        dropper.loot = loot.Select(l => new LootDropper.Loot { itemId = l.id, chance = l.chance, min = l.min, max = l.max }).ToArray();
        EditorUtility.SetDirty(dropper);
    }

    private static void Boss(BaseEnemy enemy, string species, string name, int level, int hp, float attack, int exp, int coin, params (string, float, int, int)[] loot)
    {
        Set(enemy, ("species", species), ("displayName", name), ("level", level), ("elite", true), ("boss", true), ("maxHealth", Mathf.RoundToInt(hp * 1.5f)), ("attackDamage", attack), ("defense", 0));
        if (enemy is NormalEnemy) Set(enemy, ("exp", exp), ("coin", coin));
        SetLoot(enemy.gameObject, loot);
    }

    private static void TuneMinotaur(BaseEnemy e) => Boss(e, "minotaur", "Minotaur", 8, 7800, 170f, 150, 500, ("mat_horn", 1f, 1, 2), ("steel_armor", 0.2f, 1, 1), ("potion_hp_big", 1f, 1, 2));
    private static void TuneEvil(BaseEnemy e) => Boss(e, "evil", "Pháp Sư Lửa", 15, 34000, 1000f, 500, 2000, ("mat_core", 1f, 1, 2), ("holy_cross", 0.2f, 1, 1), ("holy_shield", 0.12f, 1, 1), ("fire_sword", 0.25f, 1, 1));

    // Prefab giữ chỉ số mặc định của loài, để kéo thêm quái vào scene là dùng được ngay
    private static void TunePrefabs()
    {
        foreach (var (prefab, species, level) in new[] { ("Slime", "slime", 1), ("Mushroom", "mushroom", 7), ("FlyingEye", "eye", 7), ("TntGoblin", "tnt", 9), ("BarrelGoblin", "barrel", 9) })
        {
            using var scope = new PrefabUtility.EditPrefabContentsScope(NewEnemyDir + prefab + ".prefab");
            Tune(scope.prefabContentsRoot.GetComponent<BaseEnemy>(), species, level);
        }
        EditPrefab("Goblin", go => Tune(go.GetComponent<BaseEnemy>(), "goblin", 3));
        EditPrefab("Skeleton", go => Tune(go.GetComponent<BaseEnemy>(), "skeleton", 11));
        EditPrefab("Minotaur", go => TuneMinotaur(go.GetComponent<BaseEnemy>()));
        EditPrefab("EvilBoss", go => TuneEvil(go.GetComponent<BaseEnemy>()));
    }

    private static GameObject EnemyPrefab(string name)
    {
        string path = NewEnemyDir + name + ".prefab";
        return Load<GameObject>(File.Exists(path) ? path : EnemyDir + name + ".prefab");
    }

    private static EnemyZone Zone(Transform parent)
    {
        var zone = GetOrAdd<EnemyZone>(parent.gameObject);
        Set(zone, ("respawnFx", Fx("Puff")));
        return zone;
    }

    private static void PlaceEnemies()
    {
        var folder = SceneFolder("Enemies", true);
        var camp = new List<GameObject>();

        Transform AreaFolder(string area)
        {
            var group = folder.Find(area);
            if (group != null) return group;
            group = new GameObject(area).transform;
            group.SetParent(folder, false);
            Zone(group);
            return group;
        }

        foreach (var pack in Packs)
            for (int i = 0; i < pack.at.Length; i++)
            {
                var enemy = (GameObject)PrefabUtility.InstantiatePrefab(EnemyPrefab(pack.prefab), AreaFolder(pack.area));
                enemy.name = $"{pack.prefab} ({i + 1})";
                enemy.transform.position = new Vector3(pack.at[i].x, pack.at[i].y);
                Tune(enemy.GetComponent<BaseEnemy>(), pack.species, pack.at[i].level);
                if (pack.area == "camp") camp.Add(enemy);
            }
        foreach (var elite in Elites)
        {
            var enemy = (GameObject)PrefabUtility.InstantiatePrefab(EnemyPrefab(elite.prefab), AreaFolder(elite.area));
            enemy.name = elite.name;
            enemy.transform.position = new Vector3(elite.x, elite.y);
            Tune(enemy.GetComponent<BaseEnemy>(), elite.species, elite.level, elite.name, elite.loot);
            EliteSkills(enemy, elite.area);
            if (elite.area == "camp") camp.Add(enemy);
        }

        // Rương thưởng mở được khi dọn sạch trại
        var chest = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Assets/Prefabs/Chest/Chest.prefab"), folder);
        chest.name = "GoblinCampChest";
        chest.transform.position = new Vector3(66f, 6.5f);
        Set(chest.GetComponentInChildren<ChestEnemyRequirement>(true), ("requiredEnemies", camp.ToArray()));
    }

    // Tinh anh dùng lại chiêu của loài nhưng nhiều đợt hơn, và biết gọi lính
    private static void EliteSkills(GameObject go, string area)
    {
        void Summon(GameObject minion, int count, int max, Color color) =>
            Set(GetOrAdd<SummonSkill>(go), ("minRange", 0f), ("maxRange", 9f), ("cooldown", 16f), ("castTime", 0.7f), ("sfx", Sfx.Whirlwind), ("minion", minion), ("count", count), ("maxAlive", max), ("color", color));
        switch (area)
        {
            case "meadow":
                Set(GetOrAdd<LeapSkill>(go), ("damageMultiplier", 1f), ("maxRange", 6f), ("cooldown", 8f), ("radius", 1.9f), ("height", 3.2f), ("hops", 2), ("shake", 0.3f), ("shards", 8), ("shard", Fx("Orb")));
                Summon(EnemyPrefab("Slime"), 2, 4, new Color(0.45f, 1f, 0.85f));
                break;
            case "desert":
                Set(GetOrAdd<ChargeSkill>(go), ("repeats", 3), ("cooldown", 7f));
                Set(GetOrAdd<SpinSkill>(go), ("minRange", 0f), ("maxRange", 4f), ("cooldown", 11f), ("castTime", 0.6f), ("damageMultiplier", 0.7f), ("sfx", Sfx.Whirlwind), ("radius", 1.8f), ("color", new Color(1f, 0.8f, 0.4f)));
                break;
            case "forest":
                Set(GetOrAdd<RingShotSkill>(go), ("maxRange", 8f), ("cooldown", 8f), ("count", 12), ("waves", 3), ("twist", 15f), ("interval", 0.4f));
                Summon(EnemyPrefab("Mushroom"), 2, 2, new Color(1f, 0.5f, 0.55f));
                break;
            case "camp":
                Set(GetOrAdd<SlamSkill>(go), ("minRange", 0f), ("strikes", 7), ("interval", 0.22f), ("scatter", 3f), ("cooldown", 8f));
                Summon(EnemyPrefab("BarrelGoblin"), 2, 2, new Color(1f, 0.7f, 0.3f));
                break;
            case "graveyard":
                Set(GetOrAdd<LaneSkill>(go), ("lanes", 3), ("fan", 30f), ("length", 7f), ("cooldown", 7f));
                Set(GetOrAdd<BlinkSkill>(go), ("minRange", 2f), ("maxRange", 8f), ("cooldown", 9f), ("castTime", 0.3f), ("damageMultiplier", 1.3f), ("sfx", Sfx.SwordWave), ("repeats", 2), ("color", new Color(0.6f, 0.95f, 1f)));
                Summon(EnemyPrefab("Skeleton"), 2, 3, new Color(0.6f, 0.95f, 1f));
                break;
        }
    }

    // Quái có sẵn trong scene: giữ nguyên chỗ, chỉ đặt lại cấp theo khu và cho hồi sinh
    private static void TuneOldEnemies()
    {
        int Level(Vector2 p) => p.y > -20f ? 4                    // Bãi Goblin
            : p.y > -40f ? 6                                      // nhóm canh rương ở Hoang Mạc
            : p.x > 5f ? 11                                       // bãi kín phía đông nghĩa địa
            : p.x > -10f ? 12                                     // gò cỏ có rương
            : p.x < -50f ? 14 : 13;
        foreach (string root in new[] { "Enemy", "Enemy2" })
        {
            var group = GameObject.Find("/" + root).transform;
            foreach (var enemy in group.GetComponentsInChildren<NormalEnemy>(true))
                Tune(enemy, root == "Enemy" ? "goblin" : "skeleton", Level(enemy.transform.position));
            Zone(group);
        }

        foreach (var enemy in UnityEngine.Object.FindObjectsByType<QuestEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            switch (enemy.enemyID)
            {
                case "monster_quest2_1": Boss(enemy, "goblin", "Đầu Lĩnh Goblin", 5, 1600, 70f, 0, 0, ("mat_fang", 1f, 3, 4), ("iron_sword", 1f, 1, 1)); break;
                case "monster_quest3_1": TuneMinotaur(enemy); break;
                case "monster_quest4_1": TuneEvil(enemy); break;
            }
    }

    // ════════════════════════════════════════════════════════
    //  Kết giới
    // ════════════════════════════════════════════════════════

    private static readonly (string area, float x, float y, float w, float h)[] Gates =
    {
        ("meadow", 17f, 20.5f, 2f, 1f), ("goblin", -32f, -2.5f, 2f, 1f), ("desert", -58f, -19.5f, 2f, 1f), ("forest", 33f, 33f, 1f, 2f),
        ("camp", 32f, 8f, 1f, 2f), ("camp", 50f, 22f, 2f, 1f), ("south", -38f, -32f, 1f, 2f), ("tower", -41.5f, -56.5f, 1f, 5f),
    };

    private static void PlaceGates()
    {
        var folder = SceneFolder("Gates", true);
        var barrier = UISprite("Barrier", Vector4.zero, tiled: true);
        var lockIcon = UISprite("Lock", Vector4.zero);
        var font = PixelFont();
        foreach (var (area, x, y, w, h) in Gates)
        {
            var gate = new GameObject("Gate " + area);
            gate.transform.SetParent(folder, false);
            gate.transform.position = new Vector3(x, y);
            gate.AddComponent<BoxCollider2D>().size = new Vector2(w > h ? w + 1.6f : w, h > w ? h + 1.6f : h); // rộng hơn cầu vì được lấn ra mép nước nửa ô

            var wall = new GameObject("Barrier").AddComponent<SpriteRenderer>();
            wall.transform.SetParent(gate.transform, false);
            wall.sprite = barrier;
            wall.drawMode = SpriteDrawMode.Tiled;
            wall.transform.localScale = Vector3.one * 3f; // 32 pixel ở 100 ppu, phóng lên cho đúng cỡ pixel của map
            wall.size = new Vector2(w, h > w ? h : 1.6f) / 3f;
            wall.sortingOrder = 7;

            var sign = new GameObject("Sign");
            sign.transform.SetParent(gate.transform, false);
            sign.transform.localPosition = new Vector3(0f, (h > w ? h : 1.6f) / 2f + 0.55f);
            var plate = WorldPlate(sign.transform, new Vector2(2.6f, 0.7f), 31);
            var icon = new GameObject("Lock").AddComponent<SpriteRenderer>();
            icon.transform.SetParent(sign.transform, false);
            icon.transform.localPosition = new Vector3(-0.9f, 0f);
            icon.transform.localScale = Vector3.one * 3.4f;
            icon.sprite = lockIcon;
            icon.sortingOrder = 32;
            var label = WorldText(sign.transform, font, "", 4f, new Vector2(0.25f, 0f), 32, new Color32(255, 236, 170, 255));

            Set(gate.AddComponent<MapGate>(), ("areaId", area), ("barrier", wall), ("sign", sign), ("label", label), ("openFx", Fx("HitRing")));
        }
    }

    private static SpriteRenderer WorldPlate(Transform parent, Vector2 size, int order)
    {
        var plate = new GameObject("Plate").AddComponent<SpriteRenderer>();
        plate.transform.SetParent(parent, false);
        plate.sprite = UISprite("Dark", Vector4.one * 5f);
        plate.drawMode = SpriteDrawMode.Sliced;
        plate.transform.localScale = Vector3.one * 2.4f;
        plate.size = size / 2.4f;
        plate.sortingOrder = order;
        return plate;
    }

    private static TextMeshPro WorldText(Transform parent, TMP_FontAsset font, string text, float size, Vector2 at, int order, Color color)
    {
        var label = new GameObject("Text").AddComponent<TextMeshPro>();
        label.transform.SetParent(parent, false);
        label.rectTransform.sizeDelta = new Vector2(6f, 0.8f);
        label.rectTransform.anchoredPosition = at;
        label.font = font;
        label.fontSharedMaterial = OutlineMaterial();
        label.text = text;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.GetComponent<MeshRenderer>().sortingOrder = order;
        return label;
    }

    // ════════════════════════════════════════════════════════
    //  Bốn hiệp sĩ canh đường
    // ════════════════════════════════════════════════════════

    private static readonly (string prefab, string species, string name, string quest, float x, float y, int level, int hp, float attack, int exp, int coin, string color, (string, float, int, int)[] loot)[] Duels =
    {
        ("KnightBlue", "knight_blue", "Kỵ Sĩ Sao Mai", "quest2", -32.5f, -8.5f, 5, 1900, 60f, 60, 200, "73CCFF", new[] { ("stone_luck", 1f, 1, 1), ("charm_guard", 0.5f, 1, 1), ("mat_fang", 1f, 3, 5), ("iron_shield", 0.35f, 1, 1) }),
        ("KnightGold", "knight_gold", "Kỵ Sĩ Mặt Trời", "Quest3", -57.5f, -23.5f, 8, 4600, 125f, 120, 450, "FFCC4D", new[] { ("stone_luck", 1f, 1, 2), ("charm_guard", 0.6f, 1, 1), ("mat_crystal", 1f, 3, 5), ("power_ring", 0.35f, 1, 1) }),
        ("KnightPurple", "knight_purple", "Kỵ Sĩ Sao Hôm", "Story_Camp", 50f, 18f, 11, 11000, 400f, 250, 900, "CC73FF", new[] { ("stone_luck", 1f, 2, 3), ("charm_guard", 1f, 1, 1), ("mat_iron", 1f, 4, 6), ("star_hat", 0.3f, 1, 1), ("jade_axe", 0.25f, 1, 1) }),
        ("KnightBlack", "knight_black", "Kỵ Sĩ Bóng Đêm", "Quest4", -47f, -56.5f, 14, 21000, 950f, 400, 1600, "FF4059", new[] { ("stone_luck", 1f, 3, 4), ("charm_guard", 1f, 1, 2), ("mat_bone", 1f, 5, 8), ("shadow_sword", 0.35f, 1, 1), ("gold_helm", 0.3f, 1, 1) }),
    };

    private static void PlaceArena()
    {
        var folder = SceneFolder("Arena", true);
        var arena = new GameObject("WaveArena");
        arena.transform.SetParent(folder, false);
        arena.transform.position = new Vector3(19f, 1.5f);

        var ring = new GameObject("Ring").AddComponent<SpriteRenderer>();
        ring.transform.SetParent(arena.transform, false);
        ring.sprite = Load<CombatFx>("Assets/Sprites/NewAssets/Resources/CombatFx.asset").telegraph.frames[0];
        ring.transform.localScale = Vector3.one * (13f / ring.sprite.bounds.size.x);
        ring.color = new Color(1f, 0.8f, 0.3f, 0.5f);
        ring.sortingOrder = 1;

        var medal = new GameObject("Medal").AddComponent<SpriteRenderer>();
        medal.transform.SetParent(arena.transform, false);
        medal.sprite = ItemIcon("star_medal");
        medal.transform.localScale = Vector3.one * 1.4f;
        medal.sortingOrder = 2;

        WorldText(arena.transform, PixelFont(), "Đấu Trường", 6f, new Vector2(0f, 2.1f), 12, Gold);
        var sign = WorldText(arena.transform, PixelFont(), "Nhấn F để vào trận", 4f, new Vector2(0f, 1.35f), 12, Color.white);
        Set(arena.AddComponent<WaveArena>(), ("species", new[] { "Slime", "Goblin", "Mushroom", "FlyingEye", "TntGoblin", "Skeleton" }.Select(EnemyPrefab).ToArray()),
            ("champions", new[] { "KnightBlue", "KnightGold", "KnightPurple", "KnightBlack" }.Select(EnemyPrefab).ToArray()),
            ("unlockQuest", "Story_Meadow"), ("sign", sign), ("ring", ring));
    }

    private static void PlaceDuels()
    {
        var folder = SceneFolder("Duels", true);
        foreach (var d in Duels)
        {
            var spot = new GameObject(d.name);
            spot.transform.SetParent(folder, false);
            spot.transform.position = new Vector3(d.x, d.y);

            var knight = (GameObject)PrefabUtility.InstantiatePrefab(EnemyPrefab(d.prefab), spot.transform);
            knight.name = d.name;
            knight.transform.localPosition = Vector3.zero;
            knight.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
            Boss(knight.GetComponent<BaseEnemy>(), d.species, d.name, d.level, d.hp, d.attack, d.exp, d.coin, d.loot);
            knight.SetActive(false);

            Set(spot.AddComponent<DuelSpot>(), ("knight", knight), ("questId", d.quest), ("species", d.species), ("color", Hex(d.color)),
                ("intro", Load<DialogueSO>(StoryDir + "Duel_" + d.prefab + "_Start.asset")), ("defeated", Load<DialogueSO>(StoryDir + "Duel_" + d.prefab + "_End.asset")));
        }
    }

    // ════════════════════════════════════════════════════════
    //  NPC
    // ════════════════════════════════════════════════════════

    private static AnimatorController NpcController(string sheet)
    {
        var frames = SliceNpc(sheet);
        string dir = NpcDir + "Animation/";
        Directory.CreateDirectory(dir);
        string path = dir + sheet + ".controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        var machine = controller.layers[0].stateMachine;
        foreach (var (state, row) in new[] { ("idle", 0), ("walk", 1) })
        {
            var node = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == state);
            if (node == null) node = machine.AddState(state);
            node.motion = MakeClip($"{dir}{sheet}_{state}.anim", frames.Skip(row * 6).Take(6).ToArray(), 9f, true);
            // Hàng thứ hai của thợ rèn là đang gõ búa, để ông ấy làm việc luôn tay
            if (state == (sheet == "Smith" ? "walk" : "idle")) machine.defaultState = node;
        }
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void PlaceNpcs()
    {
        var folder = SceneFolder("Npcs", true);
        var font = PixelFont();
        var controllers = Shops.Select(s => s.sheet).Distinct().ToDictionary(s => s, NpcController);

        foreach (var (label, service, sheet, x, y) in Shops)
        {
            var npc = new GameObject(label);
            npc.transform.SetParent(folder, false);
            npc.transform.position = new Vector3(x, y);
            var body = npc.AddComponent<SpriteRenderer>();
            body.sprite = SliceNpcCached(sheet)[0];
            body.sortingOrder = 4;
            npc.AddComponent<Animator>().runtimeAnimatorController = controllers[sheet];
            var box = npc.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.7f, 0.5f);
            box.offset = new Vector2(0f, -0.35f);

            var name = WorldText(npc.transform, font, label, 4.6f, new Vector2(0f, 1f), 30, new Color32(255, 238, 170, 255));

            var prompt = new GameObject("Prompt");
            prompt.transform.SetParent(npc.transform, false);
            prompt.transform.localPosition = new Vector3(0f, 1.65f);
            WorldPlate(prompt.transform, new Vector2(3.1f, 0.7f), 31);
            string action = service == Merchant.Service.Shop ? "Mua bán" : service == Merchant.Service.Smith ? "Cường hóa" : "Trang phục";
            WorldText(prompt.transform, font, $"<color=#FFD66E>[F]</color> {action}", 4f, Vector2.zero, 32, Color.white);
            prompt.SetActive(false);

            var merchant = npc.AddComponent<Merchant>();
            Set(merchant, ("prompt", prompt));
            var so = new SerializedObject(merchant);
            so.FindProperty("service").enumValueIndex = (int)service;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        PlaceLam(folder);
        GiveQuests();
    }

    private static readonly Dictionary<string, Sprite[]> npcFrames = new();

    private static Sprite[] SliceNpcCached(string sheet)
    {
        if (!npcFrames.TryGetValue(sheet, out var frames) || frames.Length == 0 || frames[0] == null)
            npcFrames[sheet] = frames = AssetDatabase.LoadAllAssetsAtPath(NpcDir + sheet + ".png").OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
        return frames;
    }

    // Lâm được chép từ Dien để có sẵn vùng nói chuyện và bong bóng thoại
    private static void PlaceLam(Transform folder)
    {
        var dien = UnityEngine.Object.FindObjectsByType<NPC_QuestGiver>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(n => n.npcID == "npc4");
        var lam = UnityEngine.Object.Instantiate(dien.gameObject, folder);
        lam.name = "Lâm";
        lam.transform.position = LamPosition;
        lam.GetComponent<Animator>().runtimeAnimatorController = NpcController("Hunter");
        lam.GetComponent<SpriteRenderer>().sprite = SliceNpcCached("Hunter")[0];
        lam.GetComponent<NPC>().npcID = "npc5";
        lam.GetComponent<NPC_QuestGiver>().npcID = "npc5";
    }

    private static void GiveQuests()
    {
        var chapters = Load<GameData>(DataPath).chapters;
        var isNew = UISprite("MarkNew", Vector4.zero);
        var turnIn = UISprite("MarkTurnIn", Vector4.zero);
        foreach (var npc in UnityEngine.Object.FindObjectsByType<NPC_QuestGiver>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            npc.questsToGive = chapters.Where(q => q.objectives[0] is TalkObjective talk && talk.npcID == npc.npcID).ToArray();
            var old = npc.transform.Find("Marker");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var marker = new GameObject("Marker").AddComponent<SpriteRenderer>();
            marker.transform.SetParent(npc.transform, false);
            marker.transform.localPosition = new Vector3(0f, 1.55f);
            marker.transform.localScale = Vector3.one * 5f;
            marker.sprite = isNew;
            marker.sortingOrder = 31;
            Set(npc, ("marker", marker), ("newQuestMark", isNew), ("turnInMark", turnIn));
        }
    }

    // ════════════════════════════════════════════════════════
    //  Rương và kho báu
    // ════════════════════════════════════════════════════════

    private static void FillChests()
    {
        foreach (var chest in UnityEngine.Object.FindObjectsByType<ChestEnemyRequirement>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Vector2 at = chest.transform.position;
            var (coins, items) = at.x > 60f ? (1200, new[] { ("star_hat", 1), ("mat_iron", 4), ("potion_hp_big", 3) })
                : at.y > -40f ? (300, new[] { ("iron_shield", 1), ("mat_fang", 4), ("potion_hp", 3) })
                : at.x < 10f ? (1000, new[] { ("gold_helm", 1), ("mat_bone", 3) })
                : (700, new[] { ("forest_boots", 1), ("mat_bone", 2), ("potion_def", 2) });
            Fill(chest, coins, items);
        }
        foreach (var chest in UnityEngine.Object.FindObjectsByType<ChestRangeRequirement>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Fill(chest, chest.transform.position.y > -20f ? 50 : 150, chest.transform.position.y > -20f ? new[] { ("potion_hp", 2) } : new[] { ("potion_hp_big", 1), ("potion_mana", 2) });
    }

    private static void Fill(Component chest, int coins, (string id, int count)[] items)
    {
        var stacks = items.Select(i => new ItemStack { id = i.id, count = i.count }).ToList();
        if (chest is ChestEnemyRequirement e) { e.coinReward = coins; e.itemRewards = stacks; }
        if (chest is ChestRangeRequirement r) { r.coinReward = coins; r.itemRewards = stacks; }
        EditorUtility.SetDirty(chest);
        PrefabUtility.RecordPrefabInstancePropertyModifications(chest);
    }

    // Năm giáp NFT trước đây nằm hết ở điểm xuất phát, nay mỗi khu săn quái giấu một món
    private static void HideTreasure()
    {
        foreach (var item in UnityEngine.Object.FindObjectsByType<Collectible>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            int i = Array.FindIndex(Treasures, t => t.prefab == item.name);
            if (i < 0) continue;
            item.transform.position = new Vector3(Treasures[i].x, Treasures[i].y);
            Set(item, ("onceId", "nft:" + item.name));
        }
    }

    // ════════════════════════════════════════════════════════
    //  Chặn nước
    // ════════════════════════════════════════════════════════

    private static readonly string[] LandTiles = { "Tilemap_Flat", "Tilemap_color1", "Ground_", "Bridge", "Tilemap_Elevation" };
    private const float WaterCell = 0.5f;
    private static readonly Rect World = new(-92f, -68f, 164f, 118f);

    /// <summary>Trước đây đi bộ trên mặt nước được, nên kết giới trên cầu sẽ vô dụng. Viền nước quanh đất liền thành tường.</summary>
    private static void BlockWater()
    {
        var maps = UnityEngine.Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        int w = Mathf.RoundToInt(World.width / WaterCell), h = Mathf.RoundToInt(World.height / WaterCell);
        var land = new bool[w, h];
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                var at = new Vector3(World.xMin + (x + 0.5f) * WaterCell, World.yMin + (y + 0.5f) * WaterCell);
                foreach (var map in maps)
                {
                    var cell = map.WorldToCell(at);
                    var tile = map.GetTile(cell);
                    if (tile == null) continue;
                    var sprite = map.GetSprite(cell);
                    string name = sprite != null ? sprite.name : tile.name;
                    if (!LandTiles.Any(name.StartsWith) && !LandTiles.Any(tile.name.StartsWith)) continue;
                    land[x, y] = true;
                    break;
                }
            }

        bool Near(int x, int y, int r)
        {
            for (int i = -r; i <= r; i++)
                for (int j = -r; j <= r; j++)
                    if (x + i >= 0 && x + i < w && y + j >= 0 && y + j < h && land[x + i, y + j]) return true;
            return false;
        }

        var folder = SceneFolder("Water", true);
        var grid = folder.gameObject.AddComponent<Grid>();
        grid.cellSize = new Vector3(WaterCell, WaterCell, 0f);
        folder.position = World.min;
        var go = new GameObject("Shore", typeof(Tilemap)) { layer = LayerMask.NameToLayer("Water") };
        go.transform.SetParent(folder, false);
        var shore = go.GetComponent<Tilemap>();
        var wall = AssetDatabase.LoadAssetAtPath<Tile>(MapDir + "Tiles/Shore.asset");
        if (wall == null)
        {
            wall = ScriptableObject.CreateInstance<Tile>();
            wall.colliderType = Tile.ColliderType.Grid;
            AssetDatabase.CreateAsset(wall, MapDir + "Tiles/Shore.asset");
        }
        // Chừa nửa ô mép nước để không bị vướng ở con đường chỉ rộng một ô
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                if (!Near(x, y, 1) && Near(x, y, 3)) shore.SetTile(new Vector3Int(x, y, 0), wall);

        go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
        var tiles = go.AddComponent<TilemapCollider2D>();
        tiles.compositeOperation = Collider2D.CompositeOperation.Merge;
        go.AddComponent<CompositeCollider2D>().geometryType = CompositeCollider2D.GeometryType.Polygons;
        tiles.ProcessTilemapChanges();
        go.GetComponent<CompositeCollider2D>().GenerateGeometry();
    }

    /// <summary>Đi thử từ điểm xuất phát, qua từng chương: chỉ được tới những khu đã mở, và phải tới được hết các khu đó.</summary>
    [MenuItem("Tools/Game Setup/Check Map Reachable")]
    public static void CheckReachable()
    {
        const float step = 0.25f;
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerStats>(FindObjectsInactive.Include);
        var shape = player.GetComponents<Collider2D>().First(c => !c.isTrigger);
        Physics2D.SyncTransforms();
        Vector2 size = shape.bounds.size, offset = (Vector2)shape.bounds.center - (Vector2)player.transform.position;
        var filter = new ContactFilter2D { useTriggers = false };
        var hits = new List<Collider2D>();
        int w = (int)(World.width / step), h = (int)(World.height / step);
        var data = Load<GameData>(DataPath);
        var gates = UnityEngine.Object.FindObjectsByType<MapGate>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        var points = data.areas.Select(a => ("khu " + a.name, a.arrival))
            .Concat(Shops.Select(s => (s.label, new Vector2(s.x, s.y - 1f)))).Concat(Treasures.Select(t => ("NFT " + t.prefab, new Vector2(t.x, t.y))))
            .Concat(UnityEngine.Object.FindObjectsByType<NPC>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(n => (n.name, (Vector2)n.transform.position)))
            .Concat(UnityEngine.Object.FindObjectsByType<BaseEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(e => (e.name, (Vector2)e.transform.position)))
            .Concat(UnityEngine.Object.FindObjectsByType<ObjectSpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(e => (e.name, (Vector2)e.transform.position)))
            .Append(("Anhb trong làng", new Vector2(-16f, 1f))).Append(("Anhb trên làng", new Vector2(-16f, 5f))).ToList();

        // 0 = chưa xét, 1 = trống, -1 = bị chặn, 2 + i = chỉ bị kết giới i chặn
        var cells = new int[w, h];
        int Look(int x, int y)
        {
            if (cells[x, y] != 0) return cells[x, y];
            Physics2D.OverlapBox(new Vector2(World.xMin + x * step, World.yMin + y * step) + offset, size * 0.92f, 0f, filter, hits);
            int result = 1;
            foreach (var c in hits)
            {
                if (c.transform.IsChildOf(player.transform) || c.GetComponentInParent<BaseEnemy>() != null || c.GetComponentInParent<NPC>() != null) continue;
                var gate = c.GetComponentInParent<MapGate>();
                result = gate != null ? 2 + Array.IndexOf(gates, gate) : -1;
                if (gate == null) break;
            }
            return cells[x, y] = result;
        }

        int Chapter(string quest) => string.IsNullOrEmpty(quest) ? 0 : data.chapters.FindIndex(q => q.questID == quest) + 1;
        var gateChapter = gates.Select(g => Chapter(data.Area(new SerializedObject(g).FindProperty("areaId").stringValue).unlockQuest)).ToArray();
        var report = new StringBuilder($"Va chạm nhân vật {size} lệch {offset}\n");
        int problems = 0;
        for (int chapter = 0; chapter <= data.chapters.Count; chapter++)
        {
            var seen = new bool[w, h];
            var queue = new Queue<Vector2Int>();
            var start = Vector2Int.RoundToInt((data.areas[0].arrival - World.min) / step);
            queue.Enqueue(start);
            seen[start.x, start.y] = true;
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    var n = c + d;
                    if (n.x < 0 || n.y < 0 || n.x >= w || n.y >= h || seen[n.x, n.y]) continue;
                    int cell = Look(n.x, n.y);
                    if (cell == -1 || (cell >= 2 && gateChapter[cell - 2] > chapter)) continue;
                    seen[n.x, n.y] = true;
                    queue.Enqueue(n);
                }
            }
            bool Reached(Vector2 p)
            {
                var c = Vector2Int.RoundToInt((p - World.min) / step);
                for (int i = -5; i <= 5; i++)
                    for (int j = -5; j <= 5; j++)
                        if (c.x + i >= 0 && c.y + j >= 0 && c.x + i < w && c.y + j < h && seen[c.x + i, c.y + j]) return true;
                return false;
            }

            int reached = 0;
            foreach (var (name, at) in points)
            {
                bool can = Reached(at);
                if (can) reached++;
                var area = data.areas.Where(a => a.bounds.Contains(at)).OrderBy(a => a.bounds.size.sqrMagnitude).FirstOrDefault();
                bool should = area == null || Chapter(area.unlockQuest) <= chapter;
                if (can == should) continue;
                problems++;
                report.AppendLine($"  LỖI chương {chapter}: {name} {at} {(can ? "tới được dù khu chưa mở" : "KHÔNG tới được dù khu đã mở")} ({area?.name})");
            }
            report.AppendLine($"Xong {chapter} chương: tới được {reached}/{points.Count}");
        }
        File.WriteAllText("Temp/reach.txt", report.ToString());
        if (problems > 0) Debug.LogWarning($"[GameSetup] Đường đi có {problems} chỗ sai, xem Temp/reach.txt");
        else Debug.Log($"[GameSetup] Đường đi đúng ở mọi chương ({points.Count} điểm).");
    }
}
