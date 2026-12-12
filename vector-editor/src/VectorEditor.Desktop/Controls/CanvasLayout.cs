using Avalonia;
using VectorEditor.Core.Editing;
using VectorEditor.Core.Geometry;

namespace VectorEditor.Desktop.Controls;

internal readonly record struct CanvasLayout(Rect Page, double Scale)
{
    private const double Padding = 24;

    public static CanvasLayout Create(Size size)
    {
        double widthScale = (size.Width - 2 * Padding) / VectorDocument.Width;
        double heightScale = (size.Height - 2 * Padding) / VectorDocument.Height;
        double scale = Math.Max(0.01, Math.Min(widthScale, heightScale));
        var page = new Size(VectorDocument.Width * scale, VectorDocument.Height * scale);
        return new(new Rect((size.Width - page.Width) / 2, (size.Height - page.Height) / 2, page.Width, page.Height), scale);
    }

    public Point ToScreen(VectorPoint point) => new(Page.X + point.X * Scale, Page.Y + point.Y * Scale);

    public Rect ToScreenRect(ShapeBounds bounds) => new(ToScreen(bounds.TopLeft), ToScreen(bounds.BottomRight));

    public VectorPoint ToDocument(Point point) => new(
        Math.Round(Math.Clamp((point.X - Page.X) / Scale, 0, VectorDocument.Width), 2),
        Math.Round(Math.Clamp((point.Y - Page.Y) / Scale, 0, VectorDocument.Height), 2));
}
