using System.Collections.Generic;
using UnityEngine;

/// <summary>Phát SpriteFx một lần rồi trả object về pool.</summary>
public class SpriteFxPlayer : MonoBehaviour
{
    private static readonly Stack<SpriteFxPlayer> pool = new Stack<SpriteFxPlayer>();

    private SpriteRenderer view;
    private SpriteFx fx;
    private Transform follow;
    private Vector3 offset;
    private float time;
    private float duration;
    private float fadeFrom;
    private Material normal;

    /// <summary>Nhuộm thêm màu, để một hiệu ứng trắng dùng được cho nhiều chiêu.</summary>
    public SpriteFxPlayer Tint(Color color)
    {
        view.color = fx != null ? fx.tint * color : color;
        return this;
    }

    /// <summary>Lật ngược theo chiều dọc, để nhát chém thứ hai quét ngược chiều nhát đầu.</summary>
    public SpriteFxPlayer Mirror(bool on)
    {
        var s = transform.localScale;
        s.y = Mathf.Abs(s.y) * (on ? -1f : 1f);
        transform.localScale = s;
        return this;
    }

    /// <param name="follow">Nếu có, hiệu ứng bám theo object này.</param>
    /// <param name="duration">0 = phát đúng một vòng. Lớn hơn 0 = lặp lại cho đủ số giây.</param>
    public static SpriteFxPlayer Play(SpriteFx fx, Vector3 position, float angle = 0f, float scale = 1f,
        Transform follow = null, float duration = 0f)
    {
        if (fx == null || fx.frames == null || fx.frames.Length == 0) return null;
        var player = Take();
        player.fx = fx;
        player.follow = follow;
        player.offset = follow != null ? position - follow.position : Vector3.zero;
        player.duration = duration > 0f ? duration : fx.Duration;
        player.Begin(fx.frames[0], fx.tint, fx.sortingOrder, null, position, angle, Vector3.one * (fx.scale * scale));
        return player;
    }

    /// <summary>Bóng mờ để lại khi lướt.</summary>
    public static void PlayAfterImage(SpriteRenderer source, Color color, float duration = 0.25f)
    {
        var player = Take();
        player.fx = null;
        player.follow = null;
        player.duration = duration;
        player.Begin(source.sprite, color, source.sortingOrder - 1, source, source.transform.position, 0f, source.transform.lossyScale);
    }

    private static SpriteFxPlayer Take()
    {
        while (pool.Count > 0)
        {
            var old = pool.Pop();
            if (old == null) continue; // bị hủy khi chuyển scene
            old.gameObject.SetActive(true);
            return old;
        }

        var go = new GameObject("Fx");
        var player = go.AddComponent<SpriteFxPlayer>();
        player.view = go.AddComponent<SpriteRenderer>();
        player.normal = player.view.sharedMaterial;
        return player;
    }

    private void Begin(Sprite sprite, Color color, int order, SpriteRenderer source, Vector3 position, float angle, Vector3 scale)
    {
        time = 0f;
        fadeFrom = fx == null ? color.a : 0f;
        view.sprite = sprite;
        view.sharedMaterial = fx != null && fx.glow && CombatFx.Instance != null ? CombatFx.Instance.glow : normal;
        view.color = color;
        view.sortingLayerID = source != null ? source.sortingLayerID : 0;
        view.sortingOrder = order;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
        transform.localScale = scale;
    }

    public void Stop()
    {
        if (!gameObject.activeSelf) return;
        gameObject.SetActive(false);
        pool.Push(this);
    }

    private void Update()
    {
        time += Time.deltaTime;
        if (time >= duration)
        {
            Stop();
            return;
        }

        if (fx != null)
        {
            view.sprite = fx.FrameAt(time, true);
        }
        else
        {
            Color c = view.color;
            c.a = fadeFrom * (1f - time / duration);
            view.color = c;
        }

        if (follow != null) transform.position = follow.position + offset;
    }
}
