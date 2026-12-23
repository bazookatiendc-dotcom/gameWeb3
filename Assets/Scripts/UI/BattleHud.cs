using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Phần HUD chỉ hiện khi đánh nhau: thanh máu boss, số chuỗi đòn và thanh nộ.</summary>
public class BattleHud : MonoBehaviour
{
    [Header("Boss")]
    [SerializeField] private CanvasGroup bossPanel;
    [SerializeField] private TextMeshProUGUI bossName;
    [SerializeField] private Image bossFill;
    [SerializeField] private Image bossTrail;

    [Header("Chuỗi đòn")]
    [SerializeField] private CanvasGroup comboPanel;
    [SerializeField] private TextMeshProUGUI comboText;
    [SerializeField] private TextMeshProUGUI comboNote;

    [Header("Nộ")]
    [SerializeField] private Image rageFill;
    [SerializeField] private Image rageGlow;

    private BattleState state;
    private BaseEnemy boss;
    private float shownHealth = 1f;
    private float lookAt;
    private int shownCombo;

    private void Start()
    {
        bossPanel.alpha = 0f;
        comboPanel.alpha = 0f;
        state = BattleState.Instance;
        if (state == null) return;
        state.Changed += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (state != null) state.Changed -= Refresh;
    }

    private void Refresh()
    {
        rageFill.fillAmount = state.Rage / BattleState.MaxRage;
        rageGlow.enabled = state.Rage >= BattleState.MaxRage;

        if (state.Combo == shownCombo) return;
        bool grew = state.Combo > shownCombo;
        shownCombo = state.Combo;
        if (shownCombo < 3)
        {
            if (!grew) comboPanel.DOFade(0f, 0.3f).SetLink(gameObject);
            return;
        }
        comboPanel.DOKill();
        comboPanel.alpha = 1f;
        comboText.text = shownCombo.ToString();
        comboText.color = Color.Lerp(new Color(1f, 0.95f, 0.75f), new Color(1f, 0.35f, 0.12f), shownCombo / 40f);
        comboNote.text = $"liên kích  +{Mathf.Min(30, shownCombo)}%";
        comboText.rectTransform.DOKill(true);
        comboText.rectTransform.DOPunchScale(Vector3.one * 0.3f, 0.18f, 4).SetLink(gameObject);
    }

    private void Update()
    {
        if (rageGlow.enabled)
        {
            var c = rageGlow.color;
            c.a = 0.35f + 0.3f * Mathf.Sin(Time.unscaledTime * 7f);
            rageGlow.color = c;
        }

        if (Time.unscaledTime >= lookAt)
        {
            lookAt = Time.unscaledTime + 0.25f;
            var now = BaseEnemy.EngagedBoss;
            if (now != boss)
            {
                boss = now;
                if (boss != null)
                {
                    bossName.text = $"{boss.DisplayName}  <size=70%>Cấp {boss.Level}</size>";
                    shownHealth = boss.HealthRatio;
                    bossTrail.fillAmount = shownHealth;
                }
            }
        }

        bossPanel.alpha = Mathf.MoveTowards(bossPanel.alpha, boss != null ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        if (boss == null) return;
        bossFill.fillAmount = boss.HealthRatio;
        shownHealth = Mathf.MoveTowards(shownHealth, boss.HealthRatio, Time.deltaTime * 0.35f);
        bossTrail.fillAmount = shownHealth;
    }
}
