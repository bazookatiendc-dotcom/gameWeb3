using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Phần map mở rộng phía đông bắc: Đồng Cỏ → Rừng Thì Thầm → Trại Goblin, nối vòng về đảo khởi đầu. Quái và NPC ở GameSetup.World.cs.
/// Tất cả nằm dưới object "NewContent" trong scene GamePlay.
/// </summary>
public static partial class GameSetup
{
    private const string MapDir = Root + "Map/";

    [Serializable] private class PropManifest { public Prop[] items; }
    [Serializable] private class Prop { public string name; public int w, h, split, colliderW, colliderH; }

    private static readonly RectInt[] Meadow = { new(5, 26, 25, 12), new(9, 38, 16, 4), new(12, 25, 10, 1), new(3, 29, 2, 6) };
    private static readonly RectInt[] Forest = { new(38, 27, 24, 18), new(42, 45, 14, 3), new(44, 25, 12, 2), new(62, 31, 4, 8) };
    private static readonly RectInt[] Camp = { new(38, 0, 26, 18), new(44, 18, 12, 1), new(64, 4, 5, 9), new(42, -2, 14, 2) };

    // Đường đi: cát trên cỏ, cỏ trên cát
    private static readonly RectInt[] SandPaths =
    {
        new(16, 15, 1, 3), new(17, 8, 11, 1),                      // từ làng ra hai cây cầu
        new(16, 26, 1, 7), new(17, 32, 12, 1),                     // Đồng Cỏ
        new(39, 32, 11, 1), new(49, 26, 1, 6)                      // Rừng Thì Thầm
    };
    private static readonly RectInt[] GrassPatches = { new(43, 4, 17, 10), new(47, 14, 8, 2) };

    private static Transform SceneFolder(string name, bool clear)
    {
        var root = GameObject.Find("NewContent");
        if (root == null) root = new GameObject("NewContent");
        var folder = root.transform.Find(name);
        if (folder != null && clear)
        {
            UnityEngine.Object.DestroyImmediate(folder.gameObject);
            folder = null;
        }
        if (folder == null)
        {
            folder = new GameObject(name).transform;
            folder.SetParent(root.transform, false);
        }
        return folder;
    }

    [MenuItem("Tools/Game Setup/4. Rebuild New Map")]
    public static void BuildMap()
    {
        var scene = OpenGamePlay();
        var grass = GroundTiles(0);
        var sand = GroundTiles(5);
        var bridge = Tiles("Bridge", 3, 4);

        var map = SceneFolder("Map", true);
        map.gameObject.AddComponent<Grid>();
        var foam = Layer(map, "Foam", -3);
        var ground = Layer(map, "Ground", -2);
        var road = Layer(map, "Road", -1);
        var bridges = Layer(map, "Bridge", 0);

        Paint(ground, grass, Meadow);
        Paint(ground, grass, Forest);
        Paint(ground, sand, Camp);
        Paint(road, sand, SandPaths, new Vector2Int(16, 14), new Vector2Int(16, 8));
        Paint(road, grass, GrassPatches);

        BridgeVertical(bridges, bridge, 16, 18, 25);
        BridgeVertical(bridges, bridge, 49, 18, 25);
        BridgeHorizontal(bridges, bridge, 32, 29, 38);
        BridgeHorizontal(bridges, bridge, 7, 28, 38);
        PaintFoam(foam, ground);

        PlaceProps(map, ground, road, bridges);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[GameSetup] Đã dựng map mới.");
    }

    // ════════════════════════════════════════════════════════
    //  Tile
    // ════════════════════════════════════════════════════════

    private static Tilemap Layer(Transform parent, string name, int order)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<TilemapRenderer>().sortingOrder = order;
        return go.GetComponent<Tilemap>();
    }

    private static TileBase[] Tiles(string sheet, int cols, int rows)
    {
        Directory.CreateDirectory(MapDir + "Tiles");
        AssetDatabase.Refresh();
        var sprites = Slice(MapDir + "Sprites/" + sheet + ".png", 64, 64, cols, cols * rows, 64f, 0);
        return sprites.Select(sprite =>
        {
            string path = MapDir + "Tiles/" + sprite.name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            return (TileBase)tile;
        }).ToArray();
    }

    // Khối 4x4 trong Ground.png: 3x3 đầu là mảng đất, cột 3 là dải dọc, hàng 3 là dải ngang
    private static TileBase[] GroundTiles(int firstColumn)
    {
        var all = Tiles("Ground", 10, 4);
        return Enumerable.Range(0, 16).Select(i => all[i / 4 * 10 + firstColumn + i % 4]).ToArray();
    }

    private static void Paint(Tilemap map, TileBase[] set, RectInt[] rects, params Vector2Int[] connected)
    {
        var cells = new HashSet<Vector2Int>();
        foreach (var rect in rects)
            foreach (var cell in rect.allPositionsWithin) cells.Add(cell);
        var solid = new HashSet<Vector2Int>(cells.Concat(connected));

        foreach (var c in cells)
        {
            bool left = solid.Contains(c + Vector2Int.left), right = solid.Contains(c + Vector2Int.right);
            bool up = solid.Contains(c + Vector2Int.up), down = solid.Contains(c + Vector2Int.down);
            int col = left && right ? 1 : right ? 0 : left ? 2 : 3;
            int row = up && down ? 1 : down ? 0 : up ? 2 : 3;
            map.SetTile((Vector3Int)c, set[row * 4 + col]);
        }
    }

    private static void BridgeVertical(Tilemap map, TileBase[] set, int x, int y0, int y1)
    {
        for (int y = y0; y <= y1; y++)
            for (int i = 0; i < 2; i++)
                map.SetTile(new Vector3Int(x + i, y, 0), set[y == y1 ? 3 : y == y0 ? 9 : 6]);
    }

    private static void BridgeHorizontal(Tilemap map, TileBase[] set, int y, int x0, int x1)
    {
        for (int x = x0; x <= x1; x++)
            for (int i = 0; i < 2; i++)
                map.SetTile(new Vector3Int(x, y + i, 0), set[x == x0 ? 0 : x == x1 ? 2 : 1]);
    }

    // Bọt sóng động quanh bờ. Sprite rộng 3 ô nên chỉ đặt ở những ô sát nước.
    private static void PaintFoam(Tilemap foam, Tilemap ground)
    {
        var frames = Slice(MapDir + "Sprites/Foam.png", 192, 192, 8, 8, 64f, 0);
        string path = MapDir + "Tiles/Foam.asset";
        var tile = AssetDatabase.LoadAssetAtPath<AnimatedTile>(path);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<AnimatedTile>();
            AssetDatabase.CreateAsset(tile, path);
        }
        tile.m_AnimatedSprites = frames;
        tile.m_MinSpeed = tile.m_MaxSpeed = 10f;
        EditorUtility.SetDirty(tile);

        var renderer = foam.GetComponent<TilemapRenderer>();
        renderer.detectChunkCullingBounds = TilemapRenderer.DetectChunkCullingBounds.Manual;
        renderer.chunkCullingBounds = new Vector3(3f, 3f, 0f);

        foreach (var cell in ground.cellBounds.allPositionsWithin)
            if (ground.HasTile(cell) && !(ground.HasTile(cell + Vector3Int.left) && ground.HasTile(cell + Vector3Int.right)
                                          && ground.HasTile(cell + Vector3Int.up) && ground.HasTile(cell + Vector3Int.down)))
                foam.SetTile(cell, tile);
    }

    // ════════════════════════════════════════════════════════
    //  Cây, nhà, đồ trang trí
    // ════════════════════════════════════════════════════════

    private static void PlaceProps(Transform map, Tilemap ground, Tilemap road, Tilemap bridges)
    {
        var folder = new GameObject("Props").transform;
        folder.SetParent(map, false);
        var prefabs = ReadJson<PropManifest>(MapDir + "Sprites/props.json").items.ToDictionary(p => p.name, MakeProp);
        var random = new System.Random(2712); // cố định để dựng lại vẫn ra đúng map này
        var taken = KeepClear.Select(p => (p, r: 1.8f)).ToList(); // chỗ của quái, NPC, rương và điểm dịch chuyển

        void Put(string name, float x, float y, float space)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[name], folder);
            go.transform.position = new Vector3(x, y);
            taken.Add((new Vector2(x, y), space));
        }
        void Deco(int id, Vector2 at)
        {
            var renderer = new GameObject("Deco " + id).AddComponent<SpriteRenderer>();
            renderer.sprite = Load<Sprite>($"Assets/Sprites/Map/Decoration/{id:00}.png");
            renderer.transform.SetParent(folder, false);
            renderer.transform.position = at;
            taken.Add((at, 0.8f));
        }
        bool Free(Vector2 p, float space)
        {
            // Phải nằm trọn trên đất, không đè lên đường và cầu
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    var cell = new Vector3Int(Mathf.FloorToInt(p.x) + dx, Mathf.FloorToInt(p.y) + dy, 0);
                    if (!ground.HasTile(cell) || bridges.HasTile(cell)) return false;
                    if (road.HasTile(cell) && !GrassPatches.Any(r => r.Contains((Vector2Int)cell))) return false;
                }
            return taken.All(t => Vector2.Distance(t.p, p) >= Mathf.Max(space, t.r));
        }
        void Scatter(RectInt[] area, int count, float space, Action<Vector2> place)
        {
            for (int tries = 0; count > 0 && tries < 4000; tries++)
            {
                var rect = area[random.Next(area.Length)];
                var p = new Vector2(rect.x + (float)random.NextDouble() * rect.width, rect.y + (float)random.NextDouble() * rect.height);
                if (!Free(p, space)) continue;
                place(p);
                count--;
            }
        }

        // Trại Goblin đặt tay cho ra hình một cái trại
        Put("GoblinHouse", 45.5f, 14.6f, 2.6f);
        Put("GoblinHouse", 56.5f, 14.6f, 2.6f);
        Put("GoblinHouse", 62f, 9.5f, 2.6f);
        Put("GoblinRuin", 41f, 9.8f, 2.4f);
        Put("WoodTower", 40.2f, 15.2f, 2.6f);
        Put("WoodTower", 47f, 0.4f, 2.6f);
        Put("GoldMine", 66.5f, 10.4f, 3f);

        Deco(17, new Vector2(14.6f, 16.8f));                                   // bảng chỉ đường ở đầu cầu
        foreach (var p in new[] { new Vector2(26.6f, 10.2f), new Vector2(47.6f, 27.4f) }) Deco(16, p); // biển nguy hiểm trước trại goblin

        int Pick(params int[] ids) => ids[random.Next(ids.Length)];
        Scatter(Meadow, 9, 3f, p => Put("Tree", p.x, p.y, 2f));
        Scatter(Forest, 34, 2.3f, p => Put("Tree", p.x, p.y, 1.8f));
        Scatter(Camp, 4, 3.5f, p => Put("Tree", p.x, p.y, 2f));
        Scatter(Meadow, 26, 1.4f, p => Deco(Pick(7, 8, 9, 10, 11, 5, 12), p));
        Scatter(Forest, 44, 1.2f, p => Deco(Pick(1, 1, 2, 2, 3, 3, 8, 10, 11, 6), p));
        Scatter(Camp, 24, 1.4f, p => Deco(Pick(14, 15, 14, 4, 5, 6, 13), p));
    }

    // Cắt đôi sprite: phần gốc vẽ dưới nhân vật, phần ngọn vẽ đè lên, để đi vòng ra sau được
    private static GameObject MakeProp(Prop prop)
    {
        string texture = MapDir + "Sprites/" + prop.name + ".png";
        var parts = SliceRects(texture, 64f,
            (prop.name + "_Low", new Rect(0, 0, prop.w, prop.split)),
            (prop.name + "_High", new Rect(0, prop.split, prop.w, prop.h - prop.split)));

        var root = new GameObject(prop.name);
        try
        {
            foreach (var (sprite, order, y) in new[] { (parts[0], 0, 0f), (parts[1], 10, prop.split / 64f) })
            {
                var part = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
                part.sprite = sprite;
                part.sortingOrder = order;
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = new Vector3(0f, y - 0.2f);
            }
            var box = root.AddComponent<BoxCollider2D>();
            box.size = new Vector2(prop.colliderW, prop.colliderH) / 64f;
            box.offset = new Vector2(0f, prop.colliderH / 128f);
            Directory.CreateDirectory(MapDir + "Props");
            return PrefabUtility.SaveAsPrefabAsset(root, MapDir + "Props/" + prop.name + ".prefab");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }
}
