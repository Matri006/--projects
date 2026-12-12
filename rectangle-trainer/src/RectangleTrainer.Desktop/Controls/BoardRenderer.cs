using System.Globalization;
using Avalonia;
using Avalonia.Media;
using RectangleTrainer.Core.Geometry;
using RectangleTrainer.Core.Training;

namespace RectangleTrainer.Desktop.Controls;

internal static class BoardRenderer
{
    private static readonly Typeface BoardFont = new("avares://Avalonia.Fonts.Inter/Assets#Inter");
    private static readonly IBrush Muted = Brush.Parse("#8A97AF");

    public static void Render(DrawingContext context, Size size, GridFigure figure,
        DragMode mode, bool highlightCorrect, int? selected)
    {
        context.DrawRectangle(Brushes.White, null, new Rect(size));
        BoardLayout layout = BoardLayout.Create(size);
        Point[] vertices = figure.Points.Select(layout.ToScreen).ToArray();
        var stroke = Brush.Parse(highlightCorrect ? "#16A174" : figure.IsRectangle ? "#526CE5" : "#E6A047");
        var fill = Brush.Parse(highlightCorrect ? "#DCFAED" : figure.IsRectangle ? "#E4ECFF" : "#FFF2DE");
        DrawGrid(context, layout);
        DrawFigure(context, layout, vertices, stroke, fill);
        if (figure.IsAxisAligned)
            DrawDimensions(context, layout.Cell, figure, vertices, stroke);
        if (mode == DragMode.Points)
            DrawVertexLabels(context, vertices);
        DrawHandles(context, BoardHandles.Create(figure, mode, layout), mode, selected, stroke);
    }

    private static void Text(DrawingContext context, string value, Point at, IBrush color, double size = 13)
    {
        var formatted = new FormattedText(value, CultureInfo.GetCultureInfo("ru-RU"),
            FlowDirection.LeftToRight, BoardFont, size, color);
        context.DrawText(formatted, at);
    }

    private static void DrawGrid(DrawingContext context, BoardLayout layout)
    {
        var (cell, origin) = layout;
        var gridPen = new Pen(Brush.Parse("#E6ECF7"), 1);
        for (int x = 0; x <= GridFigure.Columns; x++)
        {
            double xPosition = origin.X + x * cell;
            context.DrawLine(gridPen, new(xPosition, origin.Y), new(xPosition, origin.Y + GridFigure.Rows * cell));
            Text(context, x.ToString(), new(xPosition - 4, origin.Y + GridFigure.Rows * cell + 10), Muted, 11);
        }
        for (int y = 0; y <= GridFigure.Rows; y++)
        {
            double yPosition = origin.Y + y * cell;
            context.DrawLine(gridPen, new(origin.X, yPosition), new(origin.X + GridFigure.Columns * cell, yPosition));
            Text(context, y.ToString(), new(origin.X - 20, yPosition - 7), Muted, 11);
        }
    }

    private static void DrawFigure(DrawingContext context, BoardLayout layout, Point[] vertices, IBrush stroke, IBrush fill)
    {
        var polygon = new StreamGeometry();
        using (var path = polygon.Open())
        {
            path.BeginFigure(vertices[0], true);
            foreach (Point vertex in vertices.Skip(1))
                path.LineTo(vertex);
            path.EndFigure(true);
        }
        context.DrawGeometry(fill, null, polygon);
        // Preserve the square grid inside the translucent-looking fill.
        using (context.PushGeometryClip(polygon))
        {
            DrawGridLines(context, layout, new Pen(Brush.Parse("#CCD9F5"), 1));
        }
        context.DrawGeometry(null, new Pen(stroke, 3.5), polygon);
    }

    private static void DrawGridLines(DrawingContext context, BoardLayout layout, IPen pen)
    {
        var (cell, origin) = layout;
        for (int x = 0; x <= GridFigure.Columns; x++)
            context.DrawLine(pen, new(origin.X + x * cell, origin.Y), new(origin.X + x * cell, origin.Y + GridFigure.Rows * cell));
        for (int y = 0; y <= GridFigure.Rows; y++)
            context.DrawLine(pen, new(origin.X, origin.Y + y * cell), new(origin.X + GridFigure.Columns * cell, origin.Y + y * cell));
    }

    private static void DrawDimensions(DrawingContext context, double cell, GridFigure figure, Point[] vertices, IBrush stroke)
    {
        double mark = Math.Min(11, cell / 3);
        for (int i = 0; i < 4; i++)
        {
            Point corner = vertices[i];
            double dx = i is 0 or 3 ? mark : -mark, dy = i is 0 or 1 ? mark : -mark;
            context.DrawLine(new Pen(stroke, 1.3), corner + new Vector(dx, 0), corner + new Vector(dx, dy));
            context.DrawLine(new Pen(stroke, 1.3), corner + new Vector(dx, dy), corner + new Vector(0, dy));
        }
        Text(context, $"a = {figure.SideLength(0):0.##}", new((vertices[0].X + vertices[1].X) / 2 - 21, vertices[0].Y - 28), stroke, 14);
        Text(context, $"b = {figure.SideLength(1):0.##}", new(vertices[1].X + 19, (vertices[1].Y + vertices[2].Y) / 2 - 8), stroke, 14);
    }

    private static void DrawVertexLabels(DrawingContext context, Point[] vertices)
    {
        for (int i = 0; i < 4; i++)
        {
            double dx = i is 0 or 3 ? -25 : 18, dy = i is 0 or 1 ? -26 : 14;
            Text(context, ((char)('A' + i)).ToString(), vertices[i] + new Vector(dx, dy), Muted, 12);
        }
    }

    private static void DrawHandles(DrawingContext context, Point[] handles, DragMode mode, int? selected, IBrush stroke)
    {
        for (int i = 0; i < handles.Length; i++)
        {
            Point h = handles[i];
            if (selected == i)
                context.DrawEllipse(null, new Pen(Brush.Parse("#A7B7FF"), 3), h, 18, 18);
            if (mode == DragMode.Points)
            {
                context.DrawEllipse(stroke, new Pen(Brushes.White, 3), h, 10, 10);
                context.DrawEllipse(Brushes.White, null, h, 3, 3);
            }
            else
            {
                bool vertical = i is 1 or 3;
                var box = new Rect(h.X - (vertical ? 6 : 20), h.Y - (vertical ? 20 : 6), vertical ? 12 : 40, vertical ? 40 : 12);
                context.DrawRectangle(stroke, new Pen(Brushes.White, 2), box, 6, 6);
                Text(context, (i + 1).ToString(), h + new Vector(vertical ? 12 : -4, vertical ? -8 : 12), Muted, 11);
            }
        }
    }
}
