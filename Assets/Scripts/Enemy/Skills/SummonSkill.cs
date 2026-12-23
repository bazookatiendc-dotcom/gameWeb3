using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Gọi thêm lính yếu. Lính biến mất khi chủ chết hoặc bỏ cuộc.</summary>
public class SummonSkill : EnemySkill
{
    [Header("=== Gọi lính ===")]
    [SerializeField] private GameObject minion;
    [SerializeField] private int count = 2;
    [SerializeField] private int maxAlive = 4;
    [SerializeField, Range(0f, 1f), Tooltip("Máu lính so với máu tối đa của chủ")] private float hpPortion = 0.06f;
    [SerializeField, Range(0f, 1f)] private float damagePortion = 0.45f;
    [SerializeField] private Color color = new Color(0.7f, 1f, 0.6f);

    private readonly List<GameObject> minions = new List<GameObject>();

    protected override bool Ready(BaseEnemy owner)
    {
        minions.RemoveAll(m => m == null);
        return minion != null && minions.Count < maxAlive;
    }

    protected override IEnumerator Perform(BaseEnemy owner)
    {
        owner.PlayAttackAnim();
        Sparks.Embers(transform.position, 1.2f, color, 24);
        yield return new WaitForSeconds(castTime);
        PlaySfx();
        for (int i = 0; i < count && minions.Count < maxAlive; i++)
        {
            Vector2 at = (Vector2)transform.position + Random.insideUnitCircle.normalized * 1.6f;
            SpriteFxPlayer.Play(CombatFx.Instance.puff, at)?.Tint(color);
            SpriteFxPlayer.Play(CombatFx.Instance.shockwave, at, 0f, 0.5f)?.Tint(color);
            var go = Instantiate(minion, at, Quaternion.identity, transform.parent);
            go.name = minion.name + " (lính)";
            if (go.TryGetComponent(out NormalEnemy enemy)) enemy.BecomeMinion(owner, hpPortion, damagePortion, owner.FullHealth);
            minions.Add(go);
            yield return new WaitForSeconds(0.15f);
        }
        yield return new WaitForSeconds(0.3f);
    }

    private void OnDisable()
    {
        foreach (var m in minions)
            if (m != null) Destroy(m);
        minions.Clear();
    }
}
