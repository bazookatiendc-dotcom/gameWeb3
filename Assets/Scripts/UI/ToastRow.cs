using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ToastRow : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform body;
    [SerializeField] private Image icon;
    [SerializeField] private TextMeshProUGUI label;

    public string Text { get; private set; }

    public void Set(string text, Color color, Sprite sprite)
    {
        Text = text;
        label.text = text;
        label.color = color;
        icon.gameObject.SetActive(sprite != null);
        icon.sprite = sprite;
        label.rectTransform.offsetMin = new Vector2(sprite != null ? 62f : 20f, label.rectTransform.offsetMin.y);
    }

    public void Play(Action done)
    {
        Stop();
        group.alpha = 1f;
        body.anchoredPosition = new Vector2(-40f, 0f);
        DOTween.Sequence().SetId(this).SetUpdate(true).SetLink(gameObject)
            .Append(body.DOAnchorPosX(0f, 0.18f).SetEase(Ease.OutBack))
            .AppendInterval(2.4f)
            .Append(group.DOFade(0f, 0.35f))
            .OnComplete(() => done());
    }

    public void Stop() => DOTween.Kill(this);
}
