using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>HUD chính: máu, mana, kinh nghiệm, xu, ô thuốc nhanh (phím 1-5) và các nút mở cửa sổ.</summary>
public class HudUI : MonoBehaviour
{
    [Serializable]
    public class QuickSlot
    {
        public KeyCode key;
        [Tooltip("Các món dùng được cho ô này, xếp từ yếu tới mạnh")] public string[] itemIds;
        public Image icon;
        public TextMeshProUGUI count;
        public TextMeshProUGUI timer;
        public Image cover;
    }

    [SerializeField] private Image hpFill;
    [SerializeField] private Image hpTrail;
    [SerializeField] private Image manaFill;
    [SerializeField] private Image expFill;
    [SerializeField] private TextMeshProUGUI hpText;
    [SerializeField] private TextMeshProUGUI manaText;
    [SerializeField] private TextMeshProUGUI expText;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private TextMeshProUGUI coinText;
    [SerializeField] private RectTransform coinIcon;
    [SerializeField] private Image portrait;
    [SerializeField] private QuickSlot[] quickSlots;

    public static HudUI Instance { get; private set; }

    private CanvasGroup group;
    private float shownCoin = -1f;
    private float timersAt;

    private void Awake()
    {
        Instance = this;
        group = GetComponent<CanvasGroup>();
        PlayerGear.Changed += RefreshGear;
    }

    private void Start()
    {
        Refresh();
        RefreshGear();
    }

    private void OnDestroy() => PlayerGear.Changed -= RefreshGear;

    public void Refresh()
    {
        var s = PlayerStats.Instance;
        if (s == null || s.MaxHp <= 0f) return;

        hpText.text = $"{Mathf.Ceil(s.currentHp):0}/{s.MaxHp:0}";
        manaText.text = $"{s.currentMana:0}/{s.MaxMana:0}";
        expText.text = s.requiredExp > 0 ? $"{s.currentExp}/{s.requiredExp}" : "Tối đa";
        levelText.text = s.level.ToString();

        float hp = s.currentHp / s.MaxHp;
        hpFill.fillAmount = hp;
        hpTrail.DOKill();
        if (hpTrail.fillAmount < hp) hpTrail.fillAmount = hp;
        else hpTrail.DOFillAmount(hp, 0.5f).SetDelay(0.15f).SetLink(hpTrail.gameObject); // vệt máu vừa mất tụt chậm hơn
        manaFill.fillAmount = s.currentMana / Mathf.Max(1f, s.MaxMana);
        expFill.fillAmount = s.requiredExp > 0 ? (float)s.currentExp / s.requiredExp : 1f;

        if (shownCoin == s.coin) return;
        if (shownCoin < 0f) SetCoin(s.coin);
        else
        {
            DOTween.Kill(coinText);
            DOVirtual.Float(shownCoin, s.coin, 0.4f, SetCoin).SetTarget(coinText).SetLink(gameObject);
            coinIcon.DOKill(true);
            coinIcon.DOPunchScale(Vector3.one * 0.25f, 0.25f, 6).SetLink(coinIcon.gameObject);
        }
    }

    private void SetCoin(float value)
    {
        shownCoin = Mathf.Round(value);
        coinText.text = shownCoin.ToString("N0");
    }

    private void RefreshGear()
    {
        var gear = PlayerGear.Instance;
        if (gear == null) return;

        var skin = GameData.Instance.Skin(gear.Data.skin);
        if (skin != null && skin.sprites.Length > 0) portrait.sprite = skin.icon;

        foreach (var slot in quickSlots)
        {
            int total = 0;
            foreach (string id in slot.itemIds) total += gear.Count(id);
            var item = GameData.Instance.Item(Choose(slot) ?? slot.itemIds[0]);
            slot.icon.sprite = item?.icon;
            slot.icon.color = total > 0 ? Color.white : new Color(0.4f, 0.38f, 0.45f, 0.7f);
            slot.count.text = total > 0 ? total.ToString() : "";
        }
    }

    // Lấy món yếu nhất đủ hồi đầy, không có thì lấy món mạnh nhất đang có, để khỏi phí bình lớn
    private static string Choose(QuickSlot slot)
    {
        var gear = PlayerGear.Instance;
        var stats = PlayerStats.Instance;
        string best = null;
        foreach (string id in slot.itemIds)
        {
            if (gear.Count(id) <= 0) continue;
            best = id;
            var item = GameData.Instance.Item(id);
            if (stats != null && item.healPercent > 0f && stats.MaxHp * item.healPercent / 100f >= stats.MaxHp - stats.currentHp) break;
        }
        return best;
    }

    private void Update()
    {
        bool hidden = UIWindow.InputBlocked;
        float alpha = hidden ? 0f : 1f;
        if (group.alpha != alpha)
        {
            group.alpha = alpha; // cửa sổ và khung hội thoại nằm đè lên HUD
            group.blocksRaycasts = !hidden;
        }

        if (!UIWindow.InputBlocked)
            foreach (var slot in quickSlots)
                if (Input.GetKeyDown(slot.key)) UseQuick(slot);

        if (Time.time < timersAt || PlayerGear.Instance == null) return;
        timersAt = Time.time + 0.1f;
        foreach (var slot in quickSlots)
        {
            float left = 0f;
            foreach (var (item, seconds) in PlayerGear.Instance.ActiveBuffs())
                if (Array.IndexOf(slot.itemIds, item.id) >= 0) left = seconds;
            string text = left > 0f ? Mathf.CeilToInt(left) + "s" : "";
            if (slot.timer.text != text) slot.timer.text = text;
            slot.cover.fillAmount = PlayerGear.Instance.PotionRemaining / 1.5f;
        }
    }

    public void UseQuickSlot(int index) => UseQuick(quickSlots[index]);

    private void UseQuick(QuickSlot slot) => PlayerGear.Instance?.Use(Choose(slot) ?? slot.itemIds[0]);
}
