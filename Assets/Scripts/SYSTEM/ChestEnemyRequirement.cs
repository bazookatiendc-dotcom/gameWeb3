using UnityEngine;

public class ChestEnemyRequirement : MonoBehaviour
{
    public GameObject[] requiredEnemies;
    public float interactRange = 2.5f;
    public string playerTag = "Player";
    public GameObject chestClosed;
    public GameObject chestOpen;
    public GameObject interactHint;

    [Header("Phần thưởng")]
    public int coinReward = 100;
    [Tooltip("Đồ trong rương, id lấy trong GameData")] public System.Collections.Generic.List<ItemStack> itemRewards = new System.Collections.Generic.List<ItemStack>();

    private Transform playerTransform;
    private bool isOpen = false;

    private void Start()
    {
        GameObject player = GameObject.FindWithTag(playerTag);
        if (player != null)
            playerTransform = player.transform;

        if (interactHint != null)
            interactHint.SetActive(false);

        if (chestOpen != null)
            chestOpen.SetActive(false);
    }

    private void Update()
    {
        if (isOpen || playerTransform == null) return;
        if (PlayerGear.Instance != null && PlayerGear.Instance.WasOpened(SaveId))
        {
            ShowOpened();
            return;
        }

        bool allDead = AreAllEnemiesDestroyed();
        bool inRange = Vector3.Distance(transform.position, playerTransform.position) <= interactRange;

        if (interactHint != null)
            interactHint.SetActive(allDead && inRange);

        if (allDead && inRange && Input.GetKeyDown(KeyCode.F))
            OpenChest();
    }

    private bool AreAllEnemiesDestroyed()
    {
        foreach (GameObject enemy in requiredEnemies)
        {
            if (enemy != null && enemy.activeInHierarchy)
                return false;
        }
        return true;
    }

    // Tên và vị trí làm khóa, vì nhiều rương trùng tên
    private string SaveId => $"chest:{Mathf.RoundToInt(transform.position.x)}:{Mathf.RoundToInt(transform.position.y)}";

    private void ShowOpened()
    {
        isOpen = true;
        if (chestClosed != null) chestClosed.SetActive(false);
        if (chestOpen != null) chestOpen.SetActive(true);
    }

    private void OpenChest()
    {
        if (PlayerGear.Instance != null && !PlayerGear.Instance.TryOpen(SaveId))
        {
            ShowOpened();
            return;
        }
        isOpen = true;

        if (interactHint != null)
            interactHint.SetActive(false);

        if (chestClosed != null)
            chestClosed.SetActive(false);

        if (chestOpen != null)
            chestOpen.SetActive(true);
        AudioManager.Instance?.PlaySFX(Sfx.OpenChest);
        GiveCoinReward();
    }

    private void GiveCoinReward()
    {
        PlayerStats.Instance.AddCoin(coinReward);
        Toast.Show($"Rương: +{coinReward} xu", Toast.Good);
        foreach (var item in itemRewards)
        {
            PlayerGear.Instance?.Add(item.id, item.count);
            var data = GameData.Instance.Item(item.id);
            if (data != null) Toast.Show($"+{item.count} {data.name}", Toast.Good, data.icon);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 1f, 0.5f, 0.25f);
        Gizmos.DrawSphere(transform.position, interactRange);
        Gizmos.color = new Color(0f, 1f, 0.5f, 1f);
        Gizmos.DrawWireSphere(transform.position, interactRange);
    }
}