using Avalonia.Controls;
using Avalonia.Interactivity;
using RectangleTrainer.Desktop.Views;
using static RectangleTrainer.Tests.TestAssert;

namespace RectangleTrainer.Tests.UI;

internal static class HelpWindowUiTests
{
    public static void Run(UiDriver ui)
    {
        ui.Click("HelpButton");
        HelpWindow dialog = ui.Window.OwnedWindows.OfType<HelpWindow>().SingleOrDefault()
            ?? throw new InvalidOperationException("Окно справки не найдено");
        Check(dialog.IsVisible, "Справка открывается отдельным окном");
        Button close = dialog.FindControl<Button>("CloseButton")
            ?? throw new InvalidOperationException("Кнопка закрытия справки не найдена");
        close.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(!dialog.IsVisible, "Кнопка «Понятно» закрывает справку");
    }
}
