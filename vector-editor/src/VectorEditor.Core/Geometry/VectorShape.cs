namespace VectorEditor.Core.Geometry;

public sealed record VectorShape(ShapeKind Kind, VectorPoint Start, VectorPoint End, ShapeStyle Style)
{
    private const double MinimumSize = 2;

    public ShapeBounds Bounds => ShapeBounds.FromPoints(Start, End);

    public bool HasSize => Kind == ShapeKind.Line
        ? Start.DistanceTo(End) >= MinimumSize - 1e-9
        : Bounds.Width >= MinimumSize - 1e-9 && Bounds.Height >= MinimumSize - 1e-9;

    public bool HitTest(VectorPoint point, double tolerance)
    {
        tolerance += Style.StrokeWidth / 2d;
        ShapeBounds bounds = Bounds;
        if (!bounds.Contains(point, tolerance))
            return false;

        bool hasFill = Style.Fill is not null;
        return Kind switch
        {
            ShapeKind.Line => point.DistanceToSegment(Start, End) <= tolerance,
            ShapeKind.Rectangle => hasFill || HitRectangle(point, bounds, tolerance),
            ShapeKind.Ellipse => HitEllipse(point, bounds, tolerance, hasFill),
            ShapeKind.Triangle => HitTriangle(point, bounds, tolerance, hasFill),
            _ => false,
        };
    }

    private static bool HitRectangle(VectorPoint point, ShapeBounds bounds, double tolerance) =>
        point.DistanceToSegment(bounds.TopLeft, bounds.TopRight) <= tolerance
        || point.DistanceToSegment(bounds.TopRight, bounds.BottomRight) <= tolerance
        || point.DistanceToSegment(bounds.BottomRight, bounds.BottomLeft) <= tolerance
        || point.DistanceToSegment(bounds.BottomLeft, bounds.TopLeft) <= tolerance;

    private static bool HitEllipse(VectorPoint point, ShapeBounds bounds, double tolerance, bool hasFill)
    {
        double radiusX = bounds.Width / 2;
        double radiusY = bounds.Height / 2;
        VectorPoint delta = point.Difference(bounds.Center);
        if (!WithinEllipse(delta, radiusX + tolerance, radiusY + tolerance))
            return false;

        return hasFill || radiusX <= tolerance || radiusY <= tolerance
            || !WithinEllipse(delta, radiusX - tolerance, radiusY - tolerance);
    }

    private static bool WithinEllipse(VectorPoint delta, double radiusX, double radiusY)
    {
        double x = delta.X / radiusX;
        double y = delta.Y / radiusY;
        return x * x + y * y <= 1;
    }

    private static bool HitTriangle(VectorPoint point, ShapeBounds bounds, double tolerance, bool hasFill)
    {
        VectorPoint top = bounds.TopCenter;
        VectorPoint left = bounds.BottomLeft;
        VectorPoint right = bounds.BottomRight;
        if (hasFill && point.Y >= bounds.Top && point.Y <= bounds.Bottom)
        {
            double halfWidth = (point.Y - bounds.Top) / bounds.Height * bounds.Width / 2;
            if (Math.Abs(point.X - top.X) <= halfWidth)
                return true;
        }

        return point.DistanceToSegment(top, left) <= tolerance
            || point.DistanceToSegment(left, right) <= tolerance
            || point.DistanceToSegment(right, top) <= tolerance;
    }
}
