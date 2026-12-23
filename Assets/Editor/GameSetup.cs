using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tạo và gắn hiệu ứng, quái mới, chiêu thức, thanh chiêu Q/E/R vào project.
/// Chạy lại bao nhiêu lần cũng được: cái nào có rồi thì cập nhật chứ không tạo thêm.
/// </summary>
public static partial class GameSetup
{
    private const string Root = "Assets/Sprites/NewAssets/";
    private const string ArtDir = Root + "Fx/Sprites/";
    private const string FxDir = Root + "Fx/Effects/";
    private const string EnemyDir = "Assets/Prefabs/Enemy_Prefab/";
    private const string SfxDir = Root + "Audio/";
    private const string GamePlayScene = "Assets/Scenes/GamePlay.unity";

    [Serializable] private class Manifest { public Sheet[] items; }
    [Serializable] private class Sheet { public string name, tint; public int w, h, cols, rows, count, order; public float fps, ppu; }

    [MenuItem("Tools/Game Setup/Run All")]
    public static void RunAll()
    {
        ImportEffects();
        SetupEnemies();
        BuildMap();
        SetupScene();
        BuildRpgData();
        BuildWorld();
        BuildWindows();
        BuildLoadingAndAreaUI();
        SetupLoginScene();
        Debug.Log("[GameSetup] Xong toàn bộ.");
    }

    // ════════════════════════════════════════════════════════
    //  Hiệu ứng
    // ════════════════════════════════════════════════════════

    [MenuItem("Tools/Game Setup/1. Import Effects")]
    public static void ImportEffects()
    {
        AssetDatabase.Refresh();
        Directory.CreateDirectory(FxDir);
        AssetDatabase.Refresh();

        foreach (var s in ReadJson<Manifest>(ArtDir + "fx.json").items.Concat(ReadJson<Manifest>(ArtDir + "fx_enemies.json").items))
        {
            var frames = Slice(ArtDir + s.name + ".png", s.w, s.h, s.cols, s.count, s.ppu, 1);
            ColorUtility.TryParseHtmlString("#" + s.tint, out var tint);
            MakeFx(s.name, frames, s.fps, tint, 1f, s.order);
        }

        MakeStrongEffects();
        MakeFx("SwordWave", new[] { Single("SwordWave", 26) }, 1f, Color.white, 1f, 20);
        MakeFx("Bone", new[] { Single("Bone", 22) }, 1f, Color.white, 1f, 20).spin = 720f;
        MakeFx("Telegraph", new[] { Single("Telegraph", 96) }, 1f, Color.white, 1f, 1);
        Single("IconWhirlwind", 32);
        Single("IconDash", 32);
        Single("IconSwordWave", 32);
        Single("IconUltimate", 32);

        Fx("Dynamite").spin = 540f;
        EditorUtility.SetDirty(Fx("Dynamite"));

        // Các biến thể đổi màu dùng chung một sheet
        var ring = Fx("HitRing");
        MakeFx("SporeCloud", Fx("Puff").frames, 24f, new Color(0.95f, 0.45f, 0.5f), 1.1f, 20);
        MakeFx("WaveCast", ring.frames, 40f, new Color(0.5f, 0.85f, 1f), 2.4f, 4);
        MakeFx("FireHit", Fx("Explosion").frames, 45f, Color.white, 1.1f, 20);
        MakeCombatFx();
        SetupDamagePopup();

        AssetDatabase.SaveAssets();
        Debug.Log("[GameSetup] Đã tạo hiệu ứng.");
    }

    // Hiệu ứng vẽ trắng xám trong build_hero.py, lúc chạy mới nhuộm màu theo trang phục hoặc theo chiêu
    private static void MakeStrongEffects()
    {
        var look = new Dictionary<string, (float fps, int order, bool glow)>
        {
            ["SlashArc"] = (30f, 21, true), ["Shockwave"] = (24f, 5, true), ["ImpactStar"] = (30f, 22, true), ["Thunder"] = (18f, 23, true),
            ["FirePillar"] = (18f, 20, true), ["GroundCrack"] = (7f, 1, false), ["Orb"] = (14f, 20, true), ["Spark"] = (12f, 20, true)
        };
        foreach (var s in ReadJson<Manifest>(ArtDir + "fx_strong.json").items)
        {
            var (fps, order, glow) = look[s.name];
            var fx = MakeFx(s.name, Slice(ArtDir + s.name + ".png", s.w, s.h, s.cols, s.count, s.ppu, 1), fps, Color.white, 1f, order);
            fx.glow = glow;
            EditorUtility.SetDirty(fx);
        }
        MakeFx("Lane", new[] { Single("Lane", 32) }, 1f, Color.white, 1f, 1);
    }

    // Số sát thương: phông chữ chung của game, viền tối để đọc được trên mọi nền
    private static void SetupDamagePopup()
    {
        const string path = "Assets/Prefabs/DamagePopup.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        var label = root.GetComponentInChildren<TextMeshPro>(true);
        label.font = PixelFont();
        label.fontSharedMaterial = OutlineMaterial();
        label.fontSize = 36f;
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    private static void MakeCombatFx()
    {
        foreach (string name in new[] { "Explosion", "TntExplosion", "FireHit", "Fireball", "SwordWave", "WaveCast", "HitSpark", "EyeShot", "EyeHit", "LevelUp" })
        {
            Fx(name).glow = true;
            EditorUtility.SetDirty(Fx(name));
        }

        string dir = Root + "Resources/";
        var glow = AssetDatabase.LoadAssetAtPath<Material>(dir + "SpriteGlow.mat");
        if (glow == null) AssetDatabase.CreateAsset(glow = new Material(Load<Shader>("Assets/Resources/SpriteGlow.shader")), dir + "SpriteGlow.mat");
        var shared = AssetDatabase.LoadAssetAtPath<CombatFx>(dir + "CombatFx.asset");
        if (shared == null) AssetDatabase.CreateAsset(shared = ScriptableObject.CreateInstance<CombatFx>(), dir + "CombatFx.asset");
        shared.glow = glow;
        shared.slash = Fx("SlashArc");
        shared.impact = Fx("ImpactStar");
        shared.shockwave = Fx("Shockwave");
        shared.thunder = Fx("Thunder");
        shared.firePillar = Fx("FirePillar");
        shared.crack = Fx("GroundCrack");
        shared.puff = Fx("Puff");
        shared.orb = Fx("Orb");
        shared.telegraph = Fx("Telegraph");
        shared.lane = Fx("Lane");
        EditorUtility.SetDirty(shared);
    }

    private static SpriteFx MakeFx(string name, Sprite[] frames, float fps, Color tint, float scale, int order)
    {
        string path = FxDir + name + ".asset";
        var fx = AssetDatabase.LoadAssetAtPath<SpriteFx>(path);
        if (fx == null)
        {
            fx = ScriptableObject.CreateInstance<SpriteFx>();
            AssetDatabase.CreateAsset(fx, path);
        }
        fx.frames = frames;
        fx.fps = fps;
        fx.tint = tint;
        fx.scale = scale;
        fx.sortingOrder = order;
        EditorUtility.SetDirty(fx);
        return fx;
    }

    private static T ReadJson<T>(string path) => JsonUtility.FromJson<T>(File.ReadAllText(path));

    private static SpriteFx Fx(string name) => Load<SpriteFx>(FxDir + name + ".asset");

    private static T Load<T>(string path) where T : UnityEngine.Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) throw new Exception("Không tìm thấy " + path);
        return asset;
    }

    private static void ApplyPixelArt(TextureImporter importer, float ppu, SpriteImportMode mode)
    {
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = mode;
        importer.spritePixelsPerUnit = ppu;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
    }

    private static Sprite Single(string name, float ppu)
    {
        string path = ArtDir + name + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        ApplyPixelArt(importer, ppu, SpriteImportMode.Single);
        importer.SaveAndReimport();
        return Load<Sprite>(path);
    }

    private static Sprite[] Slice(string path, int w, int h, int cols, int count, float ppu, int padding, Vector2? pivot = null)
    {
        PrepareSheet(path, ppu);
        int height = Load<Texture2D>(path).height;
        string baseName = Path.GetFileNameWithoutExtension(path);
        var rects = Enumerable.Range(0, count).Select(i => ($"{baseName}_{i:00}",
            new Rect(i % cols * (w + 2 * padding) + padding, height - (i / cols + 1) * (h + 2 * padding) + padding, w, h))).ToArray();
        return SliceInto(path, pivot, rects);
    }

    // Cắt theo vùng tùy ý, pivot ở giữa cạnh dưới
    private static Sprite[] SliceRects(string path, float ppu, params (string name, Rect rect)[] rects)
    {
        PrepareSheet(path, ppu);
        var sprites = SliceInto(path, new Vector2(0.5f, 0f), rects);
        return rects.Select(r => sprites.First(s => s.name == r.name)).ToArray();
    }

    private static void PrepareSheet(string path, float ppu)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        ApplyPixelArt(importer, ppu, SpriteImportMode.Multiple);
        importer.SaveAndReimport();
    }

    private static Sprite[] SliceInto(string path, Vector2? pivot, (string name, Rect rect)[] cells)
    {
        var importer = AssetImporter.GetAtPath(path);
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        // Giữ nguyên ID của sprite đã có để prefab đang dùng không bị mất hình
        var old = provider.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
        var rects = cells.Select(c => new SpriteRect
        {
            name = c.name,
            spriteID = old.TryGetValue(c.name, out var id) ? id : GUID.Generate(),
            rect = c.rect,
            alignment = pivot.HasValue ? SpriteAlignment.Custom : SpriteAlignment.Center,
            pivot = pivot ?? new Vector2(0.5f, 0.5f)
        }).ToArray();
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>()
            .SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();

        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
    }

    // ════════════════════════════════════════════════════════
    //  Quái
    // ════════════════════════════════════════════════════════

    [MenuItem("Tools/Game Setup/2. Setup Enemies")]
    public static void SetupEnemies()
    {
        // Animation chết đang bật loop nên quái ngã xuống rồi đứng dậy ngã lại
        foreach (var clip in new[] { "EvilWizard/Die", "Minotaur/Die", "SkeletonAnimation/Die" })
            SetLoop(Load<AnimationClip>($"Assets/Animation/{clip}.anim"), false);

        // Code gọi state "idle", các controller này đặt là "Idle" nên quái không bao giờ về dáng đứng và báo cảnh báo mỗi frame
        foreach (var path in new[] { "EvilWizard/EvilWizard", "Minotaur/Minotaur", "SkeletonAnimation/Skeleton" })
        {
            var controller = Load<AnimatorController>($"Assets/Animation/{path}.controller");
            foreach (var child in controller.layers[0].stateMachine.states)
                if (child.state.name == "Idle") child.state.name = "idle";
            EditorUtility.SetDirty(controller);
        }

        EditPrefab("Goblin", go =>
        {
            Set(go.GetComponent<BaseEnemy>(), ("deathFx", Fx("Puff")));
            AddCharge(go);
            Set(GetOrAdd<LeapSkill>(go), ("minRange", 2.5f), ("maxRange", 5f), ("cooldown", 9f), ("castTime", 0.35f), ("damageMultiplier", 1.3f), ("sfx", Sfx.Hit),
                ("radius", 1.2f), ("shake", 0.12f), ("height", 1.6f), ("color", new Color(0.7f, 1f, 0.45f)));
        });
        EditPrefab("Skeleton", go =>
        {
            Set(go.GetComponent<BaseEnemy>(), ("deathFx", Fx("Puff")));
            Set(GetOrAdd<ProjectileSkill>(go), ("minRange", 2.5f), ("maxRange", 6f), ("cooldown", 5f), ("castTime", 0.5f),
                ("damageMultiplier", 1f), ("projectile", Fx("Bone")), ("impact", Fx("HitRing")), ("speed", 7f), ("range", 8f));
            Set(GetOrAdd<LaneSkill>(go), ("minRange", 1.5f), ("maxRange", 5f), ("cooldown", 9f), ("castTime", 0.7f), ("damageMultiplier", 1.3f), ("sfx", Sfx.SwordWave),
                ("blast", Fx("ImpactStar")), ("color", new Color(0.6f, 0.95f, 1f)), ("lift", 0f), ("blastScale", 0.8f), ("length", 5f), ("halfWidth", 0.55f));
        });
        EditPrefab("Minotaur", go =>
        {
            Set(go.GetComponent<BaseEnemy>(), ("deathFx", Fx("Puff")), ("knockbackResistance", 0.7f));
            AddSlam(go);
        });
        EditPrefab("EvilBoss", go =>
        {
            Set(go.GetComponent<BaseEnemy>(), ("deathFx", Fx("Explosion")), ("knockbackResistance", 1f));
            AddBossSkills(go);
        });

        MakeNewEnemies();
        AssetDatabase.SaveAssets();
        Debug.Log("[GameSetup] Đã cập nhật quái.");
    }

    private static void AddCharge(GameObject go) =>
        Set(GetOrAdd<ChargeSkill>(go), ("minRange", 2f), ("maxRange", 4.5f), ("cooldown", 6f), ("castTime", 0.5f),
            ("damageMultiplier", 1.5f), ("sfx", Sfx.Dash), ("speed", 10f), ("distance", 4f));

    private static void AddSlam(GameObject go)
    {
        Set(GetOrAdd<SlamSkill>(go), ("minRange", 0f), ("maxRange", 3f), ("cooldown", 8f), ("castTime", 0.8f),
            ("damageMultiplier", 1.5f), ("sfx", Sfx.Explosion), ("telegraph", Fx("Telegraph")), ("explosion", Fx("Magma")),
            ("radius", 2.6f), ("atPlayer", false), ("strikes", 1), ("shake", 0.35f));
        var dust = new Color(1f, 0.75f, 0.45f);
        Set(GetOrAdd<ChargeSkill>(go), ("minRange", 3f), ("maxRange", 8f), ("cooldown", 9f), ("castTime", 0.7f), ("damageMultiplier", 1.4f), ("sfx", Sfx.Dash),
            ("speed", 13f), ("distance", 7f), ("hitRadius", 1.2f), ("repeats", 2), ("trail", new Color(1f, 0.5f, 0.3f, 0.5f)));
        Set(GetOrAdd<SpinSkill>(go), ("minRange", 0f), ("maxRange", 5f), ("cooldown", 14f), ("castTime", 0.8f), ("damageMultiplier", 0.7f), ("sfx", Sfx.Whirlwind),
            ("minPhase", 1), ("radius", 2.1f), ("seconds", 2.6f), ("speed", 4.4f), ("color", dust));
        Set(GetOrAdd<LeapSkill>(go), ("minRange", 3f), ("maxRange", 8f), ("cooldown", 12f), ("castTime", 0.5f), ("damageMultiplier", 1.7f), ("sfx", Sfx.Explosion),
            ("minPhase", 1), ("radius", 2.2f), ("airTime", 0.8f), ("height", 4f), ("hops", 2), ("shake", 0.45f), ("color", dust));
        Set(GetOrAdd<LaneSkill>(go), ("minRange", 0f), ("maxRange", 8f), ("cooldown", 13f), ("castTime", 0.8f), ("damageMultiplier", 1.5f), ("sfx", Sfx.Explosion),
            ("minPhase", 2), ("blast", Fx("Magma")), ("lift", 0f), ("blastScale", 1.8f), ("length", 9f), ("halfWidth", 0.8f), ("lanes", 3), ("fan", 32f));
    }

    private static void AddBossSkills(GameObject go)
    {
        Set(GetOrAdd<ProjectileSkill>(go), ("minRange", 2f), ("maxRange", 8f), ("cooldown", 6f), ("castTime", 0.6f),
            ("damageMultiplier", 1f), ("projectile", Fx("Fireball")), ("impact", Fx("FireHit")), ("count", 5), ("spread", 60f),
            ("speed", 7f), ("range", 10f), ("radius", 0.4f), ("scale", 1.4f));
        Set(GetOrAdd<SlamSkill>(go), ("minRange", 0f), ("maxRange", 8f), ("cooldown", 11f), ("castTime", 0.9f),
            ("damageMultiplier", 2f), ("sfx", Sfx.Explosion), ("telegraph", Fx("Telegraph")), ("explosion", Fx("Explosion")),
            ("radius", 1.5f), ("atPlayer", true), ("strikes", 7), ("interval", 0.28f), ("scatter", 3.2f), ("shake", 0.22f));
        Set(GetOrAdd<LaneSkill>(go), ("minRange", 0f), ("maxRange", 9f), ("cooldown", 9f), ("castTime", 0.75f), ("damageMultiplier", 1.6f), ("sfx", Sfx.Explosion),
            ("blast", Fx("FirePillar")), ("lift", 1.6f), ("length", 10f), ("halfWidth", 0.75f), ("lanes", 3), ("fan", 28f));
        Set(GetOrAdd<BlinkSkill>(go), ("minRange", 0f), ("maxRange", 10f), ("cooldown", 12f), ("castTime", 0.35f), ("damageMultiplier", 1.4f), ("sfx", Sfx.SwordWave),
            ("minPhase", 1), ("radius", 2.2f), ("delay", 0.55f), ("repeats", 2), ("color", new Color(1f, 0.45f, 0.2f)));
        Set(GetOrAdd<RingShotSkill>(go), ("minRange", 0f), ("maxRange", 10f), ("cooldown", 13f), ("castTime", 0.7f), ("damageMultiplier", 0.8f), ("sfx", Sfx.EnemyShoot),
            ("minPhase", 1), ("projectile", Fx("Fireball")), ("impact", Fx("FireHit")), ("count", 12), ("waves", 4), ("twist", 11f), ("interval", 0.4f), ("speed", 5.2f), ("range", 11f), ("scale", 1.2f));
        Set(GetOrAdd<SummonSkill>(go), ("minRange", 0f), ("maxRange", 12f), ("cooldown", 22f), ("castTime", 0.8f), ("sfx", Sfx.Whirlwind), ("minPhase", 2),
            ("minion", Load<GameObject>(EnemyDir + "Skeleton.prefab")), ("count", 3), ("maxAlive", 3), ("hpPortion", 0.03f), ("damagePortion", 0.35f), ("color", new Color(1f, 0.5f, 0.2f)));
    }

    [Serializable] private class EnemyManifest { public EnemySheet[] items; }
    [Serializable] private class EnemySheet { public string name; public int w, h, cols; public float ppu, pivotX, pivotY, bodyW, bodyH, bodyX; public ClipInfo[] clips; }
    [Serializable] private class ClipInfo { public string name; public int count; public float fps; }

    private const string NewEnemyDir = Root + "Enemies/";

    private static void MakeNewEnemies()
    {
        AssetDatabase.Refresh();
        foreach (var sheet in ReadJson<EnemyManifest>(NewEnemyDir + "Sprites/enemies.json").items)
            MakeEnemy(sheet);
    }

    private static void ConfigureNewEnemy(GameObject go)
    {
        // Quái mới được chép từ prefab Goblin nên mang theo chiêu của Goblin, phải gỡ hết trước khi gắn chiêu riêng
        foreach (var skill in go.GetComponents<EnemySkill>()) UnityEngine.Object.DestroyImmediate(skill, true);

        var enemy = go.GetComponent<NormalEnemy>();
        switch (go.name)
        {
            case "Slime": // nhảy bổ vào người chơi
                Stats(enemy, hp: 25, damage: 4f, exp: 6, detect: 5f, reach: 1.1f, speed: 1.8f, death: null);
                Set(GetOrAdd<ChargeSkill>(go), ("minRange", 1.6f), ("maxRange", 3.5f), ("cooldown", 5f), ("castTime", 0.45f), ("damageMultiplier", 1.3f),
                    ("sfx", Sfx.Dash), ("speed", 8f), ("distance", 3f), ("trail", new Color(0.45f, 1f, 0.85f, 0.4f)));
                Set(GetOrAdd<LeapSkill>(go), ("minRange", 1.8f), ("maxRange", 4f), ("cooldown", 7f), ("castTime", 0.4f), ("damageMultiplier", 1.4f), ("sfx", Sfx.Hit),
                    ("radius", 1.1f), ("airTime", 0.6f), ("height", 1.8f), ("shake", 0.1f), ("color", new Color(0.45f, 1f, 0.85f)));
                break;

            case "Mushroom": // phun bào tử, đứng gần thì nổ bào tử quanh người
                Stats(enemy, hp: 150, damage: 35f, exp: 15, detect: 6.5f, reach: 1.3f, speed: 2f, death: "SporeHit", keepDistance: 3f);
                Set(GetOrAdd<ProjectileSkill>(go), ("minRange", 2.5f), ("maxRange", 6.5f), ("cooldown", 5f), ("castTime", 0.6f), ("damageMultiplier", 0.8f),
                    ("projectile", Fx("SporeShot")), ("impact", Fx("SporeHit")), ("count", 3), ("spread", 40f), ("speed", 5.5f), ("range", 8f));
                Set(GetOrAdd<SlamSkill>(go), ("minRange", 0f), ("maxRange", 2.2f), ("cooldown", 8f), ("castTime", 0.7f), ("damageMultiplier", 1.4f), ("sfx", Sfx.Explosion),
                    ("telegraph", Fx("Telegraph")), ("explosion", Fx("SporeCloud")), ("radius", 2.2f), ("strikes", 1), ("shake", 0.15f));
                Set(GetOrAdd<RingShotSkill>(go), ("minRange", 0f), ("maxRange", 5f), ("cooldown", 10f), ("castTime", 0.7f), ("damageMultiplier", 0.7f), ("sfx", Sfx.EnemyShoot),
                    ("projectile", Fx("SporeShot")), ("impact", Fx("SporeHit")), ("count", 8), ("speed", 4f), ("range", 7f));
                break;

            case "FlyingEye": // bay nhanh, lao vào cắn hoặc bắn từ xa
                Stats(enemy, hp: 120, damage: 40f, exp: 16, detect: 8f, reach: 1.3f, speed: 3.4f, death: "EyeHit");
                Set(GetOrAdd<ChargeSkill>(go), ("minRange", 2f), ("maxRange", 5f), ("cooldown", 6f), ("castTime", 0.5f), ("damageMultiplier", 1.3f),
                    ("sfx", Sfx.Dash), ("speed", 11f), ("distance", 5f), ("trail", new Color(1f, 0.6f, 0.4f, 0.4f)));
                Set(GetOrAdd<ProjectileSkill>(go), ("minRange", 3f), ("maxRange", 8f), ("cooldown", 4f), ("castTime", 0.4f), ("damageMultiplier", 1f),
                    ("projectile", Fx("EyeShot")), ("impact", Fx("EyeHit")), ("count", 1), ("speed", 8f), ("range", 9f));
                Set(GetOrAdd<BlinkSkill>(go), ("minRange", 1f), ("maxRange", 6f), ("cooldown", 11f), ("castTime", 0.3f), ("damageMultiplier", 1.3f), ("sfx", Sfx.SwordWave),
                    ("radius", 1.4f), ("delay", 0.5f), ("color", new Color(1f, 0.5f, 0.35f)));
                break;

            case "TntGoblin": // đứng xa ném thuốc nổ liên tục
                Stats(enemy, hp: 250, damage: 90f, exp: 25, detect: 7.5f, reach: 1.2f, speed: 2.4f, death: "Puff", keepDistance: 5f);
                Set(GetOrAdd<ProjectileSkill>(go), ("minRange", 1.8f), ("maxRange", 7f), ("cooldown", 2.6f), ("castTime", 0.45f), ("damageMultiplier", 1f),
                    ("projectile", Fx("Dynamite")), ("impact", Fx("TntExplosion")), ("count", 1), ("speed", 6.5f), ("range", 8f), ("radius", 0.5f));
                Set(GetOrAdd<SlamSkill>(go), ("minRange", 2.5f), ("maxRange", 7f), ("cooldown", 10f), ("castTime", 0.9f), ("damageMultiplier", 1.1f), ("sfx", Sfx.Explosion),
                    ("telegraph", Fx("Telegraph")), ("explosion", Fx("TntExplosion")), ("radius", 1.3f), ("atPlayer", true), ("strikes", 3), ("interval", 0.3f), ("scatter", 2.2f), ("shake", 0.2f));
                break;

            case "BarrelGoblin": // chạy tới rồi tự nổ
                Stats(enemy, hp: 180, damage: 100f, exp: 20, detect: 7f, reach: 0.6f, speed: 3.6f, death: "TntExplosion");
                Set(GetOrAdd<SlamSkill>(go), ("minRange", 0f), ("maxRange", 1.7f), ("cooldown", 2f), ("castTime", 0.9f), ("damageMultiplier", 1.5f), ("sfx", Sfx.Explosion),
                    ("telegraph", Fx("Telegraph")), ("explosion", null), ("radius", 2f), ("strikes", 1), ("shake", 0.4f), ("selfDestruct", true));
                break;

            // Bốn hiệp sĩ canh đường (dựa theo Gareth and Lynette), chỉ số đặt trong PlaceDuels
            case "KnightBlue": // Sao Mai: nhanh, lao chém liên tiếp
                Knight(enemy, new Color(0.45f, 0.8f, 1f), rushes: 3);
                Set(GetOrAdd<RingShotSkill>(go), ("minRange", 0f), ("maxRange", 8f), ("cooldown", 9f), ("castTime", 0.6f), ("damageMultiplier", 0.8f), ("sfx", Sfx.EnemyShoot), ("minPhase", 1),
                    ("projectile", Fx("IceLance")), ("impact", Fx("IceHit")), ("count", 10), ("waves", 2), ("twist", 18f), ("speed", 5.5f), ("range", 8f));
                break;

            case "KnightGold": // Mặt Trời: sét dội theo vạch, nhảy bổ
                Knight(enemy, new Color(1f, 0.8f, 0.3f), rushes: 2);
                Set(GetOrAdd<LaneSkill>(go), ("minRange", 1f), ("maxRange", 8f), ("cooldown", 7f), ("castTime", 0.75f), ("damageMultiplier", 1.5f), ("sfx", Sfx.Explosion),
                    ("blast", Fx("Thunder")), ("color", new Color(1f, 0.85f, 0.35f)), ("lift", 2.6f), ("length", 9f), ("halfWidth", 0.8f), ("lanes", 3), ("fan", 30f), ("travel", 0.06f));
                Set(GetOrAdd<LeapSkill>(go), ("minRange", 2f), ("maxRange", 7f), ("cooldown", 10f), ("castTime", 0.4f), ("damageMultiplier", 1.6f), ("sfx", Sfx.Explosion), ("minPhase", 1),
                    ("radius", 1.9f), ("height", 3.4f), ("hops", 3), ("color", new Color(1f, 0.8f, 0.3f)), ("shards", 8), ("shard", Fx("Orb")));
                break;

            case "KnightPurple": // Sao Hôm: biến mất, hiện sau lưng
                Knight(enemy, new Color(0.8f, 0.45f, 1f), rushes: 1);
                Set(GetOrAdd<BlinkSkill>(go), ("minRange", 0f), ("maxRange", 9f), ("cooldown", 6f), ("castTime", 0.3f), ("damageMultiplier", 1.3f), ("sfx", Sfx.SwordWave), ("repeats", 3), ("delay", 0.42f));
                Set(GetOrAdd<RingShotSkill>(go), ("minRange", 0f), ("maxRange", 9f), ("cooldown", 11f), ("castTime", 0.6f), ("damageMultiplier", 0.7f), ("sfx", Sfx.EnemyShoot), ("minPhase", 1),
                    ("projectile", Fx("Orb")), ("impact", Fx("HitRing")), ("count", 7), ("waves", 6), ("twist", 17f), ("interval", 0.22f), ("speed", 4.8f), ("range", 9f), ("color", new Color(0.8f, 0.45f, 1f)));
                break;

            case "KnightBlack": // Bóng Đêm: có đủ bài của ba người kia
                Knight(enemy, new Color(1f, 0.25f, 0.35f), rushes: 3);
                Set(GetOrAdd<SpinSkill>(go), ("minRange", 0f), ("maxRange", 6f), ("cooldown", 12f), ("castTime", 0.6f), ("damageMultiplier", 0.6f), ("sfx", Sfx.Whirlwind),
                    ("radius", 2f), ("seconds", 2.4f), ("speed", 4.8f), ("color", new Color(1f, 0.25f, 0.35f)));
                Set(GetOrAdd<BlinkSkill>(go), ("minRange", 0f), ("maxRange", 9f), ("cooldown", 9f), ("castTime", 0.3f), ("damageMultiplier", 1.3f), ("sfx", Sfx.SwordWave), ("minPhase", 1), ("repeats", 3),
                    ("delay", 0.4f), ("color", new Color(1f, 0.25f, 0.35f)));
                Set(GetOrAdd<LaneSkill>(go), ("minRange", 0f), ("maxRange", 9f), ("cooldown", 10f), ("castTime", 0.7f), ("damageMultiplier", 1.5f), ("sfx", Sfx.Explosion), ("minPhase", 1),
                    ("blast", Fx("FirePillar")), ("color", new Color(1f, 0.45f, 0.5f)), ("lift", 1.6f), ("length", 9f), ("lanes", 5), ("fan", 60f));
                Set(GetOrAdd<SummonSkill>(go), ("minRange", 0f), ("maxRange", 12f), ("cooldown", 20f), ("castTime", 0.7f), ("sfx", Sfx.Whirlwind), ("minPhase", 2),
                    ("minion", Load<GameObject>(EnemyDir + "Skeleton.prefab")), ("count", 2), ("maxAlive", 2), ("hpPortion", 0.04f), ("damagePortion", 0.4f), ("color", new Color(1f, 0.25f, 0.35f)));
                break;
        }
    }

    private static void Knight(NormalEnemy enemy, Color color, int rushes)
    {
        Stats(enemy, hp: 1000, damage: 50f, exp: 60, detect: 9f, reach: 1.7f, speed: 3.6f, death: "Puff");
        Set(enemy, ("attackCooldown", 1.3f), ("knockbackResistance", 0.75f), ("boss", true));
        var trail = color;
        trail.a = 0.6f;
        Set(GetOrAdd<ChargeSkill>(enemy.gameObject), ("minRange", 2f), ("maxRange", 7f), ("cooldown", 6f), ("castTime", 0.45f), ("damageMultiplier", 1.3f), ("sfx", Sfx.Dash),
            ("speed", 14f), ("distance", 5f), ("hitRadius", 1f), ("repeats", rushes), ("trail", trail), ("slashFx", Fx("SlashArc")));
    }

    private static void Stats(NormalEnemy enemy, int hp, float damage, int exp, float detect, float reach, float speed, string death, float keepDistance = 0f) =>
        Set(enemy, ("maxHealth", hp), ("attackDamage", damage), ("attackCooldown", 1.6f), ("exp", exp), ("coin", exp), ("detectionRange", detect),
            ("attackRange", reach), ("moveSpeed", speed), ("keepDistance", keepDistance), ("deathFx", death == null ? null : Fx(death)));

    private static void MakeEnemy(EnemySheet sheet)
    {
        string animDir = NewEnemyDir + "Animation/" + sheet.name + "/";
        Directory.CreateDirectory(animDir);
        AssetDatabase.Refresh();

        var sprites = Slice(NewEnemyDir + "Sprites/" + sheet.name + ".png", sheet.w, sheet.h, sheet.cols, sheet.cols * sheet.clips.Length, sheet.ppu, 1,
            new Vector2(sheet.pivotX, sheet.pivotY));

        string controllerPath = animDir + sheet.name + ".controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        var machine = controller.layers[0].stateMachine;
        for (int row = 0; row < sheet.clips.Length; row++)
        {
            var info = sheet.clips[row];
            bool loop = info.name == "idle" || info.name == "Walk";
            var clip = MakeClip(animDir + sheet.name + "_" + info.name + ".anim", sprites.Skip(row * sheet.cols).Take(info.count).ToArray(), info.fps, loop,
                info.name == "Attack" ? "EndAttack" : null);
            var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == info.name);
            if (state == null) state = machine.AddState(info.name);
            state.motion = clip;
            if (info.name == "idle") machine.defaultState = state;
        }
        EditorUtility.SetDirty(controller);

        // Dựng từ prefab Goblin để có sẵn thanh máu, layer và phần rơi đồ
        string path = NewEnemyDir + sheet.name + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null && !AssetDatabase.CopyAsset(EnemyDir + "Goblin.prefab", path))
            throw new Exception("Không tạo được " + path);
        var goblin = Load<GameObject>(EnemyDir + "Goblin.prefab").transform;

        using var scope = new PrefabUtility.EditPrefabContentsScope(path);
        var go = scope.prefabContentsRoot;
        go.name = sheet.name;
        go.transform.position = Vector3.zero;
        var body = go.GetComponent<SpriteRenderer>();
        // Đổi controller trước: Animator trả sprite về giá trị cũ khi bị đổi controller
        go.GetComponent<Animator>().runtimeAnimatorController = controller;
        body.sprite = sprites[0];
        body.sortingOrder = 4;
        var box = go.GetComponent<BoxCollider2D>();
        box.offset = new Vector2(sheet.bodyX, 0f);
        box.size = new Vector2(sheet.bodyW, sheet.bodyH);
        for (int i = 0; i < goblin.childCount && i < go.transform.childCount; i++)
        {
            var p = goblin.GetChild(i).localPosition;
            go.transform.GetChild(i).localPosition = new Vector3(p.x, p.y - 0.852f + sheet.bodyH / 2f + 0.3f, p.z);
        }
        ConfigureNewEnemy(go);
    }

    private static AnimationClip MakeClip(string path, Sprite[] frames, float fps, bool loop, string endEvent = null)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }
        clip.frameRate = fps;

        // Lặp lại frame cuối để nó được hiển thị đủ thời gian
        var keys = frames.Append(frames[^1]).Select((s, i) => new ObjectReferenceKeyframe { time = i / fps, value = s }).ToArray();
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
        AnimationUtility.SetAnimationEvents(clip, endEvent == null
            ? new AnimationEvent[0]
            : new[] { new AnimationEvent { time = (frames.Length - 0.5f) / fps, functionName = endEvent } });
        SetLoop(clip, loop);
        return clip;
    }

    private static void SetLoop(AnimationClip clip, bool loop)
    {
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
    }

    private static void EditPrefab(string name, Action<GameObject> edit)
    {
        using var scope = new PrefabUtility.EditPrefabContentsScope(EnemyDir + name + ".prefab");
        edit(scope.prefabContentsRoot);
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component =>
        go.TryGetComponent(out T component) ? component : go.AddComponent<T>();

    private static void Set(Component target, params (string field, object value)[] values)
    {
        var so = new SerializedObject(target);
        foreach (var (field, value) in values)
        {
            var p = so.FindProperty(field) ?? throw new Exception($"{target.GetType().Name} không có field {field}");
            switch (value)
            {
                case float f: p.floatValue = f; break;
                case int i: p.intValue = i; break;
                case bool b: p.boolValue = b; break;
                case Color c: p.colorValue = c; break;
                case string s: p.stringValue = s; break;
                case Vector2 v: p.vector2Value = v; break;
                case Rect r: p.rectValue = r; break;
                case string[] list:
                    p.arraySize = list.Length;
                    for (int k = 0; k < list.Length; k++) p.GetArrayElementAtIndex(k).stringValue = list[k];
                    break;
                case UnityEngine.Object[] list:
                    p.arraySize = list.Length;
                    for (int k = 0; k < list.Length; k++) p.GetArrayElementAtIndex(k).objectReferenceValue = list[k];
                    break;
                case UnityEngine.Object o: p.objectReferenceValue = o; break;
                case null: p.objectReferenceValue = null; break;
                default: throw new Exception($"Chưa hỗ trợ kiểu của {field}");
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
    }

    // ════════════════════════════════════════════════════════
    //  Scene GamePlay
    // ════════════════════════════════════════════════════════

    private static Scene OpenGamePlay()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path == GamePlayScene) return scene;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) throw new OperationCanceledException();
        return EditorSceneManager.OpenScene(GamePlayScene);
    }

    [MenuItem("Tools/Game Setup/3. Setup GamePlay Scene")]
    public static void SetupScene()
    {
        var scene = OpenGamePlay();

        var player = UnityEngine.Object.FindFirstObjectByType<PlayerStats>(FindObjectsInactive.Include).gameObject;
        Set(player.GetComponent<PlayerStats>(), ("levelUpFx", Fx("LevelUp")));

        // Nhân vật mới chạy hoạt ảnh bằng HeroAnimator, bỏ Animator cũ và vùng chém cũ
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(player);
        var oldSlash = player.transform.Find("Slash");
        if (oldSlash != null) UnityEngine.Object.DestroyImmediate(oldSlash.gameObject);
        if (player.TryGetComponent(out Animator oldAnimator)) UnityEngine.Object.DestroyImmediate(oldAnimator);
        GetOrAdd<PlayerGear>(player);
        GetOrAdd<BattleState>(player);
        GetOrAdd<HeroAnimator>(player);
        var body = player.GetComponent<SpriteRenderer>();
        body.sprite = HeroSprites("red")[0];
        body.sortingOrder = 5;
        SetupCamera();
        var skills = GetOrAdd<PlayerSkills>(player);
        Set(skills, ("whirlwind.icon", Load<Sprite>(ArtDir + "IconWhirlwind.png")), ("whirlwind.fx", Fx("Whirlwind")),
            ("dash.icon", Load<Sprite>(ArtDir + "IconDash.png")), ("dash.fx", Fx("Puff")),
            ("swordWave.icon", Load<Sprite>(ArtDir + "IconSwordWave.png")), ("swordWave.fx", Fx("SwordWave")),
            ("swordWaveCastFx", Fx("WaveCast")), ("hitFx", Fx("HitSpark")), ("ultimate.icon", Load<Sprite>(ArtDir + "IconUltimate.png")),
            ("whirlwind.damageMultiplier", 2.4f), ("dash.damageMultiplier", 1.6f), ("swordWave.damageMultiplier", 4.5f));

        AddRespawnPoints();
        AddSounds(UnityEngine.Object.FindFirstObjectByType<AudioManager>(FindObjectsInactive.Include));

        // Quái quest nào không phải prefab thì chưa có chiêu, gắn theo ID
        foreach (var enemy in UnityEngine.Object.FindObjectsByType<QuestEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Set(enemy, ("deathFx", Fx("Puff")));
            if (enemy.enemyID == "monster_quest2_1") AddCharge(enemy.gameObject);
            if (enemy.enemyID == "monster_quest3_1") { AddSlam(enemy.gameObject); Set(enemy, ("knockbackResistance", 0.7f)); }
            if (enemy.enemyID == "monster_quest4_1") { AddBossSkills(enemy.gameObject); Set(enemy, ("knockbackResistance", 1f)); }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[GameSetup] Đã cập nhật scene GamePlay.");
    }

    // Bloom chỉ bắt vào hiệu ứng sáng quá 1 (SpriteGlow), viền màn hình do ScreenMood điều khiển
    private static void SetupCamera()
    {
        string path = Root + "CombatVolume.asset";
        var profile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
        }
        T Effect<T>() where T : UnityEngine.Rendering.VolumeComponent
        {
            if (profile.TryGet(out T found)) return found;
            var added = profile.Add<T>(true);
            AssetDatabase.AddObjectToAsset(added, profile);
            return added;
        }
        var bloom = Effect<UnityEngine.Rendering.Universal.Bloom>();
        bloom.threshold.Override(1.05f);
        bloom.intensity.Override(0.9f);
        bloom.scatter.Override(0.55f);
        bloom.maxIterations.Override(4);
        bloom.highQualityFiltering.Override(false);
        var vignette = Effect<UnityEngine.Rendering.Universal.Vignette>();
        vignette.color.Override(Color.black);
        vignette.intensity.Override(0.22f);
        vignette.smoothness.Override(0.5f);
        EditorUtility.SetDirty(profile);

        var old = GameObject.Find("CombatVolume");
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        var volume = new GameObject("CombatVolume").AddComponent<UnityEngine.Rendering.Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
        volume.gameObject.AddComponent<ScreenMood>();

        var camera = UnityEngine.Object.FindFirstObjectByType<Unity.Cinemachine.CinemachineBrain>(FindObjectsInactive.Include);
        var data = camera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        EditorUtility.SetDirty(data);
        // Nhân vật được nội suy theo khung hình nên camera cũng phải chạy theo khung hình, không thì hình bị rung
        camera.UpdateMethod = Unity.Cinemachine.CinemachineBrain.UpdateMethods.LateUpdate;
        EditorUtility.SetDirty(camera);
    }

    // Hai điểm có sẵn đều ở phía tây, chết ở map mới sẽ bị đưa đi rất xa
    private static void AddRespawnPoints()
    {
        var folder = SceneFolder("Respawn", false);
        var so = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<RespawnManager>(FindObjectsInactive.Include));
        var points = so.FindProperty("respawnPoints");
        foreach (var (name, position) in new[] { ("Village", new Vector3(1.2f, 0.6f)), ("Meadow", new Vector3(16.9f, 26.6f)) })
        {
            if (folder.Find(name) != null) continue;
            var point = new GameObject(name).transform;
            point.SetParent(folder, false);
            point.position = position;
            points.arraySize++;
            points.GetArrayElementAtIndex(points.arraySize - 1).objectReferenceValue = point;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Thêm vào cuối mảng, đúng thứ tự hằng số trong Sfx. Không đổi chỗ các tiếng đã có.
    private static void AddSounds(AudioManager audio)
    {
        string[] names = { "hit", "whirlwind", "dash", "sword_wave", "enemy_shoot", "explosion", "player_hurt", "no_mana", "pickup", "coin", "upgrade", "equip", "unlock" };
        var so = new SerializedObject(audio);
        var clips = so.FindProperty("sfxClips");
        clips.arraySize = Mathf.Max(clips.arraySize, Sfx.Hit + names.Length);
        for (int i = 0; i < names.Length; i++)
            clips.GetArrayElementAtIndex(Sfx.Hit + i).objectReferenceValue = Load<AudioClip>(SfxDir + names[i] + ".wav");
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static RectTransform NewUI(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") }.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static UnityEngine.UI.Image AddImage(RectTransform rect, Sprite sprite, Color color)
    {
        var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI AddText(RectTransform rect, TMP_FontAsset font, string text, float size, Color color, TextAlignmentOptions align)
    {
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.fontStyle = FontStyles.Bold;
        label.color = color;
        label.alignment = align;
        label.raycastTarget = false;
        return label;
    }
}
