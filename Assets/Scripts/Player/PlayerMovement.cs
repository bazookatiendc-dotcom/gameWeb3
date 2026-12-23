using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;
    [SerializeField, Tooltip("Tăng giảm tốc nhanh cỡ nào, càng cao càng nhạy")] private float acceleration = 70f;

    /// <summary>Hướng di chuyển gần nhất, dùng cho lướt và né khi người chơi đang đứng yên.</summary>
    public Vector2 LastDirection { get; private set; } = Vector2.right;
    /// <summary>Phím di chuyển đang bấm.</summary>
    public Vector2 LastInput => movement;
    public bool IsMoving => enabled && movement != Vector2.zero && SlowTo > 0.6f;
    /// <summary>Tốc độ chạy so với bình thường, để hoạt ảnh chạy khớp với bước chân.</summary>
    public float Pace => Mathf.Max(0.7f, SpeedBonus);
    /// <summary>Đang vung kiếm thì chạy chậm lại. 1 = bình thường.</summary>
    public float SlowTo { get; set; } = 1f;

    // Giày và thuốc tăng tốc
    private static float SpeedBonus => PlayerStats.Instance != null ? PlayerStats.Instance.MoveSpeed : 1f;

    private Rigidbody2D rb;
    private Vector2 movement;
    private Vector2 velocity;
    private Vector2 push;
    private float pushUntil;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        // Vật lý chạy 50 nhịp mỗi giây, không nội suy thì nhân vật giật trên màn hình 60Hz trở lên
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    private void Update()
    {
        // ClampMagnitude để đi chéo không nhanh hơn đi thẳng
        movement = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
        if (movement != Vector2.zero) LastDirection = movement.normalized;
    }

    private void FixedUpdate()
    {
        bool dead = PlayerHealth.instance != null && PlayerHealth.instance.IsDead;
        if (movement.x != 0f && SlowTo > 0.6f && !dead) Face(movement.x);
        velocity = Vector2.MoveTowards(velocity, dead ? Vector2.zero : movement * (moveSpeed * SpeedBonus * SlowTo), acceleration * Time.fixedDeltaTime);
        rb.MovePosition(rb.position + (velocity + (Time.time < pushUntil ? push : Vector2.zero)) * Time.fixedDeltaTime);
    }

    /// <summary>Trượt thêm một đoạn, dùng cho cú bước tới khi chém và khi bị đẩy lùi.</summary>
    public void Push(Vector2 distance, float seconds)
    {
        push = distance / seconds;
        pushUntil = Time.time + seconds;
    }

    /// <summary>Quay mặt sang trái (x âm) hoặc phải (x dương).</summary>
    public void Face(float x)
    {
        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * (x < 0f ? -1f : 1f);
        transform.localScale = s;
    }

    private void OnDisable() => velocity = Vector2.zero;
}
