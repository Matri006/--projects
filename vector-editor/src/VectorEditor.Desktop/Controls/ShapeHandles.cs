using Avalonia;
using VectorEditor.Core.Geometry;

namespace VectorEditor.Desktop.Controls;

internal static class ShapeHandles
{
    public static IEnumerable<ShapeHandle> Create(VectorShape shape)
    {
        if (shape.IsOpenLine)
        {
            yield return new(shape.Start, HandleKind.Start);
            yield return new(shape.End, HandleKind.End);
            if (shape.CurveControl is { } control)
                yield return new(control, HandleKind.Control);
            yield break;
        }

        ShapeBounds bounds = shape.Bounds;
        yield return new(bounds.TopLeft, HandleKind.Resize, bounds.BottomRight);
        yield return new(bounds.TopRight, HandleKind.Resize, bounds.BottomLeft);
        yield return new(bounds.BottomRight, HandleKind.Resize, bounds.TopLeft);
        yield return new(bounds.BottomLeft, HandleKind.Resize, bounds.TopRight);
    }

    public static ShapeHandle? HitTest(VectorShape shape, CanvasLayout layout, Point position)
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

internal readonly record struct ShapeHandle(VectorPoint Point, HandleKind Kind, VectorPoint Anchor = default);

internal enum HandleKind
{
    Resize,
    Start,
    End,
    Control,
}
