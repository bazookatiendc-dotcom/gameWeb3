using Unity.CodeEditor;
using UnityEditor;
using UnityEngine;

/// <summary>Đặt VS Code làm trình mở script của Unity và tạo lại file .sln/.csproj.</summary>
public static class VSCodeSetup
{
    private const string Path = @"D:\Microsoft VS Code\Code.exe";

    [MenuItem("Tools/Game Setup/Use VS Code")]
    public static void UseVSCode()
    {
        if (!System.IO.File.Exists(Path))
        {
            Debug.LogError("[VSCodeSetup] Không thấy " + Path);
            return;
        }
        CodeEditor.SetExternalScriptEditor(Path);
        CodeEditor.CurrentEditor.SyncAll();
        Debug.Log("[VSCodeSetup] Editor hiện tại: " + CodeEditor.CurrentEditorInstallation);
    }
}
