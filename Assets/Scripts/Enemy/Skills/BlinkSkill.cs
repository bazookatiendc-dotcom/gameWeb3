using System.Collections;
using UnityEngine;

/// <summary>Biến mất rồi hiện ra sau lưng nhân vật và chém ngay. Nghe tiếng là phải né.</summary>
public class BlinkSkill : EnemySkill
{
    [Header("=== Dịch chuyển ===")]
    [SerializeField] private float behind = 1.4f;
    [SerializeField, Tooltip("Hiện ra xong bao lâu thì chém")] private float delay = 0.4f;
    [SerializeField] private float radius = 1.7f;
    [SerializeField] private int repeats = 1;
    [SerializeField] private Color color = new Color(0.8f, 0.45f, 1f);

    public override bool Unstoppable => true;

    protected override IEnumerator Perform(BaseEnemy owner)
    {
        var fx = CombatFx.Instance;
        yield return new WaitForSeconds(castTime);
        for (int i = 0; i < repeats; i++)
        {
            SpriteFxPlayer.PlayAfterImage(owner.Body, color, 0.4f);
            SpriteFxPlayer.Play(fx.puff, transform.position)?.Tint(color);
            Vector2 player = owner.PlayerPosition;
            Vector2 side = i % 2 == 0 ? player - (Vector2)transform.position : Random.insideUnitCircle;
            transform.position = (Vector3)(player + (side.sqrMagnitude < 0.01f ? Vector2.right : side.normalized) * behind) + Vector3.forward * transform.position.z;
            SpriteFxPlayer.Play(fx.puff, transform.position)?.Tint(color);
            AudioManager.Instance?.PlaySFX(Sfx.Dash);
            owner.FacePlayer();
            SpriteFxPlayer.Play(fx.telegraph, transform.position, 0f, radius * 2f, null, delay);
            owner.PlayAttackAnim();
            yield return new WaitForSeconds(delay);

            Vector2 way = owner.PlayerPosition - (Vector2)transform.position;
            SpriteFxPlayer.Play(fx.slash, transform.position, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, radius / 1.4f)?.Tint(color);
            PlaySfx();
            if (way.magnitude <= radius) owner.HitPlayer(Damage(owner));
            yield return new WaitForSeconds(0.25f);
        }
        yield return new WaitForSeconds(0.4f);
    }
}
