using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Một bầy quái của khu: con nào chết thì một lúc sau hồi sinh đúng chỗ cũ, để khu luôn có quái mà săn.
/// Đặt NormalEnemy làm con của object này. Rương chỉ cần diệt mỗi con một lần nên không bị ảnh hưởng.
/// </summary>
[DefaultExecutionOrder(-50)] // sao bản mẫu trước khi quái kịp gắn bảng tên và chạy AI
public class EnemyZone : MonoBehaviour
{
    [SerializeField] private float respawnDelay = 20f;
    [SerializeField] private float eliteRespawnDelay = 90f;
    [SerializeField, Tooltip("Nhân vật đứng gần hơn mức này thì chưa hồi sinh, tránh quái hiện ra ngay trên đầu")]
    private float safeDistance = 6f;
    [SerializeField] private SpriteFx respawnFx;

    private class Spot
    {
        public GameObject template;
        public NormalEnemy alive;
        public Vector3 position;
        public bool elite;
        public float respawnAt = -1f;
    }

    private readonly List<Spot> spots = new List<Spot>();
    private float checkAt;

    private void Awake()
    {
        // Bản mẫu nằm dưới một object tắt nên Awake của nó chưa chạy, lúc cần mới nhân ra
        var holder = new GameObject("Templates").transform;
        holder.gameObject.SetActive(false);
        holder.SetParent(transform, false);

        foreach (var enemy in GetComponentsInChildren<NormalEnemy>())
        {
            var copy = Instantiate(enemy.gameObject, holder);
            copy.name = enemy.name;
            spots.Add(new Spot { template = copy, alive = enemy, position = enemy.transform.position, elite = enemy.IsElite });
        }
    }

    private void Update()
    {
        if (Time.time < checkAt) return;
        checkAt = Time.time + 0.5f;

        foreach (var spot in spots)
        {
            if (spot.alive != null) continue;
            if (spot.respawnAt < 0f) spot.respawnAt = Time.time + (spot.elite ? eliteRespawnDelay : respawnDelay);
            if (Time.time < spot.respawnAt) continue;

            var player = PlayerStats.Instance;
            if (player != null && Vector2.Distance(player.transform.position, spot.position) < safeDistance) continue;

            var go = Instantiate(spot.template, spot.position, Quaternion.identity, transform);
            go.name = spot.template.name;
            SpriteFxPlayer.Play(respawnFx, spot.position);
            spot.alive = go.GetComponent<NormalEnemy>();
            spot.respawnAt = -1f;
        }
    }
}
