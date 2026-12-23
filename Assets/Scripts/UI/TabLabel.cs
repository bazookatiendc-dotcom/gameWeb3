using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Đổi màu chữ theo nền của tab: tab đang chọn nền giấy sáng thì chữ phải tối.</summary>
[RequireComponent(typeof(TextMeshProUGUI))]
public class TabLabel : MonoBehaviour
{
    private static readonly Color onPaper = new Color32(58, 40, 44, 255);
    private static readonly Color onWood = new Color32(255, 241, 208, 255);

    private TextMeshProUGUI label;
    private Image tab;

    private void Awake()
    {
        label = GetComponent<TextMeshProUGUI>();
        tab = transform.parent.GetComponent<Image>();
    }

    private void LateUpdate()
    {
        Color color = tab.sprite != null && tab.sprite.name == "TabOn" ? onPaper : onWood;
        if (label.color != color) label.color = color;
    }
}
