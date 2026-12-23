using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

public class DamagePopup : MonoBehaviour
{
    public static readonly Color EnemyHit = new Color(1f, 0.92f, 0.4f);
    public static readonly Color Crit = new Color(1f, 0.5f, 0.12f);
    public static readonly Color PlayerHit = new Color(1f, 0.2f, 0.2f);
    public static readonly Color Heal = new Color(0.45f, 1f, 0.45f);
    public static readonly Color Mana = new Color(0.45f, 0.75f, 1f);
    public static readonly Color Coin = new Color(1f, 0.82f, 0.25f);

    public TextMeshPro textMesh;

    public void Setup(string text, Vector3 position, Color color, float size, Action onDone)
    {
        // Lệch ngẫu nhiên một chút để nhiều số không đè lên nhau
        position += new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), UnityEngine.Random.Range(0f, 0.25f));
        transform.position = position;
        textMesh.text = text;
        textMesh.color = color;

        Vector3 scale = transform.localScale;
        transform.localScale = scale * (1.6f * size);

        DOTween.Sequence()
            .Append(transform.DOScale(scale * size, 0.15f).SetEase(Ease.OutBack))
            .Join(transform.DOMoveY(position.y + 1.1f, 0.8f).SetEase(Ease.OutCubic))
            .Insert(0.35f, textMesh.DOFade(0f, 0.45f))
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                transform.localScale = scale;
                onDone();
            });
    }
}
