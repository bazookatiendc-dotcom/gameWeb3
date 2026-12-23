using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Một ô vật phẩm, dùng cho túi đồ, ô trang bị, shop và phần thưởng. Phần nào không cần thì để trống.</summary>
public class ItemCell : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image icon;
    [SerializeField] private Image frame;
    [SerializeField] private Image placeholder;
    [SerializeField] private TextMeshProUGUI corner;
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private TextMeshProUGUI price;
    [SerializeField] private GameObject wornMark;
    [SerializeField] private GameObject selection;

    public void Show(Sprite sprite, int rarity, string cornerText = "", string name = "", string priceText = "", bool worn = false, bool selected = false, bool dim = false)
    {
        icon.enabled = sprite != null;
        icon.sprite = sprite;
        icon.color = dim ? new Color(0.45f, 0.42f, 0.5f, 0.85f) : Color.white;
        if (placeholder != null) placeholder.enabled = sprite == null;
        if (frame != null)
        {
            frame.enabled = rarity >= 0 && sprite != null;
            frame.color = GearRules.RarityColor(Mathf.Max(0, rarity));
        }
        if (corner != null) corner.text = cornerText;
        if (label != null)
        {
            label.text = name;
            label.color = dim ? new Color32(120, 100, 90, 255) : new Color32(58, 40, 44, 255);
        }
        if (price != null) price.text = priceText;
        if (wornMark != null) wornMark.SetActive(worn);
        if (selection != null) selection.SetActive(selected);
    }

    public void OnClick(Action action)
    {
        if (button == null) return;
        button.onClick.RemoveAllListeners();
        if (action != null) button.onClick.AddListener(() => { AudioManager.Instance?.PlaySFX(Sfx.Click); action(); });
        button.interactable = action != null;
    }
}
