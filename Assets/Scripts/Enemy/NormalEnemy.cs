using UnityEngine;

/// <summary>
/// Enemy map bình thường. Set stats qua Inspector, không liên quan quest.
/// </summary>
public class NormalEnemy : BaseEnemy
{
    [Header("=== Stats ===")]
    [SerializeField] private int maxHealth = 60;
    [SerializeField] private float attackDamage = 8f;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float defense = 0f;
    [SerializeField] private int exp = 10;
    [SerializeField] private int coin = 10;

    protected override int MaxHealth => maxHealth;
    protected override float AttackDamage => attackDamage;
    protected override float AttackCooldown => attackCooldown;
    protected override float Defense => defense;

    /// <summary>Biến con vừa tạo thành lính triệu hồi: yếu hơn chủ, không cho xu và không rơi đồ.</summary>
    public void BecomeMinion(BaseEnemy master, float hpPortion, float damagePortion, int masterHealth)
    {
        maxHealth = Mathf.Max(1, Mathf.RoundToInt(masterHealth * hpPortion));
        attackDamage = Mathf.Max(1f, Mathf.Round(master.AttackPower * damagePortion));
        exp = 1;
        coin = 0;
        if (TryGetComponent(out LootDropper loot)) Destroy(loot);
        if (TryGetComponent(out EnemyDropper dropper)) Destroy(dropper);
        ResetHealth();
    }

    /// <summary>Đưa con vừa tạo vào đấu trường ở cấp mới. Có title thì thành boss của đợt. Không rơi đồ, thưởng do đấu trường trả.</summary>
    public void EnterArena(int newLevel, float hpScale, float attackScale, string title = null)
    {
        float k = newLevel * (newLevel + 1f) / (Level * (Level + 1f)); // cùng công thức sức mạnh với quái trên map
        maxHealth = Mathf.Max(1, Mathf.RoundToInt(maxHealth * k * hpScale));
        attackDamage = Mathf.Max(1f, Mathf.Round(attackDamage * k * attackScale));
        exp = Mathf.RoundToInt((1.1f * newLevel + 1.5f) * (title != null ? 6f : 1f));
        coin = 0;
        if (TryGetComponent(out LootDropper loot)) Destroy(loot);
        if (TryGetComponent(out EnemyDropper dropper)) Destroy(dropper);
        Enlist(newLevel, title);
        ResetHealth();
    }

    protected override void OnDeath()
    {
        PlayerStats.Instance.AddExp(exp);
        if (coin <= 0) return;
        PlayerStats.Instance.AddCoin(coin);
        DamagePopupPool.Instance?.ShowText($"+{coin} xu", transform.position + Vector3.up * 0.9f, DamagePopup.Coin);
        if (TryGetComponent(out EnemyDropper dropper)) dropper.Drop(transform.position);
    }
    public void SlashSFX()
    {
        AudioManager.Instance?.PlaySFX(Sfx.EnemyAttack);
    }
}