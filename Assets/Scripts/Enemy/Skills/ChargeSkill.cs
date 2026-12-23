using System.Collections;
using UnityEngine;

/// <summary>Lấy đà rồi lao thẳng tới chỗ nhân vật đang đứng lúc lấy đà xong (goblin lao tới, slime nhảy vồ).</summary>
public class ChargeSkill : EnemySkill
{
    [Header("=== Lao tới ===")]
    [SerializeField] private float speed = 10f;
    [SerializeField] private float distance = 4f;
    [SerializeField] private float hitRadius = 0.7f;
    [SerializeField] private Color trail = new Color(1f, 0.4f, 0.3f, 0.5f);
    [SerializeField] private SpriteFx startFx;
    [SerializeField, Tooltip("Số lần lao liên tiếp")] private int repeats = 1;
    [SerializeField, Tooltip("Có thì vẽ vệt chém khi lao (hiệp sĩ)")] private SpriteFx slashFx;

    protected override IEnumerator Perform(BaseEnemy owner)
    {
        // Lùi nhẹ lấy đà, vừa báo trước vừa dễ nhìn
        Vector2 back = ((Vector2)transform.position - owner.PlayerPosition).normalized;
        for (float t = 0f; t < castTime; t += Time.deltaTime)
        {
            transform.position += (Vector3)(back * 0.6f * Time.deltaTime);
            yield return null;
        }

        for (int i = 0; i < repeats; i++)
        {
            if (i > 0) yield return new WaitForSeconds(castTime * 0.45f);
            yield return Rush(owner);
        }
        yield return new WaitForSeconds(0.35f); // sơ hở để người chơi phản công
    }

    private IEnumerator Rush(BaseEnemy owner)
    {

        owner.FacePlayer();
        owner.PlayAttackAnim();
        PlaySfx();
        SpriteFxPlayer.Play(startFx, transform.position);

        Vector2 direction = (owner.PlayerPosition - (Vector2)transform.position).normalized;
        if (slashFx != null) SpriteFxPlayer.Play(slashFx, transform.position, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, 1.2f, transform)?.Tint(trail);
        float nextTrail = 0f;
        bool hit = false;

        for (float moved = 0f; moved < distance;)
        {
            float step = speed * Time.deltaTime;
            transform.position += (Vector3)(direction * step);
            moved += step;

            if (moved >= nextTrail)
            {
                nextTrail += 0.5f;
                SpriteFxPlayer.PlayAfterImage(owner.Body, trail);
            }

            if (!hit && Vector2.Distance(transform.position, owner.PlayerPosition) <= hitRadius)
                hit = owner.HitPlayer(Damage(owner));

            yield return null;
        }
    }
}
