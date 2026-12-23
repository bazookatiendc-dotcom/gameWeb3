using System.Collections;
using UnityEngine;

/// <summary>Nhảy vọt lên rồi giáng xuống chỗ nhân vật đang đứng, vòng đỏ báo trước nơi rơi.</summary>
public class LeapSkill : EnemySkill
{
    [Header("=== Nhảy bổ ===")]
    [SerializeField] private float radius = 1.6f;
    [SerializeField] private float airTime = 0.65f;
    [SerializeField] private float height = 2.6f;
    [SerializeField, Tooltip("Số cú nhảy liên tiếp")] private int hops = 1;
    [SerializeField] private float shake = 0.3f;
    [SerializeField] private Color color = new Color(1f, 0.6f, 0.3f);
    [SerializeField, Tooltip("Tiếp đất thì bắn thêm một vòng đạn, 0 = không")] private int shards = 0;
    [SerializeField] private SpriteFx shard;

    public override bool Unstoppable => true;

    protected override IEnumerator Perform(BaseEnemy owner)
    {
        yield return new WaitForSeconds(castTime);
        for (int i = 0; i < hops; i++)
        {
            owner.FacePlayer();
            owner.PlayAttackAnim();
            Vector2 from = transform.position;
            Vector2 to = Vector2.MoveTowards(from, owner.PlayerPosition, maxRange + 1f);
            float air = airTime * owner.Haste;
            SpriteFxPlayer.Play(CombatFx.Instance.telegraph, to, 0f, radius * 2f, null, air);

            for (float t = 0f; t < air; t += Time.deltaTime)
            {
                float k = t / air;
                transform.position = (Vector3)(Vector2.Lerp(from, to, k) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * height)) + Vector3.forward * transform.position.z;
                yield return null;
            }
            transform.position = new Vector3(to.x, to.y, transform.position.z);
            Land(owner, to);
            yield return new WaitForSeconds(i < hops - 1 ? 0.2f : 0.45f);
        }
    }

    private void Land(BaseEnemy owner, Vector2 at)
    {
        var fx = CombatFx.Instance;
        SpriteFxPlayer.Play(fx.shockwave, at, 0f, radius * 0.6f)?.Tint(color);
        SpriteFxPlayer.Play(fx.crack, at + Vector2.down * 0.3f, 0f, radius * 0.6f);
        Sparks.Burst(at, Vector2.zero, color, 14, 8f);
        PlaySfx();
        GameFeel.Shake(shake, 0.25f);
        if (Vector2.Distance(at, owner.PlayerPosition) <= radius) owner.HitPlayer(Damage(owner));

        for (int i = 0; i < shards; i++)
            SkillProjectile.Fire(new SkillProjectile.Shot
            {
                visual = shard, impact = fx.puff, from = at, direction = Quaternion.Euler(0f, 0f, 360f * i / shards) * Vector2.right,
                speed = 6f, range = 6f, radius = 0.35f, scale = 1f, damage = Damage(owner) * 0.5f, tint = color
            });
    }
}
