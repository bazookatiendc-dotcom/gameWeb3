using TMPro;
using UnityEngine;

/// <summary>Tên và cấp của quái, nằm ngay trên thanh máu. Tự tạo khi quái có displayName.</summary>
public class EnemyNameplate : MonoBehaviour
{
    private static readonly Color normal = new Color(1f, 0.96f, 0.84f);
    private static readonly Color elite = new Color(1f, 0.72f, 0.25f);

    private Transform owner;
    private Vector3 size;
    private TextMeshPro label;

    public static void Attach(BaseEnemy enemy, Transform hpBar)
    {
        var go = new GameObject("Nameplate");
        go.transform.SetParent(enemy.transform, false);
        float y = hpBar != null ? enemy.transform.InverseTransformPoint(hpBar.position).y + 0.28f : 1.1f;
        go.transform.localPosition = new Vector3(0f, y, 0f);

        var label = go.AddComponent<TextMeshPro>();
        label.font = GameData.Instance.font;
        label.fontSharedMaterial = GameData.Instance.outline;
        label.fontSize = 4f;
        label.alignment = TextAlignmentOptions.Bottom;
        label.rectTransform.sizeDelta = new Vector2(6f, 0.4f);
        label.rectTransform.pivot = new Vector2(0.5f, 0f);
        label.GetComponent<MeshRenderer>().sortingOrder = 30;

        var plate = go.AddComponent<EnemyNameplate>();
        plate.owner = enemy.transform;
        plate.label = label;
        plate.Write(enemy);
        plate.size = Vector3.one / Mathf.Abs(enemy.transform.localScale.x); // quái tinh anh to hơn nhưng chữ vẫn bằng nhau
    }

    /// <summary>Ghi lại tên và cấp, gọi khi quái vừa đổi cấp (đấu trường).</summary>
    public void Write(BaseEnemy enemy)
    {
        label.text = $"{enemy.DisplayName} <color=#FFFFFFD0>Lv{enemy.Level}</color>";
        label.color = enemy.IsElite || enemy.IsBoss ? elite : normal;
    }

    // Quái quay trái bằng scale âm, phải lật ngược lại để chữ không bị soi gương
    private void LateUpdate()
    {
        float sign = Mathf.Sign(owner.localScale.x);
        if (transform.localScale.x != size.x * sign) transform.localScale = new Vector3(size.x * sign, size.y, 1f);
    }
}
