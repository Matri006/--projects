using Avalonia.Media;
using VectorEditor.Core.Geometry;

namespace VectorEditor.Desktop.Presentation;

internal sealed record LayerItem(int Index, VectorShape Shape)
{
    public string Name => EditorText.ShapeName(Shape.Kind);
    public IBrush Swatch { get; } = Brush.Parse(Shape.Style.Stroke);
}
