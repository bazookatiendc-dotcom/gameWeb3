using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public class StatManager : MonoBehaviour
{
    public static StatManager Instance;
    public class RowData
    {
        public int Level;
        public int EXP;
        public float HP;
        public float STR;
        public float DEF;
        public float MANA;
    }

    private readonly Dictionary<int, RowData> statTable = new Dictionary<int, RowData>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadCSV();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void LoadCSV()
    {
        TextAsset csvFile = Resources.Load<TextAsset>("PlayerStatus");
        if (csvFile == null)
        {
            Debug.LogError("Khong tim thay file PlayerStatus trong Resources!");
            return;
        }

        string[] lines = csvFile.text.Split('\n');
        for (int i = 1; i < lines.Length; i++)
        {
            string[] values = lines[i].Split(',');
            if (values.Length < 6) continue;

            // InvariantCulture: máy dùng tiếng Việt hiểu dấu chấm thập phân khác với file CSV
            var culture = CultureInfo.InvariantCulture;
            var row = new RowData
            {
                Level = int.Parse(values[0], culture),
                EXP = int.Parse(values[1], culture),
                HP = float.Parse(values[2], culture),
                STR = float.Parse(values[3], culture),
                DEF = float.Parse(values[4], culture),
                MANA = float.Parse(values[5], culture)
            };
            statTable[row.Level] = row;
        }
    }

    /// <summary>Trả về null nếu level nằm ngoài bảng (đã đạt cấp tối đa).</summary>
    public RowData GetDataByLevel(int level) => statTable.TryGetValue(level, out var row) ? row : null;
}
