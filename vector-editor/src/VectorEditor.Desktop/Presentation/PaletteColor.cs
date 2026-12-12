using Avalonia.Media;

namespace VectorEditor.Desktop.Presentation;

internal sealed record PaletteColor(string Name, string? Hex)
{
    public IBrush Swatch { get; } = Hex is null ? Brushes.Transparent : Brush.Parse(Hex);
}
