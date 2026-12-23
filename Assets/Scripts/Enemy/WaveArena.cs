using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

/// <summary>
/// Đấu trường đánh theo đợt: đứng giữa vòng nhấn F để bắt đầu, mỗi đợt quái đông và mạnh hơn theo cấp nhân vật.
/// Cứ năm đợt có một hiệp sĩ bóng ma và phần thưởng lớn. Ngã xuống hoặc ra khỏi vòng thì dừng.
/// </summary>
public class WaveArena : MonoBehaviour
{
    private const int ChampionEvery = 5;

    [SerializeField, Tooltip("Từ yếu tới mạnh, đợt càng cao càng gặp nhiều loài")] private GameObject[] species;
    [SerializeField] private GameObject[] champions;
    [SerializeField] private string unlockQuest;
    [SerializeField] private TextMeshPro sign;
    [SerializeField] private SpriteRenderer ring;
    [SerializeField] private float radius = 6.5f;

    public int Wave { get; private set; }
    public bool Running { get; private set; }

    private readonly List<NormalEnemy> alive = new List<NormalEnemy>();
    private float signAt;

    private bool Lost => PlayerHealth.instance.IsDead || Vector2.Distance(PlayerStats.Instance.transform.position, transform.position) > radius + 2.5f;

    private void Update()
    {
        if (PlayerStats.Instance == null || PlayerGear.Instance == null || PlayerHealth.instance == null) return;
        bool open = Story.Reached(unlockQuest);
        if (Time.time >= signAt)
        {
            signAt = Time.time + 0.5f;
            int best = PlayerGear.Instance.Data.bestWave;
            sign.text = Running ? $"Đợt {Wave}" : !open ? "Mở sau chương 2" : best > 0 ? $"Nhấn F để vào trận\nKỷ lục: đợt {best}" : "Nhấn F để vào trận";
            ring.color = new Color(1f, Running ? 0.35f : 0.8f, 0.3f, open ? 0.5f : 0.2f);
        }
        if (Running || !open || UIWindow.InputBlocked || PlayerHealth.instance.IsDead || !Input.GetKeyDown(KeyCode.F)) return;
        if (Vector2.Distance(PlayerStats.Instance.transform.position, transform.position) < 2f) Begin();
    }

    public void Begin()
    {
        if (!Running) StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        Running = true;
        for (Wave = 1; ; Wave++)
        {
            bool champion = Wave % ChampionEvery == 0;
            int level = Mathf.Max(1, PlayerStats.Instance.level - 1 + Wave / 3);
            int count = champion ? 1 + Wave / 10 : Mathf.Min(9, 3 + Wave / 2);
            AreaTitle.Instance?.Show($"Đợt {Wave}", champion ? $"Hiệp sĩ bóng ma cấp {level}" : $"{count} quái cấp {level}");
            yield return new WaitForSeconds(1.2f);

            for (int i = 0; i < count && !Lost; i++)
            {
                Spawn(champion, level, i * 360f / count + Random.Range(-15f, 15f));
                yield return new WaitForSeconds(0.12f);
            }
            while (!Lost && alive.Any(e => e != null && !e.IsDead)) yield return null;
            if (Lost) break;

            alive.Clear();
            Reward(champion, level);
            for (float until = Time.time + (champion ? 5f : 2.5f); Time.time < until && !Lost;) yield return null;
            if (Lost) { Wave++; break; } // đợt này đã qua, chỉ bỏ đợt sau
        }
        Finish(Wave - 1);
    }

    private void Spawn(bool champion, int level, float angle)
    {
        var pool = champion ? champions : species;
        int kinds = champion ? pool.Length : Mathf.Clamp(1 + (Wave + PlayerStats.Instance.level) / 3, 1, pool.Length);
        Vector2 at = (Vector2)transform.position + (Vector2)(Quaternion.Euler(0f, 0f, angle) * Vector2.right * (radius * 0.75f));

        var fx = CombatFx.Instance;
        SpriteFxPlayer.Play(champion ? fx.thunder : fx.puff, champion ? at + Vector2.up * 2.6f : at);
        SpriteFxPlayer.Play(fx.shockwave, at, 0f, champion ? 1.4f : 0.6f)?.Tint(new Color(1f, 0.6f, 0.3f));
        var go = Instantiate(pool[Random.Range(0, kinds)], at, Quaternion.identity, transform);
        var enemy = go.GetComponent<NormalEnemy>();
        if (champion) enemy.EnterArena(level, 1.6f, 1.15f, "Hiệp Sĩ Bóng Ma");
        else enemy.EnterArena(level, 0.8f, 0.9f);
        alive.Add(enemy);
    }

    private void Reward(bool champion, int level)
    {
        int coins = level * (6 + Wave) * (champion ? 4 : 1);
        var stats = PlayerStats.Instance;
        stats.AddCoin(coins);
        stats.currentHp = Mathf.Min(stats.MaxHp, stats.currentHp + stats.MaxHp * 0.2f);
        Toast.Show($"Qua đợt {Wave}: +{coins} xu, hồi 20% máu", Toast.Good);
        AudioManager.Instance?.PlaySFX(Sfx.Coin);
        if (!champion) return;

        Vector3 at = transform.position;
        LootPickup.Spawn(GameData.Instance.Item(GearRules.LuckStone), 1 + Wave / 10, at);
        if (Random.value < 0.5f) LootPickup.Spawn(GameData.Instance.Item(GearRules.GuardCharm), 1, at);
        var gear = GameData.Instance.items.Where(i => i.IsGear && i.level <= stats.level + 1 && i.level >= stats.level - 5).ToArray();
        if (gear.Length > 0) LootPickup.Spawn(gear[Random.Range(0, gear.Length)], 1, at);
    }

    private void Finish(int cleared)
    {
        foreach (var enemy in alive)
            if (enemy != null) Destroy(enemy.gameObject);
        alive.Clear();
        Running = false;
        bool record = cleared > PlayerGear.Instance.Data.bestWave;
        if (record) PlayerGear.Instance.RecordWave(cleared);
        Toast.Show(record ? $"Kỷ lục mới: qua {cleared} đợt!" : $"Dừng lại sau {cleared} đợt", record ? Toast.Good : Color.white);
    }
}

