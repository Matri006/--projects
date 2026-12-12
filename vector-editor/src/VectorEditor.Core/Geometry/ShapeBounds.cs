namespace VectorEditor.Core.Geometry;

public readonly record struct ShapeBounds(double Left, double Top, double Right, double Bottom)
{
    public double Width => Right - Left;
    public double Height => Bottom - Top;
    public VectorPoint TopLeft => new(Left, Top);
    public VectorPoint TopRight => new(Right, Top);
    public VectorPoint BottomLeft => new(Left, Bottom);
    public VectorPoint BottomRight => new(Right, Bottom);
    public VectorPoint Center => new((Left + Right) / 2, (Top + Bottom) / 2);
    public VectorPoint TopCenter => new(Center.X, Top);

    public bool Contains(VectorPoint point, double tolerance = 0) =>
        point.X >= Left - tolerance && point.X <= Right + tolerance
        && point.Y >= Top - tolerance && point.Y <= Bottom + tolerance;

    public static ShapeBounds FromPoints(VectorPoint start, VectorPoint end) => new(
        Math.Min(start.X, end.X), Math.Min(start.Y, end.Y),
        Math.Max(start.X, end.X), Math.Max(start.Y, end.Y));
}
