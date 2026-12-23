using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class ItemDatabase : MonoBehaviour
{
    public List<ItemData> allItems;

    public ItemData GetItemById(string id)
    {
        ItemData foundItem = allItems.Find(item => item != null && item.itemId == id);
        if (foundItem == null)
            Debug.LogError($"[Database] Không tìm thấy Item nào có ID là '{id}' trong AllItems!");
        return foundItem;
    }

    /// <summary>Tạo bản sao của item với chỉ số lưu trên Firestore. Trả về null nếu item không có trong database.</summary>
    public ItemData FromFirestore(JToken fields)
    {
        ItemData original = GetItemById(Firestore.GetStr(fields, "itemId"));
        if (original == null) return null;

        ItemData item = Instantiate(original);
        Override(ref item.armor, fields, "armor");
        Override(ref item.attack, fields, "attack");
        Override(ref item.hp, fields, "hp");
        Override(ref item.mana, fields, "mana");
        Override(ref item.basePrice, fields, "basePrice");
        return item;
    }

    private static void Override(ref string value, JToken fields, string name)
    {
        if (fields?[name] != null) value = Firestore.GetStr(fields, name);
    }

    public ItemData GetRandomArmorData()
    {
        return allItems != null && allItems.Count > 0 ? allItems[Random.Range(0, allItems.Count)] : null;
    }
}
