using System.Collections;
using UnityEngine;

/// <summary>Vạch đỏ kéo dài về phía nhân vật, rồi lửa hoặc sét nổ lần lượt dọc theo vạch.</summary>
public class LaneSkill : EnemySkill
{
    [Header("=== Vạch nổ ===")]
    [SerializeField] private SpriteFx blast;
    [SerializeField] private Color color = Color.white;
    [SerializeField, Tooltip("Dời hình nổ lên trên, vì cột lửa và tia sét có tâm ở giữa hình")] private float lift = 1.6f;
    [SerializeField] private float blastScale = 1f;
    [SerializeField] private float length = 8f;
    [SerializeField] private float halfWidth = 0.75f;
    [SerializeField, Tooltip("Số vạch xòe ra như nan quạt")] private int lanes = 1;
    [SerializeField] private float fan = 30f;
    [SerializeField] private float travel = 0.05f;

    protected override IEnumerator Perform(BaseEnemy owner)
    {
        owner.FacePlayer();
        owner.PlayAttackAnim();
        Vector2 from = transform.position;
        float aim = Vector2.SignedAngle(Vector2.right, owner.PlayerPosition - from);

        for (int i = 0; i < lanes; i++)
            StartCoroutine(Lane(owner, from, aim + (lanes > 1 ? Mathf.Lerp(-fan, fan, i / (lanes - 1f)) : 0f)));
        yield return new WaitForSeconds(castTime + 0.5f);
    }

    private IEnumerator Lane(BaseEnemy owner, Vector2 from, float angle)
    {
        Vector2 way = Quaternion.Euler(0f, 0f, angle) * Vector2.right;
        var mark = SpriteFxPlayer.Play(CombatFx.Instance.lane, from + way * (length / 2f), angle, 1f, null, castTime);
        if (mark != null) mark.transform.localScale = new Vector3(length, halfWidth * 2f, 1f);
        yield return new WaitForSeconds(castTime);
        if (owner.IsDead) yield break;

        PlaySfx();
        GameFeel.Shake(0.3f, 0.3f);
        bool hit = false;
        float step = halfWidth * 1.5f;
        for (float d = step; d <= length; d += step)
        {
            Vector2 at = from + way * d;
            SpriteFxPlayer.Play(blast, at + Vector2.up * lift * blastScale, 0f, blastScale)?.Tint(color);
            Sparks.Burst(at, Vector2.up, color == Color.white ? new Color(1f, 0.5f, 0.2f) : color, 4, 6f);
            if (!hit && Vector2.Distance(at, owner.PlayerPosition) <= halfWidth + 0.25f) hit = owner.HitPlayer(Damage(owner));
            yield return new WaitForSeconds(travel);
        }
    }
}
