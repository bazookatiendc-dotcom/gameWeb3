using UnityEngine;

public interface IDamageable
{
    /// <param name="knockback">Hướng và lực đẩy lùi, để trống nếu đòn đánh không đẩy.</param>
    /// <param name="crit">Đòn chí mạng, chỉ khác ở cách hiện số.</param>
    /// <param name="stagger">Đòn nặng, cắt ngang được động tác của quái thường.</param>
    void TakeDamage(float damage, Vector2 knockback = default, bool crit = false, bool stagger = false);
}

public interface IKillable
{
    string GetKillID();
    void Die();
}
