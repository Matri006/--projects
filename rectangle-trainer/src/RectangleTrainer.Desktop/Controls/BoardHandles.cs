using Avalonia;
using RectangleTrainer.Core.Geometry;
using RectangleTrainer.Core.Training;

namespace RectangleTrainer.Desktop.Controls;

internal static class BoardHandles
{
    private const double HitRadius = 26;

    public static Point[] Create(GridFigure figure, DragMode mode, BoardLayout layout)
    {
        Point[] vertices = figure.Points.Select(layout.ToScreen).ToArray();
        return mode == DragMode.Points ? vertices : Enumerable.Range(0, 4)
            .Select(i => new Point((vertices[i].X + vertices[(i + 1) % 4].X) / 2,
                (vertices[i].Y + vertices[(i + 1) % 4].Y) / 2)).ToArray();
    }

    public static int? HitTest(Point[] handles, Point position)
    {
        int nearest = Enumerable.Range(0, handles.Length).MinBy(i => Distance(handles[i], position));
        return Distance(handles[nearest], position) <= HitRadius ? nearest : null;
    }

    public static GridPoint Anchor(GridFigure figure, DragMode mode, int selected)
    {
        int vertex = mode == DragMode.Points ? selected : selected == 3 ? 0 : selected;
        return figure.Points[vertex];
    }

    private static double Distance(Point a, Point b) =>
        Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
}
