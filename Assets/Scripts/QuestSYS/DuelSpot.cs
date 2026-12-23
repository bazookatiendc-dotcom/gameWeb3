using UnityEngine;

/// <summary>
/// Chỗ một hiệp sĩ canh đường. Tới đúng bước nhiệm vụ mà bước lại gần thì hai bên nói vài câu rồi đấu.
/// Thắng xong chương đó rồi vẫn quay lại tái đấu được để săn đá, bùa và đồ hiếm.
/// </summary>
public class DuelSpot : MonoBehaviour
{
    [SerializeField, Tooltip("Hiệp sĩ mẫu, nằm sẵn trong scene ở trạng thái tắt")] private GameObject knight;
    [SerializeField] private string questId;
    [SerializeField] private string species;
    [SerializeField] private DialogueSO intro;
    [SerializeField] private DialogueSO defeated;
    [SerializeField] private float wakeDistance = 7f;
    [SerializeField, Tooltip("Người chơi chạy xa hơn mức này thì trận đấu hủy")] private float leashDistance = 20f;
    [SerializeField] private float rematchDelay = 180f;
    [SerializeField] private Color color = Color.white;

    public string Species => species;

    private BaseEnemy alive;
    private bool talked;        // đã nói câu mở đầu trong lần chơi này
    private bool starting;
    private bool storyDuel;
    private float readyAt;
    private float checkAt;

    private bool IsStoryStep
    {
        get
        {
            var quest = QuestManager.Instance != null ? QuestManager.Instance.activeQuests.Find(q => q.questID == questId) : null;
            return quest?.Current is KillSpeciesObjective kill && kill.species == species;
        }
    }

    private void Update()
    {
        if (Time.time < checkAt || starting) return;
        checkAt = Time.time + 0.25f;
        var player = PlayerStats.Instance;
        if (player == null || PlayerHealth.instance == null) return;
        float distance = Vector2.Distance(player.transform.position, transform.position);

        if (alive != null)
        {
            if (alive.IsDead) Won();
            else if (PlayerHealth.instance.IsDead || distance > leashDistance) Leave();
            return;
        }

        if (Time.time < readyAt || distance > wakeDistance || PlayerHealth.instance.IsDead || UIWindow.InputBlocked) return;
        bool story = IsStoryStep;
        if (!story && !Story.Reached(questId)) return;

        storyDuel = story;
        if (story && !talked && intro != null && DialogueManager.instance != null)
        {
            talked = starting = true;
            DialogueManager.instance.StartDialogue(intro, () => { starting = false; Appear(); });
        }
        else Appear();
    }

    private void Appear()
    {
        var fx = CombatFx.Instance;
        SpriteFxPlayer.Play(fx.thunder, transform.position + Vector3.up * 2.6f, 0f, 1.2f)?.Tint(color);
        SpriteFxPlayer.Play(fx.shockwave, transform.position, 0f, 1.6f)?.Tint(color);
        SpriteFxPlayer.Play(fx.crack, transform.position + Vector3.down * 0.6f, 0f, 1.6f);
        Sparks.Burst(transform.position, Vector2.zero, color, 30, 10f);
        AudioManager.Instance?.PlaySFX(Sfx.Explosion);
        GameFeel.Shake(0.4f, 0.4f);

        var go = Instantiate(knight, transform.position, Quaternion.identity, transform);
        go.name = knight.name;
        go.SetActive(true);
        alive = go.GetComponent<BaseEnemy>();
        if (!storyDuel) Toast.Show($"{alive.DisplayName} nhận lời tái đấu", Toast.Good);
    }

    private void Won()
    {
        alive = null;
        readyAt = Time.time + rematchDelay;
        if (storyDuel && defeated != null) StartCoroutine(Speak());
    }

    private System.Collections.IEnumerator Speak()
    {
        yield return new WaitForSecondsRealtime(1.6f);
        while (UIWindow.InputBlocked || PlayerHealth.instance.IsDead) yield return null;
        DialogueManager.instance?.StartDialogue(defeated);
    }

    private void Leave()
    {
        SpriteFxPlayer.Play(CombatFx.Instance.puff, alive.transform.position)?.Tint(color);
        Destroy(alive.gameObject);
        alive = null;
        readyAt = Time.time + 3f;
    }
}
