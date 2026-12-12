using VectorEditor.Core.Geometry;

namespace VectorEditor.Core.Editing;

public sealed class VectorDocument
{
    public const int Width = 960;
    public const int Height = 640;

    public VectorDocument(IEnumerable<VectorShape> figures)
    {
        VectorShape[] copy = figures.ToArray();
        if (copy.Any(shape => !IsValidShape(shape)))
            throw new ArgumentException("Документ содержит недопустимую фигуру.", nameof(figures));

        Shapes = Array.AsReadOnly(copy);
    }

    public IReadOnlyList<VectorShape> Shapes { get; }

    public static VectorDocument Empty { get; } = new([]);

    public static VectorShape MoveWithinPage(VectorShape shape, VectorPoint offset)
    {
        ShapeBounds bounds = shape.Bounds;
        var clamped = new VectorPoint(
            Math.Clamp(offset.X, -bounds.Left, Width - bounds.Right),
            Math.Clamp(offset.Y, -bounds.Top, Height - bounds.Bottom));

        return shape with
        {
            Start = ClampPoint(shape.Start.Offset(clamped)),
            End = ClampPoint(shape.End.Offset(clamped)),
            CurveControl = shape.CurveControl is { } control ? ClampPoint(control.Offset(clamped)) : null,
        };
    }

    public static VectorPoint ClampPoint(VectorPoint point) => new(
        Math.Clamp(point.X, 0, Width), Math.Clamp(point.Y, 0, Height));

    private static bool IsValidShape(VectorShape? shape) =>
        shape is not null && Enum.IsDefined(shape.Kind) && shape.Style is { IsValid: true }
        && IsOnPage(shape.Start) && IsOnPage(shape.End) && shape.HasSize
        && (shape.Kind == ShapeKind.Curve
            ? shape.CurveControl is { } control && IsOnPage(control)
            : shape.CurveControl is null)
        && (shape.Kind == ShapeKind.SvgPath ? shape.Path is { IsValid: true } : shape.Path is null);

    private static bool IsOnPage(VectorPoint point) =>
        point.X is >= 0 and <= Width && point.Y is >= 0 and <= Height;
}
