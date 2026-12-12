using Avalonia;
using VectorEditor.Core.Editing;
using VectorEditor.Core.Geometry;

namespace VectorEditor.Desktop.Controls;

internal readonly record struct CanvasLayout(Rect Page, double Scale)
{
    private const double Padding = 24;

    public static CanvasLayout Create(Size size, double zoom, Vector offset)
    {
        double widthScale = (size.Width - 2 * Padding) / VectorDocument.Width;
        double heightScale = (size.Height - 2 * Padding) / VectorDocument.Height;
        double scale = Math.Max(0.01, Math.Min(widthScale, heightScale)) * zoom;
        var page = new Size(VectorDocument.Width * scale, VectorDocument.Height * scale);
        var centered = new Rect((size.Width - page.Width) / 2, (size.Height - page.Height) / 2, page.Width, page.Height);
        return new(centered.Translate(ClampOffset(size, page, offset)), scale);
    }

    private static Vector ClampOffset(Size viewport, Size page, Vector offset)
    {
        double horizontal = Math.Max(0, (page.Width - viewport.Width) / 2 + Padding);
        double vertical = Math.Max(0, (page.Height - viewport.Height) / 2 + Padding);
        return new(Math.Clamp(offset.X, -horizontal, horizontal), Math.Clamp(offset.Y, -vertical, vertical));
    }

    public Point ToScreen(VectorPoint point) => new(Page.X + point.X * Scale, Page.Y + point.Y * Scale);

    public Rect ToScreenRect(ShapeBounds bounds) => new(ToScreen(bounds.TopLeft), ToScreen(bounds.BottomRight));

    public VectorPoint ToDocument(Point point) => new(
        Math.Round(Math.Clamp((point.X - Page.X) / Scale, 0, VectorDocument.Width), 2),
        Math.Round(Math.Clamp((point.Y - Page.Y) / Scale, 0, VectorDocument.Height), 2));
}
