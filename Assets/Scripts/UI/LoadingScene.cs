using System.Collections;
using UnityEngine;

/// <summary>Bật nhạc nền của GamePlay khi màn hình chờ đã mở ra. Phần hình nằm ở LoadingScreen.</summary>
public class LoadingScene : MonoBehaviour
{
    public CanvasGroup canvasGroup;

    void Awake()
    {
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    IEnumerator Start()
    {
        yield return new WaitWhile(() => LoadingScreen.IsBusy);
        AudioManager.Instance?.PlayMusic(0);
    }
}
