using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

/// <summary>Rung camera, khựng hình khi đánh trúng, nháy trắng khi trúng đòn. Tự tạo khi được gọi lần đầu.</summary>
public class GameFeel : MonoBehaviour
{
    private static GameFeel instance;
    private static GameFeel Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("GameFeel");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<GameFeel>();
            }
            return instance;
        }
    }

    private struct FlashState
    {
        public Material original;
        public float until;
    }

    private readonly Dictionary<SpriteRenderer, FlashState> flashing = new Dictionary<SpriteRenderer, FlashState>();
    private readonly List<SpriteRenderer> finished = new List<SpriteRenderer>();
    private Material flashMaterial;
    private CameraShake cameraShake;
    private float hitStopUntil;
    private bool inHitStop;
    private float slowUntil;
    private float slowScale = 1f;
    private SpriteRenderer dark;
    private float darkUntil;

#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
    // Trên WebGL mỗi Debug.Log đều ghi ra console của trình duyệt và khá chậm, nên bản phát hành chỉ giữ cảnh báo và lỗi.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void MuteInfoLogs() => Debug.unityLogger.filterLogType = LogType.Warning;
#endif

    private void Awake()
    {
        var shader = Resources.Load<Shader>("SpriteFlash");
        if (shader != null) flashMaterial = new Material(shader);
    }

    public static void HitStop(float seconds)
    {
        var feel = Instance;
        feel.hitStopUntil = Mathf.Max(feel.hitStopUntil, Time.unscaledTime + seconds);
        feel.inHitStop = true;
        Time.timeScale = 0.05f;
    }

    /// <summary>Làm chậm cả trận trong thời gian ngắn (tính theo giờ thật), sau đó tự trả lại bình thường.</summary>
    public static void SlowMo(float scale, float seconds)
    {
        var feel = Instance;
        feel.slowScale = scale;
        feel.slowUntil = Time.unscaledTime + seconds;
        if (!feel.inHitStop) Time.timeScale = scale;
    }

    /// <summary>Máy quay giật nhẹ vào trong rồi trả lại, cho các đòn nặng.</summary>
    public static void Punch(float amount, float duration = 0.18f)
    {
        Shake(0f);
        Instance.cameraShake?.Punch(amount, duration);
    }

    /// <summary>Phủ tối cảnh vật phía sau nhân vật và quái khi tung tuyệt kỹ.</summary>
    public static void Darken(float seconds)
    {
        var feel = Instance;
        var cam = Camera.main;
        if (cam == null) return;
        if (feel.dark == null)
        {
            feel.dark = new GameObject("Darken").AddComponent<SpriteRenderer>();
            feel.dark.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), Vector2.one * 0.5f, 4f);
            feel.dark.sortingOrder = 3;
            feel.dark.color = Color.clear;
        }
        feel.dark.transform.SetParent(cam.transform, false);
        feel.dark.transform.localPosition = new Vector3(0f, 0f, 5f);
        feel.dark.transform.localScale = Vector3.one * cam.orthographicSize * 6f;
        feel.dark.gameObject.SetActive(true);
        feel.darkUntil = Time.time + seconds;
    }

    public static void Shake(float strength, float duration = 0.15f)
    {
        var feel = Instance;
        if (feel.cameraShake == null)
        {
            var cam = FindFirstObjectByType<CinemachineCamera>();
            if (cam == null) return;
            if (!cam.TryGetComponent(out feel.cameraShake))
                feel.cameraShake = cam.gameObject.AddComponent<CameraShake>();
        }
        feel.cameraShake.Play(strength, duration);
    }

    public static void Flash(SpriteRenderer target, float duration = 0.08f)
    {
        var feel = Instance;
        if (target == null || feel.flashMaterial == null) return;

        // Đang nháy dở thì chỉ kéo dài, không được lưu nhầm material trắng thành material gốc
        if (!feel.flashing.TryGetValue(target, out var state)) state.original = target.sharedMaterial;
        state.until = Time.unscaledTime + duration;
        feel.flashing[target] = state;
        target.sharedMaterial = feel.flashMaterial;
    }

    private void Update()
    {
        if (inHitStop && Time.unscaledTime >= hitStopUntil)
        {
            inHitStop = false;
            Time.timeScale = Time.unscaledTime < slowUntil ? slowScale : 1f;
        }
        if (slowUntil > 0f && Time.unscaledTime >= slowUntil)
        {
            slowUntil = 0f;
            if (!inHitStop) Time.timeScale = 1f;
        }
        if (dark != null && dark.gameObject.activeSelf)
        {
            float a = Mathf.MoveTowards(dark.color.a, Time.time < darkUntil ? 0.55f : 0f, Time.unscaledDeltaTime * 3f);
            dark.color = new Color(0.03f, 0.02f, 0.08f, a);
            if (a <= 0f) dark.gameObject.SetActive(false);
        }

        if (flashing.Count == 0) return;

        finished.Clear();
        foreach (var pair in flashing)
            if (pair.Key == null || Time.unscaledTime >= pair.Value.until) finished.Add(pair.Key);

        foreach (var target in finished)
        {
            if (target != null) target.sharedMaterial = flashing[target].original;
            flashing.Remove(target);
        }
    }

    private void OnDestroy()
    {
        if (inHitStop || slowUntil > 0f) Time.timeScale = 1f;
    }
}
