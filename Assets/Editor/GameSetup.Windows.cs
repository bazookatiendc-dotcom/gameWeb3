using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Toàn bộ giao diện trong game: HUD, túi và trang bị, shop xu, chợ NFT, nhiệm vụ, bản đồ, cài đặt, hội thoại.</summary>
public static partial class GameSetup
{
    private static readonly Color Ink = new Color32(58, 40, 44, 255);
    private static readonly Color Soft = new Color32(122, 91, 74, 255);
    private static readonly Color Cream = new Color32(255, 241, 208, 255);
    private static readonly Color Gold = new Color32(255, 214, 110, 255);
    private static readonly Vector2 Center = new(0.5f, 0.5f), TopLeft = new(0f, 1f), TopRight = new(1f, 1f), Bottom = new(0.5f, 0f);

    private static TMP_FontAsset uiFont;

    [MenuItem("Tools/Game Setup/8. Windows + HUD")]
    public static void BuildWindows()
    {
        var scene = OpenGamePlay();
        AssetDatabase.Refresh();
        uiFont = PixelFont();
        TakeMapPicture();

        // Giữ lại những gì đang được nối ở UI cũ trước khi xóa
        var database = UnityEngine.Object.FindFirstObjectByType<ItemDatabase>(FindObjectsInactive.Include);
        var ui = SceneFolder("UI", true);
        var oldRoot = GameObject.Find("------UI--------------");
        if (oldRoot != null)
            foreach (var child in oldRoot.transform.Cast<Transform>().Where(c => c.name != "Loading").ToArray())
                UnityEngine.Object.DestroyImmediate(child.gameObject);

        var character = BuildCharacter(ui, database);
        var shop = BuildShop(ui);
        var market = BuildMarket(ui, database);
        var quests = BuildQuestLog(ui);
        var map = BuildWorldMap(ui);
        var settings = BuildSettings(ui);
        var growth = BuildGrowth(ui);
        BuildHud(ui, character, growth, shop, market, quests, map, settings);
        BuildDialogue(ui);
        BuildReward(ui);
        BuildToast(ui);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[GameSetup] Đã dựng giao diện.");
    }

    // ════════════════════════════════════════════════════════
    //  Mảnh ghép chung. Tọa độ tính từ góc trên trái của cha, y đi xuống.
    // ════════════════════════════════════════════════════════

    private static RectTransform At(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = NewUI(name, parent, TopLeft, new Vector2(x, -y), new Vector2(w, h));
        rect.pivot = TopLeft;
        return rect;
    }

    private static RectTransform Fill(Transform parent, string name, float margin = 0f)
    {
        var rect = Stretch(NewUI(name, parent, Center, Vector2.zero, Vector2.zero), Vector2.zero, Vector2.one);
        rect.offsetMin = Vector2.one * margin;
        rect.offsetMax = -Vector2.one * margin;
        return rect;
    }

    private static Image Box(RectTransform rect, string sprite, float border, float scale = 3f)
    {
        var image = AddImage(rect, UISprite(sprite, Vector4.one * border), Color.white);
        SlicedRibbon(image, scale);
        return image;
    }

    private static Image Icon(RectTransform rect, Sprite sprite)
    {
        var image = AddImage(rect, sprite, Color.white);
        image.preserveAspect = true;
        return image;
    }

    private static Sprite ItemIcon(string id) => Load<Sprite>(ItemDir + id + ".png");

    private static TextMeshProUGUI Label(RectTransform rect, string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
    {
        var label = AddText(rect, uiFont, text, size, color, align);
        label.fontStyle = FontStyles.Normal;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Truncate;
        return label;
    }

    private static Button MakeButton(RectTransform rect, string normal, string pressed, string hover, string off, Vector4 border, float scale)
    {
        var image = AddImage(rect, UISprite(normal, border), Color.white);
        SlicedRibbon(image, scale);
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.SpriteSwap;
        button.spriteState = new SpriteState
        {
            highlightedSprite = UISprite(hover, border), selectedSprite = null, pressedSprite = UISprite(pressed, border), disabledSprite = off == null ? null : UISprite(off, border)
        };
        button.navigation = new Navigation { mode = Navigation.Mode.None }; // phím mũi tên và Space là của nhân vật
        return button;
    }

    private static Button TextButton(RectTransform rect, string text, float size, out TextMeshProUGUI label, bool red = false)
    {
        string kind = red ? "BtnRed" : "BtnBlue";
        var button = MakeButton(rect, kind, kind + "Pressed", "BtnHover", "BtnOff", new Vector4(24, 0, 24, 0), rect.sizeDelta.y / 64f);
        label = Label(Fill(rect, "Text"), text, size, Ink, TextAlignmentOptions.Center);
        label.margin = new Vector4(10f, 0f, 10f, 10f);
        label.enableAutoSizing = true;
        label.fontSizeMin = 22f;
        label.fontSizeMax = size;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return button;
    }

    private static Button IconButton(RectTransform rect, Sprite icon, string key, bool red = false)
    {
        string kind = red ? "SqRed" : "SqBlue";
        var button = MakeButton(rect, kind, kind + "Pressed", "SqHover", null, Vector4.zero, 1f);
        button.image.type = Image.Type.Simple;
        var picture = Icon(Fill(rect, "Icon", rect.sizeDelta.x * 0.22f), icon);
        picture.rectTransform.anchoredPosition += new Vector2(0f, 4f);
        if (!string.IsNullOrEmpty(key))
        {
            var tag = AddImage(NewUI("KeyShade", rect, Bottom, new Vector2(0f, -8f), new Vector2(key.Length > 1 ? 50f : 32f, 28f)), null, new Color(0.12f, 0.08f, 0.16f, 0.85f));
            Label(Fill(tag.transform, "Key"), key, 26f, Cream, TextAlignmentOptions.Center);
        }
        return button;
    }

    private static void Click(Button button, UnityEngine.Events.UnityAction action) => UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, action);

    private static RectTransform NewCanvas(Transform parent, string name, int order, bool clickable)
    {
        var root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler)) { layer = LayerMask.NameToLayer("UI") };
        root.transform.SetParent(parent, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        if (clickable) root.AddComponent<GraphicRaycaster>();
        return (RectTransform)root.transform;
    }

    /// <summary>Cửa sổ có nền tối, khung gỗ, ruy băng tiêu đề và nút đóng. Trả về vùng giấy bên trong khung.</summary>
    private static (UIWindow window, RectTransform body) Window(Transform parent, string name, string title, KeyCode key, float width, float height, string ribbonColor = "RibbonRed", bool openOnEscape = false)
    {
        var root = NewCanvas(parent, name, 20, true);
        root.gameObject.AddComponent<CanvasGroup>();
        var window = root.gameObject.AddComponent<UIWindow>();
        var shade = AddImage(Fill(root, "Shade"), null, new Color(0.05f, 0.03f, 0.1f, 0.6f));
        shade.raycastTarget = true;

        var panel = NewUI("Panel", root, Center, new Vector2(0f, -22f), new Vector2(width, height));
        Box(panel, "Panel", 10f, 3.4f).raycastTarget = true;
        var ribbon = AddImage(NewUI("Ribbon", panel, new Vector2(0.5f, 1f), new Vector2(0f, 14f), new Vector2(620f, 128f)), UISprite(ribbonColor, new Vector4(64, 0, 64, 0)), Color.white);
        SlicedRibbon(ribbon, 2f);
        Label(NewUI("Title", ribbon.transform, Center, new Vector2(0f, 12f), new Vector2(480f, 70f)), title, 58f, Color.white, TextAlignmentOptions.Center);

        var close = IconButton(NewUI("Close", panel, TopRight, new Vector2(-18f, -14f), new Vector2(76f, 76f)), UISprite("IcoClose", Vector4.zero), "", true);
        Click(close, window.Close);

        Set(window, ("openOnEscape", openOnEscape), ("panel", panel));
        var so = new SerializedObject(window);
        so.FindProperty("key").intValue = (int)key;
        so.ApplyModifiedPropertiesWithoutUndo();
        return (window, Fill(panel, "Body", 44f));
    }

    private static ScrollRect Scroll(RectTransform area, out RectTransform content)
    {
        var view = Fill(area, "View", 14f);
        view.offsetMax = new Vector2(-34f, -14f);
        view.gameObject.AddComponent<RectMask2D>();
        var catcher = AddImage(view, null, new Color(0f, 0f, 0f, 0f)); // để kéo được ở chỗ trống
        catcher.raycastTarget = true;

        content = NewUI("Content", view, TopLeft, Vector2.zero, Vector2.zero);
        content.anchorMin = TopLeft;
        content.anchorMax = TopRight;
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var bar = NewUI("Bar", area, new Vector2(1f, 0.5f), Vector2.zero, Vector2.zero);
        bar.anchorMin = new Vector2(1f, 0f);
        bar.anchorMax = Vector2.one;
        bar.offsetMin = new Vector2(-28f, 14f);
        bar.offsetMax = new Vector2(-12f, -14f);
        AddImage(bar, null, new Color(0.23f, 0.15f, 0.17f, 0.35f)).raycastTarget = true;
        var handle = Fill(bar, "Handle");
        var grip = AddImage(handle, null, new Color32(139, 90, 60, 255));
        grip.raycastTarget = true;
        var scrollbar = bar.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = grip;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };

        var scroll = area.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = view;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return scroll;
    }

    private static GridLayoutGroup Grid(RectTransform content, float w, float h, float gap)
    {
        var grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(w, h);
        grid.spacing = Vector2.one * gap;
        grid.padding = new RectOffset(4, 4, 4, 4);
        return grid;
    }

    /// <summary>Ô vật phẩm. caption = cao phần chữ dưới ô, 0 nếu chỉ có hình.</summary>
    private static ItemCell Cell(Transform parent, string name, float size, float width = 0f, float caption = 0f, bool priced = false, Sprite placeholder = null)
    {
        if (width == 0f) width = size;
        var root = At(parent, name, 0f, 0f, width, size + caption);
        var cell = root.gameObject.AddComponent<ItemCell>();
        var button = root.gameObject.AddComponent<Button>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.transition = Selectable.Transition.ColorTint;
        var colors = ColorBlock.defaultColorBlock;
        colors.highlightedColor = new Color(1f, 0.94f, 0.72f);
        colors.disabledColor = Color.white;
        button.colors = colors;

        RectTransform holder = root;
        float top = 0f;
        if (caption > 0f && priced)
        {
            var card = Box(root, "Inset", 4f);
            card.raycastTarget = true;
            button.targetGraphic = card;
            top = 12f;
        }
        var slot = NewUI("Slot", holder, new Vector2(0.5f, 1f), new Vector2(0f, -top), new Vector2(size, size));
        slot.pivot = new Vector2(0.5f, 1f);
        var back = Box(slot, "Slot", 4f);
        if (button.targetGraphic == null)
        {
            back.raycastTarget = true;
            button.targetGraphic = back;
        }

        Image ghost = null;
        if (placeholder != null)
        {
            ghost = Icon(Fill(slot, "Placeholder", size * 0.2f), placeholder);
            ghost.color = new Color(0f, 0f, 0f, 0.35f);
        }
        var icon = Icon(Fill(slot, "Icon", size * 0.13f), null);
        var frame = Box(Fill(slot, "Frame"), "SlotFrame", 4f);
        var corner = Label(Fill(slot, "Corner", 6f), "", Mathf.Clamp(size * 0.3f, 22f, 32f), Color.white, TextAlignmentOptions.BottomRight);
        corner.fontSharedMaterial = OutlineMaterial();
        var worn = Icon(NewUI("Worn", slot, TopLeft, new Vector2(16f, -16f), new Vector2(34f, 28f)), UISprite("Tick", Vector4.zero)).gameObject;
        var selection = Box(Fill(root, "Selection", -5f), "SlotFrame", 4f, 3.4f);
        selection.color = Gold;

        TextMeshProUGUI label = null, price = null;
        if (caption > 0f)
        {
            float priceHeight = priced ? 34f : 0f;
            label = Label(At(root, "Label", 6f, top + size + 4f, width - 12f, caption - top - priceHeight - 6f), "", priced ? 30f : 26f, Ink, TextAlignmentOptions.Top);
            label.lineSpacing = -22f;
            if (priced) price = Label(At(root, "Price", 6f, size + caption - priceHeight - 8f, width - 12f, priceHeight), "", 32f, Ink, TextAlignmentOptions.Center);
        }

        Set(cell, ("button", button), ("icon", icon), ("frame", frame), ("placeholder", ghost), ("corner", corner), ("label", label), ("price", price),
            ("wornMark", worn), ("selection", selection.gameObject));
        worn.SetActive(false);
        selection.gameObject.SetActive(false);
        return cell;
    }

    private static void Place(Component target, float x, float y) => ((RectTransform)target.transform).anchoredPosition = new Vector2(x, -y);

    private static ItemDetails Details(RectTransform area)
    {
        float w = area.sizeDelta.x;
        var details = area.gameObject.AddComponent<ItemDetails>();
        var empty = Label(At(area, "Empty", 24f, 60f, w - 48f, 160f), "", 34f, Soft, TextAlignmentOptions.Top);
        var content = Fill(area, "Content");
        var cell = Cell(content, "Item", 104f);
        Place(cell, 22f, 22f);
        var title = Label(At(content, "Title", 142f, 20f, w - 160f, 76f), "", 40f, Ink);
        title.lineSpacing = -25f;
        title.enableAutoSizing = true;
        title.fontSizeMin = 28f;
        title.fontSizeMax = 40f;
        var type = Label(At(content, "Type", 142f, 92f, w - 160f, 60f), "", 30f, Soft);
        type.textWrappingMode = TextWrappingModes.NoWrap;
        type.enableAutoSizing = true;
        type.fontSizeMin = 20f;
        type.fontSizeMax = 30f;
        var stats = Label(At(content, "Stats", 24f, 156f, w - 48f, 214f), "", 32f, Ink);
        stats.lineSpacing = -14f;
        Set(details, ("content", content.gameObject), ("cell", cell), ("title", title), ("type", type), ("stats", stats), ("empty", empty));
        return details;
    }

    // ════════════════════════════════════════════════════════
    //  Nhân vật: trang bị, túi, cường hóa, NFT, trang phục
    // ════════════════════════════════════════════════════════

    private static UIWindow BuildCharacter(Transform ui, ItemDatabase database)
    {
        var (window, body) = Window(ui, "CharacterWindow", "Nhân vật", KeyCode.B, 1640f, 900f);

        // Cột trái: nhân vật và bảy ô đồ
        var left = At(body, "Hero", 0f, 44f, 440f, 768f);
        Box(left, "Inset", 4f);
        string[] shapes = { "iron_sword", "iron_shield", "leather", "iron_helm", "leather_boots", "silver_ring", "blue_necklace" }; // theo GearKind
        var spots = new[] { new Vector2(324, 22), new Vector2(324, 126), new Vector2(20, 126), new Vector2(20, 22), new Vector2(20, 230), new Vector2(324, 230), new Vector2(324, 334) };
        var slots = new ItemCell[shapes.Length];
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i] = Cell(left, "Slot " + (GearKind)i, 96f, placeholder: ItemIcon(shapes[i]));
            Place(slots[i], spots[i].x, spots[i].y);
        }
        Icon(At(left, "Shadow", 150f, 268f, 140f, 60f), UISprite("Shadow", Vector4.zero)).preserveAspect = false;
        var hero = Icon(At(left, "HeroImage", 220f, 195f, 195f, 225f), Load<GameData>(DataPath).skins[0].sprites[0]);
        hero.transform.SetSiblingIndex(1);
        var plate = Box(At(left, "LevelPlate", 130f, 352f, 180f, 58f), "Plate", 4f);
        var level = Label(Fill(plate.transform, "Level"), "Cấp 1", 38f, Cream, TextAlignmentOptions.Center);
        var names = Label(At(left, "StatNames", 34f, 456f, 170f, 290f), "", 38f, Soft);
        var values = Label(At(left, "StatValues", 196f, 456f, 220f, 290f), "", 38f, Ink, TextAlignmentOptions.TopRight);

        // Cột giữa: các tab và túi
        string[] tabNames = { "Trang bị", "Thuốc", "Nguyên liệu", "Giáp NFT", "Trang phục" };
        var tabs = new Button[tabNames.Length];
        var tabBorder = new Vector4(5, 5, 5, 5);
        for (int i = 0; i < tabs.Length; i++)
        {
            var rect = At(body, "Tab " + tabNames[i], 462f + i * 218f, 44f, 212f, 68f);
            var image = AddImage(rect, UISprite("TabOff", tabBorder), Color.white);
            SlicedRibbon(image, 3f);
            image.raycastTarget = true;
            tabs[i] = rect.gameObject.AddComponent<Button>();
            tabs[i].targetGraphic = image;
            tabs[i].navigation = new Navigation { mode = Navigation.Mode.None };
            var text = Label(Fill(rect, "Text"), tabNames[i], 36f, Cream, TextAlignmentOptions.Center);
            text.gameObject.AddComponent<TabLabel>();
        }

        var bag = At(body, "Bag", 462f, 108f, 610f, 704f);
        Box(bag, "Inset", 4f);
        Scroll(bag, out var bagContent);
        Grid(bagContent, 100f, 100f, 9f);
        var bagCell = Cell(bagContent, "Cell", 100f);
        var empty = Label(At(bag, "Empty", 60f, 220f, 490f, 200f), "", 36f, Soft, TextAlignmentOptions.Center);

        var nft = At(body, "NftView", 462f, 108f, 1090f, 704f);
        Box(nft, "Inset", 4f);
        Scroll(nft, out var nftContent);
        Grid(nftContent, 336f, 214f, 10f);
        var nftMessage = Label(At(nft, "Message", 150f, 240f, 790f, 200f), "", 38f, Soft, TextAlignmentOptions.Center);

        // Cột phải: chi tiết, nút bấm và cường hóa
        var right = At(body, "Details", 1086f, 108f, 466f, 704f);
        Box(right, "Inset", 4f);
        var details = Details(right);
        var primary = TextButton(At(right, "Primary", 20f, 330f, 138f, 62f), "Mặc", 22f, out var primaryText);
        var reforge = TextButton(At(right, "Reforge", 164f, 330f, 138f, 62f), "Khắc", 22f, out var reforgeText);
        var sell = TextButton(At(right, "Sell", 308f, 330f, 138f, 62f), "Bán", 22f, out var sellText, true);

        var box = At(right, "Upgrade", 16f, 400f, 434f, 294f);
        Box(box, "Plate", 4f);
        var upgradeText = Label(At(box, "UpgradeText", 18f, 12f, 400f, 38f), "", 28f, Cream, TextAlignmentOptions.Center);
        upgradeText.enableAutoSizing = true;
        upgradeText.fontSizeMin = 20f;
        upgradeText.fontSizeMax = 30f;
        upgradeText.textWrappingMode = TextWrappingModes.NoWrap;
        var needs = new ItemCell[2];
        for (int i = 0; i < needs.Length; i++)
        {
            needs[i] = Cell(box, "Need " + i, 84f, 84f);
            Place(needs[i], 24f + i * 200f, 84f);
            var caption = Label(At(needs[i].transform, "Name", 92f, 12f, 112f, 72f), "", 25f, Cream);
            caption.lineSpacing = -24f;
            Set(needs[i], ("label", caption));
        }
        var wear = Gauge(box, "Durability", 24f, 48f, 386f, 32f, new Color32(120, 190, 230, 255), out var wearTrail, out var wearText, 24f);
        UnityEngine.Object.DestroyImmediate(wearTrail.gameObject);
        var stone = TextButton(At(box, "Stone", 24f, 174f, 190f, 50f), "", 25f, out var stoneText, true);
        var charm = TextButton(At(box, "Charm", 220f, 174f, 190f, 50f), "", 25f, out var charmText, true);
        var upgrade = TextButton(At(box, "UpgradeButton", 24f, 228f, 256f, 58f), "Cường hóa", 29f, out var upgradeButtonText);
        var repair = TextButton(At(box, "Repair", 286f, 228f, 124f, 58f), "Sửa", 25f, out var repairText, true);
        var verdict = Outlined(Label(NewUI("Verdict", right, Center, new Vector2(0f, -140f), new Vector2(460f, 120f)), "", 64f, Color.white, TextAlignmentOptions.Center));
        verdict.gameObject.SetActive(false);

        var screen = window.gameObject.AddComponent<CharacterWindow>();
        Set(screen, ("slots", slots), ("hero", hero), ("levelText", level), ("statNames", names), ("statValues", values), ("tabs", tabs),
            ("tabOn", UISprite("TabOn", tabBorder)), ("tabOff", UISprite("TabOff", tabBorder)), ("bagView", bag.gameObject), ("bagCell", bagCell), ("emptyText", empty),
            ("nftView", nft.gameObject), ("detailsPanel", right.gameObject), ("details", details), ("primary", primary), ("primaryText", primaryText), ("sell", sell), ("sellText", sellText), ("reforge", reforge), ("reforgeText", reforgeText),
            ("upgradeBox", box.gameObject), ("upgradeText", upgradeText), ("upgradeMaterials", needs), ("upgrade", upgrade), ("upgradeButtonText", upgradeButtonText),
            ("durabilityFill", wear), ("durabilityText", wearText), ("stone", stone), ("stoneText", stoneText), ("charm", charm), ("charmText", charmText),
            ("repair", repair), ("repairText", repairText), ("verdict", verdict));

        var inventory = window.gameObject.AddComponent<InventoryManager>();
        Set(inventory, ("slotPrefab", BuildInventorySlot()), ("contentParent", nftContent), ("database", database), ("message", nftMessage));
        nft.gameObject.SetActive(false);
        return window;
    }

    private static GameObject SavePrefab(RectTransform root, string name)
    {
        try
        {
            Directory.CreateDirectory(UIDir + "Prefabs");
            return PrefabUtility.SaveAsPrefabAsset(root.gameObject, UIDir + "Prefabs/" + name + ".prefab");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root.gameObject);
        }
    }

    private static (RectTransform root, Image icon, TextMeshProUGUI name, TextMeshProUGUI stats) NftCard(string name, float w, float h)
    {
        var root = NewUI(name, null, TopLeft, Vector2.zero, new Vector2(w, h));
        Box(root, "Plate", 4f);
        var slot = At(root, "Slot", 14f, 14f, 100f, 100f);
        Box(slot, "Slot", 4f);
        var icon = Icon(Fill(slot, "Icon", 12f), null);
        var frame = Box(Fill(slot, "Frame"), "SlotFrame", 4f);
        frame.color = GearRules.RarityColor(4);
        var title = Label(At(root, "Name", 124f, 12f, w - 134f, 36f), "", 32f, Gold);
        var stats = Label(At(root, "Stats", 124f, 46f, w - 134f, 76f), "", 24f, Cream);
        stats.lineSpacing = -14f;
        return (root, icon, title, stats);
    }

    private static GameObject BuildInventorySlot()
    {
        var (root, icon, title, stats) = NftCard("InventorySlot", 336f, 214f);
        var worn = Box(Fill(root, "WornFrame", -3f), "SlotFrame", 4f, 3.4f);
        worn.color = Gold;
        worn.enabled = false;
        var equip = TextButton(At(root, "Equip", 12f, 134f, 150f, 64f), "Mặc", 32f, out var equipText);
        var sell = TextButton(At(root, "Mint", 170f, 134f, 154f, 64f), "Mint NFT", 30f, out var sellText, true);
        Set(root.gameObject.AddComponent<InventorySlotUI>(), ("iconImage", icon), ("frameImage", worn), ("actionButton", sell), ("btnEquid", equip),
            ("buttonText", sellText), ("equipText", equipText), ("nameText", title), ("statsText", stats));
        return SavePrefab(root, "InventorySlot");
    }

    private static GameObject BuildShopSlot()
    {
        var (root, icon, title, stats) = NftCard("ShopSlot", 356f, 214f);
        var price = Label(At(root, "Price", 16f, 134f, 170f, 60f), "", 34f, Gold, TextAlignmentOptions.Left);
        var buy = TextButton(At(root, "Buy", 190f, 134f, 154f, 64f), "Mua", 32f, out var buyText);
        Set(root.gameObject.AddComponent<ShopSlotUI>(), ("iconImage", icon), ("priceText", price), ("buttonText", buyText), ("nameText", title), ("statsText", stats), ("actionButton", buy));
        return SavePrefab(root, "ShopSlot");
    }

    // ════════════════════════════════════════════════════════
    //  Shop xu và chợ NFT
    // ════════════════════════════════════════════════════════

    private static UIWindow BuildShop(Transform ui)
    {
        var (window, body) = Window(ui, "ShopWindow", "Cửa hàng", KeyCode.N, 1560f, 900f, "RibbonYellow");

        string[] icons = { "iron_sword", "iron_shield", "steel", "iron_helm", "leather_boots", "silver_ring", "blue_necklace", "potion_hp", "mat_iron" };
        var items = Load<GameData>(DataPath).items;
        var categories = new Button[icons.Length];
        var border = new Vector4(5, 5, 5, 5);
        for (int i = 0; i < categories.Length; i++)
        {
            var kind = (GearKind)i;
            var rect = At(body, "Category " + kind, 0f, 44f + i * 85f, 250f, 80f);
            var image = AddImage(rect, UISprite("Plate", border), Color.white);
            SlicedRibbon(image, 3f);
            image.raycastTarget = true;
            categories[i] = rect.gameObject.AddComponent<Button>();
            categories[i].targetGraphic = image;
            categories[i].navigation = new Navigation { mode = Navigation.Mode.None };
            Icon(At(rect, "Icon", 14f, 12f, 54f, 54f), items.First(item => item.kind == kind && item.level >= (kind <= GearKind.Necklace ? 3 : 0)).icon);
            Label(At(rect, "Text", 78f, 0f, 164f, 78f), GearRules.KindName(kind), 34f, Cream, TextAlignmentOptions.Left).gameObject.AddComponent<TabLabel>();
        }

        var coins = Box(At(body, "Coins", 1204f, 40f, 268f, 62f), "Dark", 5f);
        Icon(At(coins.transform, "Coin", 14f, 10f, 42f, 42f), ItemIcon("ui_coin"));
        var coinText = Label(At(coins.transform, "Text", 64f, 0f, 190f, 60f), "0", 42f, Gold, TextAlignmentOptions.Left);
        var hint = Label(At(body, "Hint", 270f, 44f, 900f, 56f), "", 32f, Soft, TextAlignmentOptions.Left);

        var area = At(body, "Goods", 264f, 108f, 720f, 700f);
        Box(area, "Inset", 4f).color = new Color(0.93f, 0.88f, 0.8f);
        var scroll = Scroll(area, out var content);
        Grid(content, 212f, 206f, 10f);
        var card = Cell(content, "Card", 92f, 212f, 114f, true);

        var right = At(body, "Details", 998f, 108f, 474f, 700f);
        Box(right, "Inset", 4f);
        var details = Details(right);
        var buy = TextButton(At(right, "Buy", 32f, 510f, 410f, 78f), "Mua", 38f, out var buyText);
        var many = TextButton(At(right, "BuyMany", 32f, 596f, 410f, 78f), "Mua 5", 38f, out var manyText);

        Set(window.gameObject.AddComponent<ShopWindow>(), ("categories", categories), ("categoryOn", UISprite("TabOn", border)), ("categoryOff", UISprite("Plate", border)),
            ("card", card), ("scroll", scroll), ("coinText", coinText), ("hint", hint), ("details", details), ("buy", buy), ("buyText", buyText), ("buyMany", many), ("buyManyText", manyText));
        return window;
    }

    private static UIWindow BuildMarket(Transform ui, ItemDatabase database)
    {
        var (window, body) = Window(ui, "MarketWindow", "Chợ NFT", KeyCode.M, 1240f, 860f, "RibbonBlue");
        Label(At(body, "Hint", 6f, 46f, 1130f, 44f), "Giáp người chơi khác bán, trả bằng ETH thử nghiệm (Sepolia). Đồ mua bằng xu ở phím N.", 28f, Soft, TextAlignmentOptions.Left);
        var area = At(body, "Goods", 0f, 98f, 1152f, 672f);
        Box(area, "Inset", 4f);
        Scroll(area, out var content);
        Grid(content, 356f, 214f, 10f);
        var message = Label(At(area, "Message", 150f, 240f, 850f, 160f), "", 38f, Soft, TextAlignmentOptions.Center);
        Set(window.gameObject.AddComponent<MarketplaceManager>(), ("shopSlotPrefab", BuildShopSlot()), ("shopContentParent", content), ("database", database), ("message", message));
        return window;
    }

    // ════════════════════════════════════════════════════════
    //  Nhiệm vụ
    // ════════════════════════════════════════════════════════

    private static UIWindow BuildQuestLog(Transform ui)
    {
        var (window, body) = Window(ui, "QuestWindow", "Nhiệm vụ", KeyCode.J, 1440f, 880f);

        var list = At(body, "Chapters", 0f, 50f, 430f, 742f);
        var column = list.gameObject.AddComponent<VerticalLayoutGroup>();
        column.spacing = 8f;
        column.childControlHeight = column.childForceExpandHeight = false;
        column.childControlWidth = column.childForceExpandWidth = true;
        var border = new Vector4(5, 5, 5, 5);
        var row = At(list, "Row", 0f, 0f, 430f, 84f);
        var image = AddImage(row, UISprite("Plate", border), Color.white);
        SlicedRibbon(image, 3f);
        image.raycastTarget = true;
        var rowButton = row.gameObject.AddComponent<Button>();
        rowButton.targetGraphic = image;
        rowButton.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = ColorBlock.defaultColorBlock;
        colors.disabledColor = new Color(0.72f, 0.68f, 0.72f, 1f);
        rowButton.colors = colors;
        var rowText = Label(Fill(row, "Text"), "", 34f, Cream, TextAlignmentOptions.Left);
        rowText.margin = new Vector4(22f, 0f, 12f, 4f);

        var page = At(body, "Page", 446f, 50f, 906f, 742f);
        Box(page, "Inset", 4f);
        var title = Label(At(page, "Title", 30f, 22f, 600f, 58f), "", 50f, Ink);
        var state = Label(At(page, "State", 620f, 30f, 256f, 46f), "", 34f, Ink, TextAlignmentOptions.TopRight);
        AddImage(At(page, "Line", 30f, 84f, 846f, 4f), null, new Color32(170, 130, 84, 255));
        var story = Label(At(page, "Story", 30f, 98f, 846f, 152f), "", 33f, Soft);
        story.lineSpacing = -10f;
        Label(At(page, "GoalTitle", 30f, 256f, 400f, 44f), "Mục tiêu", 38f, new Color32(168, 84, 32, 255));
        var goals = Label(At(page, "Goals", 30f, 300f, 846f, 222f), "", 34f, Ink);
        AddImage(At(page, "Line2", 30f, 528f, 846f, 4f), null, new Color32(170, 130, 84, 255));
        Label(At(page, "RewardTitle", 30f, 538f, 400f, 44f), "Phần thưởng", 38f, new Color32(168, 84, 32, 255));
        var rewards = Label(At(page, "Rewards", 30f, 582f, 450f, 150f), "", 33f, Ink);
        var items = At(page, "Items", 484f, 596f, 396f, 80f);
        var line = items.gameObject.AddComponent<HorizontalLayoutGroup>();
        line.spacing = 8f;
        line.childAlignment = TextAnchor.UpperRight;
        line.childControlWidth = line.childControlHeight = line.childForceExpandWidth = line.childForceExpandHeight = false;
        var cell = Cell(items, "Reward", 72f);

        Set(window.gameObject.AddComponent<QuestUI>(), ("row", rowButton), ("rowOn", UISprite("TabOn", border)), ("rowOff", UISprite("Plate", border)), ("title", title), ("state", state),
            ("story", story), ("objectives", goals), ("rewards", rewards), ("rewardCell", cell));
        return window;
    }

    // ════════════════════════════════════════════════════════
    //  Bản đồ thế giới
    // ════════════════════════════════════════════════════════

    private const string MapPicture = UIDir + "WorldMap.png";

    // Chụp map không có quái, NPC và nhân vật, làm hình nền cho bản đồ thế giới
    private static void TakeMapPicture()
    {
        var hidden = UnityEngine.Object.FindObjectsByType<BaseEnemy>(FindObjectsSortMode.None).Cast<Component>()
            .Concat(UnityEngine.Object.FindObjectsByType<NPC>(FindObjectsSortMode.None)).Concat(UnityEngine.Object.FindObjectsByType<Merchant>(FindObjectsSortMode.None))
            .Concat(UnityEngine.Object.FindObjectsByType<PlayerStats>(FindObjectsSortMode.None)).Concat(UnityEngine.Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None))
            .Concat(UnityEngine.Object.FindObjectsByType<MapGate>(FindObjectsSortMode.None))
            .SelectMany(c => c.GetComponentsInChildren<Renderer>()).Where(r => r.enabled).Distinct().ToArray();
        foreach (var renderer in hidden) renderer.enabled = false;

        const float zoom = 7f;
        int w = Mathf.RoundToInt(World.width * zoom), h = Mathf.RoundToInt(World.height * zoom);
        var go = new GameObject("MapCamera") { hideFlags = HideFlags.HideAndDontSave };
        var target = new RenderTexture(w * 2, h * 2, 24);
        var small = new RenderTexture(w, h, 0);
        try
        {
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = World.height / 2f;
            camera.aspect = World.width / World.height;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(71, 171, 169, 255);
            camera.transform.position = new Vector3(World.center.x, World.center.y, -50f);
            camera.targetTexture = target;
            camera.Render();
            Graphics.Blit(target, small); // chụp gấp đôi rồi thu nhỏ cho cây cối đỡ răng cưa
            RenderTexture.active = small;
            var picture = new Texture2D(w, h, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            File.WriteAllBytes(MapPicture, picture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(picture);
        }
        finally
        {
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(go);
            target.Release();
            small.Release();
            foreach (var renderer in hidden) renderer.enabled = true;
        }
        AssetDatabase.ImportAsset(MapPicture);
        var importer = (TextureImporter)AssetImporter.GetAtPath(MapPicture);
        ApplyPixelArt(importer, 100f, SpriteImportMode.Single);
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
    }

    private static UIWindow BuildGrowth(Transform ui)
    {
        var (window, body) = Window(ui, "GrowthWindow", "Kỵ sĩ", KeyCode.K, 1440f, 860f);
        var screen = window.gameObject.AddComponent<GrowthWindow>();
        var brown = new Color32(168, 84, 32, 255);

        var left = At(body, "Talents", 0f, 50f, 690f, 722f);
        Box(left, "Inset", 4f);
        Label(At(left, "Header", 28f, 16f, 300f, 50f), "Thiên phú", 44f, brown);
        var points = Label(At(left, "Points", 300f, 20f, 362f, 46f), "", 34f, Ink, TextAlignmentOptions.TopRight);
        Set(screen, ("talents.Array.size", Talents.Count), ("points", points));
        for (int i = 0; i < Talents.Count; i++)
        {
            var row = At(left, "Talent " + i, 20f, 72f + i * 94f, 650f, 86f);
            Box(row, "Plate", 4f);
            var name = Label(At(row, "Name", 18f, 6f, 300f, 40f), "", 34f, Gold);
            var note = Label(At(row, "Note", 18f, 46f, 420f, 34f), "", 24f, Cream);
            var fill = Gauge(row, "Level", 320f, 14f, 238f, 28f, new Color32(255, 168, 58, 255), out var trail, out var text, 20f);
            UnityEngine.Object.DestroyImmediate(trail.gameObject);
            UnityEngine.Object.DestroyImmediate(text.gameObject);
            var add = TextButton(At(row, "Add", 570f, 12f, 66f, 62f), "+", 44f, out _);
            string p = $"talents.Array.data[{i}].";
            Set(screen, (p + "name", name), (p + "note", note), (p + "fill", fill), (p + "add", add));
        }
        var reset = TextButton(At(left, "Reset", 190f, 644f, 310f, 62f), "Chia lại", 30f, out var resetText, true);

        var right = At(body, "Bounties", 706f, 50f, 646f, 722f);
        Box(right, "Inset", 4f);
        Label(At(right, "Header", 28f, 16f, 300f, 50f), "Truy nã", 44f, brown);
        var done = Label(At(right, "Done", 250f, 22f, 368f, 44f), "", 28f, Soft, TextAlignmentOptions.TopRight);
        Set(screen, ("reset", reset), ("resetText", resetText), ("doneText", done), ("bounties.Array.size", Bounties.Slots));
        for (int i = 0; i < Bounties.Slots; i++)
        {
            var card = At(right, "Bounty " + i, 20f, 72f + i * 212f, 606f, 202f);
            Box(card, "Plate", 4f);
            var title = Label(At(card, "Title", 22f, 12f, 562f, 46f), "", 36f, Gold);
            var fill = Gauge(card, "Progress", 22f, 60f, 562f, 36f, new Color32(214, 84, 70, 255), out var trail, out var count, 24f);
            UnityEngine.Object.DestroyImmediate(trail.gameObject);
            var item = Cell(card, "Item", 84f);
            Place(item, 22f, 106f);
            var reward = Label(At(card, "Reward", 120f, 126f, 200f, 46f), "", 34f, Cream);
            var action = TextButton(At(card, "Action", 336f, 118f, 248f, 64f), "Nhận", 30f, out var actionText);
            string p = $"bounties.Array.data[{i}].";
            Set(screen, (p + "title", title), (p + "fill", fill), (p + "count", count), (p + "reward", reward), (p + "item", item), (p + "action", action), (p + "actionText", actionText));
        }
        return window;
    }

    private static UIWindow BuildWorldMap(Transform ui)
    {
        var (window, body) = Window(ui, "MapWindow", "Bản đồ", KeyCode.T, 1720f, 930f, "RibbonBlue");

        const float mapHeight = 792f, mapWidth = mapHeight * 164f / 118f;
        var frame = Box(At(body, "Frame", 0f, 48f, mapWidth + 16f, mapHeight + 8f), "Dark", 5f);
        var map = AddImage(At(frame.transform, "Map", 8f, 4f, mapWidth, mapHeight), Load<Sprite>(MapPicture), Color.white);
        map.gameObject.AddComponent<RectMask2D>();

        // Ô mẫu cho mỗi khu
        var pin = NewUI("Pin", map.transform, Center, Vector2.zero, new Vector2(200f, 140f));
        var shade = AddImage(pin, null, new Color(0f, 0f, 0f, 0f));
        shade.raycastTarget = true;
        var pinButton = pin.gameObject.AddComponent<Button>();
        pinButton.targetGraphic = null;
        pinButton.transition = Selectable.Transition.None;
        pinButton.navigation = new Navigation { mode = Navigation.Mode.None };
        var outline = Box(Fill(pin, "Outline"), "SlotFrame", 4f, 2f);
        outline.color = Gold;
        var locked = Icon(NewUI("Lock", pin, Center, new Vector2(0f, 14f), new Vector2(36f, 46f)), UISprite("Lock", Vector4.zero));
        var name = Label(NewUI("Name", pin, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(320f, 40f)), "", 32f, Color.white, TextAlignmentOptions.Center);
        name.fontSharedMaterial = OutlineMaterial();
        name.overflowMode = TextOverflowModes.Overflow;
        name.textWrappingMode = TextWrappingModes.NoWrap;
        var mapPin = pin.gameObject.AddComponent<MapPin>();
        Set(mapPin, ("button", pinButton), ("shade", shade), ("outline", outline), ("lockIcon", locked.gameObject), ("label", name));

        var mark = Icon(NewUI("You", map.transform, Center, Vector2.zero, new Vector2(40f, 55f)), UISprite("PinRed", Vector4.zero));
        mark.rectTransform.pivot = new Vector2(0.5f, 0f);

        float x = mapWidth + 32f, width = 1632f - x;
        var right = At(body, "Info", x, 48f, width, mapHeight + 8f);
        Box(right, "Inset", 4f);
        var title = Label(At(right, "Title", 26f, 22f, width - 52f, 96f), "", 46f, Ink);
        title.lineSpacing = -25f;
        var levels = Label(At(right, "Levels", 26f, 118f, width - 52f, 44f), "", 36f, new Color32(168, 84, 32, 255));
        var purpose = Label(At(right, "Purpose", 26f, 168f, width - 52f, 250f), "", 32f, Ink);
        purpose.lineSpacing = -10f;
        var dropTitle = Label(At(right, "DropTitle", 26f, 426f, width - 52f, 40f), "", 34f, Soft);
        var drops = At(right, "Drops", 26f, 470f, width - 52f, 200f);
        Grid(drops, (width - 80f) / 3f, 178f, 8f);
        var drop = Cell(drops, "Drop", 88f, (width - 80f) / 3f, 90f);
        Label(At(right, "Note", 26f, 660f, width - 52f, 40f), "Về các làng luôn miễn phí.", 28f, Soft);
        var travel = TextButton(At(right, "Travel", 26f, 704f, width - 52f, 78f), "Dịch chuyển", 36f, out var travelText);

        Set(window.gameObject.AddComponent<WorldMapWindow>(), ("world", World), ("map", map.rectTransform), ("pin", mapPin), ("playerMark", mark.rectTransform), ("title", title), ("levels", levels),
            ("purpose", purpose), ("dropsTitle", dropTitle), ("dropCell", drop), ("travel", travel), ("travelText", travelText));
        return window;
    }

    // ════════════════════════════════════════════════════════
    //  Cài đặt
    // ════════════════════════════════════════════════════════

    private static Slider VolumeSlider(Transform parent, float x, float y, float w)
    {
        var root = At(parent, "Slider", x, y, w, 44f);
        var back = Box(root, "Slot", 4f, 2.4f);
        back.raycastTarget = true;
        var area = Fill(root, "FillArea", 9f);
        var fill = Fill(area, "Fill");
        AddImage(fill, UISprite("Gauge", Vector4.zero), new Color32(240, 180, 62, 255));
        var slide = Fill(root, "HandleArea", 0f);
        slide.offsetMin = new Vector2(16f, 0f);
        slide.offsetMax = new Vector2(-16f, 0f);
        var handle = NewUI("Handle", slide, Center, Vector2.zero, new Vector2(52f, 14f));
        handle.anchorMin = Vector2.zero;
        handle.anchorMax = new Vector2(0f, 1f);
        var knob = AddImage(handle, UISprite("SqBlue", Vector4.zero), Color.white);
        knob.raycastTarget = true;
        var slider = root.gameObject.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = knob;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        return slider;
    }

    private static UIWindow BuildSettings(Transform ui)
    {
        var (window, body) = Window(ui, "SettingsWindow", "Cài đặt", KeyCode.None, 980f, 800f, "RibbonBlue", true);
        Label(At(body, "MusicText", 20f, 56f, 220f, 50f), "Nhạc nền", 40f, Ink);
        var music = VolumeSlider(body, 260f, 58f, 600f);
        Label(At(body, "SfxText", 20f, 124f, 220f, 50f), "Âm thanh", 40f, Ink);
        var sfx = VolumeSlider(body, 260f, 126f, 600f);
        Set(window.gameObject.AddComponent<AudioSettingsUI>(), ("musicSlider", music), ("sfxSlider", sfx));

        var keys = At(body, "Keys", 10f, 196f, 872f, 416f);
        Box(keys, "Inset", 4f);
        Label(At(keys, "Title", 26f, 14f, 400f, 46f), "Phím điều khiển", 38f, new Color32(168, 84, 32, 255));
        const string left = "<color=#A85420>W A S D</color>  Di chuyển\n<color=#A85420>Chuột</color>  Chém (giữ để liên hoàn)\n<color=#A85420>Space</color>  Né\n<color=#A85420>Q  E  R</color>  Chiêu thức\n<color=#A85420>C</color>  Tuyệt kỹ (đầy nộ)\n<color=#A85420>F</color>  Nói chuyện, gọi boss\n<color=#A85420>1</color>  Hồi máu\n<color=#A85420>2</color>  Hồi mana\n<color=#A85420>3  4  5</color>  Thuốc tăng sức";
        const string right = "<color=#A85420>B</color>  Nhân vật, túi đồ\n<color=#A85420>K</color>  Thiên phú, truy nã\n<color=#A85420>N</color>  Cửa hàng xu\n<color=#A85420>M</color>  Chợ NFT\n<color=#A85420>J</color>  Nhiệm vụ\n<color=#A85420>T</color>  Bản đồ, dịch chuyển\n<color=#A85420>Esc</color>  Đóng cửa sổ, cài đặt";
        Label(At(keys, "Left", 26f, 66f, 420f, 340f), left, 35f, Ink);
        Label(At(keys, "Right", 460f, 66f, 400f, 340f), right, 35f, Ink);

        Label(At(body, "WalletText", 20f, 626f, 120f, 40f), "Ví:", 32f, Soft);
        var wallet = new GameObject("Wallet", typeof(RectTransform));
        wallet.transform.SetParent(ui, false);
        var address = Label(At(body, "WalletAddress", 80f, 626f, 790f, 40f), "Chưa kết nối ví", 32f, Ink);
        Set(wallet.AddComponent<ShowWalletAddress>(), ("walletText", address));
        Label(At(body, "WalletNote", 20f, 662f, 860f, 40f), "Đổi ví hoặc đăng xuất bằng nút ở góc trên bên phải màn hình.", 28f, Soft);
        return window;
    }

    // ════════════════════════════════════════════════════════
    //  HUD
    // ════════════════════════════════════════════════════════

    private static Image Gauge(Transform parent, string name, float x, float y, float w, float h, Color color, out Image trail, out TextMeshProUGUI text, float size)
    {
        var back = At(parent, name, x, y, w, h);
        Box(back, "Slot", 4f, 2f);
        Image Bar(string barName, Color tint)
        {
            var bar = AddImage(Fill(back, barName, 7f), UISprite("Gauge", Vector4.zero), tint);
            bar.type = Image.Type.Filled;
            bar.fillMethod = Image.FillMethod.Horizontal;
            return bar;
        }
        trail = Bar("Trail", new Color(1f, 0.95f, 0.75f, 0.8f));
        var fill = Bar("Fill", color);
        text = Label(Fill(back, "Text"), "", size, Color.white, TextAlignmentOptions.Center);
        text.fontSharedMaterial = OutlineMaterial();
        return fill;
    }

    private static void BuildHud(Transform ui, UIWindow character, UIWindow growth, UIWindow shop, UIWindow market, UIWindow quests, UIWindow map, UIWindow settings)
    {
        var root = NewCanvas(ui, "HUD", 5, true);
        root.gameObject.AddComponent<CanvasGroup>();

        // Góc trên trái: chân dung, máu, mana, kinh nghiệm, xu
        var card = At(root, "Status", 20f, 18f, 500f, 156f);
        Box(card, "Plate", 4f);
        var frame = At(card, "Portrait", 14f, 14f, 124f, 124f);
        Box(frame, "Slot", 4f);
        var window = Fill(frame, "Window", 8f);
        window.gameObject.AddComponent<RectMask2D>();
        var portrait = Icon(NewUI("Hero", window, Center, new Vector2(4f, -22f), new Vector2(176f, 176f)), Load<GameData>(DataPath).skins[0].icon);
        var badge = Box(At(card, "Level", 92f, 100f, 58f, 48f), "Dark", 5f, 2f);
        var level = Label(Fill(badge.transform, "Text"), "1", 36f, Gold, TextAlignmentOptions.Center);
        var hp = Gauge(card, "HP", 154f, 16f, 330f, 46f, new Color32(226, 66, 58, 255), out var trail, out var hpText, 32f);
        var mana = Gauge(card, "Mana", 154f, 64f, 330f, 40f, new Color32(64, 132, 232, 255), out var manaTrail, out var manaText, 28f);
        var exp = Gauge(card, "Exp", 154f, 108f, 330f, 32f, new Color32(120, 200, 80, 255), out var expTrail, out var expText, 24f);
        UnityEngine.Object.DestroyImmediate(manaTrail.gameObject);
        UnityEngine.Object.DestroyImmediate(expTrail.gameObject);

        var purse = At(root, "Coins", 20f, 180f, 230f, 58f);
        Box(purse, "Dark", 5f);
        var coin = Icon(NewUI("Coin", purse, new Vector2(0f, 0.5f), new Vector2(34f, 0f), new Vector2(42f, 42f)), ItemIcon("ui_coin"));
        var coins = Label(At(purse, "Text", 66f, 0f, 156f, 56f), "0", 40f, Gold, TextAlignmentOptions.Left);

        // Góc trên phải: các nút mở cửa sổ, nằm dưới nút kết nối ví
        var buttons = new (UIWindow window, Sprite icon, string key)[]
        {
            (character, ItemIcon("ui_bag"), "B"), (growth, ItemIcon("star_medal"), "K"), (shop, ItemIcon("ui_shop"), "N"), (market, ItemIcon("ui_market"), "M"),
            (quests, ItemIcon("ui_quest"), "J"), (map, ItemIcon("ui_map"), "T"), (settings, UISprite("IcoGear", Vector4.zero), "Esc")
        };
        for (int i = 0; i < buttons.Length; i++)
        {
            var button = IconButton(NewUI("Open " + buttons[i].window.name, root, TopRight, new Vector2(-62f - (buttons.Length - 1 - i) * 88f, -128f), new Vector2(82f, 82f)), buttons[i].icon, buttons[i].key);
            Click(button, buttons[i].window.Toggle);
        }

        BuildTracker(root);
        BuildSkillBar(root, out var quickArea);
        BuildBattleHud(root);

        // Ô thuốc nhanh
        var quick = new (KeyCode key, string label, string[] ids)[]
        {
            (KeyCode.Alpha1, "1", new[] { "bread", "potion_hp", "potion_hp_big" }), (KeyCode.Alpha2, "2", new[] { "potion_mana" }), (KeyCode.Alpha3, "3", new[] { "potion_atk" }),
            (KeyCode.Alpha4, "4", new[] { "potion_def" }), (KeyCode.Alpha5, "5", new[] { "potion_speed" })
        };
        var hud = root.gameObject.AddComponent<HudUI>();
        Set(hud, ("hpFill", hp), ("hpTrail", trail), ("manaFill", mana), ("expFill", exp), ("hpText", hpText), ("manaText", manaText), ("expText", expText), ("levelText", level),
            ("coinText", coins), ("coinIcon", coin.rectTransform), ("portrait", portrait), ("quickSlots.Array.size", quick.Length));
        for (int i = 0; i < quick.Length; i++)
        {
            var slot = At(quickArea, "Quick " + quick[i].label, i * 84f, 0f, 76f, 76f);
            var back = Box(slot, "Slot", 4f, 2.4f);
            back.raycastTarget = true;
            var button = slot.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            UnityEditor.Events.UnityEventTools.AddIntPersistentListener(button.onClick, hud.UseQuickSlot, i);
            var icon = Icon(Fill(slot, "Icon", 12f), ItemIcon(quick[i].ids[0]));
            var cover = AddImage(Fill(slot, "Cooldown", 8f), UISprite("White", Vector4.zero), new Color(0f, 0f, 0f, 0.6f));
            cover.type = Image.Type.Filled;
            cover.fillMethod = Image.FillMethod.Vertical;
            cover.fillAmount = 0f;
            var count = Outlined(Label(Fill(slot, "Count", 5f), "", 28f, Color.white, TextAlignmentOptions.BottomRight));
            var timer = Outlined(Label(Fill(slot, "Timer"), "", 32f, Gold, TextAlignmentOptions.Center));
            Outlined(Label(Fill(slot, "Key", 6f), quick[i].label, 26f, Cream));
            string p = $"quickSlots.Array.data[{i}].";
            Set(hud, (p + "itemIds", quick[i].ids), (p + "icon", icon), (p + "count", count), (p + "timer", timer), (p + "cover", cover));
            var so = new SerializedObject(hud);
            so.FindProperty(p + "key").intValue = (int)quick[i].key;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static TextMeshProUGUI Outlined(TextMeshProUGUI label)
    {
        label.fontSharedMaterial = OutlineMaterial();
        return label;
    }

    private static void BuildTracker(RectTransform root)
    {
        var panel = NewUI("QuestTracker", root, TopRight, new Vector2(-20f, -190f), new Vector2(430f, 150f));
        panel.pivot = TopRight;
        var box = Fill(panel, "Box");
        Box(box, "Dark", 5f).color = new Color(1f, 1f, 1f, 0.88f);
        var title = Label(At(box, "Title", 18f, 12f, 330f, 36f), "", 30f, Gold);
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.overflowMode = TextOverflowModes.Ellipsis;
        var goal = Label(At(box, "Goal", 18f, 50f, 322f, 90f), "", 30f, Cream);
        goal.lineSpacing = -16f;
        var arrow = Icon(NewUI("Arrow", box, TopRight, new Vector2(-46f, -58f), new Vector2(50f, 50f)), UISprite("Arrow", Vector4.zero));
        var distance = Label(NewUI("Distance", box, TopRight, new Vector2(-46f, -110f), new Vector2(90f, 36f)), "", 28f, Cream, TextAlignmentOptions.Center);
        Set(panel.gameObject.AddComponent<QuestTracker>(), ("panel", box.gameObject), ("title", title), ("objective", goal), ("arrow", arrow.rectTransform), ("distance", distance));
    }

    private static void BuildBattleHud(RectTransform root)
    {
        // Thanh máu boss ở giữa mép trên
        var boss = NewUI("BossBar", root, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(620f, 92f));
        boss.pivot = new Vector2(0.5f, 1f);
        var bossGroup = boss.gameObject.AddComponent<CanvasGroup>();
        bossGroup.blocksRaycasts = false;
        var bossName = Outlined(Label(At(boss, "Name", 0f, 0f, 620f, 46f), "", 42f, new Color32(255, 214, 140, 255), TextAlignmentOptions.Center));
        var bossFill = Gauge(boss, "Health", 0f, 48f, 620f, 40f, new Color32(214, 44, 60, 255), out var bossTrail, out var bossText, 24f);
        UnityEngine.Object.DestroyImmediate(bossText.gameObject);
        foreach (float mark in new[] { 0.3f, 0.6f }) // các mốc nổi giận
            AddImage(At(bossFill.transform.parent, "Mark", 7f + 606f * mark - 2f, 7f, 4f, 26f), UISprite("White", Vector4.zero), new Color(0f, 0f, 0f, 0.55f));

        var combo = NewUI("Combo", root, new Vector2(1f, 0.5f), new Vector2(-190f, 40f), new Vector2(320f, 170f));
        var comboGroup = combo.gameObject.AddComponent<CanvasGroup>();
        comboGroup.blocksRaycasts = false;
        combo.localRotation = Quaternion.Euler(0f, 0f, 5f);
        var comboText = Outlined(Label(NewUI("Count", combo, Center, new Vector2(0f, 26f), new Vector2(320f, 120f)), "", 118f, Color.white, TextAlignmentOptions.Center));
        var comboNote = Outlined(Label(NewUI("Note", combo, Center, new Vector2(0f, -46f), new Vector2(320f, 44f)), "", 36f, Cream, TextAlignmentOptions.Center));

        // Thanh nộ mỏng nằm ngay trên dãy chiêu
        var skillBar = (RectTransform)root.Find("SkillBar");
        var rage = NewUI("Rage", skillBar, Vector2.zero, new Vector2(0f, 108f), new Vector2(4 * 112f - 12f, 24f));
        rage.pivot = Vector2.zero;
        Box(rage, "Slot", 4f, 2f);
        var fill = AddImage(Fill(rage, "Fill", 6f), UISprite("Gauge", Vector4.zero), new Color32(255, 132, 32, 255));
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        var glow = AddImage(Fill(rage, "Glow", 6f), UISprite("White", Vector4.zero), new Color(1f, 0.95f, 0.6f, 0.4f));

        Set(root.gameObject.AddComponent<BattleHud>(), ("bossPanel", bossGroup), ("bossName", bossName), ("bossFill", bossFill), ("bossTrail", bossTrail),
            ("comboPanel", comboGroup), ("comboText", comboText), ("comboNote", comboNote), ("rageFill", fill), ("rageGlow", glow));
    }

    private static void BuildSkillBar(RectTransform root, out RectTransform quickArea)
    {
        const float size = 100f, gap = 12f;
        string[] icons = { "IconWhirlwind", "IconDash", "IconSwordWave", "IconUltimate" };
        float skillWidth = icons.Length * (size + gap), total = skillWidth + 24f + 5 * 84f;
        var bar = NewUI("SkillBar", root, Bottom, new Vector2(-total / 2f, 18f), new Vector2(total, size));
        bar.pivot = Vector2.zero;
        var skills = bar.gameObject.AddComponent<SkillBarUI>();
        Set(skills, ("slots.Array.size", icons.Length));
        for (int i = 0; i < icons.Length; i++)
        {
            var icon = Load<Sprite>(ArtDir + icons[i] + ".png");
            var slot = NewUI("Skill " + (i + 1), bar, Vector2.zero, new Vector2(size / 2f + i * (size + gap), size / 2f), new Vector2(size, size));
            Box(slot, "BarFrame", 8f, 2f);
            var picture = Icon(Fill(slot, "Icon", 14f), icon);
            var cover = AddImage(Fill(slot, "Cooldown", 14f), UISprite("White", Vector4.zero), new Color(0f, 0f, 0f, 0.7f));
            cover.type = Image.Type.Filled;
            cover.fillMethod = Image.FillMethod.Radial360;
            cover.fillOrigin = (int)Image.Origin360.Top;
            cover.fillClockwise = false;
            cover.fillAmount = 0f;
            var seconds = Outlined(Label(Fill(slot, "Seconds"), "", 46f, Color.white, TextAlignmentOptions.Center));
            var key = Outlined(Label(Fill(slot, "Key", 14f), "", 30f, Cream));
            var mana = Outlined(Label(Fill(slot, "Mana", 13f), "", 28f, new Color32(140, 200, 255, 255), TextAlignmentOptions.BottomRight));
            string p = $"slots.Array.data[{i}].";
            Set(skills, (p + "root", slot), (p + "icon", picture), (p + "cooldown", cover), (p + "cooldownText", seconds), (p + "keyText", key), (p + "manaText", mana));
        }
        quickArea = NewUI("QuickSlots", bar, Vector2.zero, new Vector2(skillWidth + 24f, 0f), new Vector2(5 * 84f, 76f));
        quickArea.pivot = Vector2.zero;
    }

    // ════════════════════════════════════════════════════════
    //  Hội thoại, phần thưởng, thông báo
    // ════════════════════════════════════════════════════════

    private static void BuildDialogue(Transform ui)
    {
        var root = NewCanvas(ui, "Dialogue", 15, true);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var panel = NewUI("Panel", root, Bottom, new Vector2(0f, 24f), new Vector2(1500f, 300f));
        panel.pivot = Bottom;
        Box(panel, "Panel", 10f, 3.4f).raycastTarget = true;

        var frame = At(panel, "Portrait", 52f, 50f, 200f, 200f);
        Box(frame, "Slot", 4f);
        var mask = Fill(frame, "Mask", 10f);
        mask.gameObject.AddComponent<RectMask2D>();
        var portrait = Icon(NewUI("Image", mask, Center, Vector2.zero, new Vector2(180f, 180f)), null);
        var plate = Box(NewUI("NamePlate", panel, TopLeft, new Vector2(420f, 4f), new Vector2(330f, 64f)), "Plate", 4f);
        var name = Label(Fill(plate.transform, "Name"), "", 40f, Gold, TextAlignmentOptions.Center);
        var text = Label(At(panel, "Text", 280f, 58f, 1160f, 140f), "", 40f, Ink);

        var end = TextButton(NewUI("End", panel, new Vector2(1f, 0f), new Vector2(-632f, 72f), new Vector2(210f, 68f)), "Để sau", 34f, out _, true);
        var next = TextButton(NewUI("Next", panel, new Vector2(1f, 0f), new Vector2(-180f, 72f), new Vector2(250f, 68f)), "Tiếp (F)", 34f, out _);
        var accept = TextButton(NewUI("Accept", panel, new Vector2(1f, 0f), new Vector2(-210f, 72f), new Vector2(310f, 68f)), "Nhận nhiệm vụ", 34f, out _);

        var manager = root.gameObject.AddComponent<DialogueManager>();
        Set(manager, ("portrait", portrait), ("actorName", name), ("dialogueText", text), ("canvasGroup", group), ("nextButton", next.gameObject));
        Click(end, manager.PlaySFXBtn);
        Click(end, manager.EndDialogue);
        Click(next, manager.PlaySFXBtn);
        Click(next, manager.AdvanceDialogue);
        accept.gameObject.SetActive(false);

        foreach (var npc in UnityEngine.Object.FindObjectsByType<NPC_QuestGiver>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Set(npc, ("btnAccept", accept.gameObject));
    }

    private static void BuildReward(Transform ui)
    {
        var root = NewCanvas(ui, "Reward", 30, true);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var panel = NewUI("Panel", root, Center, new Vector2(0f, 90f), new Vector2(990f, 470f));
        Box(panel, "Panel", 10f, 3.4f).raycastTarget = true;
        var ribbon = AddImage(NewUI("Ribbon", panel, new Vector2(0.5f, 1f), new Vector2(0f, 14f), new Vector2(700f, 128f)), UISprite("RibbonYellow", new Vector4(64, 0, 64, 0)), Color.white);
        SlicedRibbon(ribbon, 2f);
        Label(NewUI("Header", ribbon.transform, Center, new Vector2(0f, 12f), new Vector2(560f, 70f)), "Hoàn thành!", 58f, Color.white, TextAlignmentOptions.Center);
        var title = Label(At(panel, "Title", 40f, 62f, 910f, 50f), "", 44f, Ink, TextAlignmentOptions.Center);
        var amounts = Label(At(panel, "Amounts", 40f, 112f, 910f, 46f), "", 38f, new Color32(168, 84, 32, 255), TextAlignmentOptions.Center);
        var items = At(panel, "Items", 40f, 164f, 910f, 176f);
        var line = items.gameObject.AddComponent<HorizontalLayoutGroup>();
        line.spacing = 16f;
        line.childAlignment = TextAnchor.UpperCenter;
        line.childControlWidth = line.childControlHeight = line.childForceExpandWidth = line.childForceExpandHeight = false;
        var cell = Cell(items, "Item", 104f, 166f, 66f);
        var unlocks = Label(At(panel, "Unlocks", 40f, 338f, 910f, 92f), "", 36f, new Color32(116, 60, 150, 255), TextAlignmentOptions.Center);
        unlocks.lineSpacing = -14f;
        unlocks.enableAutoSizing = true;
        unlocks.fontSizeMin = 24f;
        unlocks.fontSizeMax = 36f;

        var reward = root.gameObject.AddComponent<RewardUI>();
        Set(reward, ("group", group), ("panel", panel), ("title", title), ("amounts", amounts), ("unlocks", unlocks), ("itemCell", cell));
        var close = IconButton(NewUI("Close", panel, TopRight, new Vector2(-18f, -14f), new Vector2(76f, 76f)), UISprite("IcoClose", Vector4.zero), "", true);
        Click(close, reward.Hide);
    }

    private static void BuildToast(Transform ui)
    {
        var root = NewCanvas(ui, "Toast", 40, false);
        var list = NewUI("List", root, new Vector2(0f, 0f), new Vector2(20f, 150f), new Vector2(560f, 420f));
        list.pivot = Vector2.zero;
        var column = list.gameObject.AddComponent<VerticalLayoutGroup>();
        column.spacing = 6f;
        column.childAlignment = TextAnchor.LowerLeft;
        column.childControlWidth = column.childControlHeight = column.childForceExpandWidth = column.childForceExpandHeight = false;

        var row = NewUI("Row", list, TopLeft, Vector2.zero, new Vector2(560f, 58f));
        var group = row.gameObject.AddComponent<CanvasGroup>();
        var body = Fill(row, "Body");
        Box(body, "Dark", 5f).color = new Color(1f, 1f, 1f, 0.92f);
        var icon = Icon(At(body, "Icon", 12f, 8f, 42f, 42f), null);
        var label = Label(Fill(body, "Text"), "", 32f, Cream, TextAlignmentOptions.Left);
        label.rectTransform.offsetMin = new Vector2(20f, 0f);
        label.rectTransform.offsetMax = new Vector2(-14f, 0f);
        label.enableAutoSizing = true;
        label.fontSizeMin = 22f;
        label.fontSizeMax = 32f;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        var toast = row.gameObject.AddComponent<ToastRow>();
        Set(toast, ("group", group), ("body", body), ("icon", icon), ("label", label));
        Set(root.gameObject.AddComponent<Toast>(), ("list", list), ("row", toast));
    }

    // ════════════════════════════════════════════════════════
    //  Màn hình đăng nhập
    // ════════════════════════════════════════════════════════

    [MenuItem("Tools/Game Setup/9. Login Scene")]
    public static void SetupLoginScene()
    {
        const string path = "Assets/Scenes/Login.unity";
        EditorSceneManager.SaveOpenScenes();
        var scene = EditorSceneManager.OpenScene(path);
        uiFont = PixelFont();

        var chapters = Load<GameData>(DataPath).chapters;
        var manager = UnityEngine.Object.FindFirstObjectByType<QuestManager>(FindObjectsInactive.Include);
        manager.allQuests = manager.allQuests.Where(q => q != null).Union(chapters).ToList();
        EditorUtility.SetDirty(manager);

        var canvasRoots = scene.GetRootGameObjects().Where(g => g.name == "Canvas").Select(g => g.transform).ToArray();
        // Bảng kết nối ví phải nằm trên HUD (5) nhưng dưới các cửa sổ (20)
        foreach (var wallet in canvasRoots.Where(c => c.Find("Image") == null)) wallet.GetComponent<Canvas>().sortingOrder = 10;

        // Có hai object tên Canvas: nút ví (sống qua mọi scene) và ảnh nền. Chỉ gắn chữ vào ảnh nền.
        foreach (var old in canvasRoots.SelectMany(c => c.Cast<Transform>()).Where(c => c.name is "Title" or "StartHint").ToArray()) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var hint = AddImage(NewUI("StartHint", canvasRoots.First(c => c.Find("Image") != null), Bottom, new Vector2(0f, 120f), new Vector2(1060f, 78f)), UISprite("Dark", Vector4.one * 5f), new Color(1f, 1f, 1f, 0.9f));
        SlicedRibbon(hint, 3f);
        Label(Fill(hint.transform, "Text"), "Bấm nút ở góc trên bên phải để kết nối ví và bắt đầu", 40f, Cream, TextAlignmentOptions.Center);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorSceneManager.OpenScene(GamePlayScene);
        Debug.Log("[GameSetup] Đã cập nhật màn hình đăng nhập.");
    }
}
