using System;
using UnityEngine;

/// <summary>
/// Hoạt ảnh của nhân vật, chạy thẳng trên bộ sprite của trang phục đang mặc (56 hình, thứ tự ở bảng clips).
/// Đòn đánh đọc Frame để biết lúc nào lưỡi kiếm chạm tới, nên không cần Animation Event.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class HeroAnimator : MonoBehaviour
{
    public enum Clip { Idle, Run, Attack1, Attack2, Attack3, Hurt, Death, Jump, Fall }

    private readonly struct Info
    {
        public readonly int first, count;
        public readonly float fps;
        public Info(int first, int count, float fps) { this.first = first; this.count = count; this.fps = fps; }
    }

    private static readonly Info[] clips =
    {
        new Info(0, 10, 10f), new Info(10, 8, 14f), new Info(18, 7, 20f), new Info(25, 7, 20f), new Info(32, 8, 18f),
        new Info(40, 3, 14f), new Info(43, 7, 10f), new Info(50, 3, 14f), new Info(53, 3, 14f)
    };

    public const int FrameCount = 56;

    public Clip Current { get; private set; } = Clip.Idle;
    /// <summary>Đang diễn một động tác (đánh, trúng đòn, né), chưa quay về đứng/chạy.</summary>
    public bool Acting { get; private set; }
    public int Frame => Mathf.Min((int)time, clips[(int)Current].count - 1);
    public float Speed { get; set; } = 1f;

    private SpriteRenderer body;
    private PlayerMovement movement;
    private Sprite[] frames;
    private float time;

    private void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        movement = GetComponent<PlayerMovement>();
        PlayerGear.Changed += Dress;
    }

    private void Start() => Dress();
    private void OnDestroy() => PlayerGear.Changed -= Dress;

    private void Dress()
    {
        var data = GameData.Instance;
        // Quest chưa tải xong thì OwnsSkin chưa đúng, vẫn cứ mặc trang phục đã lưu
        var skin = (PlayerGear.Instance != null ? data.Skin(PlayerGear.Instance.Data.skin) : null) ?? data.skins[0];
        frames = skin.sprites;
        if (BattleState.Instance != null) BattleState.Instance.Tint = skin.fx;
    }

    public void Play(Clip clip, float speed = 1f)
    {
        Current = clip;
        Speed = speed;
        time = 0f;
        Acting = true;
        Show();
    }

    public void Stop() => Acting = false;

    private void Update()
    {
        bool dead = PlayerHealth.instance != null && PlayerHealth.instance.IsDead;
        if (dead && Current != Clip.Death) Play(Clip.Death);
        else if (!dead && Current == Clip.Death) Acting = false;

        var info = clips[(int)Current];
        if (Acting)
        {
            time += Time.deltaTime * info.fps * Speed;
            if (time >= info.count)
            {
                time = info.count - 0.01f;
                if (Current != Clip.Death) Acting = false;
            }
        }
        if (!Acting)
        {
            var wanted = movement.IsMoving ? Clip.Run : Clip.Idle;
            if (Current != wanted) { Current = wanted; time = 0f; }
            info = clips[(int)Current];
            time = (time + Time.deltaTime * info.fps * (wanted == Clip.Run ? movement.Pace : 1f)) % info.count;
        }
        Show();
    }

    private void Show()
    {
        if (frames == null || frames.Length < FrameCount) return;
        var sprite = frames[clips[(int)Current].first + Frame];
        if (body.sprite != sprite) body.sprite = sprite;
    }
}
