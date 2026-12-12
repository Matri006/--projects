using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Media;
using VectorEditor.Core.Geometry;

namespace VectorEditor.Desktop.Controls;

internal static class SvgPathGeometry
{
    private static readonly ConditionalWeakTable<VectorShape, StreamGeometry> Geometries = new();

    public static StreamGeometry Get(VectorShape shape) => Geometries.GetValue(shape, static item =>
    {
        SvgPathData path = item.Path!;
        PathTransform transform = path.TransformTo(item.Bounds);
        return Parse(path.Commands, path.EvenOdd, new Matrix(
            transform.A, transform.B, transform.C, transform.D, transform.X, transform.Y));
    });

    public static StreamGeometry Parse(string commands, bool evenOdd, Matrix transform)
    {
        if (!commands.TrimStart().StartsWith('M') && !commands.TrimStart().StartsWith('m'))
            throw new FormatException("Контур SVG должен начинаться с команды M.");

        var geometry = StreamGeometry.Parse((evenOdd ? "F0 " : "F1 ") + commands);
        geometry.Transform = new MatrixTransform(transform);
        return geometry;
    }

    public static bool HitTest(VectorShape shape, VectorPoint point, double tolerance)
    {
        if (!shape.Bounds.Contains(point, tolerance + shape.Style.StrokeWidth / 2))
            return false;

        var screen = new Point(point.X, point.Y);
        StreamGeometry geometry = Get(shape);
        return (shape.Style.Fill is not null && shape.Style.FillOpacity > 0 && geometry.FillContains(screen))
            || (shape.Style.StrokeWidth > 0 && shape.Style.StrokeOpacity > 0
                && geometry.StrokeContains(new Pen(Brushes.Black, shape.Style.StrokeWidth + 2 * tolerance), screen));
    }
}
