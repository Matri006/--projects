using Avalonia;
using VectorEditor.Core.Geometry;

namespace VectorEditor.Desktop.Controls;

internal static class ShapeHandles
{
    public static IEnumerable<(VectorPoint Point, VectorPoint Anchor)> Create(VectorShape shape)
    {
        if (shape.Kind == ShapeKind.Line)
        {
            yield return (shape.Start, shape.End);
            yield return (shape.End, shape.Start);
            yield break;
        }

        ShapeBounds bounds = shape.Bounds;
        yield return (bounds.TopLeft, bounds.BottomRight);
        yield return (bounds.TopRight, bounds.BottomLeft);
        yield return (bounds.BottomRight, bounds.TopLeft);
        yield return (bounds.BottomLeft, bounds.TopRight);
    }

    public static (VectorPoint Point, VectorPoint Anchor)? HitTest(VectorShape shape, CanvasLayout layout, Point position)
    {
        foreach (var handle in Create(shape))
        {
            Point point = layout.ToScreen(handle.Point);
            if (Math.Abs(point.X - position.X) <= 7 && Math.Abs(point.Y - position.Y) <= 7)
                return handle;
        }

        return null;
    }
}
