using System.Collections.Generic;
using UnityEngine;

/// <summary>Đạn của nhân vật và của quái. Lấy từ pool bằng SkillProjectile.Fire.</summary>
public class SkillProjectile : MonoBehaviour
{
    public struct Shot
    {
        public SpriteFx visual;
        public SpriteFx impact;
        public Vector2 from;
        public Vector2 direction;
        public float speed;
        public float range;
        public float radius;
        public float damage;
        public float knockback;
        public float scale;
        /// <summary>Đổi màu viên đạn, để trống thì dùng màu của hiệu ứng.</summary>
        public Color tint;
        /// <summary>true = đạn của nhân vật, bay xuyên quái. false = đạn của quái, chỉ trúng nhân vật.</summary>
        public bool fromPlayer;
    }

    private static readonly Stack<SkillProjectile> pool = new Stack<SkillProjectile>();

    private readonly HashSet<IDamageable> alreadyHit = new HashSet<IDamageable>();
    private SpriteRenderer view;
    private Material normal;
    private Shot shot;
    private float time;
    private float travelled;

    public static void Fire(Shot shot)
    {
        if (shot.visual == null || shot.visual.frames.Length == 0) return;

        SkillProjectile projectile = null;
        while (projectile == null && pool.Count > 0) projectile = pool.Pop();
        if (projectile == null)
        {
            var go = new GameObject("Projectile");
            projectile = go.AddComponent<SkillProjectile>();
            projectile.view = go.AddComponent<SpriteRenderer>();
            projectile.normal = projectile.view.sharedMaterial;
        }

        shot.direction.Normalize();
        projectile.shot = shot;
        projectile.time = 0f;
        projectile.travelled = 0f;
        projectile.alreadyHit.Clear();
        projectile.view.sprite = shot.visual.frames[0];
        projectile.view.sharedMaterial = shot.visual.glow && CombatFx.Instance != null ? CombatFx.Instance.glow : projectile.normal;
        projectile.view.color = shot.tint.a > 0f ? shot.tint : shot.visual.tint;
        projectile.view.sortingOrder = shot.visual.sortingOrder;
        projectile.transform.SetPositionAndRotation(shot.from,
            Quaternion.Euler(0f, 0f, Mathf.Atan2(shot.direction.y, shot.direction.x) * Mathf.Rad2Deg));
        projectile.transform.localScale = Vector3.one * (shot.visual.scale * (shot.scale > 0f ? shot.scale : 1f));
        projectile.gameObject.SetActive(true);
    }

    private void Update()
    {
        time += Time.deltaTime;
        view.sprite = shot.visual.FrameAt(time, true);
        if (shot.visual.spin != 0f) transform.Rotate(0f, 0f, shot.visual.spin * Time.deltaTime);

        float step = shot.speed * Time.deltaTime;
        transform.position += (Vector3)(shot.direction * step);
        travelled += step;

        if (shot.fromPlayer)
        {
            if (Combat.HitEnemies(transform.position, shot.radius, shot.damage, shot.knockback, alreadyHit, shot.impact) > 0)
            {
                GameFeel.HitStop(0.04f);
                GameFeel.Shake(0.15f);
            }
        }
        else if (PlayerHealth.instance != null
                 && Vector2.Distance(transform.position, PlayerHealth.instance.transform.position) <= shot.radius + 0.3f
                 && PlayerHealth.instance.TakeHit(shot.damage))
        {
            SpriteFxPlayer.Play(shot.impact, transform.position);
            Despawn();
            return;
        }

        if (travelled >= shot.range)
        {
            if (!shot.fromPlayer) SpriteFxPlayer.Play(shot.impact, transform.position, 0f, 0.6f);
            Despawn();
        }
    }

    private void Despawn()
    {
        gameObject.SetActive(false);
        pool.Push(this);
    }
}
