using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Quest/Quest Data")]
public class QuestSO : ScriptableObject
{
    public string questID;
    public string title;
    [TextArea(4, 10)] public string description;

    public List<QuestObjective> objectives = new List<QuestObjective>();
    public Reward reward;

    public QuestSO prerequisiteQuest;
    public bool isRepeatable = false;

    [Header("=== Dialogue sau khi hoàn thành quest ===")]
    public DialogueSO dialogueAfterCompleted;
}

[Serializable]
public class Reward
{
    public int gold;
    public int exp;
    [Tooltip("Đồ tặng kèm, id lấy trong GameData")] public List<ItemStack> items = new List<ItemStack>();
}

[Serializable]
public abstract class QuestObjective : ScriptableObject
{
    [Tooltip("Dùng làm khóa khi lưu tiến độ: không được trùng trong một quest, sửa là mất tiến độ đang làm dở")]
    public string description;
    [Tooltip("Câu hiện cho người chơi, để trống thì hiện description")] public string displayText;
    public bool isCompleted;
    public abstract bool CheckCompletion();

    /// <summary>Số đã làm được, chỉ có ở mục tiêu đếm số lượng.</summary>
    public virtual int Count { get => 0; set { } }
    public virtual int Required => 1;

    public string Text
    {
        get
        {
            string text = string.IsNullOrEmpty(displayText) ? description : displayText;
            return Required > 1 ? $"{text} ({(isCompleted ? Required : Mathf.Min(Count, Required))}/{Required})" : text;
        }
    }
}
