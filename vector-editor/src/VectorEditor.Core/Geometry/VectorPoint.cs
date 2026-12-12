namespace VectorEditor.Core.Geometry;

public readonly record struct VectorPoint(double X, double Y)
{
    public VectorPoint Offset(VectorPoint delta) => new(X + delta.X, Y + delta.Y);

    public VectorPoint Difference(VectorPoint origin) => new(X - origin.X, Y - origin.Y);

    public double DistanceTo(VectorPoint point)
    {
        VectorPoint delta = Difference(point);
        return Math.Sqrt(delta.X * delta.X + delta.Y * delta.Y);
    }

    public double DistanceToSegment(VectorPoint start, VectorPoint end)
    {
        VectorPoint edge = end.Difference(start);
        double lengthSquared = edge.X * edge.X + edge.Y * edge.Y;
        if (lengthSquared == 0)
            return DistanceTo(start);

        VectorPoint offset = Difference(start);
        double t = Math.Clamp((offset.X * edge.X + offset.Y * edge.Y) / lengthSquared, 0, 1);
        return DistanceTo(new(start.X + t * edge.X, start.Y + t * edge.Y));
    }
}
