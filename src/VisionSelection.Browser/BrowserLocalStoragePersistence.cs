using System.Runtime.InteropServices.JavaScript;
using VisionSelection.App;

namespace VisionSelection.Browser;

/// <summary>
/// 浏览器端持久化：使用 localStorage 保存整个工作台快照，
/// 键名 vision-selection-workbench-v1 与原 Web 版完全一致。
/// </summary>
public sealed class BrowserLocalStoragePersistence : IWorkbenchPersistence
{
    public string? Load()
    {
        try
        {
            return LocalStorage.GetItem(WorkbenchStore.StorageKey);
        }
        catch
        {
            return null;
        }
    }

    public void Save(string json)
    {
        try
        {
            LocalStorage.SetItem(WorkbenchStore.StorageKey, json);
        }
        catch
        {
            // 隐私模式 / 配额不足时静默忽略，与原 Web 版 try/catch 行为一致
        }
    }
}

internal static partial class LocalStorage
{
    [JSImport("globalThis.localStorage.getItem")]
    internal static partial string? GetItem(string key);

    [JSImport("globalThis.localStorage.setItem")]
    internal static partial void SetItem(string key, string value);
}
