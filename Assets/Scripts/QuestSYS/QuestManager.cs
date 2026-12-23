using System;
using System.Collections.Generic;
using UnityEngine;

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance;

    /// <summary>Tiến độ quest vừa đổi: nhận, xong một mục tiêu, đếm thêm quái, hoàn thành hoặc tải xong.</summary>
    public static event Action Changed;

    public List<ActiveQuest> activeQuests = new List<ActiveQuest>();
    public List<string> completedQuests = new List<string>();
    public List<string> permanentlyDestroyedObjects = new List<string>();
    public bool IsLoaded { get; private set; } = false;

    [Header("=== Quest Database ===")]
    public List<QuestSO> allQuests; // kéo tất cả QuestSO vào đây trong Inspector

    private readonly Dictionary<string, QuestSO> questSOCache = new Dictionary<string, QuestSO>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        foreach (var q in allQuests)
            if (q != null && !questSOCache.ContainsKey(q.questID))
                questSOCache[q.questID] = q;

        PlayerGear.Changed += CheckGearObjectives;
    }

    private void OnDestroy()
    {
        if (Instance == this) PlayerGear.Changed -= CheckGearObjectives;
    }

    public QuestSO Find(string questID) => questSOCache.TryGetValue(questID, out var so) ? so : null;

    // ====================== LOAD TỪ FIREBASE ======================
    public void LoadAllProgress(List<QuestProgress> activeData, List<string> completedData, List<string> destroyedData)
    {
        completedQuests = completedData ?? new List<string>();
        permanentlyDestroyedObjects = destroyedData ?? new List<string>();

        activeQuests.Clear();
        foreach (var data in activeData)
        {
            QuestSO so = Find(data.questID);
            if (so == null)
            {
                Debug.LogWarning($"[QuestManager] Không tìm thấy QuestSO cho questID: {data.questID}");
                continue;
            }

            var quest = new ActiveQuest(so);
            foreach (var obj in quest.objectives)
                if (data.completedObjectives.Contains(obj.description))
                    obj.isCompleted = true;
            quest.SetCounts(data.counts);
            activeQuests.Add(quest);
        }

        IsLoaded = true;
        ActivateQuestObjects();
        CheckGearObjectives();
        Changed?.Invoke();
    }

    public void AcceptQuest(QuestSO quest)
    {
        if (completedQuests.Contains(quest.questID) && !quest.isRepeatable) return;
        if (activeQuests.Exists(q => q.questID == quest.questID)) return; // tránh nhận trùng

        var newQuest = new ActiveQuest(quest);

        // Nếu đã giết quái của quest trước khi nhận thì tính luôn
        foreach (var obj in newQuest.objectives)
            if (obj is KillObjective k && permanentlyDestroyedObjects.Contains(k.targetEnemyInstanceID))
            {
                k.currentAmount++;
                obj.isCompleted = k.CheckCompletion();
            }

        activeQuests.Add(newQuest);
        SaveToFirebase();
        Changed?.Invoke();
        CheckGearObjectives();
    }

    // ====================== HOÀN THÀNH OBJECTIVE ======================
    public void CompleteObjective(string questID, string objectiveDesc)
    {
        var quest = activeQuests.Find(q => q.questID == questID);
        if (quest == null) return;

        var obj = quest.objectives.Find(o => o.description == objectiveDesc);
        if (obj != null) obj.isCompleted = true;

        if (quest.IsCompleted())
        {
            int before = Story.Progress;
            if (!completedQuests.Contains(quest.questID)) completedQuests.Add(quest.questID); // quest lặp lại chỉ ghi một lần
            activeQuests.Remove(quest);
            GiveReward(questID, before);
            SaveToFirebase();
            ActivateQuestObjects();
        }
        else SaveToFirebase();

        Changed?.Invoke();
    }

    private static void ActivateQuestObjects()
    {
        foreach (var a in FindObjectsByType<QuestObjectActivator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            a.CheckAndActivate();
    }

    // ====================== NHẬN THƯỞNG ======================
    private void GiveReward(string questID, int progressBefore)
    {
        QuestSO quest = Find(questID);
        if (quest == null)
        {
            Debug.LogWarning($"[GiveReward] Không tìm thấy QuestSO cho '{questID}', hãy thêm vào QuestManager.allQuests");
            return;
        }

        var reward = quest.reward;
        if (reward != null && PlayerStats.Instance != null)
        {
            PlayerStats.Instance.AddExp(reward.exp);
            PlayerStats.Instance.AddCoin(reward.gold);
            foreach (var item in reward.items) PlayerGear.Instance?.Add(item.id, item.count);
        }

        // Skin và khu vực được suy ra từ số chương đã qua, ở đây chỉ báo cho người chơi cái gì vừa mở
        var unlocked = new List<string>();
        int now = Story.Progress;
        foreach (var area in GameData.Instance.areas)
            if (JustReached(area.unlockQuest, progressBefore, now)) unlocked.Add("Mở khu: " + area.name);
        foreach (var skin in GameData.Instance.skins)
            if (JustReached(skin.unlockQuest, progressBefore, now)) unlocked.Add("Trang phục mới: " + skin.name);

        AudioManager.Instance?.PlaySFX(unlocked.Count > 0 ? Sfx.Unlock : Sfx.LevelUp);
        FindFirstObjectByType<RewardUI>()?.Show(quest, unlocked);
    }

    private static bool JustReached(string questID, int before, int now)
    {
        int chapter = Story.ChapterOf(questID);
        return chapter > before && chapter <= now;
    }

    // ====================== NOTIFY ======================
    public void NotifyEnemyKilled(string enemyInstanceID)
    {
        if (permanentlyDestroyedObjects.Contains(enemyInstanceID)) return;
        permanentlyDestroyedObjects.Add(enemyInstanceID);
        if (!CountKill(o => o is KillObjective k && k.targetEnemyInstanceID == enemyInstanceID)) SaveToFirebase();
    }

    /// <summary>Gọi khi bất kỳ con quái nào chết, để tính cho mục tiêu "diệt N con cùng loài".</summary>
    public void NotifySpeciesKilled(string species)
    {
        if (!string.IsNullOrEmpty(species)) CountKill(o => o is KillSpeciesObjective k && k.species == species);
    }

    private bool CountKill(Predicate<QuestObjective> matches)
    {
        bool counted = false;
        foreach (var quest in activeQuests.ToArray())
            foreach (var obj in quest.objectives)
            {
                if (obj.isCompleted || !matches(obj)) continue;
                counted = true;
                obj.Count++;
                if (obj.CheckCompletion()) CompleteObjective(quest.questID, obj.description);
                else
                {
                    SaveToFirebase();
                    Changed?.Invoke();
                }
            }
        return counted;
    }

    private void CheckGearObjectives()
    {
        foreach (var quest in activeQuests.ToArray())
            foreach (var obj in quest.objectives)
                if (!obj.isCompleted && obj is GearObjective && obj.CheckCompletion())
                    CompleteObjective(quest.questID, obj.description);
    }

    public void NotifyEscortComplete(string escortNPCID, string destinationID)
    {
        foreach (var quest in activeQuests)
            foreach (var obj in quest.objectives)
                if (obj is EscortObjective e && e.escortNPCID == escortNPCID && e.destinationLocationID == destinationID)
                {
                    e.escortCompleted = true;
                    CompleteObjective(quest.questID, obj.description);
                    return;
                }
    }

    public bool IsDestroyed(string instanceID) => permanentlyDestroyedObjects.Contains(instanceID);

    // ====================== SAVE / LOAD ======================
    public void SaveToFirebase()
    {
        // Chưa tải xong mà lưu thì sẽ xóa mất tiến trình cũ
        string wallet = ShowWalletAddress.CurrentWallet;
        if (!IsLoaded || wallet == "") return;

        FirestoreManager.Instance.SavePlayerQuests(wallet, GetActiveForSave(), completedQuests, permanentlyDestroyedObjects);
    }

    /// <summary>Xóa tiến trình trong bộ nhớ khi đăng xuất, để ví khác đăng nhập không thấy quest của ví trước.</summary>
    public void ResetProgress()
    {
        IsLoaded = false;
        activeQuests.Clear();
        completedQuests = new List<string>();
        permanentlyDestroyedObjects = new List<string>();
    }

    private List<QuestProgress> GetActiveForSave()
    {
        var list = new List<QuestProgress>();
        foreach (var q in activeQuests)
            list.Add(new QuestProgress
            {
                questID = q.questID,
                completedObjectives = q.GetCompletedNames(),
                counts = q.GetCounts(),
                isCompleted = q.IsCompleted()
            });
        return list;
    }

    // ====================== INNER CLASSES ======================
    [Serializable]
    public class ActiveQuest
    {
        public string questID;
        public string title;
        public List<QuestObjective> objectives = new List<QuestObjective>();

        public ActiveQuest(QuestSO data)
        {
            questID = data.questID;
            title = data.title;
            foreach (var o in data.objectives)
            {
                var copy = Instantiate(o);
                copy.isCompleted = false; // có asset lỡ lưu sẵn isCompleted = 1, bản mới luôn phải bắt đầu từ chưa xong
                copy.Count = 0;
                objectives.Add(copy);
            }
        }

        /// <summary>Mục tiêu đang phải làm, null nếu đã xong hết.</summary>
        public QuestObjective Current => objectives.Find(o => !o.isCompleted);

        public bool IsCompleted() => objectives.TrueForAll(o => o.isCompleted);

        public List<string> GetCompletedNames()
        {
            var list = new List<string>();
            foreach (var o in objectives)
                if (o.isCompleted) list.Add(o.description);
            return list;
        }

        // Số quái đã diệt của từng mục tiêu, dạng "thứ tự:số lượng"
        public List<string> GetCounts()
        {
            var list = new List<string>();
            for (int i = 0; i < objectives.Count; i++)
                if (!objectives[i].isCompleted && objectives[i].Count > 0) list.Add($"{i}:{objectives[i].Count}");
            return list;
        }

        public void SetCounts(List<string> saved)
        {
            if (saved == null) return;
            foreach (string entry in saved)
            {
                string[] parts = entry.Split(':');
                if (parts.Length == 2 && int.TryParse(parts[0], out int i) && int.TryParse(parts[1], out int count) && i >= 0 && i < objectives.Count)
                    objectives[i].Count = count;
            }
        }
    }

    [Serializable]
    public class QuestProgress
    {
        public string questID;
        public List<string> completedObjectives = new List<string>();
        public List<string> counts = new List<string>();
        public bool isCompleted;
    }
}
