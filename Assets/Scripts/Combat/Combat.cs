using System.Collections.Generic;
using UnityEngine;

/// <summary>Các hàm gây sát thương dùng chung cho đòn đánh thường và chiêu thức của nhân vật.</summary>
public static class Combat
{
    private static readonly List<Collider2D> overlaps = new List<Collider2D>();

    private static ContactFilter2D EnemyFilter()
    {
        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(LayerMask.GetMask("Enemy"));
        return filter;
    }

    /// <summary>
    /// Đánh mọi quái trong vòng tròn, trả về số quái trúng đòn.
    /// alreadyHit giúp đòn kéo dài nhiều frame (lướt, đạn xuyên) chỉ trúng mỗi quái một lần.
    /// </summary>
    public static int HitEnemies(Vector2 center, float radius, float damage, float knockback,
        HashSet<IDamageable> alreadyHit = null, SpriteFx hitFx = null, Vector2? from = null, bool stagger = false)
    {
        Physics2D.OverlapCircle(center, radius, EnemyFilter(), overlaps);

        int count = 0;
        foreach (var col in overlaps)
            if (Hit(col, from ?? center, damage, knockback, alreadyHit, hitFx, stagger)) count++;

        if (count > 0) AudioManager.Instance?.PlaySFX(Sfx.Hit);
        return count;
    }

    public static bool Hit(Collider2D col, Vector2 from, float damage, float knockback,
        HashSet<IDamageable> alreadyHit = null, SpriteFx hitFx = null, bool stagger = false)
    {
        if (!col.TryGetComponent(out IDamageable target)) return false;
        if (alreadyHit != null && !alreadyHit.Add(target)) return false;

        Vector2 center = col.bounds.center;
        Vector2 push = center - from;
        push = push.sqrMagnitude > 0.0001f ? push.normalized : Vector2.zero;

        var state = BattleState.Instance;
        bool crit = false;
        if (state != null)
        {
            damage = state.Roll(damage, out crit);
            state.OnHit(crit);
            var tint = crit ? new Color(1f, 0.75f, 0.3f) : state.Tint;
            SpriteFxPlayer.Play(CombatFx.Instance.impact, center, Random.Range(0f, 360f), crit ? 1.25f : 0.75f)?.Tint(tint);
            Sparks.Burst(center, push, tint, crit ? 16 : 7, crit ? 10f : 7f);
        }
        SpriteFxPlayer.Play(hitFx, center, Random.Range(0f, 360f));
        if (crit)
        {
            GameFeel.HitStop(0.09f);
            GameFeel.Shake(0.22f, 0.2f);
        }
        target.TakeDamage(damage, push * knockback, crit, stagger);
        PlayerStats.Instance?.Leech(damage * Affixes.LeechRate);
        return true;
    }
}

/// <summary>Vị trí của từng âm thanh trong AudioManager.sfxClips.</summary>
public static class Sfx
{
    public const int Slash = 0;
    public const int OpenChest = 1;
    public const int EnemyAttack = 2;
    public const int LevelUp = 3;
    public const int Click = 4;
    public const int Hit = 5;
    public const int Whirlwind = 6;
    public const int Dash = 7;
    public const int SwordWave = 8;
    public const int EnemyShoot = 9;
    public const int Explosion = 10;
    public const int PlayerHurt = 11;
    public const int NoMana = 12;
    public const int Pickup = 13;
    public const int Coin = 14;
    public const int Upgrade = 15;
    public const int Equip = 16;
    public const int Unlock = 17;
}
