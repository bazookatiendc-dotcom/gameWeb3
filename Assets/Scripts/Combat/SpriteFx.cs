using UnityEngine;

/// <summary>Một hiệu ứng dạng chuỗi sprite. Tạo mới bằng Create > Fx > Sprite Fx.</summary>
[CreateAssetMenu(menuName = "Fx/Sprite Fx")]
public class SpriteFx : ScriptableObject
{
    public Sprite[] frames;
    public float fps = 30f;
    public Color tint = Color.white;
    [Tooltip("Kích thước nhân thêm, 1 = đúng kích thước sprite")]
    public float scale = 1f;
    public int sortingOrder = 20;
    [Tooltip("Độ xoay mỗi giây khi dùng làm đạn")]
    public float spin = 0f;
    [Tooltip("Vẽ kiểu cộng sáng, hợp với vệt chém, lửa, sét")]
    public bool glow;

    public float Duration => frames.Length / fps;

    public Sprite FrameAt(float time, bool loop)
    {
        int i = (int)(time * fps);
        return frames[loop ? i % frames.Length : Mathf.Min(i, frames.Length - 1)];
    }
}
