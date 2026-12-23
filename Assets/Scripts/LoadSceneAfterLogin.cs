using System.Collections;
using UnityEngine;

public class LoadSceneAfterLogin : MonoBehaviour
{
    public static LoadSceneAfterLogin Instance;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // Giữ đối tượng này tồn tại vĩnh viễn
        }
        else
        {
            Destroy(gameObject); // Xóa bản sao thừa nếu quay lại cảnh cũ
        }
    }

    public void LoadNextScene()
    {
        if (LoadingScreen.IsBusy) return;
        LoadingScreen.LoadScene("GamePlay", "Đang vào thế giới", ready: IsPlayerReady);
        StopAllCoroutines();
        StartCoroutine(WaitAndLoadQuests());
    }

    static bool IsPlayerReady() => PlayerStats.Instance != null && PlayerStats.Instance.IsLoaded
                                   && QuestManager.Instance != null && QuestManager.Instance.IsLoaded;

    // Đợi đúng lúc có ví và FirestoreManager, không đoán theo số giây cố định vì mạng chậm sẽ làm mất quest.
    IEnumerator WaitAndLoadQuests()
    {
        yield return new WaitUntil(() => ShowWalletAddress.CurrentWallet != ""
                                         && FirestoreManager.Instance != null
                                         && QuestManager.Instance != null);
        FirestoreManager.Instance.LoadPlayerQuests(ShowWalletAddress.CurrentWallet, QuestManager.Instance.LoadAllProgress);
    }
}
