using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>Ruy băng tên khu vực, trượt xuống vài giây khi nhân vật bước vào khu mới.</summary>
public class AreaTitle : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform ribbon;
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI subtitle;
    [SerializeField] private float hold = 2.2f;

    public static AreaTitle Instance { get; private set; }

    private float shownY;

    private void Awake()
    {
        Instance = this;
        shownY = ribbon.anchoredPosition.y;
        group.alpha = 0f;
    }

    public void Show(string areaName, string note)
    {
        title.text = areaName;
        subtitle.text = note;

        DOTween.Kill(this);
        group.alpha = 0f;
        ribbon.anchoredPosition = new Vector2(ribbon.anchoredPosition.x, shownY + 80f);
        DOTween.Sequence().SetId(this).SetLink(gameObject)
            .Append(group.DOFade(1f, 0.3f))
            .Join(ribbon.DOAnchorPosY(shownY, 0.45f).SetEase(Ease.OutBack))
            .AppendInterval(hold)
            .Append(group.DOFade(0f, 0.5f));
    }
}
