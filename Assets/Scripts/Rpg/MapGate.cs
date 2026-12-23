using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>Kết giới chặn đường sang một khu, tự tan khi cốt truyện mở khu đó.</summary>
[RequireComponent(typeof(BoxCollider2D))]
public class MapGate : MonoBehaviour
{
    [SerializeField, Tooltip("id khu trong GameData")] private string areaId;
    [SerializeField] private SpriteRenderer barrier;
    [SerializeField] private GameObject sign;
    [SerializeField] private TextMeshPro label;
    [SerializeField] private SpriteFx openFx;

    private bool open;
    private float nextMessageAt;

    private void Start()
    {
        QuestManager.Changed += Check;
        var area = GameData.Instance.Area(areaId);
        if (label != null) label.text = $"Chương {Story.ChapterOf(area.unlockQuest)}";
        if (barrier != null) barrier.DOFade(0.55f, 0.9f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(barrier.gameObject);
        Check();
    }

    private void OnDestroy() => QuestManager.Changed -= Check;

    private void Check()
    {
        bool shouldOpen = Story.IsOpen(GameData.Instance.Area(areaId));
        if (shouldOpen == open) return;
        open = shouldOpen;
        GetComponent<BoxCollider2D>().enabled = !open;
        if (sign != null) sign.SetActive(!open);
        if (barrier == null) return;

        barrier.gameObject.SetActive(true);
        if (!open) return;
        if (Time.timeSinceLevelLoad > 3f) SpriteFxPlayer.Play(openFx, transform.position, 0f, 3f); // vừa vào map thì tan luôn, không cần hiệu ứng
        barrier.gameObject.SetActive(false);
    }

    private void OnCollisionEnter2D(Collision2D other)
    {
        if (!other.collider.CompareTag("Player") || Time.time < nextMessageAt) return;
        nextMessageAt = Time.time + 2f;
        var area = GameData.Instance.Area(areaId);
        int chapter = Story.ChapterOf(area.unlockQuest);
        Toast.Show($"{area.name} đang bị kết giới chặn. Hoàn thành chương {chapter} để mở.", Toast.Bad);
        AudioManager.Instance?.PlaySFX(Sfx.NoMana);
    }
}
