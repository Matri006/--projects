namespace VectorEditor.Core.Geometry;

public sealed record VectorShape(ShapeKind Kind, VectorPoint Start, VectorPoint End, ShapeStyle Style)
{
    private const double MinimumSize = 2;

    public VectorPoint? CurveControl { get; init; }
    public SvgPathData? Path { get; init; }

    public bool IsOpenLine => Kind is ShapeKind.Line or ShapeKind.Curve;

    public ShapeBounds Bounds
    {
        get
        {
            ShapeBounds bounds = ShapeBounds.FromPoints(Start, End);
            return Kind == ShapeKind.Curve && CurveControl is { } control
                ? new(Math.Min(bounds.Left, control.X), Math.Min(bounds.Top, control.Y),
                    Math.Max(bounds.Right, control.X), Math.Max(bounds.Bottom, control.Y))
                : bounds;
        }
    }

    public bool HasSize => Kind switch
    {
        ShapeKind.Line => Start.DistanceTo(End) >= MinimumSize - 1e-9,
        ShapeKind.Curve => CurveControl is { } control
            && Math.Max(Start.DistanceTo(End), Start.DistanceTo(control)) >= MinimumSize - 1e-9,
        _ => Bounds.Width >= MinimumSize - 1e-9 && Bounds.Height >= MinimumSize - 1e-9,
    };

    public VectorPoint CurvePointAt(double position)
    {
        VectorPoint control = CurveControl ?? Start;
        double remaining = 1 - position;
        return new(remaining * remaining * Start.X + 2 * remaining * position * control.X + position * position * End.X,
            remaining * remaining * Start.Y + 2 * remaining * position * control.Y + position * position * End.Y);
    }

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
            ShapeKind.Curve => HitCurve(point, tolerance),
            ShapeKind.Rectangle => hasFill || HitRectangle(point, bounds, tolerance),
            ShapeKind.Ellipse => HitEllipse(point, bounds, tolerance, hasFill),
            ShapeKind.Triangle => HitTriangle(point, bounds, tolerance, hasFill),
            _ => false,
        };
    }

    private bool HitCurve(VectorPoint point, double tolerance)
    {
        int steps = (int)Math.Clamp(Math.Ceiling(Math.Sqrt((Bounds.Width + Bounds.Height) / tolerance) * 2), 8, 128);
        VectorPoint previous = Start;
        for (int index = 1; index <= steps; index++)
        {
            VectorPoint next = CurvePointAt((double)index / steps);
            if (point.DistanceToSegment(previous, next) <= tolerance)
                return true;
            previous = next;
        }

        return false;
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
