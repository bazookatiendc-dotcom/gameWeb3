using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Chiêu của nhân vật: Q xoáy kiếm, E lướt chém, R sóng kiếm bay về phía chuột, C tuyệt kỹ dùng nộ, và Space né.
/// </summary>
public class PlayerSkills : MonoBehaviour
{
    public static PlayerSkills Instance { get; private set; }

    [Serializable]
    public class Skill
    {
        public string displayName;
        public KeyCode key;
        public Sprite icon;
        public float manaCost;
        public float cooldown;
        [Tooltip("Lớn hơn 0 = dùng thanh nộ thay cho mana")] public float rageCost;
        [Tooltip("Nhân với sức đánh của nhân vật")] public float damageMultiplier = 1f;
        public SpriteFx fx;

        [NonSerialized] public float readyAt;
        public float Remaining => Mathf.Max(0f, readyAt - Time.time);
    }

    [Header("=== Q: Xoáy kiếm ===")]
    [SerializeField] private Skill whirlwind = new Skill { displayName = "Xoáy kiếm", key = KeyCode.Q, manaCost = 2, cooldown = 4, damageMultiplier = 1.5f };
    [SerializeField] private float whirlwindRadius = 2.2f;

    [Header("=== E: Lướt ===")]
    [SerializeField] private Skill dash = new Skill { displayName = "Lướt", key = KeyCode.E, manaCost = 1, cooldown = 3, damageMultiplier = 1f };
    [SerializeField] private float dashDistance = 4f;
    [SerializeField] private float dashTime = 0.18f;
    [SerializeField] private Color afterImage = new Color(0.4f, 0.8f, 1f, 0.6f);

    [Header("=== R: Sóng kiếm ===")]
    [SerializeField] private Skill swordWave = new Skill { displayName = "Sóng kiếm", key = KeyCode.R, manaCost = 6, cooldown = 10, damageMultiplier = 3f };
    [SerializeField] private SpriteFx swordWaveCastFx;
    [SerializeField] private float swordWaveRange = 9f;
    [SerializeField] private float swordWaveSpeed = 14f;

    [Header("=== C: Thiên lôi ===")]
    [SerializeField] private Skill ultimate = new Skill { displayName = "Thiên lôi", key = KeyCode.C, rageCost = 100, cooldown = 3, damageMultiplier = 1f };
    [SerializeField] private float ultimateRadius = 6f;

    [Header("=== Space: Né ===")]
    [SerializeField] private float dodgeDistance = 3f;
    [SerializeField] private float dodgeTime = 0.22f;
    [SerializeField] private float dodgeCooldown = 0.8f;
    [SerializeField, Tooltip("Đòn quái chạm vào trong khoảng này sau khi né thì là né hoàn hảo")] private float perfectWindow = 0.24f;

    [Header("=== Chung ===")]
    [SerializeField] private SpriteFx hitFx;

    public Skill[] All { get; private set; }

    /// <summary>Bấm chiêu nhưng chưa hồi hoặc thiếu mana, để thanh chiêu báo cho người chơi.</summary>
    public event Action<Skill> CastFailed;

    private readonly HashSet<IDamageable> alreadyHit = new HashSet<IDamageable>();
    private PlayerMovement movement;
    private SpriteRenderer body;
    private Rigidbody2D rb;
    private HeroAnimator hero;
    private Player_Combat combat;
    private float dodgeReadyAt;

    /// <summary>Đang lướt, né hoặc tung tuyệt kỹ: không đánh thường được.</summary>
    public bool Busy { get; private set; }

    private void Awake()
    {
        Instance = this;
        All = new[] { whirlwind, dash, swordWave, ultimate };
        movement = GetComponent<PlayerMovement>();
        body = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        hero = GetComponent<HeroAnimator>();
        combat = GetComponent<Player_Combat>();
    }

    private void Update()
    {
        if (Busy || PlayerStats.Instance == null || PlayerHealth.instance == null || PlayerHealth.instance.IsDead) return;
        if (UIWindow.InputBlocked) return;

        if (Input.GetKeyDown(KeyCode.Space) && Time.time >= dodgeReadyAt) StartCoroutine(Dodge());
        else if (Input.GetKeyDown(whirlwind.key) && TryUse(whirlwind)) StartCoroutine(Whirlwind());
        else if (Input.GetKeyDown(dash.key) && TryUse(dash)) StartCoroutine(Dash());
        else if (Input.GetKeyDown(swordWave.key) && TryUse(swordWave)) SwordWave();
        else if (Input.GetKeyDown(ultimate.key) && TryUse(ultimate)) StartCoroutine(Ultimate());
    }

    private bool TryUse(Skill skill)
    {
        if (skill.Remaining > 0f || !(skill.rageCost > 0f ? BattleState.Instance.SpendRage(skill.rageCost) : PlayerHealth.instance.TrySpendMana(skill.manaCost)))
        {
            AudioManager.Instance?.PlaySFX(Sfx.NoMana);
            CastFailed?.Invoke(skill);
            return false;
        }
        skill.readyAt = Time.time + skill.cooldown;
        return true;
    }

    private static float Damage(Skill skill) => PlayerStats.Instance.Attack * skill.damageMultiplier;

    private IEnumerator Whirlwind()
    {
        AudioManager.Instance?.PlaySFX(Sfx.Whirlwind);
        SpriteFxPlayer.Play(whirlwind.fx, transform.position, 0f, whirlwindRadius * 2f, transform);
        SpriteFxPlayer.Play(CombatFx.Instance.shockwave, transform.position, 0f, whirlwindRadius * 0.55f)?.Tint(BattleState.Instance.Tint);
        hero.Play(HeroAnimator.Clip.Attack1, 1.6f);

        // Đánh hai nhịp theo vòng xoáy, mỗi nhịp một nửa sát thương
        float facing = Mathf.Sign(transform.localScale.x);
        for (int i = 0; i < 2; i++)
        {
            facing = -facing;
            movement.Face(facing);
            SpriteFxPlayer.Play(CombatFx.Instance.slash, transform.position, i * 180f, 1.4f, transform)?.Tint(BattleState.Instance.Tint);
            if (Combat.HitEnemies(transform.position, whirlwindRadius, Damage(whirlwind) * 0.5f, 7f, null, hitFx, null, true) > 0)
            {
                GameFeel.HitStop(0.05f);
                GameFeel.Shake(0.2f, 0.2f);
            }
            yield return new WaitForSeconds(0.14f);
        }
    }

    private IEnumerator Dash()
    {
        Busy = true;
        movement.enabled = false;
        hero.Play(HeroAnimator.Clip.Attack2, 1.2f);
        PlayerHealth.instance.MakeInvulnerable(dashTime + 0.1f);
        AudioManager.Instance?.PlaySFX(Sfx.Dash);
        SpriteFxPlayer.Play(dash.fx, transform.position);

        alreadyHit.Clear();
        Vector2 direction = movement.LastDirection;
        if (direction.x != 0f) movement.Face(direction.x);

        // Dùng MovePosition trong nhịp vật lý để tường vẫn chặn được, không lướt xuyên núi
        var wait = new WaitForFixedUpdate();
        for (float t = 0f; t < dashTime; t += Time.fixedDeltaTime)
        {
            SpriteFxPlayer.PlayAfterImage(body, afterImage);
            rb.MovePosition(rb.position + direction * (dashDistance / dashTime * Time.fixedDeltaTime));
            if (Combat.HitEnemies(rb.position, 0.8f, Damage(dash), 3f, alreadyHit, hitFx) > 0)
                GameFeel.Shake(0.12f);
            yield return wait;
        }

        SpriteFxPlayer.Play(CombatFx.Instance.slash, transform.position, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, 1.3f)?.Tint(BattleState.Instance.Tint);
        movement.enabled = true;
        Busy = false;
    }

    // Né không tốn gì ngoài thời gian hồi. Né đúng lúc đòn chạm tới thì cả trận chậm lại và đòn sau chắc chắn chí mạng.
    private IEnumerator Dodge()
    {
        Busy = true;
        dodgeReadyAt = Time.time + dodgeCooldown;
        movement.enabled = false;
        PlayerHealth.instance.MakeInvulnerable(dodgeTime + 0.08f);
        PlayerHealth.instance.OpenPerfectWindow(perfectWindow);
        AudioManager.Instance?.PlaySFX(Sfx.Dash);
        hero.Play(HeroAnimator.Clip.Fall, 1.2f);
        SpriteFxPlayer.Play(dash.fx, transform.position, 0f, 0.6f);

        Vector2 direction = movement.LastInput != Vector2.zero ? movement.LastInput.normalized : movement.LastDirection;
        if (direction.x != 0f) movement.Face(direction.x);
        var ghost = BattleState.Instance.Tint;
        ghost.a = 0.45f;
        var wait = new WaitForFixedUpdate();
        for (float t = 0f; t < dodgeTime; t += Time.fixedDeltaTime)
        {
            SpriteFxPlayer.PlayAfterImage(body, ghost, 0.2f);
            float ease = Mathf.Lerp(1.5f, 0.5f, t / dodgeTime); // vọt nhanh lúc đầu rồi hãm lại
            rb.MovePosition(rb.position + direction * (dodgeDistance / dodgeTime * ease * Time.fixedDeltaTime));
            yield return wait;
        }

        hero.Stop();
        movement.enabled = true;
        Busy = false;
    }

    // Trời tối lại, sét đánh dồn dập vào quái xung quanh rồi kết thúc bằng một cú nổ lớn
    private IEnumerator Ultimate()
    {
        Busy = true;
        movement.enabled = false;
        var tint = BattleState.Instance.Tint;
        var fx = CombatFx.Instance;
        PlayerHealth.instance.MakeInvulnerable(2.2f);
        GameFeel.Darken(1.7f);
        GameFeel.SlowMo(0.3f, 0.35f);
        GameFeel.Punch(0.12f, 0.6f);
        AudioManager.Instance?.PlaySFX(Sfx.LevelUp);
        hero.Play(HeroAnimator.Clip.Jump, 0.4f);
        Sparks.Embers(transform.position, 1.2f, tint, 40);
        yield return new WaitForSeconds(0.25f);

        float power = Damage(ultimate);
        for (int i = 0; i < 9; i++)
        {
            var target = BaseEnemy.RandomNear(transform.position, ultimateRadius);
            Vector2 at = target != null ? (Vector2)target.transform.position : (Vector2)transform.position + UnityEngine.Random.insideUnitCircle * ultimateRadius * 0.7f;
            SpriteFxPlayer.Play(fx.thunder, at + Vector2.up * 2.6f, 0f, 1f)?.Tint(Color.Lerp(tint, Color.white, 0.35f));
            SpriteFxPlayer.Play(fx.shockwave, at, 0f, 0.6f)?.Tint(tint);
            Sparks.Burst(at, Vector2.zero, tint, 9, 8f);
            AudioManager.Instance?.PlaySFX(i % 2 == 0 ? Sfx.Explosion : Sfx.Hit);
            GameFeel.Shake(0.22f, 0.15f);
            Combat.HitEnemies(at, 1.2f, power * 0.8f, 1.5f, null, hitFx, null, true);
            yield return new WaitForSeconds(0.11f);
        }

        hero.Play(HeroAnimator.Clip.Attack3, 1.5f);
        yield return new WaitForSeconds(0.16f);
        SpriteFxPlayer.Play(fx.shockwave, transform.position, 0f, 3f)?.Tint(tint);
        SpriteFxPlayer.Play(fx.crack, transform.position + Vector3.down * 0.5f, 0f, 2.2f);
        Sparks.Burst(transform.position, Vector2.zero, tint, 50, 14f, 0.16f);
        AudioManager.Instance?.PlaySFX(Sfx.Explosion);
        GameFeel.Shake(0.6f, 0.45f);
        if (Combat.HitEnemies(transform.position, ultimateRadius * 0.85f, power * 3.5f, 13f, null, hitFx, null, true) > 0) GameFeel.HitStop(0.12f);
        yield return new WaitForSeconds(0.2f);

        movement.enabled = true;
        Busy = false;
    }

    private void SwordWave()
    {
        Vector2 from = transform.position;
        Vector2 aim = combat.AimDirection();

        movement.Face(aim.x);
        hero.Play(HeroAnimator.Clip.Attack3, 1.7f);
        SpriteFxPlayer.Play(CombatFx.Instance.slash, from, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg, 1.6f)?.Tint(BattleState.Instance.Tint);
        AudioManager.Instance?.PlaySFX(Sfx.SwordWave);
        SpriteFxPlayer.Play(swordWaveCastFx, from, 0f, 1f, transform);
        GameFeel.Shake(0.15f, 0.2f);

        SkillProjectile.Fire(new SkillProjectile.Shot
        {
            visual = swordWave.fx,
            impact = hitFx,
            from = from + aim * 0.6f,
            direction = aim,
            speed = swordWaveSpeed,
            range = swordWaveRange,
            radius = 0.9f,
            tint = Color.Lerp(BattleState.Instance.Tint, Color.white, 0.3f),
            damage = Damage(swordWave),
            knockback = 6f,
            fromPlayer = true
        });
    }

    private void OnDisable()
    {
        // Coroutine bị ngắt giữa chừng thì phải trả lại quyền di chuyển
        if (movement != null) movement.enabled = true;
        Busy = false;
    }
}
