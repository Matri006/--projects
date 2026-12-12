using System.Globalization;
using System.Xml.Linq;
using VectorEditor.Core.Editing;
using VectorEditor.Core.Geometry;

namespace VectorEditor.Core.Files;

public static class SvgExporter
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";

    public static Task WriteAsync(Stream stream, VectorDocument document)
    {
        var root = new XElement(Svg + "svg",
            new XAttribute("width", VectorDocument.Width),
            new XAttribute("height", VectorDocument.Height),
            new XAttribute("viewBox", $"0 0 {VectorDocument.Width} {VectorDocument.Height}"),
            document.Shapes.Select(WriteShape));

        return new XDocument(root).SaveAsync(stream, SaveOptions.None, CancellationToken.None);
    }

    private static XElement WriteShape(VectorShape shape)
    {
        ShapeBounds bounds = shape.Bounds;
        XElement element = shape.Kind switch
        {
            ShapeKind.Line => new XElement(Svg + "line",
                Attribute("x1", shape.Start.X), Attribute("y1", shape.Start.Y),
                Attribute("x2", shape.End.X), Attribute("y2", shape.End.Y)),
            ShapeKind.Curve when shape.CurveControl is { } control => new XElement(Svg + "path",
                new XAttribute("d", $"M {PointText(shape.Start)} Q {PointText(control)} {PointText(shape.End)}")),
            ShapeKind.SvgPath when shape.Path is { } path => WritePath(path, bounds),
            ShapeKind.Rectangle => new XElement(Svg + "rect",
                Attribute("x", bounds.Left), Attribute("y", bounds.Top),
                Attribute("width", bounds.Width), Attribute("height", bounds.Height)),
            ShapeKind.Ellipse => new XElement(Svg + "ellipse",
                Attribute("cx", bounds.Center.X), Attribute("cy", bounds.Center.Y),
                Attribute("rx", bounds.Width / 2), Attribute("ry", bounds.Height / 2)),
            ShapeKind.Triangle => new XElement(Svg + "polygon",
                new XAttribute("points", $"{PointText(bounds.TopCenter)} {PointText(bounds.BottomLeft)} {PointText(bounds.BottomRight)}")),
            _ => throw new ArgumentOutOfRangeException(nameof(shape)),
        };

        element.Add(new XAttribute("fill", shape.IsOpenLine ? "none" : shape.Style.Fill ?? "none"),
            new XAttribute("stroke", shape.Style.StrokeWidth == 0 ? "none" : shape.Style.Stroke),
            Attribute("stroke-width", shape.Style.StrokeWidth),
            Attribute("stroke-opacity", shape.Style.StrokeOpacity),
            Attribute("fill-opacity", shape.Style.FillOpacity),
            new XAttribute("stroke-linecap", "round"),
            new XAttribute("stroke-linejoin", "round"));
        return element;
    }

    private static XElement WritePath(SvgPathData path, ShapeBounds bounds)
    {
        PathTransform matrix = path.TransformTo(bounds);
        string transform = FormattableString.Invariant(
            $"matrix({matrix.A} {matrix.B} {matrix.C} {matrix.D} {matrix.X} {matrix.Y})");
        return new XElement(Svg + "path", new XAttribute("d", path.Commands),
            new XAttribute("vector-effect", "non-scaling-stroke"),
            new XAttribute("transform", transform), new XAttribute("fill-rule", path.EvenOdd ? "evenodd" : "nonzero"));
    }

    private static string PointText(VectorPoint point) => FormattableString.Invariant($"{point.X},{point.Y}");

    private static XAttribute Attribute(string name, double value) => new(name, value.ToString(CultureInfo.InvariantCulture));
}
