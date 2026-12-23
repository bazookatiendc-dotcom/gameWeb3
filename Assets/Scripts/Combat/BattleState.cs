using System;
using UnityEngine;

/// <summary>Nhịp chiến đấu của nhân vật: chuỗi đòn, tỉ lệ chí mạng và thanh nộ để dùng tuyệt kỹ.</summary>
public class BattleState : MonoBehaviour
{
    public const float MaxRage = 100f;
    private const float ComboSeconds = 3f;
    private const float BaseCritChance = 0.08f;
    private const float CritMultiplier = 1.8f;
    private const int HitsPerWear = 60;   // chém trúng ngần này lần thì vũ khí mòn 1
    private const int HurtsPerWear = 12;  // trúng đòn ngần này lần thì giáp, khiên, mũ... mòn 1

    public static BattleState Instance { get; private set; }

    public int Combo { get; private set; }
    public float Rage { get; private set; }
    /// <summary>Màu vệt chém của trang phục đang mặc.</summary>
    public Color Tint { get; set; } = new Color(1f, 0.5f, 0.2f);
    public event Action Changed;

    private float comboUntil;
    private int hitsLanded;
    private int hitsTaken;
    private float sureCritUntil;

    private void Awake() => Instance = this;

    private void Update()
    {
        if (Combo == 0 || Time.time < comboUntil) return;
        Combo = 0;
        Changed?.Invoke();
    }

    public float CritChance => BaseCritChance + Talents.Bonus(Talents.Kind.Crit);

    /// <summary>Sát thương thật của một đòn: chuỗi càng dài càng mạnh (tối đa +30%), có thể chí mạng.</summary>
    public float Roll(float damage, out bool crit)
    {
        crit = Time.time < sureCritUntil || UnityEngine.Random.value < CritChance;
        return damage * (1f + Mathf.Min(0.3f, Combo * 0.01f)) * UnityEngine.Random.Range(0.93f, 1.07f) * (crit ? CritMultiplier : 1f);
    }

    public void OnHit(bool crit)
    {
        Combo++;
        if (++hitsLanded % HitsPerWear == 0) PlayerGear.Instance?.WearDown(true, 1);
        comboUntil = Time.time + ComboSeconds;
        AddRage(crit ? 4f : 2f);
    }

    public void OnKill(BaseEnemy enemy)
    {
        AddRage(enemy.IsElite ? 30f : 6f);
        Bounties.OnKill(enemy);
    }
    public void OnHurt()
    {
        AddRage(4f);
        if (++hitsTaken % HurtsPerWear == 0) PlayerGear.Instance?.WearDown(false, 1);
    }

    public void OnPerfectDodge()
    {
        sureCritUntil = Time.time + 2f;
        GameFeel.SlowMo(0.3f, 0.45f);
        AudioManager.Instance?.PlaySFX(Sfx.Unlock);
        DamagePopupPool.Instance?.ShowText("Né hoàn hảo!", transform.position + Vector3.up * 1.1f, new Color(0.55f, 0.95f, 1f), 0.9f);
        SpriteFxPlayer.Play(CombatFx.Instance.shockwave, transform.position, 0f, 0.8f)?.Tint(new Color(0.5f, 0.9f, 1f));
        AddRage(15f);
    }

    public void AddRage(float amount)
    {
        Rage = Mathf.Clamp(Rage + amount * (amount > 0f ? 1f + Talents.Bonus(Talents.Kind.Rage) : 1f), 0f, MaxRage);
        Changed?.Invoke();
    }

    public bool SpendRage(float amount)
    {
        if (Rage < amount) return false;
        AddRage(-amount);
        return true;
    }
}
