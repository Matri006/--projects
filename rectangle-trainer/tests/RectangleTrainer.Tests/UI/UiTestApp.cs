using Avalonia.Controls.ApplicationLifetimes;
using RectangleTrainer.Desktop;
using RectangleTrainer.Desktop.Views;

namespace RectangleTrainer.Tests.UI;

internal sealed class UiTestApp : App
{
    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();
        var desktop = (IClassicDesktopStyleApplicationLifetime)ApplicationLifetime!;
        var window = (MainWindow)desktop.MainWindow!;
        window.Opened += async (_, _) =>
        {
            try
            {
                await Task.Delay(350);
                var ui = new UiDriver(window);
                LearningUiTests.Run(ui);
                AssessmentUiTests.Run(ui);
                await LayoutUiTests.Run(ui);
                HelpWindowUiTests.Run(ui);
                Console.WriteLine($"ALL {TestAssert.Passed} CHECKS PASSED. Screenshots: {UiDriver.Artifacts}");
                desktop.Shutdown(0);
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                desktop.Shutdown(1);
            }
        };
    }
}
