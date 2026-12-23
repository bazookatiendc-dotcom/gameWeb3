using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Khung chung của mọi cửa sổ (túi đồ, shop, nhiệm vụ, bản đồ...): phím tắt, Esc để đóng, mỗi lúc chỉ mở một cái.
/// </summary>
[RequireComponent(typeof(Canvas), typeof(CanvasGroup))]
public class UIWindow : MonoBehaviour
{
    [SerializeField] private KeyCode key;
    [SerializeField, Tooltip("Bấm Esc khi không có cửa sổ nào mở thì mở cái này")] private bool openOnEscape;
    [SerializeField] private RectTransform panel;

    public static UIWindow Current { get; private set; }

    /// <summary>Đang mở cửa sổ hoặc đang nói chuyện: chuột và phím chiêu không được điều khiển nhân vật.</summary>
    public static bool InputBlocked => Current != null || Talking;

    private static bool Talking => DialogueManager.instance != null && DialogueManager.instance.isDialogueActive;
    private static int changedFrame = -1; // cùng một lần bấm Esc không được vừa đóng cửa sổ này vừa mở cửa sổ khác

    public event Action Opened;
    public event Action Closed;
    public bool IsOpen => Current == this;

    private Canvas canvas;
    private CanvasGroup group;

    private void Awake()
    {
        canvas = GetComponent<Canvas>();
        group = GetComponent<CanvasGroup>();
        Hide();
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    private void Update()
    {
        if (Time.frameCount == changedFrame || LoadingScreen.IsBusy || IsTyping()) return;

        if (IsOpen)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Pressed(key)) Close();
        }
        else if (!Talking && (Pressed(key) || (openOnEscape && Current == null && Input.GetKeyDown(KeyCode.Escape)))) Open();
    }

    private static bool Pressed(KeyCode code) => code != KeyCode.None && Input.GetKeyDown(code);

    // Đang gõ email trong bảng kết nối ví thì phím tắt không được hoạt động
    private static bool IsTyping()
    {
        var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        return selected != null && selected.TryGetComponent(out TMP_InputField _);
    }

    public void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    public void Open()
    {
        if (IsOpen || Talking) return;
        CloseCurrent();
        Current = this;
        changedFrame = Time.frameCount;
        AudioManager.Instance?.PlaySFX(Sfx.Click);

        canvas.enabled = true;
        group.interactable = group.blocksRaycasts = true;
        DOTween.Kill(this);
        group.alpha = 0f;
        group.DOFade(1f, 0.12f).SetUpdate(true).SetId(this).SetLink(gameObject);
        if (panel != null)
        {
            panel.localScale = Vector3.one * 0.94f;
            panel.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetUpdate(true).SetId(this).SetLink(gameObject);
        }
        Opened?.Invoke();
    }

    public void Close()
    {
        if (!IsOpen) return;
        Current = null;
        changedFrame = Time.frameCount;
        Hide();
        Closed?.Invoke();
    }

    public static void CloseCurrent()
    {
        if (Current != null) Current.Close();
    }

    private void Hide()
    {
        DOTween.Kill(this);
        group.alpha = 0f;
        group.interactable = group.blocksRaycasts = false;
        canvas.enabled = false;
    }
}
