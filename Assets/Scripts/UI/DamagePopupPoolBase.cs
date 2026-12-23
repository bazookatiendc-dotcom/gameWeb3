using System.Collections.Generic;
using UnityEngine;

public class DamagePopupPool : MonoBehaviour
{
    public static DamagePopupPool Instance;

    [Header("Prefab Damage Popup")]
    public GameObject damagePopupPrefab;

    private readonly Stack<DamagePopup> pool = new Stack<DamagePopup>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        // Tạo sẵn một ít để tránh lag lúc đầu
        for (int i = 0; i < 8; i++) Return(Create());
    }

    private DamagePopup Create() => Instantiate(damagePopupPrefab, transform).GetComponent<DamagePopup>();

    private void Return(DamagePopup popup)
    {
        popup.gameObject.SetActive(false);
        pool.Push(popup);
    }

    public void ShowDamage(int damageAmount, Vector3 position, Color color) => ShowText(damageAmount.ToString(), position, color);

    public void ShowText(string text, Vector3 position, Color color, float size = 1f)
    {
        DamagePopup popup = pool.Count > 0 ? pool.Pop() : Create();
        popup.gameObject.SetActive(true);
        popup.Setup(text, position, color, size, () => Return(popup));
    }
}
