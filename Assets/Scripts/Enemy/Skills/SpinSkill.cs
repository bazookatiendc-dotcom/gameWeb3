using System.Collections;
using UnityEngine;

/// <summary>Xoay vũ khí liên tục và đuổi theo nhân vật, ai đứng trong tầm thì dính nhiều nhịp.</summary>
public class SpinSkill : EnemySkill
{
    [Header("=== Xoay ===")]
    [SerializeField] private float radius = 1.7f;
    [SerializeField] private float seconds = 2f;
    [SerializeField] private float speed = 4.2f;
    [SerializeField] private float tick = 0.35f;
    [SerializeField] private Color color = new Color(1f, 0.45f, 0.3f);

    public override bool Unstoppable => true;

    protected override IEnumerator Perform(BaseEnemy owner)
    {
        SpriteFxPlayer.Play(CombatFx.Instance.telegraph, transform.position, 0f, radius * 2f, transform, castTime);
        yield return new WaitForSeconds(castTime);

        float next = 0f;
        int turn = 0;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            transform.position = (Vector3)Vector2.MoveTowards(transform.position, owner.PlayerPosition, speed * Time.deltaTime) + Vector3.forward * transform.position.z;
            if (t >= next)
            {
                next += tick;
                owner.PlayAttackAnim();
                PlaySfx();
                float scale = radius / 1.5f;
                SpriteFxPlayer.Play(CombatFx.Instance.slash, transform.position, turn * 130f, scale, transform)?.Tint(color);
                SpriteFxPlayer.Play(CombatFx.Instance.slash, transform.position, turn * 130f + 180f, scale, transform)?.Tint(color);
                turn++;
                if (Vector2.Distance(transform.position, owner.PlayerPosition) <= radius) owner.HitPlayer(Damage(owner));
            }
            yield return null;
        }
        yield return new WaitForSeconds(0.9f); // chóng mặt, đây là lúc phản công
    }
}
