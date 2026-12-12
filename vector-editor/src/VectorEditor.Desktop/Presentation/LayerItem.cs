using Avalonia.Media;
using VectorEditor.Core.Geometry;

namespace VectorEditor.Desktop.Presentation;

internal sealed record LayerItem(int Index, VectorShape Shape)
{
    public string Name => EditorText.ShapeName(Shape.Kind);
    public IBrush Swatch { get; } = Shape.Style.StrokeWidth > 0 && Shape.Style.StrokeOpacity > 0
        ? new SolidColorBrush(Color.Parse(Shape.Style.Stroke), Shape.Style.StrokeOpacity)
        : Shape.Style.Fill is { } fill
            ? new SolidColorBrush(Color.Parse(fill), Shape.Style.FillOpacity)
            : Brushes.Transparent;
}
