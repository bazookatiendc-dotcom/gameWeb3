using System;
using UnityEngine;

/// <summary>Đồ rơi khi quái chết: nguyên liệu, thuốc hoặc trang bị (không phải NFT).</summary>
public class LootDropper : MonoBehaviour
{
    [Serializable]
    public struct Loot
    {
        [Tooltip("id trong GameData")] public string itemId;
        [Range(0f, 1f)] public float chance;
        public int min;
        public int max;
    }

    public Loot[] loot = new Loot[0];

    public void Drop(Vector3 at)
    {
        foreach (var entry in loot)
        {
            if (UnityEngine.Random.value > entry.chance * (1f + 4f * Talents.Bonus(Talents.Kind.Luck))) continue;
            var item = GameData.Instance.Item(entry.itemId);
            if (item != null) LootPickup.Spawn(item, UnityEngine.Random.Range(entry.min, Mathf.Max(entry.min, entry.max) + 1), at);
        }
    }
}
