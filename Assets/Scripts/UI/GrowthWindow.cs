using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Cửa sổ Kỵ sĩ (phím K): cộng điểm thiên phú và bảng truy nã.</summary>
public class GrowthWindow : MonoBehaviour
{
    [Serializable]
    public class TalentRow { public TextMeshProUGUI name; public TextMeshProUGUI note; public Image fill; public Button add; }

    [Serializable]
    public class BountyCard { public TextMeshProUGUI title; public Image fill; public TextMeshProUGUI count; public TextMeshProUGUI reward; public ItemCell item; public Button action; public TextMeshProUGUI actionText; }

    [SerializeField] private TalentRow[] talents;
    [SerializeField] private TextMeshProUGUI points;
    [SerializeField] private Button reset;
    [SerializeField] private TextMeshProUGUI resetText;
    [SerializeField] private BountyCard[] bounties;
    [SerializeField] private TextMeshProUGUI doneText;

    private UIWindow window;

    private void Awake()
    {
        window = GetComponent<UIWindow>();
        window.Opened += Refresh;
        PlayerGear.Changed += RefreshIfOpen;
        for (int i = 0; i < talents.Length; i++)
        {
            var kind = (Talents.Kind)i;
            talents[i].add.onClick.AddListener(() => Talents.Add(kind));
        }
        reset.onClick.AddListener(() => Talents.Reset());
    }

    private void OnDestroy() => PlayerGear.Changed -= RefreshIfOpen;

    private void RefreshIfOpen()
    {
        if (window.IsOpen) Refresh();
    }

    private void Refresh()
    {
        if (PlayerGear.Instance == null) return;
        int free = Talents.Free, spent = 0;
        for (int i = 0; i < talents.Length; i++)
        {
            int level = Talents.Level((Talents.Kind)i);
            spent += level;
            talents[i].name.text = $"{Talents.Names[i]}  <size=80%>{level}/{Talents.MaxPoints}</size>";
            talents[i].note.text = Talents.Notes[i] + " mỗi điểm";
            talents[i].fill.fillAmount = level / (float)Talents.MaxPoints;
            talents[i].add.interactable = free > 0 && level < Talents.MaxPoints;
        }
        points.text = free > 0 ? $"Còn <color=#2F8F3A>{free}</color> điểm" : "Lên cấp để có thêm điểm";
        resetText.text = $"Chia lại - {Talents.ResetCost} xu";
        reset.interactable = spent > 0 && PlayerStats.Instance.coin >= Talents.ResetCost;

        var list = Bounties.Current();
        for (int i = 0; i < bounties.Length; i++)
        {
            var card = bounties[i];
            bool has = list != null && i < list.Count;
            card.title.transform.parent.gameObject.SetActive(has);
            if (!has) continue;
            var bounty = list[i];
            var item = GameData.Instance.Item(bounty.itemId);
            card.title.text = bounty.title;
            card.count.text = $"{Mathf.Min(bounty.have, bounty.need)}/{bounty.need}";
            card.fill.fillAmount = bounty.have / (float)bounty.need;
            card.reward.text = $"+{bounty.coins} xu";
            card.item.Show(item?.icon, item?.rarity ?? 0, "x" + bounty.itemCount);
            card.actionText.text = bounty.Done ? "Nhận" : $"Đổi - {Bounties.RerollCost} xu";
            card.action.interactable = bounty.Done || PlayerStats.Instance.coin >= Bounties.RerollCost;
            card.action.onClick.RemoveAllListeners();
            card.action.onClick.AddListener(() =>
            {
                if (bounty.Done) Bounties.Claim(bounty);
                else Bounties.Reroll(bounty);
                Refresh();
            });
        }
        doneText.text = $"Xong {PlayerGear.Instance.Data.bountiesDone} lệnh, đấu trường đợt {PlayerGear.Instance.Data.bestWave}";
    }
}
