using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Đòn thường: chuỗi ba nhát chém về phía chuột (chuột trái hoặc phải, giữ để đánh liên tục).
/// Nhát thứ ba rộng và mạnh nhất, làm quái thường khựng lại.
/// </summary>
public class Player_Combat : MonoBehaviour
{
    private class Swing
    {
        public HeroAnimator.Clip clip;
        public int hitFrame;
        public float windup, recover;      // tốc độ hoạt ảnh trước và sau lúc chạm
        public float power, reach, radius, knockback, lunge, hitStop, shake, fxScale;
    }

    private static readonly Swing[] Chain =
    {
        new Swing { clip = HeroAnimator.Clip.Attack1, hitFrame = 4, windup = 1.75f, recover = 1.1f, power = 0.5f, reach = 0.9f, radius = 1.25f, knockback = 3.5f, lunge = 0.35f, hitStop = 0.045f, shake = 0.1f, fxScale = 0.85f },
        new Swing { clip = HeroAnimator.Clip.Attack2, hitFrame = 2, windup = 1.1f, recover = 1.15f, power = 0.6f, reach = 0.95f, radius = 1.3f, knockback = 4f, lunge = 0.4f, hitStop = 0.05f, shake = 0.13f, fxScale = 0.95f },
        new Swing { clip = HeroAnimator.Clip.Attack3, hitFrame = 4, windup = 1.35f, recover = 0.95f, power = 1.15f, reach = 1.1f, radius = 1.75f, knockback = 9f, lunge = 0.8f, hitStop = 0.1f, shake = 0.3f, fxScale = 1.35f },
    };

    private const float InputBuffer = 0.3f;     // bấm sớm chừng này giây vẫn được tính
    private const float ChainKeeps = 0.55f;     // ngừng tay lâu hơn thì chuỗi về nhát đầu
    private const float AimAssist = 3.2f;       // tự hướng vào quái gần nhất trong tầm này nếu chuột chỉ lệch chút ít

    private readonly HashSet<IDamageable> alreadyHit = new HashSet<IDamageable>();
    private HeroAnimator hero;
    private PlayerMovement movement;
    private Swing swing;
    private Vector2 aim = Vector2.right;
    private bool struck;
    private bool holding;
    private int step;
    private float chainUntil;
    private float bufferedUntil = float.NegativeInfinity;

    private void Awake()
    {
        hero = GetComponent<HeroAnimator>();
        movement = GetComponent<PlayerMovement>();
    }

    private void Update()
    {
        bool dead = PlayerHealth.instance != null && PlayerHealth.instance.IsDead;
        if (dead || UIWindow.InputBlocked)
        {
            holding = false;
            if (swing != null) End();
            return;
        }

        ReadMouse();
        bool wants = holding || Time.time <= bufferedUntil;
        bool busy = PlayerSkills.Instance != null && PlayerSkills.Instance.Busy;

        if (swing == null)
        {
            if (wants && !busy) Begin();
            return;
        }
        if (busy || hero.Current != swing.clip)
        {
            End(); // bị chiêu khác hoặc cú né cắt ngang
            return;
        }

        if (!struck && hero.Frame >= swing.hitFrame) Strike();
        if (!struck) return;

        int after = hero.Frame - swing.hitFrame;
        if (wants && after >= (step == 0 ? 3 : 1)) Begin();
        else if (!hero.Acting || (after >= 2 && movement.LastInput != Vector2.zero)) End();
    }

    // Chuột trái bấm trúng nút trên màn hình thì không phải là đánh
    private void ReadMouse()
    {
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (Input.GetMouseButtonDown(1) || (Input.GetMouseButtonDown(0) && !overUI))
        {
            holding = true;
            bufferedUntil = Time.time + InputBuffer;
        }
        if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1)) holding = false;
    }

    /// <summary>Hướng từ nhân vật tới chuột, lệch vào quái gần đó nếu người chơi chỉ hơi trượt.</summary>
    public Vector2 AimDirection()
    {
        Vector2 from = transform.position;
        var cam = Camera.main;
        Vector2 dir = cam != null ? (Vector2)cam.ScreenToWorldPoint(Input.mousePosition) - from : movement.LastDirection;
        dir = dir.sqrMagnitude < 0.01f ? movement.LastDirection : dir.normalized;

        BaseEnemy best = BaseEnemy.Nearest(from, AimAssist);
        if (best == null) return dir;
        Vector2 toEnemy = ((Vector2)best.transform.position - from).normalized;
        return Vector2.Dot(toEnemy, dir) > 0.35f ? toEnemy : dir;
    }

    /// <summary>Bắt đầu nhát kế tiếp trong chuỗi.</summary>
    public void Begin()
    {
        if (Time.time > chainUntil) step = 0;
        swing = Chain[step];
        step = (step + 1) % Chain.Length;
        bufferedUntil = float.NegativeInfinity;
        struck = false;

        aim = AimDirection();
        movement.Face(aim.x);
        movement.SlowTo = 0.25f;
        float lunge = swing.lunge;
        if (BaseEnemy.Nearest(transform.position, 1.3f) != null) lunge *= 0.25f; // đã sát quái thì không chui qua nó
        movement.Push(aim * lunge, 0.12f);

        hero.Play(swing.clip, swing.windup * (1f + Talents.Bonus(Talents.Kind.Haste)));
        chainUntil = Time.time + 2f;
        AudioManager.Instance?.PlaySFX(Sfx.Slash);
    }

    private void Strike()
    {
        struck = true;
        hero.Speed = swing.recover * (1f + Talents.Bonus(Talents.Kind.Haste));
        bool finisher = swing == Chain[2];

        Vector2 at = (Vector2)transform.position + aim * swing.reach;
        float angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
        var fx = CombatFx.Instance;
        var tint = BattleState.Instance.Tint;
        SpriteFxPlayer.Play(fx.slash, (Vector2)transform.position + aim * 0.35f, angle, swing.fxScale)?.Tint(tint).Mirror(swing == Chain[1]);
        if (finisher)
        {
            SpriteFxPlayer.Play(fx.shockwave, at, 0f, 0.75f)?.Tint(tint);
            SpriteFxPlayer.Play(fx.crack, (Vector2)transform.position + aim * 1.2f + Vector2.down * 0.5f, 0f, 0.8f);
            Sparks.Burst(at, aim, tint, 14, 9f);
        }

        float attack = PlayerStats.Instance != null ? PlayerStats.Instance.Attack : 10f;
        alreadyHit.Clear();
        int hits = Combat.HitEnemies(at, swing.radius, attack * swing.power, swing.knockback, alreadyHit, null, transform.position, finisher);
        if (hits > 0)
        {
            GameFeel.HitStop(swing.hitStop);
            GameFeel.Shake(swing.shake, finisher ? 0.25f : 0.15f);
            if (finisher) GameFeel.Punch(0.04f);
        }
        else if (finisher) GameFeel.Shake(0.12f);
    }

    private void End()
    {
        swing = null;
        chainUntil = Mathf.Min(chainUntil, Time.time + ChainKeeps);
        movement.SlowTo = 1f;
        if (hero.Current >= HeroAnimator.Clip.Attack1 && hero.Current <= HeroAnimator.Clip.Attack3) hero.Stop();
    }

    private void OnDisable()
    {
        if (movement != null) movement.SlowTo = 1f;
        swing = null;
    }
}
