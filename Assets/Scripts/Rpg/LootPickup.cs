using UnityEngine;

/// <summary>Món đồ rơi dưới đất: nảy lên, nằm chờ rồi tự bay về nhân vật khi lại gần.</summary>
public class LootPickup : MonoBehaviour
{
    private const float MagnetRange = 3.2f;
    private const float PickRange = 0.5f;
    private const float Lifetime = 60f;
    private const float PopTime = 0.45f;

    private GearItem item;
    private int count;
    private Vector3 from, to;
    private float age;
    private float speed;

    public static void Spawn(GearItem item, int count, Vector3 at)
    {
        if (count <= 0) return;
        var go = new GameObject("Loot " + item.id);
        var body = go.AddComponent<SpriteRenderer>();
        body.sprite = item.icon;
        body.sortingOrder = 6;
        go.transform.localScale = Vector3.one * 1.1f;
        go.transform.position = at;

        var loot = go.AddComponent<LootPickup>();
        loot.item = item;
        loot.count = count;
        loot.from = at;
        loot.to = at + (Vector3)(Random.insideUnitCircle.normalized * Random.Range(0.5f, 1.1f));
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (age < PopTime)
        {
            float t = age / PopTime;
            transform.position = Vector3.Lerp(from, to, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.9f);
            return;
        }
        if (age > Lifetime)
        {
            Destroy(gameObject);
            return;
        }

        var player = PlayerGear.Instance;
        if (player == null) return;
        float distance = Vector2.Distance(player.transform.position, transform.position);
        if (distance < PickRange)
        {
            string label = player.PickUp(item, count);
            Toast.Show($"+{count} {label}", GearRules.RarityColor(item.rarity), item.icon);
            AudioManager.Instance?.PlaySFX(Sfx.Pickup);
            Destroy(gameObject);
        }
        else if (distance < MagnetRange)
        {
            speed += 30f * Time.deltaTime;
            transform.position = Vector2.MoveTowards(transform.position, player.transform.position, speed * Time.deltaTime);
        }
        else
        {
            speed = 0f;
            transform.position = to + Vector3.up * (Mathf.Sin(age * 4f) * 0.06f);
            from = to;
        }
    }
}
