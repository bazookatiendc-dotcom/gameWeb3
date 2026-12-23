using System.Collections;
using UnityEngine;

/// <summary>Bắn một hoặc nhiều viên đạn về phía nhân vật.</summary>
public class ProjectileSkill : EnemySkill
{
    [Header("=== Đạn ===")]
    [SerializeField] private SpriteFx projectile;
    [SerializeField] private SpriteFx impact;
    [SerializeField] private int count = 1;
    [SerializeField, Tooltip("Tổng góc xòe của các viên đạn, tính bằng độ")] private float spread = 0f;
    [SerializeField, Tooltip("0 = bắn cùng lúc, lớn hơn 0 = bắn từng viên cách nhau ngần này giây")] private float interval = 0f;
    [SerializeField] private float speed = 7f;
    [SerializeField] private float range = 9f;
    [SerializeField] private float radius = 0.35f;
    [SerializeField] private float scale = 1f;

    protected override IEnumerator Perform(BaseEnemy owner)
    {
        owner.PlayAttackAnim();
        yield return new WaitForSeconds(castTime);

        for (int i = 0; i < count; i++)
        {
            if (i == 0 || interval > 0f) PlaySfx();
            owner.FacePlayer();

            Vector2 aim = owner.PlayerPosition - (Vector2)transform.position;
            float angle = count > 1 ? Mathf.Lerp(-spread / 2f, spread / 2f, i / (count - 1f)) : 0f;

            SkillProjectile.Fire(new SkillProjectile.Shot
            {
                visual = projectile,
                impact = impact,
                from = transform.position,
                direction = Quaternion.Euler(0f, 0f, angle) * aim,
                speed = speed,
                range = range,
                radius = radius,
                scale = scale,
                damage = Damage(owner)
            });

            if (interval > 0f) yield return new WaitForSeconds(interval);
        }

        yield return new WaitForSeconds(0.3f);
    }
}
