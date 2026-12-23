using System.Collections;
using UnityEngine;

public class LoadSceneAfterLogout : MonoBehaviour
{
    public static LoadSceneAfterLogout Instance;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void LoadNextScene()
    {
        LoadingScreen.LoadScene("Login", "Đang lưu và đăng xuất", before: SaveThenLeave);
    }

    IEnumerator SaveThenLeave()
    {
        if (LoadSceneAfterLogin.Instance != null) LoadSceneAfterLogin.Instance.StopAllCoroutines();
        if (PlayerStats.Instance != null) PlayerStats.Instance.SaveNow();

        float deadline = Time.realtimeSinceStartup + 5f;
        while (FirestoreManager.Instance != null && FirestoreManager.Instance.PendingWrites > 0 && Time.realtimeSinceStartup < deadline)
            yield return null;

        // Các object này sống qua mọi scene. Nếu giữ lại, ví đăng nhập sau sẽ dùng nhân vật của ví trước.
        DestroyOwner(PlayerStats.Instance);
        DestroyOwner(StatManager.Instance);
        DestroyOwner(FirestoreManager.Instance);
        DestroyOwner(ShowWalletAddress.Instance);
        DestroyOwner(DialogueManager.instance);
        DestroyOwner(AudioManager.Instance);
        DestroyOwner(Web3Manager.Instance);
        if (QuestManager.Instance != null) QuestManager.Instance.ResetProgress();

        yield return null;
    }

    static void DestroyOwner(MonoBehaviour singleton)
    {
        if (singleton != null) Destroy(singleton.gameObject);
    }
}
