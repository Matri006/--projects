using Avalonia;
using Avalonia.Media;
using VectorEditor.Core.Editing;
using VectorEditor.Core.Geometry;

namespace VectorEditor.Desktop.Controls;

internal static class CanvasRenderer
{
    private static readonly IBrush Workspace = Brush.Parse("#F5F5F5");
    private static readonly IPen PageEdge = new Pen(Brush.Parse("#CDCDCD"));
    private static readonly IPen GridLine = new Pen(Brush.Parse("#EEEEEE"));
    private static readonly IPen MajorGridLine = new Pen(Brush.Parse("#E0E0E0"));
    private static readonly IBrush Accent = Brush.Parse("#333333");
    private static readonly IPen Selection = new Pen(Accent, 1, DashStyle.Dash);
    private static readonly IPen HandleEdge = new Pen(Accent, 1.5);

    public static void Render(DrawingContext context, Size size, VectorDocument document, int selected,
        VectorShape? preview, bool replaceSelected, bool showGrid, bool showSelection)
    {
        CanvasLayout layout = CanvasLayout.Create(size);
        Rect page = layout.Page;
        context.DrawRectangle(Workspace, null, new Rect(size));
        context.DrawRectangle(Brushes.White, PageEdge, page);
        using (context.PushClip(page))
        {
            if (showGrid)
                RenderGrid(context, layout);

            for (int index = 0; index < document.Shapes.Count; index++)
            {
                VectorShape shape = replaceSelected && index == selected && preview is not null
                    ? preview : document.Shapes[index];
                RenderShape(context, layout, shape);
            }
            if (preview is not null && !replaceSelected)
                RenderShape(context, layout, preview);
        }

        if (showSelection && selected >= 0)
            RenderSelection(context, layout, preview ?? document.Shapes[selected]);
    }

    private static void RenderGrid(DrawingContext context, CanvasLayout layout)
    {
        const int cell = 32;
        Rect page = layout.Page;
        for (int x = cell; x < VectorDocument.Width; x += cell)
        {
            double position = layout.ToScreen(new(x, 0)).X;
            context.DrawLine(x % (cell * 5) == 0 ? MajorGridLine : GridLine,
                new Point(position, page.Top), new Point(position, page.Bottom));
        }
        for (int y = cell; y < VectorDocument.Height; y += cell)
        {
            double position = layout.ToScreen(new(0, y)).Y;
            context.DrawLine(y % (cell * 5) == 0 ? MajorGridLine : GridLine,
                new Point(page.Left, position), new Point(page.Right, position));
        }
    }

    private static void RenderShape(DrawingContext context, CanvasLayout layout, VectorShape shape)
    {
        var stroke = new Pen(Brush.Parse(shape.Style.Stroke), shape.Style.StrokeWidth * layout.Scale,
            lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        IBrush? fill = shape.Style.Fill is string color ? Brush.Parse(color) : null;
        ShapeBounds bounds = shape.Bounds;
        Rect rect = layout.ToScreenRect(bounds);

        switch (shape.Kind)
        {
            case ShapeKind.Line:
                context.DrawLine(stroke, layout.ToScreen(shape.Start), layout.ToScreen(shape.End));
                break;
            case ShapeKind.Rectangle:
                context.DrawRectangle(fill, stroke, rect);
                break;
            case ShapeKind.Ellipse:
                context.DrawEllipse(fill, stroke, rect);
                break;
            case ShapeKind.Triangle:
                var triangle = new StreamGeometry();
                using (StreamGeometryContext path = triangle.Open())
                {
                    path.BeginFigure(layout.ToScreen(bounds.TopCenter), true);
                    path.LineTo(layout.ToScreen(bounds.BottomLeft));
                    path.LineTo(layout.ToScreen(bounds.BottomRight));
                    path.EndFigure(true);
                }
                context.DrawGeometry(fill, stroke, triangle);
                break;
        }
    }

    private static void RenderSelection(DrawingContext context, CanvasLayout layout, VectorShape shape)
    {
        if (shape.Kind != ShapeKind.Line)
            context.DrawRectangle(null, Selection, layout.ToScreenRect(shape.Bounds));

        foreach (var (corner, _) in ShapeHandles.Create(shape))
        {
            Point point = layout.ToScreen(corner);
            context.DrawRectangle(Brushes.White, HandleEdge, new Rect(point.X - 4, point.Y - 4, 8, 8), 2, 2);
        }
    }
}
