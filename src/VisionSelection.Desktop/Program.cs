using AwA.Arc;
using AwAUI;
using AwAUI.Desktop;
using AwAUI.Platform;
using VisionSelection.App;

namespace VisionSelection.Desktop;

public static class Program
{
    public static int Main(string[] args) =>
        AwAppBuilder.Create()
            .UseArcTheme(t => t.Accent(ArcAccentPreset.Blue))
            .Run<WorkbenchPage>(args, window =>
            {
                window.Title = "VisionSelection · 机器视觉方案选型台";
                window.MinWidth = 1200;
                window.MinHeight = 720;
                window.State = WindowState.Maximized;
            });
}
