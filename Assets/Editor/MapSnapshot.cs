using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Chụp toàn cảnh scene đang mở ra Temp/map.png, tiện xem bố cục map.</summary>
public static class MapSnapshot
{
    [MenuItem("Tools/Game Setup/Snapshot Map")]
    public static void Snapshot()
    {
        const int size = 2000;           // 10 pixel cho mỗi ô
        var center = new Vector2(10, 30);
        var go = new GameObject("SnapshotCamera") { hideFlags = HideFlags.HideAndDontSave };
        var rt = new RenderTexture(size, size, 24);
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 100;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.magenta; // chỗ chưa có tile
            cam.transform.position = new Vector3(center.x, center.y, -50);
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            File.WriteAllBytes("Temp/map.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log("[MapSnapshot] Đã lưu Temp/map.png");
        }
        finally
        {
            RenderTexture.active = null;
            Object.DestroyImmediate(go);
            rt.Release();
        }
    }
}
