using System.Collections.Generic;
using UnityEngine;

/// <summary>NPC dịch vụ: thương nhân (shop xu), thợ rèn (cường hóa), thợ may (trang phục). Lại gần bấm F.</summary>
public class Merchant : MonoBehaviour
{
    public enum Service { Shop, Smith, Tailor }

    [SerializeField] private Service service;
    [SerializeField] private float range = 2f;
    [SerializeField] private GameObject prompt;

    private static readonly List<Merchant> all = new List<Merchant>();

    private void OnEnable() => all.Add(this);
    private void OnDisable() => all.Remove(this);

    /// <summary>Nhân vật có đang đứng cạnh NPC loại này không (thương nhân bớt 10%, thợ rèn thêm 10% tỉ lệ).</summary>
    public static bool Near(Service wanted)
    {
        foreach (var merchant in all)
            if (merchant.service == wanted && merchant.PlayerInRange(1.5f)) return true;
        return false;
    }

    private bool PlayerInRange(float extra = 0f) =>
        PlayerStats.Instance != null && Vector2.Distance(PlayerStats.Instance.transform.position, transform.position) <= range + extra;

    private void Update()
    {
        bool near = PlayerInRange() && !UIWindow.InputBlocked;
        if (prompt != null && prompt.activeSelf != near) prompt.SetActive(near);
        if (!near || !Input.GetKeyDown(KeyCode.F)) return;

        AudioManager.Instance?.PlaySFX(Sfx.Click);
        switch (service)
        {
            case Service.Shop: ShopWindow.Instance?.Open(); break;
            case Service.Smith: CharacterWindow.Instance?.Open(CharacterWindow.Tab.Gear); break;
            case Service.Tailor: CharacterWindow.Instance?.Open(CharacterWindow.Tab.Skins); break;
        }
    }
}
