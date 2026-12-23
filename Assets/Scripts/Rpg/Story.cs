using UnityEngine;

/// <summary>Tiến độ cốt truyện, dùng để mở khu vực và skin.</summary>
public static class Story
{
    /// <summary>Số chương đã qua, tính theo chương xa nhất. Người chơi cũ đã xong quest sau vẫn được mở các khu trước.</summary>
    public static int Progress
    {
        get
        {
            if (QuestManager.Instance == null) return 0;
            var chapters = GameData.Instance.chapters;
            for (int i = chapters.Count - 1; i >= 0; i--)
                if (chapters[i] != null && QuestManager.Instance.completedQuests.Contains(chapters[i].questID)) return i + 1;
            return 0;
        }
    }

    public static int ChapterOf(string questID) =>
        string.IsNullOrEmpty(questID) ? 0 : GameData.Instance.chapters.FindIndex(q => q != null && q.questID == questID) + 1;

    /// <summary>Đã qua chương của quest này chưa. Quest trống = không tính là đạt được.</summary>
    public static bool Reached(string questID)
    {
        int chapter = ChapterOf(questID);
        return chapter > 0 && Progress >= chapter;
    }

    public static bool IsOpen(AreaData area) => area == null || string.IsNullOrEmpty(area.unlockQuest) || Reached(area.unlockQuest);

    /// <summary>Khu mà nhân vật đang đứng, null nếu đang ở giữa các khu.</summary>
    public static AreaData AreaAt(Vector2 position)
    {
        AreaData best = null;
        foreach (var area in GameData.Instance.areas)
            if (area.bounds.Contains(position) && (best == null || area.bounds.size.sqrMagnitude < best.bounds.size.sqrMagnitude)) best = area;
        return best;
    }

    /// <summary>Quest cốt truyện đang làm hoặc sắp nhận, null nếu đã xong hết.</summary>
    public static QuestSO Current
    {
        get
        {
            var manager = QuestManager.Instance;
            if (manager == null) return null;
            foreach (var quest in GameData.Instance.chapters)
                if (quest != null && !manager.completedQuests.Contains(quest.questID)) return quest;
            return null;
        }
    }
}
