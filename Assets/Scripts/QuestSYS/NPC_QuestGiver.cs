using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class NPC_QuestGiver : MonoBehaviour
{
    public enum News { None, NewQuest, TurnIn }

    [Header("=== NPC Info ===")]
    public string npcID = "npc1";

    [Header("=== Quest có thể giao ===")]
    public QuestSO[] questsToGive;

    [Header("=== UI ===")]
    public GameObject btnAccept;

    [Header("=== Dấu trên đầu ===")]
    [SerializeField] private SpriteRenderer marker;
    [SerializeField] private Sprite newQuestMark;
    [SerializeField] private Sprite turnInMark;

    private TalkObjective currentWaitingTalkObjective = null;
    private QuestSO currentSelectedQuest = null;

    // Mọi NPC dùng chung một nút Accept, nên phải biết ai đang nói chuyện
    private static NPC_QuestGiver speaker;

    private NPC_MoveAfterDialogue moveAfterDialogue;

    private void Awake()
    {
        if (btnAccept != null) btnAccept.SetActive(false);
        moveAfterDialogue = GetComponent<NPC_MoveAfterDialogue>();
        QuestManager.Changed += RefreshMarker;
    }

    private void Start() => RefreshMarker();
    private void OnDestroy() => QuestManager.Changed -= RefreshMarker;

    private void RefreshMarker()
    {
        if (marker == null) return;
        News news = GetNews();
        marker.enabled = news != News.None;
        marker.sprite = news == News.TurnIn ? turnInMark : newQuestMark;
    }

    /// <summary>NPC có quest mới để giao, hay đang chờ người chơi quay lại nói chuyện.</summary>
    public News GetNews()
    {
        if (QuestManager.Instance == null || questsToGive == null) return News.None;
        QuestSO quest = GetCurrentQuestForThisNPC();
        if (quest == null) return News.None;
        return IsQuestActive(quest.questID) ? News.TurnIn : News.NewQuest;
    }

    /// <summary>NPC có gì để nói không: quest đang chờ, quest mới, hoặc lời thoại sau khi xong quest.</summary>
    public bool CanTalk()
    {
        return QuestManager.Instance != null && questsToGive != null
               && (GetCurrentQuestForThisNPC() != null || GetLastCompletedQuestWithDialogue() != null);
    }

    public void OnPlayerTalk()
    {
        StopAllCoroutines(); // bỏ chuỗi hội thoại cũ nếu người chơi đã thoát giữa chừng
        speaker = this;
        currentWaitingTalkObjective = null;
        if (btnAccept != null) btnAccept.SetActive(false);
        if (QuestManager.Instance == null || questsToGive == null || questsToGive.Length == 0)
        {
            Debug.LogError("QuestManager.Instance is NULL hoặc NPC chưa có quest!");
            return;
        }

        currentSelectedQuest = GetCurrentQuestForThisNPC();

        if (currentSelectedQuest == null)
        {
            QuestSO last = GetLastCompletedQuestWithDialogue();
            if (last != null) DialogueManager.instance.StartDialogue(last.dialogueAfterCompleted);
            return;
        }

        currentWaitingTalkObjective = FindNextTalkObjective(currentSelectedQuest);
        if (currentWaitingTalkObjective == null) return;

        if (currentWaitingTalkObjective.dialogueToPlay != null && currentWaitingTalkObjective.dialogueToPlay.Length > 0)
            StartCoroutine(PlayDialogueSequence(currentWaitingTalkObjective.dialogueToPlay));
        else
            Debug.LogWarning($"TalkObjective {currentWaitingTalkObjective.description} chưa có dialogueToPlay!");
    }

    private QuestSO GetCurrentQuestForThisNPC()
    {
        // Ưu tiên quest đang làm mà bước hiện tại là nói chuyện với NPC này
        foreach (QuestSO quest in questsToGive)
        {
            if (quest == null) continue;
            var active = ActiveOf(quest.questID);
            if (active?.Current is TalkObjective talk && talk.npcID == npcID) return quest;
        }

        // Không có thì tìm quest mới có thể nhận
        foreach (QuestSO quest in questsToGive)
        {
            if (quest == null || IsQuestActive(quest.questID)) continue;
            if (QuestManager.Instance.completedQuests.Contains(quest.questID) && !quest.isRepeatable) continue;
            if (quest.prerequisiteQuest != null && !QuestManager.Instance.completedQuests.Contains(quest.prerequisiteQuest.questID)) continue;
            if (quest.objectives.Count > 0 && quest.objectives[0] is TalkObjective first && first.npcID == npcID) return quest;
        }

        return null;
    }

    private QuestSO GetLastCompletedQuestWithDialogue()
    {
        for (int i = questsToGive.Length - 1; i >= 0; i--)
        {
            QuestSO quest = questsToGive[i];
            if (quest != null && quest.dialogueAfterCompleted != null && QuestManager.Instance.completedQuests.Contains(quest.questID))
                return quest;
        }
        return null;
    }

    private TalkObjective FindNextTalkObjective(QuestSO quest)
    {
        var active = ActiveOf(quest.questID);
        QuestObjective next = active != null ? active.Current : quest.objectives.FirstOrDefault();
        return next is TalkObjective talk && talk.npcID == npcID ? talk : null;
    }

    private static QuestManager.ActiveQuest ActiveOf(string questID) => QuestManager.Instance.activeQuests.Find(q => q.questID == questID);
    private static bool IsQuestActive(string questID) => ActiveOf(questID) != null;

    private IEnumerator PlayDialogueSequence(DialogueSO[] dialogues)
    {
        for (int i = 0; i < dialogues.Length - 1; i++)
        {
            bool finished = false;
            DialogueManager.instance.StartDialogue(dialogues[i], () => finished = true);
            yield return new WaitUntil(() => finished);
        }

        UnityAction listener = null;
        listener = () =>
        {
            DialogueManager.instance.onLastLineReached.RemoveListener(listener);
            DialogueManager.instance.isWaitingForAccept = true;
            ShowAcceptButton();
        };
        DialogueManager.instance.onLastLineReached.AddListener(listener);
        DialogueManager.instance.StartDialogue(dialogues[dialogues.Length - 1], null);
    }

    private void ShowAcceptButton()
    {
        if (btnAccept == null) return;
        if (btnAccept.TryGetComponent(out Button button))
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnAcceptQuest);
        }

        var active = ActiveOf(currentSelectedQuest.questID);
        bool last = active != null && active.objectives.Count(o => !o.isCompleted) == 1;
        var label = btnAccept.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null) label.text = active == null ? "Nhận nhiệm vụ" : last ? "Nhận thưởng" : "Tiếp tục";
        btnAccept.SetActive(true);
    }

    public void OnAcceptQuest()
    {
        // Chỉ NPC đang nói chuyện mới được xử lý, và chỉ một lần
        if (speaker != this || currentSelectedQuest == null || currentWaitingTalkObjective == null) return;
        speaker = null;
        AudioManager.Instance?.PlaySFX(Sfx.Click);
        DialogueManager.instance.isWaitingForAccept = false;

        if (btnAccept != null) btnAccept.SetActive(false);
        if (DialogueManager.instance.isDialogueActive) DialogueManager.instance.EndDialogue();

        string questID = currentSelectedQuest.questID;
        string objectiveDesc = currentWaitingTalkObjective.description;

        if (!IsQuestActive(questID)) QuestManager.Instance.AcceptQuest(currentSelectedQuest);
        QuestManager.Instance.CompleteObjective(questID, objectiveDesc);

        currentWaitingTalkObjective = null;
        currentSelectedQuest = null;

        if (ActiveOf(questID)?.Current is ReachLocationObjective && moveAfterDialogue != null)
            moveAfterDialogue.StartEscortImmediately();
    }
}
