using System.Collections;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth instance;

    [Header("Hồi phục")]
    [SerializeField] private float healInterval = 2f;
    [SerializeField, Tooltip("Cứ ngần này giây hồi 2% mana, ít nhất 1")] private float manaInterval = 5f;

    // Dù giáp cao tới đâu, đòn trúng vẫn mất ít nhất 20% sức đánh của quái (và không dưới 10, trừ khi quái yếu hơn)
    private const float MinDamage = 10f;
    private const float MinDamageRatio = 0.2f;

    public bool IsDead { get; private set; }
    public bool IsInvulnerable => Time.time < invulnerableUntil;

    private float invulnerableUntil;
    private float perfectUntil;
    private SpriteRenderer body;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        body = GetComponent<SpriteRenderer>();
        StartCoroutine(WaitForPlayerStats());
    }

    IEnumerator WaitForPlayerStats()
    {
        while (PlayerStats.Instance == null || PlayerStats.Instance.maxHp <= 0)
            yield return null;

        UpdateUI();
        StartCoroutine(PassiveHeal());
        StartCoroutine(PassiveMana());
    }

    // Lượng hồi = 1% máu tối đa, ít nhất 4
    IEnumerator PassiveHeal()
    {
        var wait = new WaitForSeconds(healInterval);
        while (true)
        {
            yield return wait;
            var stats = PlayerStats.Instance;
            if (IsDead || stats == null || stats.currentHp >= stats.MaxHp) continue;

            stats.currentHp = Mathf.Min(stats.currentHp + Mathf.Max(Mathf.FloorToInt(stats.MaxHp / 100f), 4), stats.MaxHp);
            UpdateUI();
        }
    }

    IEnumerator PassiveMana()
    {
        var wait = new WaitForSeconds(manaInterval);
        while (true)
        {
            yield return wait;
            var stats = PlayerStats.Instance;
            // Bình mana cho phép vượt mức tối đa, nên chỉ hồi khi đang thiếu chứ không cắt phần dư
            if (stats == null || stats.currentMana >= stats.MaxMana) continue;

            stats.currentMana = Mathf.Min(stats.currentMana + Mathf.Max(1f, Mathf.Floor(stats.MaxMana / 50f)), stats.MaxMana);
            UpdateUI();
        }
    }

    public bool TrySpendMana(float amount)
    {
        if (PlayerStats.Instance.currentMana < amount) return false;
        PlayerStats.Instance.currentMana -= amount;
        UpdateUI();
        return true;
    }

    public void MakeInvulnerable(float seconds) => invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);

    /// <summary>Đòn nào chạm vào nhân vật trong khoảng này thì tính là né hoàn hảo.</summary>
    public void OpenPerfectWindow(float seconds) => perfectUntil = Time.time + seconds;

    /// <summary>Trả về false nếu đòn không có tác dụng (đang lướt, đang hồi sinh).</summary>
    public bool TakeHit(float dmg)
    {
        // Đang nói chuyện thì không né được, nên quái gần đó cũng không đánh trúng
        if (DialogueManager.instance != null && DialogueManager.instance.isDialogueActive) return false;
        if (IsDead || PlayerStats.Instance == null) return false;
        if (IsInvulnerable)
        {
            if (Time.time < perfectUntil)
            {
                perfectUntil = 0f;
                BattleState.Instance?.OnPerfectDodge();
            }
            return false;
        }

        float least = Mathf.Max(Mathf.Min(MinDamage, dmg), dmg * MinDamageRatio);
        float finalDamage = Mathf.Round(Mathf.Max(dmg - PlayerStats.Instance.Defense, least));
        PlayerStats.Instance.currentHp = Mathf.Max(0f, PlayerStats.Instance.currentHp - finalDamage);

        DamagePopupPool.Instance?.ShowDamage((int)finalDamage, transform.position + Vector3.up * 0.5f, DamagePopup.PlayerHit);
        AudioManager.Instance?.PlaySFX(Sfx.PlayerHurt);
        GameFeel.Flash(body);
        GameFeel.Shake(0.2f, 0.2f);
        ScreenMood.Hurt(finalDamage / Mathf.Max(1f, PlayerStats.Instance.MaxHp));
        Sparks.Burst(transform.position, Vector2.zero, new Color(1f, 0.2f, 0.2f), 8, 5f);
        BattleState.Instance?.OnHurt();

        if (PlayerStats.Instance.currentHp <= 0f)
        {
            IsDead = true;
            PlayerStats.Instance.PlayerDead();
        }
        UpdateUI();
        return true;
    }

    public void Revive()
    {
        PlayerStats.Instance.currentHp = PlayerStats.Instance.MaxHp;
        IsDead = false;
        MakeInvulnerable(2f);
        UpdateUI();
    }

    public void UpdateUI() => HudUI.Instance?.Refresh();
}
