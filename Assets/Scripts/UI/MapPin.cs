using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Một khu trên bản đồ thế giới: bấm vào để xem, khu chưa mở thì phủ tối và có ổ khóa.</summary>
public class MapPin : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image shade;
    [SerializeField] private Image outline;
    [SerializeField] private GameObject lockIcon;
    [SerializeField] private TextMeshProUGUI label;

    public void Place(Vector2 min, Vector2 max, Action onClick)
    {
        var rect = (RectTransform)transform;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        button.onClick.AddListener(() => { AudioManager.Instance?.PlaySFX(Sfx.Click); onClick(); });
    }

    public void Show(string areaName, bool open, int chapter, bool selected)
    {
        shade.color = open ? new Color(0f, 0f, 0f, 0f) : new Color(0.07f, 0.05f, 0.14f, 0.72f);
        outline.enabled = selected;
        lockIcon.SetActive(!open);
        label.text = open ? areaName : $"Chương {chapter}";
        label.color = selected ? new Color32(255, 226, 120, 255) : Color.white;
    }
}
