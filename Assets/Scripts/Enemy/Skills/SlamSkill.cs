using System.Collections;
using UnityEngine;

/// <summary>Vòng đỏ hiện dưới đất rồi nổ. Dùng cho cú dậm của Minotaur, thiên thạch của boss và goblin thùng nổ.</summary>
public class SlamSkill : EnemySkill
{
    [Header("=== Vùng nổ ===")]
    [SerializeField] private SpriteFx telegraph;
    [SerializeField] private SpriteFx explosion;
    [SerializeField] private float radius = 2f;
    [SerializeField, Tooltip("true = nổ dưới chân nhân vật, false = nổ quanh quái")] private bool atPlayer = false;
    [SerializeField] private int strikes = 1;
    [SerializeField] private float interval = 0.45f;
    [SerializeField, Tooltip("Từ cú thứ hai rơi lệch ngẫu nhiên trong bán kính này, dùng cho mưa thiên thạch")] private float scatter = 0f;
    [SerializeField] private float shake = 0.3f;
    [SerializeField, Tooltip("Nổ xong quái chết theo")] private bool selfDestruct = false;

    protected override IEnumerator Perform(BaseEnemy owner)
    {
        owner.PlayAttackAnim();

        for (int i = 0; i < strikes; i++)
        {
            // Chạy trên chính component này để các vòng nổ gối lên nhau
            Vector2 center = atPlayer ? owner.PlayerPosition : (Vector2)transform.position;
            if (i > 0 && scatter > 0f) center += Random.insideUnitCircle * scatter;
            StartCoroutine(Strike(owner, center));
            if (i < strikes - 1) yield return new WaitForSeconds(interval);
        }

        yield return new WaitForSeconds(castTime + 0.4f);
    }

    private IEnumerator Strike(BaseEnemy owner, Vector2 center)
    {
        SpriteFxPlayer.Play(telegraph, center, 0f, radius * 2f, null, castTime);
        yield return new WaitForSeconds(castTime);
        if (owner.IsDead) yield break;

        SpriteFxPlayer.Play(explosion, center, 0f, radius * 2f);
        SpriteFxPlayer.Play(CombatFx.Instance.crack, center, 0f, radius * 0.6f);
        Sparks.Burst(center, Vector2.zero, new Color(1f, 0.55f, 0.2f), 14, 8f);
        PlaySfx();
        GameFeel.Shake(shake, 0.25f);

        if (Vector2.Distance(center, owner.PlayerPosition) <= radius)
            owner.HitPlayer(Damage(owner));

        if (selfDestruct) owner.Die();
    }
}
