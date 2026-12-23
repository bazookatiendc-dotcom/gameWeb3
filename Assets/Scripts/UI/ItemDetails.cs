using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Khung chi tiết của món đang chọn: tên, loại, chỉ số, so sánh với món đang mặc.</summary>
public class ItemDetails : MonoBehaviour
{
    [SerializeField] private GameObject content;
    [SerializeField] private ItemCell cell;
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI type;
    [SerializeField] private TextMeshProUGUI stats;
    [SerializeField] private TextMeshProUGUI empty;

    private const string Better = "#2F8F3A", Worse = "#C23B32", Soft = "#7A5B4A";

    public void Clear(string message)
    {
        content.SetActive(false);
        empty.text = message;
    }

    public void Show(GearItem item, int upgrade = 0, OwnedGear wornNow = null, bool compare = false, OwnedGear owned = null)
    {
        content.SetActive(true);
        empty.text = "";
        cell.Show(item.icon, item.rarity);
        title.text = item.name + (upgrade > 0 ? $" +{upgrade}" : "");

        bool lowLevel = item.IsGear && PlayerStats.Instance != null && PlayerStats.Instance.level < item.level;
        type.text = item.IsGear
            ? $"{GearRules.RarityName(item.rarity)} - {GearRules.KindName(item.kind)} - <color={(lowLevel ? Worse : Soft)}>Cần cấp {item.level}</color>"
            : GearRules.KindName(item.kind);

        var text = new StringBuilder();
        if (item.IsGear)
        {
            float k = GearRules.UpgradeMultiplier(upgrade);
            var other = wornNow != null ? GameData.Instance.Item(wornNow.id) : null;
            float o = wornNow != null ? GearRules.UpgradeMultiplier(wornNow.level) : 0f;
            void Line(string name, float value, float worn, string unit = "")
            {
                if (value == 0f && (!compare || worn == 0f)) return;
                text.Append($"{name}: +{value:0}{unit}");
                float diff = Mathf.Round(value) - Mathf.Round(worn);
                if (compare && diff != 0f) text.Append($"  <color={(diff > 0f ? Better : Worse)}>({(diff > 0f ? "+" : "")}{diff:0}{unit})</color>");
                text.AppendLine();
            }
            Line("Tấn công", item.attack * k, other != null ? other.attack * o : 0f);
            Line("Giáp", item.defense * k, other != null ? other.defense * o : 0f);
            Line("Máu", item.hp * k, other != null ? other.hp * o : 0f);
            Line("Mana", item.mana * k, other != null ? other.mana * o : 0f);
            Line("Tốc độ", item.speed, other != null ? other.speed : 0f, "%");
        }
        if (Affixes.Has(owned)) text.AppendLine($"<color=#7A3FA8>{Affixes.Describe(owned)}</color>");
        if (!string.IsNullOrEmpty(item.note)) text.Append($"<color={Soft}>{item.note}</color>");
        stats.text = text.ToString();
    }

    public void Show(SkinData skin, bool owned)
    {
        content.SetActive(true);
        empty.text = "";
        cell.Show(skin.icon, -1);
        title.text = skin.name;
        type.text = owned ? "Trang phục - đã có" : "Trang phục - chưa có";

        var text = new StringBuilder();
        if (skin.attack > 0) text.AppendLine($"Tấn công: +{skin.attack:0}");
        if (skin.defense > 0) text.AppendLine($"Giáp: +{skin.defense:0}");
        if (skin.hp > 0) text.AppendLine($"Máu: +{skin.hp:0}");
        text.Append($"<color={Soft}>{skin.note}</color>");
        stats.text = text.ToString();
    }
}
