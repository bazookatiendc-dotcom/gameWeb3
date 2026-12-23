using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>Màn hình chờ (prefab trong Resources), ruy băng tên khu và các vùng khu vực của map mới.</summary>
public static partial class GameSetup
{
    private const string UIDir = Root + "UI/";

    [MenuItem("Tools/Game Setup/5. Loading Screen + Area Titles")]
    public static void BuildLoadingAndAreaUI()
    {
        var scene = OpenGamePlay();
        AssetDatabase.Refresh();
        var font = PixelFont();
        BuildLoadingPrefab(font);
        BuildAreaTitle(font);

        var zones = SceneFolder("Areas", true);
        foreach (var area in Load<GameData>(DataPath).areas) AddZone(zones, area.name, area.levels, area.bounds);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[GameSetup] Đã tạo màn hình chờ và tên khu.");
    }

    private static void AddZone(Transform parent, string areaName, string note, Rect area)
    {
        var go = new GameObject(areaName) { layer = LayerMask.NameToLayer("Ignore Raycast") };
        go.transform.SetParent(parent, false);
        go.transform.position = area.center;
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = area.size;
        var so = new SerializedObject(go.AddComponent<AreaZone>());
        so.FindProperty("areaName").stringValue = areaName;
        so.FindProperty("note").stringValue = note;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Font tĩnh có sẵn đủ chữ tiếng Việt, không phình to thêm mỗi lần chạy game
    private static TMP_FontAsset PixelFont()
    {
        string path = UIDir + "Font/VT323 SDF.asset";
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (font != null) return font;

        const string vietnamese = "àáảãạăằắẳẵặâầấẩẫậèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵđ";
        string characters = new string(Enumerable.Range(32, 95).Select(i => (char)i).ToArray()) + vietnamese + vietnamese.ToUpperInvariant() + "…–";
        font = TMP_FontAsset.CreateFontAsset(Load<Font>(UIDir + "Font/VT323-Regular.ttf"), 60, 6, GlyphRenderMode.SDFAA, 1024, 1024);
        if (!font.TryAddCharacters(characters, out string missing)) Debug.LogWarning("[GameSetup] Font thiếu chữ: " + missing);
        font.atlasPopulationMode = AtlasPopulationMode.Static;

        AssetDatabase.CreateAsset(font, path);
        font.material.name = "VT323 SDF Material";
        AssetDatabase.AddObjectToAsset(font.material, font);
        for (int i = 0; i < font.atlasTextures.Length; i++)
        {
            if (font.atlasTextures[i] == null) continue;
            font.atlasTextures[i].name = "VT323 SDF Atlas " + i;
            AssetDatabase.AddObjectToAsset(font.atlasTextures[i], font);
        }
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        return font;
    }

    // Mọi chữ có viền dùng chung một material, để không phải vẽ riêng từng chữ
    private static Material OutlineMaterial()
    {
        string path = UIDir + "Font/VT323 Outline.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = material == null;
        if (isNew) material = new Material(PixelFont().material) { name = "VT323 Outline" };
        material.EnableKeyword("OUTLINE_ON");
        material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.28f);
        material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.32f); // viền ăn vào nét chữ, nên phải làm nét dày thêm
        material.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(30, 20, 40, 255));
        if (isNew) AssetDatabase.CreateAsset(material, path);
        else EditorUtility.SetDirty(material);
        return material;
    }

    private static Texture2D ScrollTexture(string name)
    {
        string path = UIDir + "Sprites/" + name + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.SaveAndReimport();
        return Load<Texture2D>(path);
    }

    // tiled = lát kín được: ảnh lặp và mesh hình chữ nhật
    private static Sprite UISprite(string name, Vector4 border, bool tiled = false)
    {
        string path = UIDir + "Sprites/" + name + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        bool sliced = border != Vector4.zero || tiled;
        bool ready = importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single && importer.spriteBorder == border
                     && importer.filterMode == FilterMode.Point && (!sliced || settings.spriteMeshType == SpriteMeshType.FullRect)
                     && importer.wrapMode == (tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp);
        if (!ready)
        {
            ApplyPixelArt(importer, 100f, SpriteImportMode.Single);
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = sliced ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            importer.SetTextureSettings(settings);
            importer.spriteBorder = border;
            importer.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
        return Load<Sprite>(path);
    }

    private static RectTransform Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static void SlicedRibbon(UnityEngine.UI.Image image, float pixelScale)
    {
        image.type = UnityEngine.UI.Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1f / pixelScale;
    }

    private static void BuildLoadingPrefab(TMP_FontAsset font)
    {
        var root = new GameObject("LoadingScreen", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        try
        {
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var center = new Vector2(0.5f, 0.5f);
            var bottom = new Vector2(0.5f, 0f);
            var panel = Stretch(NewUI("Panel", root.transform, center, Vector2.zero, Vector2.zero), Vector2.zero, Vector2.one);
            AddImage(panel, null, new Color32(71, 171, 169, 255));

            // Ba lớp nền trôi khác tốc độ, 1 pixel gốc = 2.5 đơn vị
            const float zoom = 2.5f;
            UnityEngine.UI.RawImage Layer(string name, float y)
            {
                var texture = ScrollTexture(name);
                var rect = NewUI(name, panel, bottom, Vector2.zero, Vector2.zero);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = new Vector2(1f, 0f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.offsetMin = new Vector2(0f, y);
                rect.offsetMax = new Vector2(0f, y + texture.height * zoom);
                var image = rect.gameObject.AddComponent<UnityEngine.UI.RawImage>();
                image.texture = texture;
                image.raycastTarget = false;
                image.uvRect = new Rect(0f, 0f, 1920f / (texture.width * zoom), 1f);
                return image;
            }
            var clouds = Layer("LoadingClouds", 330f);
            var trees = Layer("LoadingTrees", 476f);
            var ground = Layer("LoadingGround", 0f);

            // Nhân vật chạy trước, hai con goblin đuổi theo sau
            // Khung hình hiệp sĩ có nhiều khoảng trống phía dưới nên phải đặt thấp hơn
            const float heroFeet = 52f, goblinFeet = 229f;
            var hero = Runner(panel, "Hero", HeroRun(), new Vector2(1130f, heroFeet), 3f);
            var tnt = Runner(panel, "TntGoblin", EnemyWalk("TntGoblin"), new Vector2(790f, goblinFeet), 2.5f);
            var barrel = Runner(panel, "BarrelGoblin", EnemyWalk("BarrelGoblin"), new Vector2(570f, goblinFeet), 2.5f);

            var ribbon = AddImage(NewUI("TitleRibbon", panel, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(900f, 160f)),
                UISprite("RibbonBlue", new Vector4(64, 0, 64, 0)), Color.white);
            SlicedRibbon(ribbon, 2.5f);
            var title = AddText(NewUI("Title", ribbon.transform, center, new Vector2(0f, 14f), new Vector2(700f, 90f)), font, "", 68, Color.white, TextAlignmentOptions.Center);

            var shade = NewUI("BottomShade", panel, bottom, Vector2.zero, Vector2.zero);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = new Vector2(1f, 0f);
            shade.offsetMin = Vector2.zero;
            shade.offsetMax = new Vector2(0f, 190f);
            AddImage(shade, null, new Color(0.08f, 0.06f, 0.14f, 0.82f));

            var frame = AddImage(NewUI("Bar", panel, bottom, new Vector2(0f, 132f), new Vector2(1100f, 60f)), UISprite("BarFrame", new Vector4(8, 8, 8, 8)), Color.white);
            SlicedRibbon(frame, 2f);
            var inside = Stretch(NewUI("Inside", frame.transform, center, Vector2.zero, Vector2.zero), Vector2.zero, Vector2.one);
            inside.offsetMin = new Vector2(16f, 16f);
            inside.offsetMax = new Vector2(-16f, -16f);
            var fill = Stretch(NewUI("Fill", inside, center, Vector2.zero, Vector2.zero), Vector2.zero, new Vector2(0f, 1f));
            AddImage(fill, UISprite("BarFill", Vector4.zero), Color.white);
            var percent = AddText(NewUI("Percent", panel, bottom, new Vector2(640f, 132f), new Vector2(160f, 60f)), font, "0%", 52, new Color32(242, 193, 78, 255), TextAlignmentOptions.Left);
            // Giấy phép OGA-BY của bộ slime bắt buộc ghi tên tác giả trong game
            var credit = AddText(NewUI("Credit", panel, bottom, new Vector2(0f, 14f), new Vector2(1700f, 34f)), font,
                "Slime art: CraftPix.net 2D Game Assets (OGA-BY 3.0, modified)", 26, new Color(1f, 1f, 1f, 0.6f), TextAlignmentOptions.Center);
            credit.raycastTarget = false;
            var tip = AddText(NewUI("Tip", panel, bottom, new Vector2(0f, 52f), new Vector2(1700f, 60f)), font, "", 46, Color.white, TextAlignmentOptions.Center);

            var materialPath = UIDir + "PixelWipe.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Load<Shader>(UIDir + "PixelWipe.shader"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            var wipe = AddImage(Stretch(NewUI("Wipe", root.transform, center, Vector2.zero, Vector2.zero), Vector2.zero, Vector2.one), null, new Color32(22, 16, 38, 255));
            wipe.material = material;
            wipe.raycastTarget = true; // chặn bấm nút khi đang chuyển cảnh
            var wipeText = AddText(NewUI("WipeText", root.transform, center, Vector2.zero, new Vector2(1600f, 140f)), font, "", 92, Color.white, TextAlignmentOptions.Center);

            var so = new SerializedObject(root.AddComponent<LoadingScreen>());
            so.FindProperty("canvas").objectReferenceValue = canvas;
            so.FindProperty("panel").objectReferenceValue = panel.gameObject;
            so.FindProperty("wipe").objectReferenceValue = wipe;
            so.FindProperty("wipeText").objectReferenceValue = wipeText;
            so.FindProperty("title").objectReferenceValue = title;
            so.FindProperty("percent").objectReferenceValue = percent;
            so.FindProperty("tip").objectReferenceValue = tip;
            so.FindProperty("barFill").objectReferenceValue = fill;

            var layers = so.FindProperty("layers");
            var speeds = new[] { (clouds, 0.004f), (trees, 0.04f), (ground, 0.16f) };
            layers.arraySize = speeds.Length;
            for (int i = 0; i < speeds.Length; i++)
            {
                layers.GetArrayElementAtIndex(i).FindPropertyRelative("image").objectReferenceValue = speeds[i].Item1;
                layers.GetArrayElementAtIndex(i).FindPropertyRelative("speed").floatValue = speeds[i].Item2;
            }
            var runners = so.FindProperty("runners");
            var cast = new[] { hero, tnt, barrel };
            runners.arraySize = cast.Length;
            for (int i = 0; i < cast.Length; i++)
            {
                var p = runners.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("image").objectReferenceValue = cast[i].image;
                p.FindPropertyRelative("fps").floatValue = 12f;
                var frames = p.FindPropertyRelative("frames");
                frames.arraySize = cast[i].frames.Length;
                for (int k = 0; k < cast[i].frames.Length; k++) frames.GetArrayElementAtIndex(k).objectReferenceValue = cast[i].frames[k];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Root + "Resources");
            PrefabUtility.SaveAsPrefabAsset(root, Root + "Resources/LoadingScreen.prefab");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static (UnityEngine.UI.Image image, Sprite[] frames) Runner(Transform parent, string name, Sprite[] frames, Vector2 feet, float zoom)
    {
        // Đặt theo pivot của sprite để các frame không bị giật
        var rect = NewUI(name, parent, Vector2.zero, feet, frames[0].rect.size * zoom);
        rect.pivot = new Vector2(0.5f, 0f);
        return (AddImage(rect, frames[0], Color.white), frames);
    }

    private static Sprite[] HeroRun()
    {
        var clip = Load<AnimationClip>("Assets/Animation/Player_Animatiion/Walk.anim");
        var binding = AnimationUtility.GetObjectReferenceCurveBindings(clip).First(b => b.type == typeof(SpriteRenderer));
        return AnimationUtility.GetObjectReferenceCurve(clip, binding).Select(k => (Sprite)k.value).Distinct().ToArray();
    }

    private static Sprite[] EnemyWalk(string name)
    {
        var sheet = ReadJson<EnemyManifest>(NewEnemyDir + "Sprites/enemies.json").items.First(s => s.name == name);
        int row = System.Array.FindIndex(sheet.clips, c => c.name == "Walk");
        return AssetDatabase.LoadAllAssetsAtPath(NewEnemyDir + "Sprites/" + name + ".png").OfType<Sprite>().OrderBy(s => s.name, System.StringComparer.Ordinal)
            .Skip(row * sheet.cols).Take(sheet.clips[row].count).ToArray();
    }

    private static void BuildAreaTitle(TMP_FontAsset font)
    {
        var folder = SceneFolder("UI", false);
        var old = folder.Find("AreaTitle");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var root = new GameObject("AreaTitle", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(CanvasGroup)) { layer = LayerMask.NameToLayer("UI") };
        root.transform.SetParent(folder, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1;
        var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var group = root.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = group.interactable = false;

        var ribbon = AddImage(NewUI("Ribbon", root.transform, new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(760f, 150f)),
            UISprite("RibbonRed", new Vector4(64, 0, 64, 0)), Color.white);
        SlicedRibbon(ribbon, 2.3f);
        var center = new Vector2(0.5f, 0.5f);
        var title = AddText(NewUI("Title", ribbon.transform, center, new Vector2(0f, 14f), new Vector2(560f, 90f)), font, "", 70, Color.white, TextAlignmentOptions.Center);
        title.textWrappingMode = TextWrappingModes.NoWrap; // tên khu dài thì chữ nhỏ lại, không xuống dòng
        title.enableAutoSizing = true;
        title.fontSizeMin = 40f;
        title.fontSizeMax = 70f;
        AddImage(NewUI("NoteShade", ribbon.transform, center, new Vector2(0f, -98f), new Vector2(360f, 52f)), null, new Color(0.08f, 0.06f, 0.14f, 0.7f));
        var note = AddText(NewUI("Note", ribbon.transform, center, new Vector2(0f, -98f), new Vector2(900f, 50f)), font, "", 42, Color.white, TextAlignmentOptions.Center);

        var so = new SerializedObject(root.AddComponent<AreaTitle>());
        so.FindProperty("group").objectReferenceValue = group;
        so.FindProperty("ribbon").objectReferenceValue = ribbon.rectTransform;
        so.FindProperty("title").objectReferenceValue = title;
        so.FindProperty("subtitle").objectReferenceValue = note;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
