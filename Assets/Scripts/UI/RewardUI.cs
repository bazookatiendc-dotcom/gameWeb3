using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>Bảng phần thưởng hiện lên khi xong một nhiệm vụ, tự đóng sau vài giây hoặc khi bấm vào.</summary>
public class RewardUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform panel;
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI amounts;
    [SerializeField] private TextMeshProUGUI unlocks;
    [SerializeField] private ItemCell itemCell;
    [SerializeField] private float hold = 4f;

    private CellPool<ItemCell> cells;

    private void Awake()
    {
        cells = new CellPool<ItemCell>(itemCell);
        Hide();
    }

    public void Show(QuestSO quest, List<string> unlocked)
    {
        title.text = quest.title;
        amounts.text = $"+{quest.reward.gold} xu     +{quest.reward.exp} kinh nghiệm";
        unlocks.text = string.Join("\n", unlocked);

        cells.Begin();
        foreach (var stack in quest.reward.items)
        {
            var item = GameData.Instance.Item(stack.id);
            if (item != null) cells.Next().Show(item.icon, item.rarity, stack.count > 1 ? "x" + stack.count : "", item.name);
        }
        cells.End();

        DOTween.Kill(this);
        group.alpha = 1f;
        group.blocksRaycasts = group.interactable = true;
        panel.localScale = Vector3.zero;
        DOTween.Sequence().SetId(this).SetUpdate(true).SetLink(gameObject)
            .Append(panel.DOScale(1f, 0.4f).SetEase(Ease.OutBack))
            .AppendInterval(hold)
            .Append(group.DOFade(0f, 0.3f))
            .OnComplete(Hide);
    }

    public void Hide()
    {
        DOTween.Kill(this);
        group.alpha = 0f;
        group.blocksRaycasts = group.interactable = false;
    }
}
