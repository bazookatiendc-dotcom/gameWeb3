using DG.Tweening;
using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance;
    public GameObject levelup;

    [Header("Player Data")]
    public string walletAddress;
    public int level = 1;
    public int currentExp = 0;

    [Header("Chỉ số gốc theo cấp (chưa tính trang bị)")]
    public int requiredExp;
    public float maxHp;
    public float maxMana;
    public float strength;
    public float defense;

    [Header("Current Status")]
    public float currentHp;
    public float currentMana;

    // Chỉ số thật dùng khi chơi = gốc + trang bị + thuốc. Chỉ lưu chỉ số gốc.
    /// <summary>Hút máu từ đòn đánh. Đã ngã xuống thì không hồi lại được.</summary>
    public void Leech(float amount)
    {
        if (amount > 0f && currentHp > 0f) currentHp = Mathf.Min(MaxHp, currentHp + amount);
    }

    public float MaxHp => Mathf.Round((maxHp + Gear(g => g.Hp)) * (1f + Talents.Bonus(Talents.Kind.Health)));
    public float MaxMana => maxMana + Gear(g => g.Mana);
    public float Attack => (strength + Gear(g => g.Attack)) * (1f + Gear(g => g.BuffAttack) / 100f + Talents.Bonus(Talents.Kind.Attack));
    public float Defense => (defense + Gear(g => g.Defense)) * (1f + Gear(g => g.BuffDefense) / 100f);
    public float MoveSpeed => 1f + Gear(g => g.Speed + g.BuffSpeed) / 100f;

    private static float Gear(System.Func<PlayerGear, float> pick) => PlayerGear.Instance != null ? pick(PlayerGear.Instance) : 0f;

    [Header("Currency")]
    public int coin = 0;

    [Header("Lưu tự động")]
    [SerializeField, Tooltip("Gom các thay đổi (exp, coin...) rồi lưu một lần sau ngần này giây")]
    private float saveDelay = 5f;
    [SerializeField, Tooltip("Lưu vị trí định kỳ, vì trình duyệt không báo khi người chơi đóng tab")]
    private float autoSaveInterval = 30f;

    [SerializeField] private RespawnManager respawnManager;
    [SerializeField] private SpriteFx levelUpFx;

    /// <summary>Chỉ được lưu sau khi đã tải xong, nếu không sẽ ghi đè tiến trình cũ bằng chỉ số mặc định.</summary>
    public bool IsLoaded { get; private set; }

    private float saveAt = float.PositiveInfinity;

    private void Awake()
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

    private async void Start()
    {
        if (levelup != null) levelup.SetActive(false);

        Apply(new PlayerSaveData()); // chỉ số tạm cho tới khi tải xong, cũng dùng khi chạy thử không có ví

        try
        {
            string address = await ThirdwebManager.Instance.SDK.wallet.GetAddress();
            if (this == null || string.IsNullOrEmpty(address)) return;
            walletAddress = address.Trim();
            LoadPlayerData();
        }
        catch (System.Exception e)
        {
            Debug.LogError("Không lấy được ví, tiến trình sẽ không được lưu: " + e.Message);
        }
    }

    private void Update()
    {
        if (Time.unscaledTime >= saveAt) SaveNow();
    }

    public void LoadPlayerData()
    {
        FirestoreManager.Instance.LoadPlayer(walletAddress, OnPlayerLoaded, () =>
        {
            Debug.LogError("Không tải được nhân vật, thử lại sau 5 giây.");
            if (this != null) Invoke(nameof(LoadPlayerData), 5f);
        });
    }

    private void OnPlayerLoaded(PlayerSaveData d)
    {
        if (this == null) return;
        if (d.position != Vector3.zero) transform.position = d.position;
        Apply(d);
        IsLoaded = true;
        SaveLater(autoSaveInterval);
    }

    private void Apply(PlayerSaveData d)
    {
        level = d.level;
        currentExp = d.exp;
        maxHp = d.maxHp;
        maxMana = d.maxMana;
        strength = d.strength;
        defense = d.defense;
        coin = d.coin;
        PlayerGear.Instance?.Load(d.rpg); // trước máu, vì máu tối đa tính cả trang bị
        currentHp = d.hp > 0 ? Mathf.Min(d.hp, MaxHp) : MaxHp; // thoát game lúc đang chết thì vào lại với đầy máu
        currentMana = d.mana;

        var row = StatManager.Instance != null ? StatManager.Instance.GetDataByLevel(level) : null;
        requiredExp = row != null ? row.EXP : 0;
        RefreshUI();
    }

    public void AddExp(int amount)
    {
        currentExp += amount;
        bool leveledUp = false;

        // requiredExp = 0 nghĩa là chưa có bảng chỉ số hoặc đã max cấp, không được lặp
        while (requiredExp > 0 && currentExp >= requiredExp)
        {
            var next = StatManager.Instance.GetDataByLevel(level + 1);
            if (next == null)
            {
                currentExp = requiredExp;
                break;
            }

            currentExp -= requiredExp;
            level = next.Level;
            maxHp += next.HP;
            maxMana += next.MANA;
            strength += next.STR;
            defense += next.DEF;
            requiredExp = next.EXP;
            currentHp = MaxHp;
            currentMana = Mathf.Max(currentMana, MaxMana);
            leveledUp = true;
        }

        if (leveledUp)
        {
            AudioManager.Instance?.PlaySFX(Sfx.LevelUp);
            TriggerLevelUpAnimation();
            Toast.Show($"Lên cấp {level}!", Toast.Good);
        }
        MarkDirty();
    }

    private void TriggerLevelUpAnimation()
    {
        if (levelup == null) return;

        Transform t = levelup.transform;
        t.DOKill();
        levelup.SetActive(true);
        SpriteFxPlayer.Play(levelUpFx, transform.position, 0f, 1f, transform);

        // Nhân vật quay trái bằng scale âm nên phải đảo lại để chữ không bị ngược
        void SetSize(float size) => t.localScale = new Vector3(size * Mathf.Sign(transform.localScale.x), size, size);
        SetSize(0f);
        DOTween.Sequence()
            .Append(DOVirtual.Float(0f, 0.5f, 0.5f, SetSize).SetEase(Ease.OutBack))
            .Append(DOVirtual.Float(0.5f, 0.5f, 0.7f, SetSize))
            .Append(DOVirtual.Float(0.5f, 0f, 0.2f, SetSize).SetEase(Ease.InBack))
            .OnComplete(() => levelup.SetActive(false))
            .SetTarget(t)
            .SetLink(levelup);
    }

    public void AddCoin(int amount)
    {
        coin += amount;
        MarkDirty();
    }

    /// <summary>Trừ xu nếu đủ. Không đủ thì báo cho người chơi và trả về false.</summary>
    public bool TrySpend(int amount)
    {
        if (coin < amount)
        {
            Toast.Show($"Không đủ xu, còn thiếu {amount - coin}", Toast.Bad);
            AudioManager.Instance?.PlaySFX(Sfx.NoMana);
            return false;
        }
        coin -= amount;
        SaveSoon();
        return true;
    }

    /// <summary>Trang bị hoặc thuốc vừa đổi, máu hiện tại không được vượt mức tối đa mới.</summary>
    public void OnGearChanged()
    {
        currentHp = Mathf.Min(currentHp, MaxHp);
        RefreshUI();
    }

    /// <summary>Lưu sau 1 giây, dùng khi mua bán và đổi trang bị để bấm liên tục chỉ tốn một request.</summary>
    public void SaveSoon()
    {
        RefreshUI();
        SaveLater(1f);
    }

    /// <summary>Cập nhật UI ngay và hẹn lưu, để giết nhiều quái liên tục chỉ tốn một request.</summary>
    public void MarkDirty()
    {
        RefreshUI();
        SaveLater(saveDelay);
    }

    /// <summary>Lưu ngay, dùng trước khi rời game.</summary>
    public void SaveData()
    {
        RefreshUI();
        SaveNow();
    }

    public void SaveNow()
    {
        saveAt = float.PositiveInfinity;
        if (!IsLoaded || FirestoreManager.Instance == null) return;

        FirestoreManager.Instance.SavePlayer(walletAddress, new PlayerSaveData
        {
            level = level,
            exp = currentExp,
            hp = Mathf.Max(0f, currentHp),
            mana = currentMana,
            strength = strength,
            defense = defense,
            maxHp = maxHp,
            maxMana = maxMana,
            coin = coin,
            position = transform.position,
            rpg = PlayerGear.Instance != null ? PlayerGear.Instance.ToJson() : ""
        });
        SaveLater(autoSaveInterval);
    }

    private void SaveLater(float delay) => saveAt = Mathf.Min(saveAt, Time.unscaledTime + delay);

    private void RefreshUI()
    {
        HudUI.Instance?.Refresh();
    }

    public void PlayerDead()
    {
        // Gục ngã thì đồ đang mặc sứt mẻ thêm
        PlayerGear.Instance?.WearDown(true, 6);
        PlayerGear.Instance?.WearDown(false, 6);
        respawnManager.Respawn();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) SaveNow();
    }

    private void OnApplicationQuit() => SaveNow();
}
