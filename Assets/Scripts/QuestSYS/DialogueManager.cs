using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager instance;

    [Header("UI References")]
    public Image portrait;
    public TextMeshProUGUI actorName;
    public TextMeshProUGUI dialogueText;
    public CanvasGroup canvasGroup;
    [SerializeField] private GameObject nextButton;
    [SerializeField, Tooltip("Số chữ hiện ra mỗi giây")] private float typeSpeed = 55f;

    public bool isDialogueActive;
    public bool isWaitingForAccept = false;
    public DialogueSO currentDialogue;
    private int dialogueIndex;
    private float shownCharacters;

    public UnityEvent onDialogueEnded = new UnityEvent();
    public UnityEvent onLastLineReached = new UnityEvent();

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        SetVisible(false);
    }

    private void Update()
    {
        if (!isDialogueActive || dialogueText.maxVisibleCharacters >= dialogueText.textInfo.characterCount) return;
        shownCharacters += typeSpeed * Time.unscaledDeltaTime;
        dialogueText.maxVisibleCharacters = Mathf.FloorToInt(shownCharacters);
    }

    public void StartDialogue(DialogueSO dialogueSO, UnityAction onEndAction = null)
    {
        currentDialogue = dialogueSO;
        dialogueIndex = 0;
        isDialogueActive = true;
        UIWindow.CloseCurrent();
        onDialogueEnded.RemoveAllListeners();
        if (onEndAction != null) onDialogueEnded.AddListener(onEndAction);

        ShowDialogue();
    }

    public void AdvanceDialogue()
    {
        // Chữ còn đang chạy thì hiện hết câu trước, bấm lần nữa mới sang câu sau
        if (dialogueText.maxVisibleCharacters < dialogueText.textInfo.characterCount)
        {
            dialogueText.maxVisibleCharacters = int.MaxValue;
            return;
        }
        if (isWaitingForAccept) return;

        dialogueIndex++;
        if (dialogueIndex < currentDialogue.lines.Length) ShowDialogue();
        else EndDialogue();
    }

    // Ảnh nhân vật cắt từ sheet có viền trống rất rộng, nên phóng to phần có hình cho vừa khung
    private void ShowPortrait(Sprite sprite)
    {
        portrait.sprite = sprite;
        portrait.enabled = sprite != null;
        if (sprite == null) return;

        Vector2 min = sprite.vertices[0], max = min;
        foreach (Vector2 v in sprite.vertices)
        {
            min = Vector2.Min(min, v);
            max = Vector2.Max(max, v);
        }
        var frame = ((RectTransform)portrait.transform.parent).rect.size;
        float scale = Mathf.Min(frame.x / (max.x - min.x), frame.y / (max.y - min.y));
        portrait.rectTransform.sizeDelta = sprite.bounds.size * scale;
        portrait.rectTransform.anchoredPosition = ((Vector2)sprite.bounds.center - (min + max) / 2f) * scale;
    }

    public void ShowDialogue()
    {
        DialogueLine line = currentDialogue.lines[dialogueIndex];
        ShowPortrait(line.speaker.portrait);
        actorName.text = line.speaker.actorName;
        dialogueText.text = line.text;
        dialogueText.maxVisibleCharacters = 0;
        shownCharacters = 0f;
        dialogueText.ForceMeshUpdate();
        SetVisible(true);

        bool last = dialogueIndex == currentDialogue.lines.Length - 1;
        if (last) onLastLineReached?.Invoke();
        if (nextButton != null) nextButton.SetActive(!isWaitingForAccept);
    }

    public void EndDialogue()
    {
        isDialogueActive = false;
        isWaitingForAccept = false;
        SetVisible(false);
        onLastLineReached.RemoveAllListeners(); // thoát giữa chừng thì NPC khác không được dùng nhầm nút Accept của NPC này

        // Listener có thể mở ngay hội thoại mới, nên tách danh sách cũ ra trước khi gọi
        var ended = onDialogueEnded;
        onDialogueEnded = new UnityEvent();
        ended.Invoke();
    }

    private void SetVisible(bool visible)
    {
        canvasGroup.alpha = visible ? 1 : 0;
        canvasGroup.interactable = visible;
        canvasGroup.blocksRaycasts = visible;
    }

    public void PlaySFXBtn() => AudioManager.Instance?.PlaySFX(Sfx.Click);
}
