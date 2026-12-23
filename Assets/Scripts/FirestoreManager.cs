using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

/// <summary>Dữ liệu nhân vật trong Users/{wallet}. Giá trị mặc định là chỉ số của người chơi mới.</summary>
public class PlayerSaveData
{
    public int level = 1;
    public int exp = 0;
    public float hp = 20f;
    public float mana = 15f;
    public float strength = 10f;
    public float defense = 5f;
    public float maxHp = 20f;
    public float maxMana = 15f;
    public int coin = 0;
    public Vector3 position = Vector3.zero;
    public string rpg = ""; // RpgSave dạng JSON: túi đồ, trang bị, skin, rương đã mở
}

public class FirestoreManager : MonoBehaviour
{
    public static FirestoreManager Instance;

    /// <summary>Số request ghi chưa xong, dùng để đợi lưu xong trước khi thoát về Login.</summary>
    public int PendingWrites { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else Destroy(gameObject);
    }

    // ====================== ĐỌC Users/{wallet} ======================
    // Stats, quest và vị trí NPC nằm chung một document, nên các nơi hỏi cùng lúc dùng chung một request.
    private readonly List<Action<bool, JToken>> waiting = new List<Action<bool, JToken>>();
    private string cachedWallet;
    private JToken cachedFields;
    private float cachedAt = float.NegativeInfinity;

    private void GetUser(string wallet, Action<bool, JToken> done)
    {
        if (cachedWallet == wallet && Time.realtimeSinceStartup - cachedAt < 5f)
        {
            done(true, cachedFields);
            return;
        }

        waiting.Add(done);
        if (waiting.Count == 1) StartCoroutine(FetchUser(wallet));
    }

    private IEnumerator FetchUser(string wallet)
    {
        bool success = false;
        JToken fields = null;
        yield return Firestore.Send("GET", Firestore.Url("Users/" + wallet), null, (ok, status, body) =>
        {
            success = ok || status == 404; // 404 = người chơi mới
            fields = body?["fields"];
        }, attempts: 5);

        if (success)
        {
            cachedWallet = wallet;
            cachedFields = fields;
            cachedAt = Time.realtimeSinceStartup;
        }

        var callbacks = waiting.ToArray();
        waiting.Clear();
        foreach (var callback in callbacks) callback(success, fields);
    }

    private void Write(string method, string url, JObject fields, int attempts = 3, Action<bool> done = null)
    {
        cachedAt = float.NegativeInfinity;
        StartCoroutine(WriteRoutine(method, url, fields, attempts, done));
    }

    private IEnumerator WriteRoutine(string method, string url, JObject fields, int attempts, Action<bool> done)
    {
        PendingWrites++;
        bool success = false;
        yield return Firestore.Send(method, url, fields, (ok, status, body) => success = ok, attempts);
        PendingWrites--;
        done?.Invoke(success);
    }

    // ====================== NHÂN VẬT ======================
    public void SavePlayer(string wallet, PlayerSaveData d)
    {
        var stats = new JObject
        {
            ["level"] = Firestore.Int(d.level),
            ["exp"] = Firestore.Int(d.exp),
            ["hp"] = Firestore.Num(d.hp),
            ["mana"] = Firestore.Num(d.mana),
            ["strength"] = Firestore.Num(d.strength),
            ["defense"] = Firestore.Num(d.defense),
            ["maxHP"] = Firestore.Num(d.maxHp),
            ["maxMana"] = Firestore.Num(d.maxMana),
            ["lastPosition"] = Firestore.Pos(d.position)
        };
        // Xu và đồ phải đi chung một request, nếu không mất mạng giữa chừng sẽ trừ xu mà không có đồ
        Write("PATCH", Firestore.Url("Users/" + wallet, "stats", "coin", "rpg"),
            new JObject { ["stats"] = Firestore.Map(stats), ["coin"] = Firestore.Int(d.coin), ["rpg"] = Firestore.Str(d.rpg) });
    }

    /// <summary>
    /// onFailed được gọi khi không đọc được dữ liệu. Khi đó không được lưu, nếu không sẽ ghi đè tiến trình cũ.
    /// </summary>
    public void LoadPlayer(string wallet, Action<PlayerSaveData> onLoaded, Action onFailed)
    {
        GetUser(wallet, (ok, fields) =>
        {
            if (!ok)
            {
                onFailed();
                return;
            }

            var d = new PlayerSaveData();
            JObject stats = Firestore.MapFields(fields, "stats");
            if (stats != null)
            {
                d.level = Mathf.Max(1, (int)Firestore.GetNum(stats, "level", d.level));
                d.exp = (int)Firestore.GetNum(stats, "exp");
                d.hp = Firestore.GetNum(stats, "hp", d.hp);
                d.mana = Firestore.GetNum(stats, "mana", d.mana);
                d.strength = Firestore.GetNum(stats, "strength", d.strength);
                d.defense = Firestore.GetNum(stats, "defense", d.defense);
                d.maxHp = Firestore.GetNum(stats, "maxHP", d.maxHp);
                d.maxMana = Firestore.GetNum(stats, "maxMana", d.maxMana);
                Firestore.TryGetPos(stats, "lastPosition", out d.position);
            }
            d.coin = (int)Firestore.GetNum(fields, "coin");
            d.rpg = Firestore.GetStr(fields, "rpg");
            onLoaded(d);
        });
    }

    // ====================== VẬT PHẨM ======================
    public static JObject ItemFields(ItemData item, string tokenId = "")
    {
        return new JObject
        {
            ["itemId"] = Firestore.Str(item.itemId),
            ["itemName"] = Firestore.Str(item.itemName),
            ["metadataUri"] = Firestore.Str(item.metadataUri),
            ["basePrice"] = Firestore.Str(item.basePrice),
            ["armor"] = Firestore.Str(item.armor),
            ["attack"] = Firestore.Str(item.attack),
            ["hp"] = Firestore.Str(item.hp),
            ["mana"] = Firestore.Str(item.mana),
            ["isMinted"] = Firestore.Bool(!string.IsNullOrEmpty(tokenId)),
            ["tokenId"] = Firestore.Str(tokenId)
        };
    }

    public void AddItemToInventory(string wallet, ItemData item, Action<bool> done = null)
    {
        Write("POST", Firestore.Url($"Users/{wallet}/Inventory"), ItemFields(item), 1, done);
    }

    /// <summary>NFT dùng tokenId làm tên document nên gửi lại nhiều lần cũng không bị nhân đôi.</summary>
    public void AddNftToInventory(string wallet, ItemData item, string tokenId, Action<bool> done)
    {
        Write("PATCH", Firestore.Url($"Users/{wallet}/Inventory/nft_{tokenId}"), ItemFields(item, tokenId), 3, done);
    }

    public void SetInventoryTokenId(string wallet, string docId, string tokenId)
    {
        // exists=true: vật phẩm có thể đã bị xóa trong lúc chờ mint, không được tạo lại document rỗng
        Write("PATCH", Firestore.Url($"Users/{wallet}/Inventory/{docId}", "isMinted", "tokenId") + "&currentDocument.exists=true",
            new JObject { ["isMinted"] = Firestore.Bool(true), ["tokenId"] = Firestore.Str(tokenId) });
    }

    public void DeleteInventoryItem(string wallet, string docId, Action<bool> done) =>
        Write("DELETE", Firestore.Url($"Users/{wallet}/Inventory/{docId}"), null, 3, done);

    public void AddToMarketplace(string seller, ItemData item, string tokenId, Action<bool> done)
    {
        JObject fields = ItemFields(item, tokenId);
        fields["price"] = Firestore.Str(item.basePrice);
        fields["seller"] = Firestore.Str(seller);
        Write("PATCH", Firestore.Url($"Marketplace/nft_{tokenId}"), fields, 3, done);
    }

    public void DeleteFromMarketplace(string docId, Action<bool> done) =>
        Write("DELETE", Firestore.Url($"Marketplace/{docId}"), null, 3, done);

    // ====================== QUEST ======================
    public delegate void OnQuestsLoaded(List<QuestManager.QuestProgress> activeQuests, List<string> completedQuests, List<string> destroyedObjects);

    public void SavePlayerQuests(string wallet, List<QuestManager.QuestProgress> activeQuests, List<string> completedQuests, List<string> destroyedObjects)
    {
        var active = new JObject();
        foreach (var q in activeQuests)
            active[q.questID] = Firestore.Map(new JObject
            {
                ["completedObjectives"] = Firestore.StrArray(q.completedObjectives),
                ["counts"] = Firestore.StrArray(q.counts),
                ["isCompleted"] = Firestore.Bool(q.isCompleted)
            });

        Write("PATCH", Firestore.Url("Users/" + wallet, "activeQuests", "completedQuests", "permanentlyDestroyedObjects"),
            new JObject
            {
                ["activeQuests"] = Firestore.Map(active),
                ["completedQuests"] = Firestore.StrArray(completedQuests),
                ["permanentlyDestroyedObjects"] = Firestore.StrArray(destroyedObjects)
            });
    }

    public void LoadPlayerQuests(string wallet, OnQuestsLoaded callback)
    {
        GetUser(wallet, (ok, fields) =>
        {
            if (!ok)
            {
                Debug.LogError("[Firestore] Không tải được quest, tạm khóa việc lưu quest để không ghi đè tiến trình cũ.");
                return;
            }

            var active = new List<QuestManager.QuestProgress>();
            JObject activeFields = Firestore.MapFields(fields, "activeQuests");
            if (activeFields != null)
                foreach (var quest in activeFields.Properties())
                {
                    JObject data = Firestore.MapFields(activeFields, quest.Name);
                    active.Add(new QuestManager.QuestProgress
                    {
                        questID = quest.Name,
                        completedObjectives = Firestore.GetStrArray(data, "completedObjectives"),
                        counts = Firestore.GetStrArray(data, "counts"),
                        isCompleted = Firestore.GetBool(data, "isCompleted")
                    });
                }

            callback(active, Firestore.GetStrArray(fields, "completedQuests"), Firestore.GetStrArray(fields, "permanentlyDestroyedObjects"));
        });
    }

    // ====================== VỊ TRÍ NPC ======================
    public void SaveNPCPosition(string wallet, string npcID, Vector3 position)
    {
        // Mask đúng 1 NPC, nếu mask cả npcPositions thì vị trí các NPC khác sẽ bị xóa.
        Write("PATCH", Firestore.Url("Users/" + wallet, Firestore.FieldPath("npcPositions", npcID)),
            new JObject { ["npcPositions"] = Firestore.Map(new JObject { [npcID] = Firestore.Pos(position) }) });
    }

    /// <summary>Trả về Vector3.zero nếu NPC chưa có vị trí đã lưu.</summary>
    public void LoadNPCPosition(string wallet, string npcID, Action<Vector3> callback)
    {
        GetUser(wallet, (ok, fields) =>
        {
            Firestore.TryGetPos(Firestore.MapFields(fields, "npcPositions"), npcID, out Vector3 pos);
            callback(pos);
        });
    }
}
