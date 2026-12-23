using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Các dòng thông báo ngắn ở góc màn hình: nhặt đồ, thiếu xu, mở khóa...</summary>
public class Toast : MonoBehaviour
{
    public static readonly Color Good = new Color32(255, 236, 170, 255);
    public static readonly Color Bad = new Color32(255, 140, 120, 255);

    [SerializeField] private RectTransform list;
    [SerializeField] private ToastRow row;
    [SerializeField] private int maxRows = 3;

    private static Toast instance;
    private readonly List<ToastRow> shown = new List<ToastRow>();
    private readonly Stack<ToastRow> pool = new Stack<ToastRow>();

    private void Awake()
    {
        instance = this;
        row.gameObject.SetActive(false);
    }

    public static void Show(string text, Color color, Sprite icon = null)
    {
        if (instance != null) instance.Add(text, color, icon);
    }

    private void Add(string text, Color color, Sprite icon)
    {
        // Bấm liên tục một nút thì làm mới dòng cũ thay vì chất thêm dòng giống hệt
        var same = shown.Find(r => r.Text == text);
        if (same != null)
        {
            same.Play(() => Recycle(same));
            return;
        }
        if (shown.Count >= maxRows) Recycle(shown[0]);

        var next = pool.Count > 0 ? pool.Pop() : Instantiate(row, list);
        next.gameObject.SetActive(true);
        next.transform.SetAsLastSibling();
        next.Set(text, color, icon);
        shown.Add(next);
        next.Play(() => Recycle(next));
    }

    private void Recycle(ToastRow old)
    {
        if (!shown.Remove(old)) return;
        old.Stop();
        old.gameObject.SetActive(false);
        pool.Push(old);
    }
}
