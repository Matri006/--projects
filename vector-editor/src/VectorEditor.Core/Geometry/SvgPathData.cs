namespace VectorEditor.Core.Geometry;

public sealed record SvgPathData(string Commands, ShapeBounds OriginalBounds, PathTransform Transform)
{
    public bool EvenOdd { get; init; }

    public bool IsValid => !string.IsNullOrWhiteSpace(Commands) && Transform.IsFinite
        && double.IsFinite(OriginalBounds.Left) && double.IsFinite(OriginalBounds.Top)
        && OriginalBounds.Width is > 0 and < double.PositiveInfinity
        && OriginalBounds.Height is > 0 and < double.PositiveInfinity;

    public PathTransform TransformTo(ShapeBounds bounds)
    {
        double scaleX = bounds.Width / OriginalBounds.Width;
        double scaleY = bounds.Height / OriginalBounds.Height;
        return new(Transform.A * scaleX, Transform.B * scaleY, Transform.C * scaleX, Transform.D * scaleY,
            bounds.Left + (Transform.X - OriginalBounds.Left) * scaleX,
            bounds.Top + (Transform.Y - OriginalBounds.Top) * scaleY);
    }
}

public readonly record struct PathTransform(double A, double B, double C, double D, double X, double Y)
{
    public bool IsFinite => double.IsFinite(A) && double.IsFinite(B) && double.IsFinite(C)
        && double.IsFinite(D) && double.IsFinite(X) && double.IsFinite(Y);
}
