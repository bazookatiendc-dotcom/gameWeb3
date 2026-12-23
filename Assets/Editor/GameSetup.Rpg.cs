using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>Dữ liệu RPG: đồ, trang phục, khu vực (asset GameData) và các chương cốt truyện.</summary>
public static partial class GameSetup
{
    private const string ItemDir = Root + "Items/";
    private const string SkinDir = Root + "Skins/";
    private const string NpcDir = Root + "Npc/";
    private const string DataPath = Root + "Resources/GameData.asset";
    private const string QuestDir = "Assets/Scripts/QuestSYS/Quest/";
    private const string StoryDir = QuestDir + "Story/";
    private const string ActorDir = "Assets/Scripts/QuestSYS/ActorSOs/";

    [MenuItem("Tools/Game Setup/6. RPG Data + Story")]
    public static void BuildRpgData()
    {
        AssetDatabase.Refresh();
        ImportFlatSprites(ItemDir, 32f);

        var data = AssetDatabase.LoadAssetAtPath<GameData>(DataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<GameData>();
            AssetDatabase.CreateAsset(data, DataPath);
        }
        data.items = MakeItems();
        data.skins = MakeSkins();
        data.areas = MakeAreas();
        data.chapters = MakeStory();
        data.font = PixelFont();
        data.outline = OutlineMaterial();
        data.promptPlate = UISprite("Dark", Vector4.one * 5f);
        data.shadow = UISprite("Shadow", Vector4.zero);
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        Debug.Log($"[GameSetup] Dữ liệu RPG: {data.items.Count} món, {data.skins.Count} trang phục, {data.areas.Count} khu, {data.chapters.Count} chương.");
    }

    // Chỉ import lại ảnh chưa đúng cài đặt, vì mỗi lần import mất gần nửa giây
    private static void ImportFlatSprites(string folder, float ppu)
    {
        foreach (string file in Directory.GetFiles(folder, "*.png"))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
            if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single
                && importer.spritePixelsPerUnit == ppu && importer.filterMode == FilterMode.Point) continue;
            ApplyPixelArt(importer, ppu, SpriteImportMode.Single);
            importer.SaveAndReimport();
        }
    }

    // ════════════════════════════════════════════════════════
    //  Đồ
    // ════════════════════════════════════════════════════════

    private static List<GearItem> MakeItems()
    {
        var list = new List<GearItem>();

        void Gear(GearKind kind, string id, string name, int level, int rarity, int price, string note,
            float atk = 0, float def = 0, float hp = 0, float mana = 0, float speed = 0, string icon = null) =>
            list.Add(new GearItem
            {
                id = id, name = name, kind = kind, level = level, rarity = rarity, price = price, note = note,
                icon = icon != null ? Load<Sprite>(icon) : Load<Sprite>(ItemDir + id + ".png"),
                attack = atk, defense = def, hp = hp, mana = mana, speed = speed
            });

        const GearKind W = GearKind.Weapon, S = GearKind.Shield, A = GearKind.Armor, H = GearKind.Helmet, B = GearKind.Boots, R = GearKind.Ring, N = GearKind.Necklace;

        Gear(W, "wood_sword", "Kiếm gỗ", 1, 0, 40, "Kiếm tập của làng.", atk: 8);
        Gear(W, "iron_sword", "Kiếm sắt", 3, 0, 150, "Chắc tay, dễ dùng.", atk: 30);
        Gear(W, "war_axe", "Rìu chiến", 4, 1, 220, "Nặng và mạnh.", atk: 36, hp: 15);
        Gear(W, "knight_sword", "Kiếm hiệp sĩ", 6, 1, 450, "Kiếm của đội kỵ sĩ Guild.", atk: 100);
        Gear(W, "spike_mace", "Chùy gai", 7, 1, 600, "Goblin rất sợ thứ này.", atk: 120, def: 10);
        Gear(W, "ice_sword", "Băng kiếm", 9, 2, 1200, "Rèn từ tinh thể trong rừng.", atk: 220, mana: 15);
        Gear(W, "jade_axe", "Rìu ngọc bích", 10, 2, 1500, "Lưỡi ngọc không bao giờ cùn.", atk: 250, hp: 60);
        Gear(W, "fire_sword", "Hỏa kiếm", 12, 3, 2800, "Còn vương lửa của Dungeon.", atk: 380);
        Gear(W, "shadow_sword", "Kiếm bóng đêm", 13, 3, 3300, "Vũ khí của Kỵ Sĩ Xương.", atk: 430, speed: 3);
        Gear(W, "holy_sword", "Thánh kiếm", 15, 4, 6500, "Thanh kiếm được rèn để hạ Pháp Sư Lửa.", atk: 620, hp: 150);

        Gear(S, "wood_shield", "Khiên gỗ", 1, 0, 30, "Vài tấm ván ghép lại.", def: 3, hp: 5);
        Gear(S, "oak_shield", "Khiên sồi", 3, 0, 120, "Gỗ sồi viền sắt.", def: 10, hp: 20);
        Gear(S, "iron_shield", "Khiên sắt", 6, 1, 350, "Đỡ được thuốc nổ.", def: 30, hp: 60);
        Gear(S, "wolf_shield", "Khiên sói", 9, 2, 900, "Gia huy của kỵ sĩ phương bắc.", def: 65, hp: 140);
        Gear(S, "dragon_shield", "Khiên rồng", 12, 3, 2100, "Bọc vảy rồng.", def: 115, hp: 260);
        Gear(S, "holy_shield", "Thánh khiên", 15, 4, 5200, "Ánh sáng đẩy lùi lửa.", def: 180, hp: 420);

        const string old = "Assets/Sprites/Armor/";
        Gear(A, "cloth", "Áo vải", 1, 0, 35, "Hơn là không mặc gì.", def: 4, hp: 10);
        Gear(A, "leather", "Áo da", 3, 0, 130, "Nhẹ và bền.", def: 12, hp: 30);
        Gear(A, "bronze_armor", "Giáp đồng", 6, 1, 420, "Bộ giáp đầu tiên ra hồn.", def: 40, hp: 90, icon: old + "29.png");
        Gear(A, "steel_armor", "Giáp thép", 9, 2, 1100, "Giáp chuẩn của kỵ sĩ.", def: 85, hp: 200, icon: old + "22.png");
        Gear(A, "sapphire_armor", "Giáp lam ngọc", 12, 3, 2500, "Khảm tinh thể, chống lửa.", def: 150, hp: 380, icon: old + "30.png");
        Gear(A, "royal_armor", "Giáp hoàng kim", 15, 4, 6000, "Chỉ kỵ sĩ giỏi nhất được mặc.", def: 240, hp: 600, icon: old + "28.png");

        Gear(H, "leather_cap", "Mũ da", 1, 0, 25, "Che được mưa.", def: 2, hp: 8);
        Gear(H, "mage_hat", "Mũ phù thủy", 4, 1, 140, "Dùng chiêu được nhiều hơn.", mana: 20, hp: 15);
        Gear(H, "iron_helm", "Mũ sắt", 6, 1, 300, "Kín mặt, nhìn hơi hẹp.", def: 22, hp: 70);
        Gear(H, "star_hat", "Mũ tinh tú", 10, 2, 1000, "Mỗi ngôi sao là một câu chú.", mana: 60, atk: 40);
        Gear(H, "gold_helm", "Mũ hoàng kim", 12, 3, 1900, "Sáng chói cả chiến trường.", def: 90, hp: 260);

        Gear(B, "leather_boots", "Giày da", 1, 0, 30, "Đi nhanh hơn chân đất.", hp: 5, speed: 4);
        Gear(B, "nomad_boots", "Giày lữ khách", 4, 1, 150, "Dành cho người đi xa.", hp: 25, speed: 6);
        Gear(B, "forest_boots", "Giày thợ săn", 7, 1, 400, "Bước êm trên lá khô.", def: 15, speed: 8);
        Gear(B, "steel_boots", "Giày thép", 10, 2, 950, "Nặng nhưng chắc.", def: 45, hp: 100, speed: 8);
        Gear(B, "wind_boots", "Giày gió", 13, 3, 2300, "Chân gần như không chạm đất.", def: 60, hp: 180, speed: 14);

        Gear(R, "silver_ring", "Nhẫn bạc", 2, 0, 90, "Slime Chúa hay nuốt phải.", atk: 8);
        Gear(R, "power_ring", "Nhẫn sức mạnh", 7, 2, 480, "Tay cầm kiếm nhẹ hẳn đi.", atk: 45);
        Gear(R, "star_medal", "Huy chương sao", 12, 3, 2100, "Huy chương của kỵ sĩ đã khuất.", atk: 130);

        Gear(N, "bone_necklace", "Vòng xương", 2, 0, 80, "Bùa may mắn của goblin.", hp: 20, mana: 5);
        Gear(N, "blue_necklace", "Dây chuyền lam", 6, 1, 350, "Mát lạnh khi chạm vào.", hp: 50, mana: 30);
        Gear(N, "ruby_necklace", "Dây chuyền ruby", 11, 2, 1600, "Viên ruby đập như tim.", hp: 200, atk: 60, mana: 40);
        Gear(N, "holy_cross", "Thánh giá", 15, 4, 4200, "Được ban phước chống Pháp Sư Lửa.", hp: 450, mana: 80, def: 60);

        void Potion(string id, string name, int rarity, int price, string note, Action<GearItem> effect)
        {
            var item = new GearItem { id = id, name = name, kind = GearKind.Potion, rarity = rarity, price = price, note = note, icon = Load<Sprite>(ItemDir + id + ".png") };
            effect(item);
            list.Add(item);
        }
        Potion("bread", "Bánh mì", 0, 8, "Hồi 15% máu.", i => i.healPercent = 15);
        Potion("potion_hp", "Bình máu", 0, 25, "Hồi 35% máu.", i => i.healPercent = 35);
        Potion("potion_hp_big", "Bình máu lớn", 1, 70, "Hồi 75% máu.", i => i.healPercent = 75);
        Potion("potion_mana", "Bình mana", 0, 30, "Hồi 40 mana, hoặc 40% nếu nhiều hơn. Được vượt mức tối đa.", i => i.manaAmount = 40);
        Potion("potion_atk", "Thuốc cuồng nộ", 1, 80, "Tăng 30% tấn công trong 60 giây.", i => { i.buffAttack = 30; i.buffSeconds = 60; });
        Potion("potion_def", "Thuốc hộ thể", 1, 80, "Tăng 30% giáp trong 60 giây.", i => { i.buffDefense = 30; i.buffSeconds = 60; });
        Potion("potion_speed", "Thuốc tốc hành", 1, 60, "Chạy nhanh hơn 25% trong 45 giây.", i => { i.buffSpeed = 25; i.buffSeconds = 45; });
        Potion("exp_book", "Sách kinh nghiệm", 2, 250, "Nhận ngay 100 kinh nghiệm.", i => i.exp = 100);

        void Material(string id, string name, int rarity, int price, string note) =>
            list.Add(new GearItem { id = id, name = name, kind = GearKind.Material, rarity = rarity, price = price, note = note, level = rarity * 3 + 1, icon = Load<Sprite>(ItemDir + id + ".png") });
        Material("mat_slime", "Nhựa slime", 0, 15, "Cường hóa +1, +2. Rơi ở Đồng Cỏ Slime.");
        Material("mat_fang", "Nanh goblin", 0, 30, "Cường hóa +3, +4. Rơi ở Bãi Goblin và Hoang Mạc.");
        Material("mat_crystal", "Tinh thể rừng", 1, 60, "Cường hóa +5, +6. Rơi ở Rừng Thì Thầm.");
        Material("mat_iron", "Quặng sắt", 1, 110, "Cường hóa +7, +8. Rơi ở Trại Goblin.");
        Material("mat_bone", "Xương cổ", 2, 180, "Cường hóa +9, +10. Rơi ở Nghĩa Địa Xương.");
        Material("stone_luck", "Đá may mắn", 1, 120, "Bật khi cường hóa: thêm 15% tỉ lệ thành công. Đập xong là mất.");
        Material("charm_guard", "Bùa hộ khí", 2, 260, "Bật khi cường hóa: đập xịt không mất độ bền, không vỡ đồ. Chỉ mất bùa khi xịt.");
        Material("mat_horn", "Sừng Minotaur", 2, 0, "Hàng quý, thương nhân trả giá rất cao.");
        Material("mat_core", "Lõi lửa", 4, 0, "Cần cho cấp +10. Chỉ Pháp Sư Lửa có.");
        return list;
    }

    // ════════════════════════════════════════════════════════
    //  Trang phục
    // ════════════════════════════════════════════════════════

    private static List<SkinData> MakeSkins()
    {
        var skins = new List<SkinData>
        {
            new SkinData { id = "red", name = "Kỵ sĩ Đỏ", note = "Áo khoác của chàng phụ bếp ngày đầu tới làng.", sprites = HeroSprites("red"), fx = Hex("FF7024") },
            new SkinData { id = "blue", name = "Kỵ sĩ Lam", note = "Giáp của Sao Mai, người canh bình minh.", sprites = HeroSprites("blue"), fx = Hex("2DFFF3"), unlockQuest = "quest2", hp = 30 },
            new SkinData { id = "yellow", name = "Kỵ sĩ Kim", note = "Giáp của Mặt Trời, còn nóng như giữa trưa.", sprites = HeroSprites("yellow"), fx = Hex("FFCE38"), unlockQuest = "Quest3", hp = 40, attack = 15 },
            new SkinData { id = "purple", name = "Kỵ sĩ Tử", note = "Áo choàng của Sao Hôm, nhẹ như bóng chiều.", sprites = HeroSprites("purple"), fx = Hex("D65CFF"), unlockQuest = "Story_Camp", hp = 60, attack = 30, defense = 15 },
            new SkinData { id = "white", name = "Kỵ sĩ Bạch Kim", note = "Thợ may trong làng may riêng cho người chịu chi.", sprites = HeroSprites("white"), fx = Hex("96DEFF"), price = 3000, hp = 80, attack = 25, defense = 20 },
            new SkinData { id = "black", name = "Hắc Kỵ Sĩ", note = "Bộ giáp Bóng Đêm, giờ không còn ai phải sợ nó.", sprites = HeroSprites("black"), fx = Hex("FF2848"), unlockQuest = "Quest4", hp = 150, attack = 80, defense = 40 },
        };
        foreach (var skin in skins) skin.icon = Load<Sprite>(ItemDir + "skin_" + skin.id + ".png");
        return skins;
    }

    [Serializable] private class HeroCells { public HeroCell[] cells; }
    [Serializable] private class HeroCell { public int x, y, w, h; public float px, py; }

    private static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var color) ? color : Color.white;

    // Mỗi hình được cắt sát và có tâm xoay riêng, nên bàn chân luôn đứng yên một chỗ dù vệt chém rộng hẹp khác nhau
    private static Sprite[] HeroSprites(string skin)
    {
        string path = SkinDir + "Hero_" + skin + ".png";
        var ready = NumberedSprites(path);
        if (ready.Length == HeroAnimator.FrameCount) return ready;

        PrepareSheet(path, 32f);
        int height = Load<Texture2D>(path).height;
        var cells = ReadJson<HeroCells>(SkinDir + "hero.json").cells;
        var importer = AssetImporter.GetAtPath(path);
        var factory = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var rects = cells.Select((c, i) => new SpriteRect
        {
            name = $"Hero_{skin}_{i:00}", spriteID = GUID.Generate(), rect = new Rect(c.x, height - c.y - c.h, c.w, c.h),
            alignment = SpriteAlignment.Custom, pivot = new Vector2(c.px, c.py)
        }).ToArray();
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
        return NumberedSprites(path);
    }

    private static Sprite[] NumberedSprites(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
        .OrderBy(s => int.TryParse(s.name.Substring(s.name.LastIndexOf('_') + 1), out int n) ? n : 0).ToArray();

    // ════════════════════════════════════════════════════════
    //  Khu vực
    // ════════════════════════════════════════════════════════

    private static List<AreaData> MakeAreas()
    {
        static AreaData Area(string id, string name, string levels, string purpose, string unlock, Rect bounds, Vector2 arrival, int cost, params string[] drops) =>
            new AreaData { id = id, name = name, levels = levels, purpose = purpose, unlockQuest = unlock, bounds = bounds, arrival = arrival, travelCost = cost, drops = drops };

        return new List<AreaData>
        {
            Area("start", "Đảo Khởi Đầu", "An toàn", "Nơi bắt đầu. Có thương nhân, thợ rèn, thợ may, và đấu trường đánh theo đợt ở góc đông nam.", "", new Rect(-9, -5, 38, 24), new Vector2(1.2f, 0.6f), 0),
            Area("meadow", "Đồng Cỏ Slime", "Quái cấp 1-3", "Tập đánh, lên cấp đầu và kiếm nhựa slime để cường hóa +1, +2. Slime Chúa ở phía bắc rơi nhẫn bạc.", "Quest1",
                new Rect(3, 25, 27, 17), new Vector2(16.9f, 27f), 10, "mat_slime", "silver_ring", "bread"),
            Area("village", "Làng Gió", "An toàn", "Làng đầu tiên. Mua đồ, rèn đồ và nhận nhiệm vụ của HiuTao.", "", new Rect(-43, -2, 29, 18), new Vector2(-29.3f, 6.4f), 0),
            Area("goblin", "Bãi Goblin", "Quái cấp 3-5", "Săn nanh goblin để cường hóa +3, +4. Đầu lĩnh Goblin canh số hàng bị cướp.", "Story_Meadow",
                new Rect(-40, -17, 26, 12.5f), new Vector2(-32f, -5.5f), 20, "mat_fang", "potion_hp", "bone_necklace"),
            Area("guild", "Thị Trấn Guild", "An toàn", "Trụ sở kỵ sĩ, có thợ rèn. Chủ Guild giao nhiệm vụ Minotaur.", "Story_Meadow", new Rect(-69, -18, 29, 17), new Vector2(-55.7f, -7.4f), 0),
            Area("desert", "Hoang Mạc Goblin", "Quái cấp 5-7", "Chỗ kiếm xu tốt: goblin đông và rơi nhiều tiền. Diệt nhóm canh để mở rương lớn.", "quest2",
                new Rect(-66, -34, 26, 12.5f), new Vector2(-58f, -22.5f), 30, "mat_fang", "power_ring", "potion_hp"),
            Area("labyrinth", "Đấu Trường Minotaur", "Boss cấp 8", "Boss chương 4. Sau khi thắng có thể tốn 40 mana gọi lại để săn sừng bán lấy xu.", "quest2",
                new Rect(-89, -38, 23, 20), new Vector2(-68f, -28.6f), 40, "mat_horn", "steel_armor"),
            Area("forest", "Rừng Thì Thầm", "Quái cấp 7-9", "Săn tinh thể để cường hóa +5, +6. Nấm Độc Vương ở phía bắc rơi dây chuyền.", "Quest3",
                new Rect(36, 25, 30, 23), new Vector2(37f, 33f), 40, "mat_crystal", "blue_necklace", "potion_mana"),
            Area("camp", "Trại Goblin", "Quái cấp 9-11", "Đào quặng sắt để cường hóa +7, +8. Dọn sạch trại để mở kho báu của Tù Trưởng.", "Story_Forest",
                new Rect(38, -2, 31, 22), new Vector2(50f, 19.4f), 50, "mat_iron", "jade_axe", "ruby_necklace"),
            Area("south", "Làng Phía Nam", "An toàn", "Hai ngôi làng dưới chân nghĩa địa, chỗ nghỉ trước trận cuối.", "Story_Camp", new Rect(-35, -47, 53, 24), new Vector2(-33f, -32f), 0),
            Area("graveyard", "Nghĩa Địa Xương", "Quái cấp 11-14", "Săn xương cổ để cường hóa +9, +10. Kỵ Sĩ Xương giữ kiếm bóng đêm.", "Story_Camp",
                new Rect(-39, -66, 57, 19), new Vector2(1.5f, -48.2f), 60, "mat_bone", "shadow_sword", "star_medal"),
            Area("tower", "Điện Pháp Sư", "Boss cấp 15", "Trận cuối với Pháp Sư Lửa. Gọi lại bằng 40 mana để săn lõi lửa và giáp NFT.", "Story_Graveyard",
                new Rect(-87, -66, 48, 20), new Vector2(-66f, -56.5f), 80, "mat_core", "holy_cross"),
        };
    }

    // ════════════════════════════════════════════════════════
    //  Cốt truyện
    // ════════════════════════════════════════════════════════

    private static T Asset<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    // Mỗi dòng: "người nói: câu nói"
    private static DialogueSO Talk(string path, params string[] lines)
    {
        var dialogue = Asset<DialogueSO>(path);
        dialogue.lines = lines.Select(line =>
        {
            int colon = line.IndexOf(':');
            return new DialogueLine { speaker = Actor(line.Substring(0, colon)), text = line.Substring(colon + 1).Trim() };
        }).ToArray();
        EditorUtility.SetDirty(dialogue);
        return dialogue;
    }

    private static ActorSO Actor(string key) => key switch
    {
        "Đỏ" => Load<ActorSO>(ActorDir + "Red Knight.asset"),
        "Anhb" => Load<ActorSO>(ActorDir + "Anhb.asset"),
        "HiuTao" => Load<ActorSO>(QuestDir + "Quest2/HiuTao_NPC.asset"),
        "Guild" => Load<ActorSO>(QuestDir + "Quest3/NameActor.asset"),
        "Dien" => Load<ActorSO>(QuestDir + "Quest4/Dien.asset"),
        "Lâm" => Load<ActorSO>(ActorDir + "Lam.asset"),
        "Linh" => Load<ActorSO>(ActorDir + "Linh.asset"),
        "Sao Mai" => Load<ActorSO>(ActorDir + "KnightBlue.asset"),
        "Mặt Trời" => Load<ActorSO>(ActorDir + "KnightGold.asset"),
        "Sao Hôm" => Load<ActorSO>(ActorDir + "KnightPurple.asset"),
        "Bóng Đêm" => Load<ActorSO>(ActorDir + "KnightBlack.asset"),
        _ => throw new Exception("Không có nhân vật " + key)
    };

    // description là khóa lưu tiến độ nên giữ nguyên với quest cũ, chỉ đổi câu hiển thị
    private static T Objective<T>(string path, string description, string shown, Action<T> more = null) where T : QuestObjective
    {
        var objective = Asset<T>(path);
        objective.description = description;
        objective.displayText = shown;
        objective.isCompleted = false;
        more?.Invoke(objective);
        EditorUtility.SetDirty(objective);
        return objective;
    }

    private static TalkObjective TalkTo(string path, string description, string shown, string npc, params DialogueSO[] dialogue) =>
        Objective<TalkObjective>(path, description, shown, o => { o.npcID = npc; o.dialogueToPlay = dialogue; });

    private static QuestSO Chapter(string path, string id, string title, string story, QuestSO before, int gold, int exp, DialogueSO after,
        (string id, int count)[] items, params QuestObjective[] objectives)
    {
        var quest = Asset<QuestSO>(path);
        quest.questID = id;
        quest.title = title;
        quest.description = story;
        quest.objectives = objectives.ToList();
        quest.reward = new Reward { gold = gold, exp = exp, items = items.Select(i => new ItemStack { id = i.id, count = i.count }).ToList() };
        quest.prerequisiteQuest = before;
        quest.isRepeatable = false;
        quest.dialogueAfterCompleted = after;
        EditorUtility.SetDirty(quest);
        return quest;
    }

    private static List<QuestSO> MakeStory()
    {
        PrepareLam();
        PrepareActors();

        KillSpeciesObjective Hunt(string path, string description, string species, int amount, string area) =>
            Objective<KillSpeciesObjective>(StoryDir + path, description, "", o => { o.species = species; o.requiredAmount = amount; o.areaId = area; });

        DialogueSO Say(string file, params string[] lines) => Talk(StoryDir + file + ".asset", lines);

        // Cốt truyện phỏng theo "Gareth and Lynette" của Tennyson: một chân phụ bếp giấu tên đi cứu người, bị cô gái dẫn đường
        // chê bai suốt chặng, phải thắng bốn hiệp sĩ canh đường mang tên bốn thời khắc trong ngày. description là khóa lưu nên giữ nguyên.

        // Chương 1
        string q1 = QuestDir + "Quest_1/";
        var c1 = Chapter(q1 + "Quest1.asset", "Quest1", "Kẻ từ nhà bếp",
            "Chị của Linh bị Pháp Sư Lửa giam trong điện phía nam. Cô tới Guild xin một kỵ sĩ, Guild lại cử bạn: người rửa bát áo đỏ, không tên, không huy hiệu. Bốn con đường tới điện đều có một hiệp sĩ canh giữ.",
            null, 100, 20,
            Talk(q1 + "EndQuest1.asset", "Linh: Đừng có đứng đó. Đồng cỏ ở phía bắc, đi trước đi. Và đứng xuôi gió giùm tôi, người anh toàn mùi hành."),
            new[] { ("wood_sword", 1), ("bread", 5), ("potion_hp", 2), ("stone_luck", 1) },
            TalkTo(q1 + "Nói chuyện NPC_1.asset", "Nói chuyện với Anhb", "Gặp Anhb bên bờ đảo", "npc1",
                Talk(q1 + "AnhbCoversation.asset",
                    "Anhb: Người của Guild tới rồi! Ngài là kỵ sĩ... ủa, sao áo ngài dính đầy bột mì vậy?",
                    "Đỏ: Tôi làm ở nhà bếp. Nhưng tôi đã xin nhận chuyến này.",
                    "Linh: Tôi xin một kỵ sĩ để cứu chị tôi. Họ đưa cho tôi một tên phụ bếp!",
                    "Đỏ: Cô cứ nói gì cũng được. Tôi vẫn sẽ đi tới cùng.",
                    "Anhb: Thôi nào hai người. Vào làng đã, ngoài này không an toàn.")),
            Objective<ReachLocationObjective>(q1 + "NPC_1 đến vị trí chỉ định.asset", "Đi theo Anhb", "Đi theo Anhb vào làng"),
            TalkTo(q1 + "TestTalk.asset", "Nói chuyện tiếp với Anhb", "Hỏi Anhb về ngôi làng", "npc1",
                Talk(q1 + "TestDIa.asset",
                    "Anhb: Đây là Làng Gió. Trong làng có thương nhân, thợ rèn và bảng truy nã, bấm K để xem.",
                    "Linh: Hỏi anh ta chỗ rửa bát đi, chắc anh ta thạo hơn.",
                    "Anhb: Lên trên này, tôi có thứ muốn đưa cho ngài.")),
            Objective<ReachLocationObjective>(q1 + "Test.asset", "Đi đến chỗ Anhb", "Theo Anhb lên trên"),
            TalkTo(q1 + "Talk_Anhb_end.asset", "Nói chuyện sau khi di chuyển đến làng", "Nhận quà của Anhb", "npc1",
                Talk(q1 + "Anhb_endQuesst 1.asset",
                    "Anhb: Bốn hiệp sĩ canh đường tự gọi mình là Sao Mai, Mặt Trời, Sao Hôm và Bóng Đêm.",
                    "Anhb: Một năm trước, họ còn là bốn kỵ sĩ giỏi nhất của Guild. Giờ họ chặn đường chính người mình.",
                    "Linh: Nghe chưa? Bốn người đó. Còn anh thì có cái vá múc canh.",
                    "Anhb: Cầm thanh kiếm gỗ này đi. Đánh liền ba nhát, nhát cuối mạnh nhất. Thấy dấu chấm than thì né bằng Space.")));

        // Chương 2
        string m = StoryDir + "Meadow_";
        var c2 = Chapter(m + "Quest.asset", "Story_Meadow", "Mùi hành trên đồng cỏ",
            "Slime tràn xuống đồng cỏ. Linh không tin một người phụ bếp biết cầm kiếm, còn dân làng thì không có ai khác để nhờ.",
            c1, 150, 30,
            Talk(m + "After.asset", "Linh: Cầu phía nam mở rồi. HiuTao trong làng có chuyện cần nhờ. Đi, và đừng có huýt sáo."),
            new[] { ("cloth", 1), ("leather_cap", 1), ("potion_hp", 3), ("mat_slime", 4) },
            TalkTo(m + "Start.asset", "Nhận việc dọn đồng cỏ", "Nói chuyện với Anhb", "npc1",
                Talk(m + "StartDia.asset",
                    "Anhb: Slime đang phá hết ruộng phía bắc đảo. Ngài giúp chúng tôi được không?",
                    "Linh: Để tôi đoán, anh sẽ nấu chúng thành thạch?",
                    "Đỏ: Nếu cô đói thì được.",
                    "Anhb: Mở túi bằng phím B rồi mặc kiếm vào. Slime Chúa ở tận cùng phía bắc, chưa chắc tay thì tránh nó ra.")),
            Objective<GearObjective>(m + "Wear.asset", "Mặc một món vũ khí", "Mở túi (phím B) và mặc vũ khí", o => { o.goal = GearObjective.Goal.WearWeapon; o.amount = 1; }),
            Hunt("Meadow_Kill.asset", "Diệt slime", "slime", 6, "meadow"),
            TalkTo(m + "End.asset", "Báo tin cho Anhb", "Quay lại gặp Anhb", "npc1",
                Talk(m + "EndDia.asset",
                    "Anhb: Ruộng yên rồi! Người làng gửi ngài bộ đồ này.",
                    "Linh: Hừ. Slime thì đứa trẻ nào cầm chổi cũng đuổi được.",
                    "Đỏ: Lúc chúng tan ra, kết giới ở cầu phía nam cũng rung lên. Đường mở rồi.",
                    "Linh: ...Mắt anh cũng tinh đấy. Với một người phụ bếp.")));

        // Chương 3: Sao Mai
        string q2 = QuestDir + "Quest2/";
        var c3 = Chapter(q2 + "Quest2.asset", "quest2", "Kỵ Sĩ Sao Mai",
            "Goblin cướp chuyến hàng của HiuTao rồi nộp cho một hiệp sĩ áo lam. Hiệp sĩ đầu tiên canh đường đang chờ bên kia cây cầu.",
            c2, 250, 80,
            Talk(q2 + "After_quest2.asset", "HiuTao: Chủ Guild ở thị trấn phía tây sẽ muốn nghe chuyện này. Hai người qua đó đi!"),
            new[] { ("oak_shield", 1), ("potion_hp", 3), ("mat_fang", 4), ("charm_guard", 1) },
            TalkTo(q2 + "StartQuest2.asset", "Nói chuyện với HiuTao", "Gặp HiuTao trong Làng Gió", "npc2",
                Talk(q2 + "StartQuest2_Dialogue.asset",
                    "HiuTao: Cứu với! Goblin cướp sạch chuyến hàng của tôi rồi!",
                    "HiuTao: Tên đầu lĩnh mang hàng nộp cho một hiệp sĩ áo lam. Hắn nhanh tới mức tôi chỉ thấy ánh kiếm.",
                    "Linh: Sao Mai. Đây là lúc anh nên quay về với đống nồi của mình.",
                    "Đỏ: Nồi thì đợi được. Chị cô thì không.")),
            Hunt("Goblin_Kill.asset", "Diệt goblin ở Bãi Goblin", "goblin", 5, "goblin"),
            Objective<KillObjective>(q2 + "KillEnemy1.asset", "Đánh bại 1 quái vật", "Hạ Đầu Lĩnh Goblin"),
            Objective<KillSpeciesObjective>(StoryDir + "Duel_Blue.asset", "Thắng Kỵ Sĩ Sao Mai", "Đấu với Kỵ Sĩ Sao Mai ở đầu cầu", o => { o.species = "knight_blue"; o.requiredAmount = 1; o.areaId = "goblin"; }),
            TalkTo(q2 + "EndQuest2.asset", "Nói chuyện sau khi đánh quái", "Mang hàng về cho HiuTao", "npc2",
                Talk(q2 + "EndQuest2_Dialogue.asset",
                    "HiuTao: Hàng còn nguyên! Mà bộ giáp lam kia ở đâu ra vậy?",
                    "Đỏ: Của Sao Mai. Anh ta thua rồi mới nhớ ra mình là ai.",
                    "Linh: Ăn may thôi. Nắng sớm chiếu vào mắt anh ta.",
                    "HiuTao: Trời hôm nay âm u mà cô?")));
        Say("Duel_KnightBlue_Start", "Sao Mai: Kẻ nào qua cầu lúc bình minh đều phải trả giá.", "Linh: Đây là hiệp sĩ của tôi... à không, là phụ bếp của tôi.", "Sao Mai: Guild hết người rồi sao? Lấy vũ khí của hắn rồi đuổi về bếp!", "Đỏ: Anh cứ thử tới lấy.");
        Say("Duel_KnightBlue_End", "Sao Mai: Khoan... tôi là người của Guild. Sao tôi lại đứng đây?", "Đỏ: Pháp Sư Lửa đã làm gì các anh?", "Sao Mai: Hắn đốt tên chúng tôi. Mất tên rồi thì ai ra lệnh cũng phải nghe. Người giữ đường tới đấu trường khỏe hơn tôi nhiều. Cầm lấy bộ giáp này.");

        // Chương 4: Mặt Trời
        string q3 = QuestDir + "Quest3/";
        var c4 = Chapter(q3 + "Quest3.asset", "Quest3", "Kỵ Sĩ Mặt Trời",
            "Hiệp sĩ thứ hai canh con đường tới đấu trường Minotaur, nơi giữ cửa vào miền đông. Giữa trưa ở hoang mạc, không ai thắng được anh ta.",
            c3, 450, 120,
            Talk(q3 + "End.asset", "Guild: Thợ săn Lâm đang ở đầu cầu phía đông Đồng Cỏ. Anh ta biết đường vào rừng."),
            new[] { ("knight_sword", 1), ("potion_hp_big", 2), ("mat_crystal", 2), ("stone_luck", 2) },
            TalkTo(q3 + "talk1.asset", "Nói chuyện với hội trưởng", "Gặp Chủ Guild ở thị trấn phía tây", "npc3",
                Talk(q3 + "talk1DIa.asset",
                    "Guild: Vậy là cậu đã thắng Sao Mai. Tôi biết mình không nhìn lầm người.",
                    "Linh: Ông biết anh ta là ai sao? Tôi tưởng ông cử đại một người rửa bát!",
                    "Guild: Cậu ấy nhờ tôi giấu tên cho tới khi xứng đáng. Tôi đã hứa, nên cô đừng hỏi thêm.",
                    "Guild: Mặt Trời thì khác hẳn Sao Mai. Tìm thợ rèn, cường hóa một món lên +2 rồi hãy đi.",
                    "Guild: Nhớ kỹ: đập xịt thì món đồ mất độ bền. Độ bền cạn mà còn đập tiếp là vỡ luôn.")),
            Objective<GearObjective>(StoryDir + "Labyrinth_Upgrade.asset", "Cường hóa một món lên +2", "Cường hóa một món lên +2 (phím B)", o => { o.goal = GearObjective.Goal.UpgradeTo; o.amount = 2; }),
            Objective<KillSpeciesObjective>(StoryDir + "Duel_Gold.asset", "Thắng Kỵ Sĩ Mặt Trời", "Đấu với Kỵ Sĩ Mặt Trời ở Hoang Mạc", o => { o.species = "knight_gold"; o.requiredAmount = 1; o.areaId = "desert"; }),
            Objective<KillObjective>(q3 + "KillMiinator.asset", "Hạ gục Minator", "Hạ Minotaur ở đấu trường"),
            TalkTo(q3 + "TalkEnd.asset", "Tìm chủ guild", "Báo tin cho Chủ Guild", "npc3",
                Talk(q3 + "talkEndDia.asset",
                    "Guild: Cậu còn sống! Mặt đất rung tới tận đây.",
                    "Linh: Con Minotaur to như cái nhà. Anh ta cứ thế lao vào. Tôi... thôi, không có gì.",
                    "Đỏ: Cô định khen tôi à?",
                    "Linh: Tôi định nói là anh vẫn còn mùi hành. Nhưng ít hơn rồi.",
                    "Guild: Hai người còn lại canh phía đông và phía nam. Cầm thanh kiếm hiệp sĩ này. Cậu xứng đáng với nó.")));
        Say("Duel_KnightGold_Start", "Mặt Trời: Ngươi hạ được Sao Mai? Cậu ta là người yếu nhất trong bọn ta.", "Linh: Lần này anh chạy đi, tôi không cười đâu. Thật đấy.", "Đỏ: Cô đứng lùi lại. Sét của anh ta đánh theo đường thẳng.");
        Say("Duel_KnightGold_End", "Mặt Trời: Chân ta... trượt trên cát. Không, đừng tìm cớ. Ngươi thắng.", "Mặt Trời: Pháp Sư giữ tên bọn ta trong ngọn lửa ở điện. Con Minotaur phía sau canh khóa vào rừng.", "Mặt Trời: Người kế tiếp là Sao Hôm. Đừng tin mắt mình khi đấu với hắn.");

        // Chương 5
        string f = StoryDir + "Forest_";
        var c5 = Chapter(f + "Quest.asset", "Story_Forest", "Rừng Thì Thầm",
            "Bào tử nấm làm người đi rừng nghe thấy giọng của người thân. Linh nghe tiếng chị gọi, và lần đầu tiên cô nhờ bạn giúp.",
            c4, 700, 180,
            Talk(f + "After.asset", "Lâm: Phía nam khu rừng là Trại Goblin. Coi chừng thuốc nổ!"),
            new[] { ("iron_helm", 1), ("potion_mana", 3), ("mat_crystal", 4), ("charm_guard", 1) },
            TalkTo(f + "Start.asset", "Gặp thợ săn Lâm", "Gặp thợ săn Lâm ở đầu cầu phía đông Đồng Cỏ", "npc5",
                Talk(f + "StartDia.asset",
                    "Lâm: Đứng lại! À, người của Guild. Đi rừng nhớ bịt tai vào.",
                    "Linh: Tôi vừa nghe tiếng chị tôi. Trong kia. Chị ấy gọi tên tôi!",
                    "Lâm: Không phải chị cô đâu. Bào tử nấm đấy. Bao nhiêu người đã đi theo giọng nói đó rồi.",
                    "Linh: ...Này, phụ bếp. Dọn chúng đi giùm tôi. Làm ơn.")),
            Hunt("Forest_Mushroom.asset", "Diệt nấm độc", "mushroom", 5, "forest"),
            Hunt("Forest_Eye.asset", "Diệt mắt bay", "eye", 4, "forest"),
            TalkTo(f + "End.asset", "Báo cho Lâm", "Quay lại gặp Lâm", "npc5",
                Talk(f + "EndDia.asset",
                    "Lâm: Nghe kìa, rừng im rồi. Lâu lắm tôi mới nghe tiếng chim.",
                    "Linh: Tôi đã mắng anh suốt từ làng tới đây. Sao anh không bỏ về?",
                    "Đỏ: Cô mắng tôi vì cô sợ cho chị mình. Tôi giận sao được.",
                    "Linh: ...Từ giờ anh được đi bên cạnh, không phải đi sau nữa.")));

        // Chương 6: Sao Hôm
        string g = StoryDir + "Camp_";
        var c6 = Chapter(g + "Quest.asset", "Story_Camp", "Kỵ Sĩ Sao Hôm",
            "Trại Goblin chế thuốc nổ cho Pháp Sư Lửa, và Sao Hôm là người trông trại. Anh ta ngã xuống rồi lại đứng lên, như bóng chiều không bao giờ hết.",
            c5, 1000, 250,
            Talk(g + "After.asset", "Lâm: Đường về phương nam mở rồi. Tìm Dien ở làng cạnh nghĩa địa, ông ấy biết về Pháp Sư."),
            new[] { ("steel_armor", 1), ("potion_atk", 2), ("mat_iron", 4), ("stone_luck", 2), ("charm_guard", 1) },
            TalkTo(g + "Start.asset", "Nhận việc phá trại", "Hỏi Lâm về Trại Goblin", "npc5",
                Talk(g + "StartDia.asset",
                    "Lâm: Trại đó có hai loại: bọn ném thuốc nổ và bọn ôm thùng lao vào người.",
                    "Lâm: Còn hiệp sĩ áo tím thì biến mất ngay trước mắt cậu, rồi hiện ra sau lưng.",
                    "Linh: Tôi sẽ canh lưng cho anh. Tôi hét là anh né đấy nhé.",
                    "Đỏ: Lần đầu tiên cô không bảo tôi quay về bếp.")),
            Hunt("Camp_Tnt.asset", "Diệt goblin ném thuốc nổ", "tnt", 4, "camp"),
            Hunt("Camp_Barrel.asset", "Diệt goblin ôm thùng", "barrel", 3, "camp"),
            Objective<KillSpeciesObjective>(StoryDir + "Duel_Purple.asset", "Thắng Kỵ Sĩ Sao Hôm", "Đấu với Kỵ Sĩ Sao Hôm ở cổng bắc trại", o => { o.species = "knight_purple"; o.requiredAmount = 1; o.areaId = "camp"; }),
            TalkTo(g + "End.asset", "Mang áo choàng về cho Lâm", "Quay lại gặp Lâm", "npc5",
                Talk(g + "EndDia.asset",
                    "Lâm: Khói bốc cao tới tận đây! Hai người làm thật rồi.",
                    "Linh: Anh ấy ngã ba lần, đứng dậy cả ba. Tôi hét khản cả giọng.",
                    "Đỏ: Nhờ cô hét mà tôi né được đấy.",
                    "Lâm: Ừm. Tôi thấy hai người hết cãi nhau rồi. Rừng này đúng là có phép.")));
        Say("Duel_KnightPurple_Start", "Sao Hôm: Ngày sắp tàn. Các ngươi cũng vậy.", "Linh: Đánh cho hắn một trận đi, kỵ sĩ!", "Đỏ: Cô vừa gọi tôi là gì?", "Linh: Lo nhìn phía trước kìa!");
        Say("Duel_KnightPurple_End", "Sao Hôm: Giỏi lắm. Ta đã thôi đếm số lần mình ngã rồi.", "Sao Hôm: Người cuối cùng canh cửa điện. Hắn mang mặt nạ đầu lâu và không bao giờ nói.", "Sao Hôm: Bọn ta gọi hắn là Bóng Đêm. Nhưng ta nhớ... hắn từng rất nhỏ.");

        // Chương 7
        string y = StoryDir + "Graveyard_";
        string q4 = QuestDir + "Quest4/";
        var c7 = Chapter(y + "Quest.asset", "Story_Graveyard", "Những người không ai gọi tên",
            "Lính gác của Pháp Sư là các hiệp sĩ đã chết mà tên họ đã bị đốt. Dien giữ cuốn sổ ghi lại từng cái tên. Hãy cho họ được yên nghỉ.",
            c6, 1500, 350,
            Talk(y + "After.asset", "Dien: Kết giới cuối cùng đã tan. Khi nào sẵn sàng thì nói với tôi."),
            new[] { ("sapphire_armor", 1), ("potion_hp_big", 4), ("mat_bone", 4), ("stone_luck", 2), ("charm_guard", 2) },
            TalkTo(y + "Start.asset", "Gặp Dien ở nghĩa địa", "Tìm Dien cạnh nghĩa địa phía nam", "npc4",
                Talk(y + "StartDia.asset",
                    "Dien: Cậu nghe thấy không? Xương đang gõ vào nhau dưới đất.",
                    "Dien: Tôi canh nghĩa địa này ba mươi năm và nhớ hết tên từng người. Pháp Sư đốt tên họ, nên họ quên mất mình đã chết.",
                    "Linh: Chị tôi... có ở trong số này không?",
                    "Dien: Không. Chị cô còn sống, trong điện kia. Cho những người này yên nghỉ đi, đường sẽ mở.")),
            Hunt("Graveyard_Kill.asset", "Diệt bộ xương", "skeleton", 8, "graveyard"),
            TalkTo(y + "End.asset", "Báo cho Dien", "Quay lại gặp Dien", "npc4",
                Talk(y + "EndDia.asset",
                    "Dien: Im rồi. Cảm ơn cậu, thay cho cả họ. Còn cậu, tên cậu là gì? Tôi cần ghi vào sổ.",
                    "Đỏ: Để khi nào tôi quay lại hẵng ghi.",
                    "Linh: Đừng có nói như thể anh sẽ không quay lại!",
                    "Dien: Trong điện còn một hiệp sĩ mặt đầu lâu. Tôi không có tên cậu ta trong sổ. Nghĩa là cậu ta chưa chết.")));

        // Chương 8: Bóng Đêm và Pháp Sư Lửa
        var c8 = Chapter(q4 + "Quest4.asset", "Quest4", "Bóng Đêm và Ngọn Lửa",
            "Trước cửa điện là hiệp sĩ cuối cùng, kẻ mà ai cũng gọi là Thần Chết. Sau lưng hắn là Pháp Sư Lửa, và chị của Linh.",
            c7, 3000, 800,
            Talk(q4 + "EndQuest4.asset", "Dien: Bàn thờ trong điện vẫn gọi được cái bóng của hắn. Bốn hiệp sĩ cũng đang đợi cậu tái đấu đấy."),
            new[] { ("holy_sword", 1), ("mat_core", 1), ("exp_book", 2), ("charm_guard", 3) },
            TalkTo(q4 + "TalkStart.asset", "Nói chuyện với Dien", "Nói với Dien rằng bạn đã sẵn sàng", "npc4",
                Talk(q4 + "TalkStartDia.asset",
                    "Dien: Chưa ai thắng được Bóng Đêm, vì chưa ai dám tới gần đủ để nhìn vào mặt nạ.",
                    "Linh: Nếu anh thua thì tôi sẽ mắng anh cả đời. Nghe chưa?",
                    "Đỏ: Vậy tôi phải thắng thôi.",
                    "Dien: Pháp Sư càng yếu càng điên. Thấy vạch đỏ dưới chân thì né ngay. Để dành nộ cho lúc hắn cuồng bạo.")),
            Objective<KillSpeciesObjective>(StoryDir + "Duel_Black.asset", "Thắng Kỵ Sĩ Bóng Đêm", "Đấu với Kỵ Sĩ Bóng Đêm trước điện", o => { o.species = "knight_black"; o.requiredAmount = 1; o.areaId = "tower"; }),
            Objective<KillObjective>(q4 + "killEvil.asset", "Kill Evil", "Hạ Pháp Sư Lửa"),
            TalkTo(q4 + "EndQuest.asset", "Nói chuyện với Dien sau khi danh bai Evil", "Quay về gặp Dien", "npc4",
                Talk(q4 + "EndQuestDia.asset",
                    "Dien: Bầu trời sáng lên rồi. Còn đây hẳn là chị của cô Linh?",
                    "Linh: Chị ấy ngủ một giấc là khỏe. Còn cậu bé trong bộ giáp đen thì đang ăn hết bánh của ông kìa.",
                    "Dien: Giờ thì cho tôi biết tên được chưa, chàng phụ bếp?",
                    "Đỏ: Ông cứ ghi là Đỏ. Từ nhà bếp của Guild.",
                    "Linh: Ghi thêm vào: kỵ sĩ giỏi nhất tôi từng gặp. Và nấu ăn cũng được.")));
        Say("Duel_KnightBlack_Start", "Linh: Đó là Thần Chết. Sao nó không nói gì?", "Đỏ: Hắn cầm kiếm run tay. Người chết thì không run.", "Bóng Đêm: ...");
        Say("Duel_KnightBlack_End", "Bóng Đêm: Đừng... đừng đánh nữa. Em xin lỗi!", "Linh: Bên trong mặt nạ là... một đứa trẻ?", "Bóng Đêm: Ông ấy bắt em đội cái này để không ai dám tới gần. Tên em cũng bị đốt rồi.", "Đỏ: Ra ngoài đợi anh. Anh vào lấy lại tên cho tất cả mọi người.");

        return new List<QuestSO> { c1, c2, c3, c4, c5, c6, c7, c8 };
    }

    private static Sprite[] SliceNpc(string name) => Slice(NpcDir + name + ".png", 192, 192, 6, 12, 64f, 0);

    // Chân dung hội thoại: nhân vật chính theo model mới, Linh và bốn hiệp sĩ
    private static void PrepareActors()
    {
        ImportFlatSprites(NpcDir + "Portraits", 32f);
        void Face(string file, string name, Sprite portrait)
        {
            var actor = Asset<ActorSO>(ActorDir + file + ".asset");
            actor.actorName = name;
            actor.portrait = portrait;
            EditorUtility.SetDirty(actor);
        }
        Face("Red Knight", "Đỏ", Load<Sprite>(ItemDir + "skin_red.png"));
        Face("Linh", "Linh", Load<Sprite>(NpcDir + "Portraits/Linh.png"));
        foreach (var (file, name) in new[] { ("KnightBlue", "Kỵ Sĩ Sao Mai"), ("KnightGold", "Kỵ Sĩ Mặt Trời"), ("KnightPurple", "Kỵ Sĩ Sao Hôm"), ("KnightBlack", "Kỵ Sĩ Bóng Đêm") })
            Face(file, name, Load<Sprite>(NpcDir + "Portraits/" + file + ".png"));
    }

    private static void PrepareLam()
    {
        string portrait = NpcDir + "LamPortrait.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(portrait);
        ApplyPixelArt(importer, 64f, SpriteImportMode.Single);
        importer.SaveAndReimport();
        var actor = Asset<ActorSO>(ActorDir + "Lam.asset");
        actor.actorName = "Thợ săn Lâm";
        actor.portrait = Load<Sprite>(portrait);
        EditorUtility.SetDirty(actor);
    }
}
