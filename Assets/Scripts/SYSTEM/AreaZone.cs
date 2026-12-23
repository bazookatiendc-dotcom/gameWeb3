using UnityEngine;

/// <summary>Vùng trigger của một khu trên map, báo tên khu khi nhân vật bước vào.</summary>
[RequireComponent(typeof(Collider2D))]
public class AreaZone : MonoBehaviour
{
    [SerializeField] private string areaName;
    [SerializeField] private string note;

    private const float RepeatDelay = 20f; // đi qua đi lại ở mép khu không hiện liên tục
    private float nextShowAt;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || Time.time < nextShowAt || AreaTitle.Instance == null) return;
        nextShowAt = Time.time + RepeatDelay;
        AreaTitle.Instance.Show(areaName, note);
    }
}
