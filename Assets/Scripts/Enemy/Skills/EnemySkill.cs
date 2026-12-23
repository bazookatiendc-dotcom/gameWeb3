using System.Collections;
using UnityEngine;

/// <summary>
/// Chiêu thức của quái. Gắn lên cùng object với NormalEnemy hoặc QuestEnemy, BaseEnemy sẽ tự dùng
/// khi nhân vật ở trong khoảng minRange - maxRange và chiêu đã hồi.
/// </summary>
public abstract class EnemySkill : MonoBehaviour
{
    [Header("=== Điều kiện ===")]
    [SerializeField] protected float minRange = 0f;
    [SerializeField] protected float maxRange = 5f;
    [SerializeField] protected float cooldown = 6f;
    [SerializeField, Tooltip("Boss phải nổi giận tới mức này mới dùng: 0 = luôn dùng, 1 = dưới 60% máu, 2 = dưới 30%")] protected int minPhase = 0;

    [Header("=== Ra đòn ===")]
    [SerializeField, Tooltip("Thời gian báo trước để người chơi kịp né")]
    protected float castTime = 0.6f;
    [SerializeField, Tooltip("Nhân với Attack Damage của quái")]
    protected float damageMultiplier = 1.5f;
    [SerializeField] protected int sfx = Sfx.EnemyShoot;

    private float readyAt;

    // Lệch nhau một chút để cả bầy không ra chiêu cùng lúc
    protected virtual void OnEnable() => readyAt = Time.time + Random.Range(0.5f, cooldown * 0.5f);

    public bool CanCast(BaseEnemy owner, float distance) =>
        Time.time >= readyAt && owner.Phase >= minPhase && distance >= minRange && distance <= maxRange && Ready(owner);

    /// <summary>Điều kiện riêng của từng chiêu, ví dụ còn chỗ để gọi thêm lính.</summary>
    protected virtual bool Ready(BaseEnemy owner) => true;
    /// <summary>true = đòn nặng của nhân vật không cắt ngang được (đang nhảy trên không, đang xoay).</summary>
    public virtual bool Unstoppable => false;

    public IEnumerator Cast(BaseEnemy owner)
    {
        readyAt = Time.time + cooldown * owner.Haste * Random.Range(0.85f, 1.15f);
        yield return Perform(owner);
    }

    protected abstract IEnumerator Perform(BaseEnemy owner);

    protected float Damage(BaseEnemy owner) => owner.AttackPower * damageMultiplier;
    protected void PlaySfx() => AudioManager.Instance?.PlaySFX(sfx);
}
