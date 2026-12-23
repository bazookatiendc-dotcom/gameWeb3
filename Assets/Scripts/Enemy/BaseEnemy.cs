using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Base class chứa toàn bộ AI, di chuyển, animation.
/// Subclass chỉ cần override stats và OnDeath().
/// Chiêu thức: gắn thêm component EnemySkill (ChargeSkill, ProjectileSkill, SlamSkill) lên cùng object.
/// </summary>
public abstract class BaseEnemy : MonoBehaviour, IDamageable, IKillable
{
    [Header("=== Danh tính ===")]
    [SerializeField, Tooltip("Tên loài, nhiệm vụ 'diệt N con' đếm theo tên này")] private string species;
    [SerializeField] private string displayName;
    [SerializeField, Tooltip("Chỉ để hiện cho người chơi biết sức quái")] private int level = 1;
    [SerializeField] private bool elite;
    [SerializeField, Tooltip("Boss: có thanh máu lớn trên màn hình và nổi giận khi còn 60% rồi 30% máu")] private bool boss;

    [Header("=== AI ===")]
    [SerializeField] private Transform player;
    [SerializeField] private float detectionRange = 6f;
    [SerializeField] private float attackRange = 1.2f;
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField, Tooltip("Quái đánh xa: đuổi tới khoảng cách này thì dừng lại, 0 = áp sát")]
    private float keepDistance = 0f;

    [Header("=== Cảm giác đánh ===")]
    [SerializeField, Range(0f, 1f), Tooltip("0 = bị đẩy lùi bình thường, 1 = không bị đẩy")]
    private float knockbackResistance = 0f;
    [SerializeField] private SpriteFx deathFx;

    [Header("=== Debug ===")]
    [SerializeField] private bool showAttackGizmos = true;

    // ── Stats do subclass cung cấp ───────────────────────────
    protected abstract int MaxHealth { get; }
    protected abstract float AttackDamage { get; }
    protected abstract float AttackCooldown { get; }
    protected abstract float Defense { get; }

    // ── Animator state names ─────────────────────────────────
    private const string StateIdle = "idle";
    private const string StateWalk = "Walk";
    private const string StateAttack = "Attack";
    private const string StateDie = "Die";

    private const float ProvokedRange = 15f;      // bị đánh từ xa thì đuổi theo dù ngoài tầm phát hiện
    private const float ProvokedSeconds = 5f;
    private const float SeparationRadius = 0.8f;  // khoảng cách tối thiểu giữa các quái đang đuổi
    private const float MaxAttackSeconds = 4f;    // phòng khi animation bị ngắt và không gọi EndAttack

    // ── Internal ─────────────────────────────────────────────
    private static readonly List<BaseEnemy> alive = new List<BaseEnemy>();

    private Animator anim;
    private SpriteRenderer body;
    private EnemySkill[] skills;
    private Vector3 startPosition;
    private Vector2 knockbackVelocity;

    private float attackTimer = 0f;
    private float attackStartedAt;
    private float provokedUntil;
    private int currentHealth;

    private bool isDead = false;
    private bool isAttacking = false;
    private bool isCasting = false;
    private EnemySkill casting;
    private Coroutine castRoutine;
    private float stunnedUntil;
    private float shieldedUntil;
    private int phase;

    [Header("=== HP Bar ===")]
    [SerializeField] private Transform hpBarFill;
    private float _hpBarFullScaleX;

    private enum AIState
    {
        Idle,
        Chase,
        Wait,   // đã trong tầm đánh, đứng chờ hồi chiêu
        Attack,
        Return
    }

    private AIState currentState = AIState.Idle;

    // ════════════════════════════════════════════════════════
    //  Unity lifecycle
    // ════════════════════════════════════════════════════════

    protected virtual void Awake()
    {
        anim = GetComponent<Animator>();
        body = GetComponent<SpriteRenderer>();
        skills = GetComponents<EnemySkill>();

        startPosition = transform.position;
        currentHealth = MaxHealth;

        if (player == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag("Player");
            if (go != null) player = go.transform;
        }
        if (hpBarFill != null)
            _hpBarFullScaleX = hpBarFill.localScale.x;
        if (!string.IsNullOrEmpty(displayName)) EnemyNameplate.Attach(this, hpBarFill);
    }

    protected virtual void OnEnable() => alive.Add(this);
    protected virtual void OnDisable() => alive.Remove(this);

    void Update()
    {
        if (isDead || player == null)
            return;

        ApplyKnockback();

        bool stunned = Time.time < stunnedUntil;
        anim.speed = stunned ? 0f : phase > 0 ? 1f + 0.12f * phase : 1f;
        if (stunned) return;

        if (attackTimer > 0f)
            attackTimer -= Time.deltaTime;

        if (isAttacking && Time.time - attackStartedAt > MaxAttackSeconds)
            isAttacking = false;

        // Đang đánh hoặc ra chiêu thì không xử lý state khác
        if (isAttacking || isCasting)
            return;

        float dist = Vector2.Distance(transform.position, player.position);
        bool playerAlive = PlayerHealth.instance == null || !PlayerHealth.instance.IsDead;
        float chaseRange = Time.time < provokedUntil ? ProvokedRange : detectionRange;

        if (playerAlive && dist <= chaseRange && TryCastSkill(dist))
        {
            SetState(AIState.Attack);
            return;
        }

        if (playerAlive && dist <= attackRange)
            SetState(attackTimer <= 0f ? AIState.Attack : AIState.Wait);
        else if (playerAlive && dist <= chaseRange)
            SetState(AIState.Chase);
        else if (currentState != AIState.Idle)
            SetState(AIState.Return);

        switch (currentState)
        {
            case AIState.Idle:
                PlayAnim(StateIdle);
                break;

            case AIState.Chase:
                if (dist > keepDistance)
                {
                    PlayAnim(StateWalk);
                    MoveToward(player.position);
                }
                else PlayAnim(StateIdle);
                KeepDistanceFromOthers();
                FlipToward(player.position);
                break;

            case AIState.Wait:
                PlayAnim(StateIdle);
                KeepDistanceFromOthers();
                FlipToward(player.position);
                break;

            case AIState.Attack:
                DoAttack();
                break;

            case AIState.Return:
                DoReturn();
                break;
        }
    }

    // ════════════════════════════════════════════════════════
    //  AI States
    // ════════════════════════════════════════════════════════

    void SetState(AIState next)
    {
        if (next == currentState) return;
        currentState = next;

        if (next == AIState.Return || next == AIState.Idle)
            CombatMusicManager.Instance?.ExitCombat(this);
        else
            CombatMusicManager.Instance?.EnterCombat(this);
    }

    void DoAttack()
    {
        FlipToward(player.position);
        attackTimer = AttackCooldown * Haste;
        attackStartedAt = Time.time;
        isAttacking = true;
        anim.Play(StateAttack, 0, 0f);
    }

    void DoReturn()
    {
        if (Vector2.Distance(transform.position, startPosition) > 0.05f)
        {
            PlayAnim(StateWalk);
            MoveToward(startPosition);
            FlipToward(startPosition);
        }
        else
        {
            transform.position = startPosition;
            attackTimer = 0f;
            SetState(AIState.Idle);
        }
    }

    // ════════════════════════════════════════════════════════
    //  Chiêu thức
    // ════════════════════════════════════════════════════════

    public string Species => species;
    public string DisplayName => displayName;
    public int Level => level;
    public bool IsElite => elite;
    public Vector2 PlayerPosition => player.position;
    public float AttackPower => AttackDamage;
    public int FullHealth => MaxHealth;
    public SpriteRenderer Body => body;
    public bool IsDead => isDead;

    private bool TryCastSkill(float dist)
    {
        foreach (var skill in skills)
        {
            if (!skill.CanCast(this, dist)) continue;
            castRoutine = StartCoroutine(CastRoutine(skill));
            return true;
        }
        return false;
    }

    private IEnumerator CastRoutine(EnemySkill skill)
    {
        isCasting = true;
        casting = skill;
        FlipToward(player.position);
        DamagePopupPool.Instance?.ShowText("!", transform.position + Vector3.up * 1.1f, DamagePopup.PlayerHit, 1.5f);
        yield return skill.Cast(this);
        anim.Play(StateIdle);
        attackTimer = Mathf.Max(attackTimer, 0.4f); // không đánh thường ngay sau khi ra chiêu
        isCasting = false;
        casting = null;
    }

    /// <summary>Quái thường trúng đòn nặng thì khựng lại, đang ra chiêu cũng bị cắt ngang. Tinh anh và boss không bị.</summary>
    private void Stagger()
    {
        if (elite || boss || (casting != null && casting.Unstoppable)) return;
        if (castRoutine != null) StopCoroutine(castRoutine);
        isCasting = isAttacking = false;
        casting = null;
        attackTimer = Mathf.Max(attackTimer, 0.5f);
        stunnedUntil = Time.time + 0.35f;
    }

    // Boss còn 60% rồi 30% máu thì nổi giận: miễn đòn một nhịp, đánh nhanh hơn và mở thêm chiêu (EnemySkill.minPhase)
    private void CheckPhase()
    {
        float ratio = (float)currentHealth / MaxHealth;
        int next = ratio <= 0.3f ? 2 : ratio <= 0.6f ? 1 : 0;
        if (next <= phase) return;
        phase = next;
        shieldedUntil = Time.time + 1f;
        var fx = CombatFx.Instance;
        var red = new Color(1f, 0.25f, 0.15f);
        SpriteFxPlayer.Play(fx.shockwave, transform.position, 0f, 2f)?.Tint(red);
        SpriteFxPlayer.Play(fx.crack, transform.position + Vector3.down * 0.6f, 0f, 1.8f);
        Sparks.Embers(transform.position, 1.6f, red, 50);
        DamagePopupPool.Instance?.ShowText(phase == 1 ? "Nổi giận!" : "Cuồng bạo!", transform.position + Vector3.up * 1.8f, red, 1.7f);
        AudioManager.Instance?.PlaySFX(Sfx.Explosion);
        GameFeel.Shake(0.45f, 0.5f);
        GameFeel.SlowMo(0.35f, 0.4f);
        if (Vector2.Distance(transform.position, player.position) < 3f && player.TryGetComponent(out PlayerMovement move))
            move.Push(((Vector2)(player.position - transform.position)).normalized * 2.5f, 0.2f);
    }

    /// <summary>Hệ số thời gian hồi đòn, boss càng giận hồi càng nhanh.</summary>
    public float Haste => 1f - 0.18f * phase;
    public int Phase => phase;
    public bool IsBoss => boss;
    public float HealthRatio => Mathf.Clamp01((float)currentHealth / MaxHealth);
    public Vector3 Home => startPosition;

    /// <summary>Gọi sau khi đổi chỉ số lúc đang chơi (lính được triệu hồi, hiệp sĩ tái đấu).</summary>
    /// <summary>Đổi thành quái đấu trường: đuổi theo ngay, và không tính vào nhiệm vụ hay truy nã của loài.</summary>
    protected void Enlist(int newLevel, string title)
    {
        species = "arena";
        level = newLevel;
        if (title != null) { displayName = title; boss = true; }
        provokedUntil = float.MaxValue;
        GetComponentInChildren<EnemyNameplate>()?.Write(this);
    }

    protected void ResetHealth() { currentHealth = MaxHealth; UpdateHPBar(); }

    public void Heal(float portion)
    {
        if (isDead) return;
        int amount = Mathf.RoundToInt(MaxHealth * portion);
        currentHealth = Mathf.Min(MaxHealth, currentHealth + amount);
        UpdateHPBar();
        DamagePopupPool.Instance?.ShowText("+" + amount, transform.position + Vector3.up * 0.8f, DamagePopup.Heal);
    }

    /// <summary>Quái còn sống gần nhất trong bán kính, null nếu không có.</summary>
    public static BaseEnemy Nearest(Vector2 from, float radius)
    {
        BaseEnemy best = null;
        float bestSqr = radius * radius;
        foreach (var enemy in alive)
        {
            float sqr = ((Vector2)enemy.transform.position - from).sqrMagnitude;
            if (enemy.isDead || sqr > bestSqr) continue;
            bestSqr = sqr;
            best = enemy;
        }
        return best;
    }

    public static BaseEnemy RandomNear(Vector2 from, float radius)
    {
        BaseEnemy pick = null;
        int seen = 0;
        foreach (var enemy in alive)
            if (!enemy.isDead && Vector2.Distance(enemy.transform.position, from) <= radius && Random.Range(0, ++seen) == 0) pick = enemy;
        return pick;
    }

    /// <summary>Boss đang giao chiến gần nhân vật, cho thanh máu lớn trên màn hình.</summary>
    public static BaseEnemy EngagedBoss
    {
        get
        {
            foreach (var enemy in alive)
                if (enemy.boss && !enemy.isDead && enemy.player != null && enemy.currentState != AIState.Idle && enemy.currentState != AIState.Return) return enemy;
            return null;
        }
    }

    public void PlayAttackAnim() => anim.Play(StateAttack, 0, 0f);
    public void FacePlayer() => FlipToward(player.position);

    /// <summary>Gây sát thương lên nhân vật, trả về false nếu nhân vật đang né hoặc đã chết.</summary>
    public bool HitPlayer(float damage) => PlayerHealth.instance != null && PlayerHealth.instance.TakeHit(damage);

    // ════════════════════════════════════════════════════════
    //  Animation Event
    // ════════════════════════════════════════════════════════

    /// <summary>Gọi ở frame cuối animation Attack bằng Animation Event</summary>
    public void EndAttack()
    {
        // Chiêu thức cũng dùng animation Attack nhưng tự tính sát thương riêng
        if (isDead || isCasting) return;
        DealDamage();
        isAttacking = false;
    }

    public void AttackLT()
    {
        if (isDead || isCasting) return;
        DealDamage();
    }

    protected virtual void DealDamage()
    {
        // +0.3f để dễ trúng hơn một chút
        if (player != null && Vector2.Distance(transform.position, player.position) <= attackRange + 0.3f)
            HitPlayer(AttackDamage);
    }

    // ════════════════════════════════════════════════════════
    //  IDamageable / IKillable
    // ════════════════════════════════════════════════════════

    public void TakeDamage(float damage, Vector2 knockback = default, bool crit = false, bool stagger = false)
    {
        if (isDead)
            return;
        if (Time.time < shieldedUntil)
        {
            DamagePopupPool.Instance?.ShowText("Miễn đòn", transform.position + Vector3.up * 0.6f, Color.gray);
            return;
        }

        int finalDamage = Mathf.Max(1, Mathf.RoundToInt(damage * (1f - Defense / 100f)));
        currentHealth -= finalDamage;

        provokedUntil = Time.time + ProvokedSeconds;
        knockbackVelocity = knockback * (1f - knockbackResistance);

        UpdateHPBar();
        GameFeel.Flash(body);
        DamagePopupPool.Instance?.ShowText(crit ? finalDamage + "!" : finalDamage.ToString(), transform.position + Vector3.up * 0.5f,
            crit ? DamagePopup.Crit : DamagePopup.EnemyHit, crit ? 1.6f : 1f);

        if (currentHealth <= 0)
        {
            Die();
            return;
        }
        if (stagger) Stagger();
        if (boss) CheckPhase();
    }

    private void ApplyKnockback()
    {
        if (knockbackVelocity.sqrMagnitude < 0.01f) return;
        transform.position += (Vector3)(knockbackVelocity * Time.deltaTime);
        knockbackVelocity *= Mathf.Exp(-12f * Time.deltaTime);
    }

    private void UpdateHPBar()
    {
        if (hpBarFill == null) return;

        float ratio = Mathf.Clamp01((float)currentHealth / MaxHealth);
        hpBarFill.DOKill();
        hpBarFill.DOScaleX(_hpBarFullScaleX * ratio, 0.3f).SetEase(Ease.OutCubic).SetLink(gameObject);
    }

    public void Die()
    {
        if (isDead)
            return;

        isDead = true;
        StopAllCoroutines();
        CombatMusicManager.Instance?.ExitCombat(this);

        // Xác quái còn nằm lại một lúc, không được chặn đòn đánh
        foreach (var col in GetComponentsInChildren<Collider2D>()) col.enabled = false;

        anim.speed = 1f;
        anim.Play(StateDie);
        BattleState.Instance?.OnKill(this);
        Sparks.Burst(transform.position, Vector2.zero, new Color(1f, 0.6f, 0.3f), elite || boss ? 40 : 14, elite || boss ? 11f : 7f);
        if (boss)
        {
            GameFeel.SlowMo(0.2f, 0.9f);
            GameFeel.Shake(0.6f, 0.6f);
            SpriteFxPlayer.Play(CombatFx.Instance.shockwave, transform.position, 0f, 3f)?.Tint(new Color(1f, 0.8f, 0.4f));
        }
        SpriteFxPlayer.Play(deathFx, transform.position);
        if (TryGetComponent(out LootDropper loot)) loot.Drop(transform.position);
        QuestManager.Instance?.NotifySpeciesKilled(species);
        OnDeath();
        Destroy(gameObject, 1.5f);
    }

    public virtual string GetKillID()
    {
        return gameObject.name;
    }

    /// <summary>Override để thêm logic khi chết</summary>
    protected virtual void OnDeath()
    {

    }

    // ════════════════════════════════════════════════════════
    //  Helpers
    // ════════════════════════════════════════════════════════

    void MoveToward(Vector3 target)
    {
        transform.position = (Vector3)Vector2.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime)
                             + Vector3.forward * transform.position.z;
    }

    // Đẩy nhẹ các quái đang đứng chồng lên nhau, để bầy quái vây quanh thay vì dồn vào một chỗ
    void KeepDistanceFromOthers()
    {
        Vector2 push = Vector2.zero;
        foreach (var other in alive)
        {
            if (other == this || other.isDead) continue;
            Vector2 away = transform.position - other.transform.position;
            float d = away.magnitude;
            if (d < SeparationRadius && d > 0.001f) push += away / d * (1f - d / SeparationRadius);
        }
        transform.position += (Vector3)(push * moveSpeed * Time.deltaTime);
    }

    void FlipToward(Vector3 target)
    {
        float dirX = target.x - transform.position.x;

        if (Mathf.Abs(dirX) > 0.05f)
        {
            Vector3 s = transform.localScale;
            s.x = Mathf.Abs(s.x) * (dirX < 0 ? -1f : 1f);
            transform.localScale = s;
        }
    }

    void PlayAnim(string stateName)
    {
        if (!anim.GetCurrentAnimatorStateInfo(0).IsName(stateName))
            anim.Play(stateName);
    }

    // ════════════════════════════════════════════════════════
    //  Gizmos
    // ════════════════════════════════════════════════════════

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        if (showAttackGizmos)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }

    // Tránh enemy bị hủy mà vẫn nằm trong danh sách combat
    protected virtual void OnDestroy()
    {
        CombatMusicManager.Instance?.ExitCombat(this);
    }
}
