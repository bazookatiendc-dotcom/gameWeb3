using System.Collections;
using UnityEngine;

/// <summary>Bắn đạn ra khắp vòng tròn, nhiều đợt xoay dần thành hình xoắn ốc. Người chơi phải luồn qua kẽ hở.</summary>
public class RingShotSkill : EnemySkill
{
    [Header("=== Vòng đạn ===")]
    [SerializeField] private SpriteFx projectile;
    [SerializeField] private SpriteFx impact;
    [SerializeField] private int count = 10;
    [SerializeField] private int waves = 1;
    [SerializeField, Tooltip("Mỗi đợt xoay thêm bao nhiêu độ")] private float twist = 12f;
    [SerializeField] private float interval = 0.35f;
    [SerializeField] private float speed = 5f;
    [SerializeField] private float range = 9f;
    [SerializeField] private float radius = 0.35f;
    [SerializeField] private float scale = 1f;
    [SerializeField, Tooltip("Để trong suốt thì dùng màu gốc của viên đạn")] private Color color = Color.clear;

    protected override IEnumerator Perform(BaseEnemy owner)
    {
        owner.PlayAttackAnim();
        for (float t = 0f; t < castTime; t += 0.12f)
        {
            Sparks.Embers(transform.position, 0.7f, color.a > 0f ? color : new Color(1f, 0.6f, 0.3f), 4);
            yield return new WaitForSeconds(0.12f);
        }

        float start = Random.Range(0f, 360f);
        for (int w = 0; w < waves; w++)
        {
            PlaySfx();
            for (int i = 0; i < count; i++)
                SkillProjectile.Fire(new SkillProjectile.Shot
                {
                    visual = projectile, impact = impact, from = transform.position,
                    direction = Quaternion.Euler(0f, 0f, start + w * twist + 360f * i / count) * Vector2.right,
                    speed = speed, range = range, radius = radius, scale = scale, damage = Damage(owner), tint = color
                });
            if (w < waves - 1) yield return new WaitForSeconds(interval);
        }
        yield return new WaitForSeconds(0.4f);
    }
}
