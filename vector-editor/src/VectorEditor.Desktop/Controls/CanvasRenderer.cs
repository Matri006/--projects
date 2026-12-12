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
    private static readonly IPen CurveGuide = new Pen(Accent, 1, DashStyle.Dot);

    public static void Render(DrawingContext context, Size size, CanvasLayout layout, VectorDocument document, int selected,
        VectorShape? preview, bool replaceSelected, bool showGrid, bool showSelection)
    {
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
        if (shape.Kind == ShapeKind.SvgPath)
        {
            using (context.PushTransform(Matrix.CreateScale(layout.Scale, layout.Scale)
                * Matrix.CreateTranslation(layout.Page.X, layout.Page.Y)))
            {
                context.DrawGeometry(Fill(shape.Style), Stroke(shape.Style, 1), SvgPathGeometry.Get(shape));
            }
            return;
        }

        IPen? stroke = Stroke(shape.Style, layout.Scale);
        IBrush? fill = Fill(shape.Style);
        ShapeBounds bounds = shape.Bounds;
        Rect rect = layout.ToScreenRect(bounds);

        switch (shape.Kind)
        {
            case ShapeKind.Line when stroke is not null:
                context.DrawLine(stroke, layout.ToScreen(shape.Start), layout.ToScreen(shape.End));
                break;
            case ShapeKind.Curve when shape.CurveControl is { } control:
                var curve = new StreamGeometry();
                using (StreamGeometryContext path = curve.Open())
                {
                    path.BeginFigure(layout.ToScreen(shape.Start), false);
                    path.QuadraticBezierTo(layout.ToScreen(control), layout.ToScreen(shape.End));
                    path.EndFigure(false);
                }
                context.DrawGeometry(null, stroke, curve);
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

    private static IPen? Stroke(ShapeStyle style, double scale) => style.StrokeWidth > 0 && style.StrokeOpacity > 0
        ? new Pen(new SolidColorBrush(Color.Parse(style.Stroke), style.StrokeOpacity), style.StrokeWidth * scale,
            lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round)
        : null;

    private static IBrush? Fill(ShapeStyle style) => style.Fill is string color && style.FillOpacity > 0
        ? new SolidColorBrush(Color.Parse(color), style.FillOpacity) : null;

    private static void RenderSelection(DrawingContext context, CanvasLayout layout, VectorShape shape)
    {
        if (!shape.IsOpenLine)
            context.DrawRectangle(null, Selection, layout.ToScreenRect(shape.Bounds));

        if (shape.CurveControl is { } control)
        {
            context.DrawLine(CurveGuide, layout.ToScreen(shape.Start), layout.ToScreen(control));
            context.DrawLine(CurveGuide, layout.ToScreen(control), layout.ToScreen(shape.End));
        }

        foreach (ShapeHandle handle in ShapeHandles.Create(shape))
        {
            Point point = layout.ToScreen(handle.Point);
            context.DrawRectangle(Brushes.White, HandleEdge, new Rect(point.X - 4, point.Y - 4, 8, 8), 2, 2);
        }
    }
}
