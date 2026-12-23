using System.Threading.Tasks;
using AwA.Arc;
using AwAUI;
using AwAUI.Browser;
using VisionSelection.App;

namespace VisionSelection.Browser;

/// <summary>
/// WebAssembly 浏览器入口：把共享的 <see cref="WorkbenchPage"/> 挂到 wwwroot/index.html 中 id 为 app 的 canvas。
/// 默认 WebGL2 GPU 渲染（不可用时自动回退软件渲染，?renderer=software 强制软件渲染）；
/// 内置 Noto Sans 覆盖拉丁文字，这里再挂载 Noto Sans SC 作为中文回退字体。
/// </summary>
public static class Program
{
    public static Task<int> Main(string[] args)
    {
        // 浏览器端用 localStorage 持久化工作台状态（键名与原 Web 版保持一致）。
        WorkbenchStore.Persistence = new BrowserLocalStoragePersistence();

        return BrowserAppBuilder.Create()
            .UseFallbackFont("fonts/NotoSansSC-Regular.otf")
            .UseArcTheme(t => t.Accent(ArcAccentPreset.Blue))
            .RunAsync<WorkbenchPage>(args);
    }
}
