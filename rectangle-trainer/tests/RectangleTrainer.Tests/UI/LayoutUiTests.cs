using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using static RectangleTrainer.Tests.TestAssert;

namespace RectangleTrainer.Tests.UI;

internal static class LayoutUiTests
{
    public static async Task Run(UiDriver ui)
    {
        ui.Window.Width = 1000;
        ui.Window.Height = 800;
        await Task.Delay(200);
        Dispatcher.UIThread.RunJobs();
        var button = ui.Find<Button>("CheckButton");
        Point? at = button.TranslatePoint(new Point(), ui.Window);
        Check(at.HasValue && at.Value.Y + button.Bounds.Height <= ui.Window.Bounds.Height + 1,
            "Кнопки не обрезаются при минимальном размере окна");
        ui.Capture("06-minimum-window");
    }
}
