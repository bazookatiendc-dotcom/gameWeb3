using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Viền màn hình: đỏ lên khi trúng đòn, đập theo nhịp khi sắp hết máu. Nằm cùng Volume của scene GamePlay.</summary>
[RequireComponent(typeof(Volume))]
public class ScreenMood : MonoBehaviour
{
    private const float Calm = 0.22f;
    private static readonly Color Blood = new Color(0.62f, 0.02f, 0.05f);

    private static ScreenMood instance;
    private Vignette vignette;
    private float hurt;

    private void Awake()
    {
        instance = this;
        GetComponent<Volume>().profile.TryGet(out vignette); // .profile tạo bản sao, không ghi đè lên asset
    }

    /// <param name="portion">Phần máu vừa mất so với máu tối đa.</param>
    public static void Hurt(float portion)
    {
        if (instance != null) instance.hurt = Mathf.Max(instance.hurt, Mathf.Clamp(0.35f + portion * 2f, 0.35f, 1f));
    }

    private void Update()
    {
        if (vignette == null) return;
        hurt = Mathf.MoveTowards(hurt, 0f, Time.unscaledDeltaTime * 1.8f);

        var stats = PlayerStats.Instance;
        float danger = 0f;
        if (stats != null && stats.MaxHp > 0f && stats.currentHp > 0f)
        {
            float ratio = stats.currentHp / stats.MaxHp;
            if (ratio < 0.3f) danger = (0.3f - ratio) / 0.3f * (0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 5f));
        }
        float red = Mathf.Clamp01(Mathf.Max(hurt, danger));
        vignette.color.value = Color.Lerp(Color.black, Blood, red);
        vignette.intensity.value = Mathf.Lerp(Calm, 0.48f, red);
    }
}
