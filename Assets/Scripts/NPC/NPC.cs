using System.Collections;
using UnityEngine;

public class NPC : MonoBehaviour
{
    public CapsuleCollider2D col;
    public Rigidbody2D rb;
    public NPC_Patrol patrol;
    public GameObject interaction;
    public Animator animator;
    public string npcID = "npc1";

    private bool isEscorting;
    private NPC_QuestGiver questGiver;
    private bool playerNear;

    void Start()
    {
        questGiver = GetComponent<NPC_QuestGiver>();

        if (patrol != null) patrol.enabled = true;
        if (interaction != null) interaction.SetActive(false);

        if (rb != null)
            rb.bodyType = RigidbodyType2D.Kinematic;

        StartCoroutine(LoadSavedPosition());
        QuestManager.Changed += OnQuestChanged;
    }

    private void OnDestroy() => QuestManager.Changed -= OnQuestChanged;

    // Vừa đứng cạnh vừa mở được quest mới thì hiện nút nói chuyện luôn, không bắt đi ra rồi vào lại
    private void OnQuestChanged()
    {
        if (playerNear && !isEscorting && interaction != null && !interaction.activeSelf && HasPendingTalkObjective()) interaction.SetActive(true);
    }

    // Địa chỉ ví được lấy bất đồng bộ nên lúc Start thường chưa có, phải đợi
    private IEnumerator LoadSavedPosition()
    {
        yield return new WaitUntil(() => ShowWalletAddress.CurrentWallet != "" && FirestoreManager.Instance != null);
        FirestoreManager.Instance.LoadNPCPosition(ShowWalletAddress.CurrentWallet, npcID, savedPos =>
        {
            if (this != null && !isEscorting && savedPos != Vector3.zero) transform.position = savedPos;
        });
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        playerNear = true;
        if (HasPendingTalkObjective())
        {
            if (patrol != null) patrol.enabled = false;

            if (interaction != null)
                interaction.SetActive(true);

            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = Vector2.zero;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        playerNear = false;
        if (patrol != null) patrol.enabled = true;

        if (interaction != null)
            interaction.SetActive(false);
    }

    private bool HasPendingTalkObjective() => questGiver != null && questGiver.CanTalk();

    public void BeginEscort()
    {
        isEscorting = true;

        if (patrol != null) patrol.enabled = false;
        if (interaction != null) interaction.SetActive(false);

        rb.bodyType = RigidbodyType2D.Kinematic;

        if (animator != null)
            animator.Play("walk");
    }

    public void EndEscort()
    {
        isEscorting = false;

        rb.bodyType = RigidbodyType2D.Kinematic;

        if (interaction != null)
            interaction.SetActive(false);

        if (animator != null)
            animator.Play("idle");

        if (patrol != null)
            Invoke(nameof(EnablePatrol), 0.5f);
    }

    private void EnablePatrol()
    {
        if (patrol != null)
            patrol.enabled = true;
    }
}