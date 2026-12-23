using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Màn hình chờ dùng chung cho cả game, tự tạo từ Resources/LoadingScreen khi cần:
/// - LoadScene: đổi scene và đợi dữ liệu tải xong (đăng nhập, đăng xuất).
/// - Transition: che màn hình trong chớp mắt rồi mở ra (hồi sinh, dịch chuyển).
/// </summary>
public class LoadingScreen : MonoBehaviour
{
    [Serializable]
    private class ScrollLayer
    {
        public RawImage image;
        [Tooltip("Số lần ảnh trôi hết một vòng trong một giây")] public float speed;
    }

    [Serializable]
    private class Runner
    {
        public Image image;
        public Sprite[] frames;
        public float fps = 12f;
    }

    [SerializeField] private Canvas canvas;
    [SerializeField] private GameObject panel;
    [SerializeField] private Image wipe;
    [SerializeField] private TextMeshProUGUI wipeText;
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI percent;
    [SerializeField] private TextMeshProUGUI tip;
    [SerializeField] private RectTransform barFill;
    [SerializeField] private ScrollLayer[] layers;
    [SerializeField] private Runner[] runners;

    [Header("=== Thời gian (giây) ===")]
    [SerializeField] private float wipeDuration = 0.35f;
    [SerializeField, Tooltip("Hiện ít nhất ngần này để không bị nháy")] private float minDuration = 1.5f;
    [SerializeField, Tooltip("Mạng chậm quá thì vào game luôn, dữ liệu tải xong sau")] private float maxWaitForData = 12f;
    [SerializeField] private float tipInterval = 4f;

    private static readonly string[] Tips =
    {
        "Nhấn Q để xoay kiếm, đánh trúng mọi quái đứng quanh bạn.",
        "Nhấn E để lướt chém. Khi đang lướt, bạn không nhận sát thương.",
        "Nhấn R để phóng kiếm khí về phía con trỏ chuột.",
        "Giữ chuột trái để đánh liền ba nhát. Nhát thứ ba mạnh nhất và hất quái ra xa.",
        "Né bằng Space đúng lúc quái ra đòn: thời gian chậm lại và bạn được thêm nộ.",
        "Thanh nộ đầy thì nhấn C để gọi sét. Để dành cho lúc boss cuồng bạo.",
        "Đập đồ xịt thì mất độ bền. Độ bền cạn mà còn đập tiếp là vỡ luôn món đồ.",
        "Bùa hộ khí giữ món đồ khi đập xịt. Đá may mắn tăng tỉ lệ thành công.",
        "Mỗi lần sửa đồ, độ bền tối đa giảm đi một chút. Đừng tiếc món cũ quá.",
        "Mỗi cấp được một điểm thiên phú. Nhấn K để cộng điểm và nhận lệnh truy nã.",
        "Đồ rơi từ quái có thể kèm dòng phụ như Khát Máu hay Thần Tốc. Muốn đổi dòng khác thì bấm Khắc trong túi.",
        "Đấu trường ở góc đông nam Đảo Khởi Đầu: càng qua nhiều đợt, thưởng càng lớn.",
        "Bốn hiệp sĩ vẫn đợi ở chỗ cũ. Quay lại tái đấu để săn đá, bùa và đồ hiếm.",
        "Vòng đỏ dưới đất là chỗ sắp nổ. Chạy ra ngoài ngay!",
        "Goblin thùng nổ sẽ tự nổ khi lại gần. Lướt ra xa là nó phí mạng.",
        "Nhấn F để nói chuyện với dân làng, mở rương và đọc tiếp lời thoại.",
        "Nhấn B để mở túi đồ, J để xem nhiệm vụ, N để vào cửa hàng.",
        "Mana tự hồi theo thời gian. Đừng xài hết trước khi gặp boss.",
        "Nấm phun ba bào tử một lần. Đứng lệch sang bên là né được.",
        "Vừa hồi sinh, bạn có hai giây không nhận sát thương.",
        "Trại Goblin có rương vàng. Hạ hết goblin trong trại mới mở được.",
    };

    private static readonly int ProgressId = Shader.PropertyToID("_Progress");
    private static LoadingScreen instance;

    private bool busy;
    private float shownProgress;
    private float nextTipAt;
    private int tipIndex;

    /// <summary>Đang che màn hình, người chơi chưa điều khiển được.</summary>
    public static bool IsBusy => instance != null && instance.busy;

    private static LoadingScreen Instance
    {
        get
        {
            if (instance == null)
            {
                var prefab = Resources.Load<LoadingScreen>("LoadingScreen");
                if (prefab != null) instance = Instantiate(prefab);
            }
            return instance;
        }
    }

    /// <summary>Đổi scene. before chạy trước khi rời scene cũ, ready trả về true khi scene mới đã đủ dữ liệu.</summary>
    public static void LoadScene(string scene, string title, Func<IEnumerator> before = null, Func<bool> ready = null)
    {
        if (IsBusy) return;
        if (Instance != null) instance.StartCoroutine(instance.LoadRoutine(scene, title, before, ready));
        else SceneManager.LoadScene(scene); // thiếu prefab thì vẫn phải vào được game
    }

    /// <summary>Che màn hình, chạy middle lúc không ai thấy, rồi mở ra và gọi done.</summary>
    public static void Transition(string text, Action middle, Action done = null)
    {
        if (!IsBusy && Instance != null)
        {
            instance.StartCoroutine(instance.TransitionRoutine(text, middle, done));
            return;
        }
        middle?.Invoke();
        done?.Invoke();
    }

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        wipe.material = new Material(wipe.material); // không ghi đè lên asset
        panel.SetActive(false);
        SetWipe(0f);
        wipeText.text = "";
        canvas.enabled = false;
    }

    private void OnDestroy()
    {
        if (wipe != null) Destroy(wipe.material);
    }

    private void Update()
    {
        if (!panel.activeSelf) return;

        float time = Time.unscaledTime;
        foreach (var layer in layers)
        {
            var rect = layer.image.uvRect;
            rect.x = Mathf.Repeat(time * layer.speed, 1f);
            layer.image.uvRect = rect;
        }
        foreach (var runner in runners)
            runner.image.sprite = runner.frames[(int)(time * runner.fps) % runner.frames.Length];

        if (time >= nextTipAt) NextTip();
    }

    private IEnumerator LoadRoutine(string scene, string text, Func<IEnumerator> before, Func<bool> ready)
    {
        Begin();
        yield return Wipe(0f, 1f);

        title.text = text;
        tipIndex = UnityEngine.Random.Range(0, Tips.Length);
        NextTip();
        shownProgress = 0f;
        ShowProgress(0f);
        panel.SetActive(true);
        yield return Wipe(1f, 0f);

        float startedAt = Time.unscaledTime;
        if (before != null) yield return before();

        Time.timeScale = 1f;
        var loading = SceneManager.LoadSceneAsync(scene);
        while (!loading.isDone)
        {
            ShowProgress(loading.progress * 0.7f);
            yield return null;
        }

        float sceneReadyAt = Time.unscaledTime;
        while (Time.unscaledTime - startedAt < minDuration || (ready != null && !ready()))
        {
            float waited = Time.unscaledTime - sceneReadyAt;
            if (waited > maxWaitForData)
            {
                Debug.LogWarning("[LoadingScreen] Dữ liệu tải lâu hơn " + maxWaitForData + " giây, cho vào game trước.");
                break;
            }
            ShowProgress(0.7f + 0.25f * (1f - Mathf.Exp(-waited)));
            yield return null;
        }

        while (shownProgress < 0.999f)
        {
            ShowProgress(1f);
            yield return null;
        }

        yield return Wipe(0f, 1f);
        panel.SetActive(false);
        yield return Wipe(1f, 0f);
        End();
    }

    private IEnumerator TransitionRoutine(string text, Action middle, Action done)
    {
        Begin();
        yield return Wipe(0f, 1f);
        wipeText.text = text;
        middle?.Invoke();
        yield return new WaitForSecondsRealtime(0.7f); // đủ để đọc chữ và camera kịp tới nơi
        wipeText.text = "";
        done?.Invoke();
        yield return Wipe(1f, 0f);
        End();
    }

    private void Begin()
    {
        busy = true;
        canvas.enabled = true;
    }

    private void End()
    {
        canvas.enabled = false;
        busy = false;
    }

    private IEnumerator Wipe(float from, float to)
    {
        for (float t = 0f; t < wipeDuration; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            SetWipe(Mathf.Lerp(from, to, t / wipeDuration));
            yield return null;
        }
        SetWipe(to);
    }

    private void SetWipe(float value) => wipe.material.SetFloat(ProgressId, value);

    // Thanh chạy êm tới giá trị thật chứ không nhảy cóc
    private void ShowProgress(float target)
    {
        shownProgress = Mathf.MoveTowards(shownProgress, Mathf.Max(target, shownProgress), Time.unscaledDeltaTime * 1.6f);
        barFill.anchorMax = new Vector2(shownProgress, 1f);
        percent.text = Mathf.RoundToInt(shownProgress * 100f) + "%";
    }

    private void NextTip()
    {
        tip.text = "Mẹo: " + Tips[tipIndex++ % Tips.Length];
        nextTipAt = Time.unscaledTime + tipInterval;
    }
}
