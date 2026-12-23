using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>Thanh chiêu Q/E/R: icon, phím bấm, mana cần và thời gian hồi.</summary>
public class SkillBarUI : MonoBehaviour
{
    [Serializable]
    public class Slot
    {
        public RectTransform root;
        public UnityEngine.UI.Image icon;
        [Tooltip("Image kiểu Filled phủ lên icon khi đang hồi")] public UnityEngine.UI.Image cooldown;
        public TextMeshProUGUI cooldownText;
        public TextMeshProUGUI keyText;
        public TextMeshProUGUI manaText;

        [NonSerialized] public int shownSeconds = -1;
        [NonSerialized] public bool wasReady = true;
    }

    [SerializeField] private Slot[] slots;
    [SerializeField] private Color notEnoughMana = new Color(0.45f, 0.45f, 0.7f);

    private PlayerSkills skills;

    private void Start()
    {
        skills = PlayerSkills.Instance;
        if (skills == null)
        {
            gameObject.SetActive(false);
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            var skill = skills.All[i];
            slots[i].icon.sprite = skill.icon;
            slots[i].keyText.text = skill.key.ToString();
            slots[i].manaText.text = skill.rageCost > 0f ? "" : skill.manaCost.ToString("0");
        }
        skills.CastFailed += OnCastFailed;
    }

    private void OnDestroy()
    {
        if (skills != null) skills.CastFailed -= OnCastFailed;
    }

    private void Update()
    {
        if (skills == null || PlayerStats.Instance == null) return;

        for (int i = 0; i < slots.Length; i++)
        {
            var slot = slots[i];
            var skill = skills.All[i];
            float remaining = skill.Remaining;

            bool fury = skill.rageCost > 0f && BattleState.Instance != null;
            float lack = fury ? Mathf.Max(0f, 1f - BattleState.Instance.Rage / skill.rageCost) : 0f;
            slot.cooldown.fillAmount = Mathf.Max(lack, skill.cooldown > 0f ? remaining / skill.cooldown : 0f);

            // Chỉ đổi chữ khi số giây đổi, tránh dựng lại canvas mỗi frame
            int seconds = Mathf.CeilToInt(remaining);
            if (seconds != slot.shownSeconds)
            {
                slot.shownSeconds = seconds;
                slot.cooldownText.text = seconds > 0 ? seconds.ToString() : "";
            }

            bool ready = remaining <= 0f && lack <= 0f;
            if (ready && !slot.wasReady)
            {
                slot.root.DOKill(true);
                slot.root.DOPunchScale(Vector3.one * 0.15f, 0.25f, 6).SetLink(slot.root.gameObject);
            }
            slot.wasReady = ready;

            slot.icon.color = fury || PlayerStats.Instance.currentMana >= skill.manaCost ? Color.white : notEnoughMana;
        }
    }

    private void OnCastFailed(PlayerSkills.Skill skill)
    {
        int i = Array.IndexOf(skills.All, skill);
        if (i < 0 || i >= slots.Length) return;
        slots[i].root.DOKill(true);
        slots[i].root.DOShakeAnchorPos(0.2f, 6f, 30).SetLink(slots[i].root.gameObject);
    }
}
