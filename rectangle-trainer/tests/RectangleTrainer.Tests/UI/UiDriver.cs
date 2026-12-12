using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using RectangleTrainer.Desktop.Controls;
using RectangleTrainer.Desktop.Views;

namespace RectangleTrainer.Tests.UI;

internal sealed class UiDriver(MainWindow window)
{
    public static string Artifacts { get; } = Path.GetFullPath("artifacts/screenshots");
    public MainWindow Window => window;
    public GeometryBoard Board => Find<GeometryBoard>("Board");

    public T Find<T>(string name) where T : Control =>
        window.FindControl<T>(name) ?? throw new InvalidOperationException(name);

    public void Click(string name) => Find<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    public void PressKey(Key key) => Board.RaiseEvent(new KeyEventArgs
    {
        RoutedEvent = InputElement.KeyDownEvent,
        Key = key,
    });

    public string Value(string name) => Find<TextBlock>(name).Text ?? "";

    public void Capture(string name)
    {
        Directory.CreateDirectory(Artifacts);
        window.UpdateLayout();
        using var bitmap = new RenderTargetBitmap(
            new PixelSize((int)window.Bounds.Width, (int)window.Bounds.Height), new Vector(96, 96));
        bitmap.Render(window);
        bitmap.Save(Path.Combine(Artifacts, name + ".png"), PngBitmapEncoderOptions.Default);
    }
}
