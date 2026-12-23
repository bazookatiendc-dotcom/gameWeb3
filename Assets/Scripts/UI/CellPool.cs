using System.Collections.Generic;
using UnityEngine;

/// <summary>Danh sách ô sinh từ một ô mẫu, dùng lại ô cũ thay vì xóa rồi tạo mới mỗi lần vẽ lại.</summary>
public class CellPool<T> where T : Component
{
    private readonly T template;
    private readonly List<T> cells = new List<T>();
    private int used;

    public CellPool(T template)
    {
        this.template = template;
        template.gameObject.SetActive(false);
    }

    public void Begin() => used = 0;

    public T Next()
    {
        if (used == cells.Count) cells.Add(Object.Instantiate(template, template.transform.parent));
        var cell = cells[used++];
        cell.gameObject.SetActive(true);
        return cell;
    }

    public void End()
    {
        for (int i = used; i < cells.Count; i++) cells[i].gameObject.SetActive(false);
    }
}
