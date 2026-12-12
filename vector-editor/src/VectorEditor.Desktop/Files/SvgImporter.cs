using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;
using VectorEditor.Core.Editing;
using VectorEditor.Core.Geometry;
using VectorEditor.Desktop.Controls;

namespace VectorEditor.Desktop.Files;

internal static partial class SvgImporter
{
    private const string SvgNamespace = "http://www.w3.org/2000/svg";
    private const string NumberPattern = @"[-+]?(?:\d*\.\d+|\d+\.?)(?:[eE][-+]?\d+)?";
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static async Task<VectorDocument> ReadAsync(Stream stream)
    {
        try
        {
            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                Async = true,
                DtdProcessing = DtdProcessing.Ignore,
                XmlResolver = null,
                MaxCharactersInDocument = 8_000_000,
            });
            var root = (await XDocument.LoadAsync(reader, LoadOptions.None, CancellationToken.None)).Root;
            if (root is null || root.Name.LocalName != "svg" || root.Name.NamespaceName is not (SvgNamespace or ""))
                throw new FormatException("В файле отсутствует корневой элемент svg.");

            Rect? viewport = ReadViewport(root);
            var paths = new List<ImportedPath>();
            var definitions = new Dictionary<string, XElement>(StringComparer.Ordinal);
            foreach (XElement element in root.Descendants())
            {
                if ((string?)element.Attribute("id") is { } id)
                    definitions.TryAdd(id, element);
            }

            var css = new SvgStyles(root);
            Visit(root, Matrix.Identity, Paint.Default, viewport?.Size ?? new Size(300, 150), definitions, css, paths, 0);
            return FitToPage(paths, viewport);
        }
        catch (Exception error) when (error is XmlException or FormatException or ArgumentException
            or InvalidOperationException or OverflowException)
        {
            throw new InvalidDataException($"Не удалось открыть SVG. {error.Message}", error);
        }
    }

    public static void ValidatePaths(VectorDocument document)
    {
        try
        {
            foreach (VectorShape shape in document.Shapes.Where(shape => shape.Kind == ShapeKind.SvgPath))
            {
                if (!IsFinite(SvgPathGeometry.Get(shape).Bounds))
                    throw new FormatException("Некорректные координаты контура.");
            }
        }
        catch (Exception error) when (error is FormatException or ArgumentException or InvalidOperationException)
        {
            throw new InvalidDataException("Проект содержит некорректный контур SVG.", error);
        }
    }

    private static void Visit(XElement element, Matrix parentMatrix, Paint inherited, Size viewport,
        IReadOnlyDictionary<string, XElement> definitions, SvgStyles css, List<ImportedPath> paths, int depth)
    {
        if (depth >= 64)
            throw new FormatException("Слишком глубокая вложенность элементов SVG.");
        if (element.Name.NamespaceName is not (SvgNamespace or ""))
            return;

        string name = element.Name.LocalName;
        if (name is "title" or "desc" or "metadata" or "defs" or "namedview" or "style")
            return;

        Dictionary<string, string> attributes = css.AttributesFor(element);

        string? Value(string key) => attributes.GetValueOrDefault(key);
        if (Value("display") == "none")
            return;
        if (Value("clip-path") is { } clip && clip != "none"
            || Value("mask") is { } mask && mask != "none"
            || Value("filter") is { } filter && filter != "none")
            throw new NotSupportedException("SVG содержит маску, фильтр или область обрезки.");

        Matrix matrix = ParseTransform(Value("transform")) * parentMatrix;
        double diagonal = Math.Sqrt((viewport.Width * viewport.Width + viewport.Height * viewport.Height) / 2);
        var paint = new Paint(
            Inherit(Value("fill"), inherited.Fill), Inherit(Value("stroke"), inherited.Stroke),
            Inherit(Value("color"), inherited.Color),
            Value("stroke-width") is { } strokeWidth && strokeWidth != "inherit"
                ? Length(strokeWidth, diagonal) : inherited.Width,
            Opacity(Value("fill-opacity"), inherited.FillOpacity),
            Opacity(Value("stroke-opacity"), inherited.StrokeOpacity),
            Opacity(Value("opacity"), 1) * inherited.Opacity,
            Value("fill-rule") is { } fillRule && fillRule != "inherit" ? fillRule == "evenodd" : inherited.EvenOdd,
            Value("visibility") is { } visibility && visibility != "inherit"
                ? visibility is not ("hidden" or "collapse") : inherited.Visible,
            Value("vector-effect") == "non-scaling-stroke");

        if (name is "svg" or "g" or "a" or "symbol")
        {
            foreach (XElement child in element.Elements())
                Visit(child, matrix, paint, viewport, definitions, css, paths, depth + 1);
            return;
        }

        double X(string key, double fallback = 0) => Value(key) is { } value ? Length(value, viewport.Width) : fallback;
        double Y(string key, double fallback = 0) => Value(key) is { } value ? Length(value, viewport.Height) : fallback;
        if (name == "use")
        {
            string? href = Value("href") ?? (string?)element.Attribute(XName.Get("href", "http://www.w3.org/1999/xlink"));
            if (href is null || !href.StartsWith('#') || !definitions.TryGetValue(href[1..], out XElement? source))
                throw new NotSupportedException("SVG содержит ссылку на внешний или отсутствующий объект.");
            Visit(source, Matrix.CreateTranslation(X("x"), Y("y")) * matrix, paint, viewport, definitions, css, paths, depth + 1);
            return;
        }

        if (!paint.Visible || paint.Opacity == 0)
            return;

        string? path = name switch
        {
            "path" => Value("d"),
            "line" => FormattableString.Invariant($"M {X("x1")},{Y("y1")} L {X("x2")},{Y("y2")}"),
            "rect" => Rectangle(X("x"), Y("y"), X("width"), Y("height"),
                Value("rx") is null ? Y("ry") : X("rx"), Value("ry") is null ? X("rx") : Y("ry")),
            "circle" => Circle(X("cx"), Y("cy"), Length(Value("r") ?? "0", diagonal)),
            "ellipse" => Ellipse(X("cx"), Y("cy"), X("rx"), Y("ry")),
            "polygon" or "polyline" => Polyline(Value("points") ?? "", name == "polygon"),
            _ => throw new NotSupportedException($"Элемент SVG <{name}> пока не поддерживается."),
        };
        if (string.IsNullOrWhiteSpace(path))
            return;

        Rect bounds = SvgPathGeometry.Parse(path, paint.EvenOdd, matrix).Bounds;
        if (!IsFinite(bounds))
            throw new FormatException("Контур SVG содержит недопустимые координаты.");
        if (bounds.Width == 0 && bounds.Height == 0)
            return;

        string? stroke = ReadColor(paint.Stroke, paint.Color, out double strokeAlpha);
        string? fill = ReadColor(name == "line" ? "none" : paint.Fill, paint.Color, out double fillAlpha);
        double width = stroke is null ? 0 : paint.Width;
        double strokeOpacity = strokeAlpha * paint.StrokeOpacity * paint.Opacity;
        double fillOpacity = fillAlpha * paint.FillOpacity * paint.Opacity;
        if ((width <= 0 || strokeOpacity == 0) && (fill is null || fillOpacity == 0))
            return;

        if (paths.Count >= 10_000)
            throw new FormatException("В SVG слишком много контуров.");
        var style = new ShapeStyle(stroke ?? "#000000", fill, width)
        {
            StrokeOpacity = strokeOpacity,
            FillOpacity = fillOpacity,
        };
        paths.Add(new(path, bounds, matrix, style, paint.EvenOdd, paint.NonScalingStroke));
    }

    private static VectorDocument FitToPage(List<ImportedPath> paths, Rect? viewport)
    {
        if (paths.Count == 0)
            return VectorDocument.Empty;

        Rect drawing = paths.Select(path => path.Bounds).Aggregate((left, right) => left.Union(right));
        Rect area = viewport is { } view ? drawing.Union(view) : drawing;
        double scale = Math.Min(VectorDocument.Width / Math.Max(area.Width, 1e-6),
            VectorDocument.Height / Math.Max(area.Height, 1e-6));
        var map = Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(
            (VectorDocument.Width - area.Width * scale) / 2 - area.X * scale,
            (VectorDocument.Height - area.Height * scale) / 2 - area.Y * scale);

        return new VectorDocument(paths.Select(path =>
        {
            Rect pageBounds = path.Bounds.TransformToAABB(map);
            double left = Math.Clamp(pageBounds.Left, 0, VectorDocument.Width - 2);
            double top = Math.Clamp(pageBounds.Top, 0, VectorDocument.Height - 2);
            var start = new VectorPoint(left, top);
            var end = new VectorPoint(Math.Clamp(pageBounds.Right, left + 2, VectorDocument.Width),
                Math.Clamp(pageBounds.Bottom, top + 2, VectorDocument.Height));
            Matrix matrix = path.Matrix * map;
            double strokeScale = path.NonScalingStroke ? scale
                : Math.Sqrt((matrix.M11 * matrix.M11 + matrix.M12 * matrix.M12
                    + matrix.M21 * matrix.M21 + matrix.M22 * matrix.M22) / 2);
            var style = path.Style with { StrokeWidth = Math.Clamp(path.Style.StrokeWidth * strokeScale, 0, 1000) };
            return new VectorShape(ShapeKind.SvgPath, start, end, style)
            {
                Path = new(path.Commands, ShapeBounds.FromPoints(start, end),
                    new(matrix.M11, matrix.M12, matrix.M21, matrix.M22, matrix.M31, matrix.M32)) { EvenOdd = path.EvenOdd },
            };
        }));
    }

    private static Rect? ReadViewport(XElement root)
    {
        if ((string?)root.Attribute("viewBox") is { } viewBox)
        {
            double[] values = Numbers(viewBox);
            if (values is not [double x, double y, double width, double height] || width <= 0 || height <= 0)
                throw new FormatException("Некорректный viewBox.");
            return new(x, y, width, height);
        }
        double w = Length((string?)root.Attribute("width") ?? "0", 300);
        double h = Length((string?)root.Attribute("height") ?? "0", 150);
        return w > 0 && h > 0 ? new Rect(0, 0, w, h) : null;
    }

    private static Matrix ParseTransform(string? text)
    {
        Matrix result = Matrix.Identity;
        if (string.IsNullOrWhiteSpace(text) || text.Trim() == "none")
            return result;

        int end = 0;
        foreach (Match match in TransformPattern().Matches(text))
        {
            EnsureSeparator(text.AsSpan(end, match.Index - end));
            double[] args = Numbers(match.Groups[2].Value);
            Matrix next = (match.Groups[1].Value, args) switch
            {
                ("matrix", [double a, double b, double c, double d, double x, double y]) => new(a, b, c, d, x, y),
                ("translate", [double x]) => Matrix.CreateTranslation(x, 0),
                ("translate", [double x, double y]) => Matrix.CreateTranslation(x, y),
                ("scale", [double x]) => Matrix.CreateScale(x, x),
                ("scale", [double x, double y]) => Matrix.CreateScale(x, y),
                ("rotate", [double a]) => Matrix.CreateRotation(Matrix.ToRadians(a)),
                ("rotate", [double a, double x, double y]) => Matrix.CreateRotation(Matrix.ToRadians(a), new Point(x, y)),
                ("skewX", [double a]) => Matrix.CreateSkew(Matrix.ToRadians(a), 0),
                ("skewY", [double a]) => Matrix.CreateSkew(0, Matrix.ToRadians(a)),
                _ => throw new FormatException("Некорректное преобразование transform."),
            };
            result = next * result;
            end = match.Index + match.Length;
        }
        EnsureSeparator(text.AsSpan(end));
        return result;
    }

    private static string? Rectangle(double x, double y, double width, double height, double rx, double ry)
    {
        if (width <= 0 || height <= 0)
            return null;
        rx = Math.Clamp(rx, 0, width / 2);
        ry = Math.Clamp(ry, 0, height / 2);
        double right = x + width, bottom = y + height;
        if (rx == 0 || ry == 0)
            return FormattableString.Invariant($"M {x},{y} H {right} V {bottom} H {x} Z");
        return FormattableString.Invariant(
            $"M {x + rx},{y} H {right - rx} A {rx},{ry} 0 0 1 {right},{y + ry} V {bottom - ry} A {rx},{ry} 0 0 1 {right - rx},{bottom} H {x + rx} A {rx},{ry} 0 0 1 {x},{bottom - ry} V {y + ry} A {rx},{ry} 0 0 1 {x + rx},{y} Z");
    }

    private static string? Circle(double x, double y, double radius) => Ellipse(x, y, radius, radius);

    private static string? Ellipse(double x, double y, double rx, double ry) => rx <= 0 || ry <= 0 ? null
        : FormattableString.Invariant($"M {x + rx},{y} A {rx},{ry} 0 0 1 {x - rx},{y} A {rx},{ry} 0 0 1 {x + rx},{y} Z");

    private static string? Polyline(string text, bool close)
    {
        double[] numbers = Numbers(text);
        if (numbers.Length % 2 != 0)
            throw new FormatException("В списке точек SVG отсутствует координата.");
        return numbers.Length < 4 ? null
            : "M " + string.Join(' ', numbers.Chunk(2).Select(point => FormattableString.Invariant($"{point[0]},{point[1]}")))
                + (close ? " Z" : "");
    }

    private static string Inherit(string? value, string parent) => value is null or "inherit" ? parent : value.Trim();

    private static double Opacity(string? text, double fallback) => text is null or "inherit" ? fallback
        : Math.Clamp(Length(text, 1), 0, 1);

    private static string? ReadColor(string text, string current, out double alpha)
    {
        alpha = 1;
        if (text.Equals("currentColor", StringComparison.OrdinalIgnoreCase))
            text = current;
        if (text == "none")
            return null;
        if (text is "transparent")
        {
            alpha = 0;
            return "#000000";
        }

        if (text.StartsWith('#') && text.Length is 4 or 5)
            text = "#" + string.Concat(text.Skip(1).SelectMany(character => new[] { character, character }));
        if (text.StartsWith('#') && text.Length == 9)
        {
            if (!byte.TryParse(text.AsSpan(7, 2), NumberStyles.HexNumber, Invariant, out byte opacity))
                throw new FormatException($"Недопустимый цвет SVG: {text}.");
            alpha = opacity / 255d;
            text = text[..7];
        }

        if ((text.StartsWith("rgb(") || text.StartsWith("rgba(")) && text.EndsWith(')'))
        {
            string[] components = text[(text.IndexOf('(') + 1)..^1].Split(
                [',', ' ', '/', '\t', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries);
            if (components.Length is 3 or 4)
            {
                byte Component(string value) => (byte)Math.Round(Math.Clamp(Length(value, 255), 0, 255));
                alpha = components.Length == 4 ? Opacity(components[3], 1) : 1;
                return $"#{Component(components[0]):X2}{Component(components[1]):X2}{Component(components[2]):X2}";
            }
        }

        if (!Color.TryParse(text, out Color color))
            throw new NotSupportedException($"Цвет SVG «{text}» пока не поддерживается.");
        alpha *= color.A / 255d;
        return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
    }

    private static double Length(string text, double basis)
    {
        Match match = LengthPattern().Match(text.Trim());
        if (!match.Success)
            throw new FormatException($"Недопустимая длина SVG: {text}.");

        double multiplier = match.Groups[2].Value.ToLowerInvariant() switch
        {
            "%" => basis / 100,
            "in" => 96,
            "cm" => 96 / 2.54,
            "mm" => 96 / 25.4,
            "pt" => 96 / 72d,
            "pc" => 16,
            _ => 1,
        };
        return ReadNumber(match.Groups[1].Value) * multiplier;
    }

    private static double[] Numbers(string text)
    {
        var values = new List<double>();
        int end = 0;
        foreach (Match match in NumberToken().Matches(text))
        {
            EnsureSeparator(text.AsSpan(end, match.Index - end));
            values.Add(ReadNumber(match.Value));
            end = match.Index + match.Length;
        }
        EnsureSeparator(text.AsSpan(end));
        return values.ToArray();
    }

    private static double ReadNumber(string text)
    {
        double value = double.Parse(text, NumberStyles.Float, Invariant);
        return double.IsFinite(value) ? value : throw new FormatException("Недопустимое число SVG.");
    }

    private static void EnsureSeparator(ReadOnlySpan<char> separators)
    {
        foreach (char separator in separators)
        {
            if (!char.IsWhiteSpace(separator) && separator != ',')
                throw new FormatException("Недопустимый разделитель в SVG.");
        }
    }

    private static bool IsFinite(Rect bounds) => double.IsFinite(bounds.Left) && double.IsFinite(bounds.Top)
        && double.IsFinite(bounds.Right) && double.IsFinite(bounds.Bottom);

    [GeneratedRegex(NumberPattern, RegexOptions.CultureInvariant)]
    private static partial Regex NumberToken();

    [GeneratedRegex("^(" + NumberPattern + ")(%|px|in|cm|mm|pt|pc)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LengthPattern();

    [GeneratedRegex(@"([a-zA-Z]+)\s*\(([^()]*)\)", RegexOptions.CultureInvariant)]
    private static partial Regex TransformPattern();

    private sealed record ImportedPath(string Commands, Rect Bounds, Matrix Matrix, ShapeStyle Style, bool EvenOdd, bool NonScalingStroke);

    private sealed record Paint(string Fill, string Stroke, string Color, double Width, double FillOpacity,
        double StrokeOpacity, double Opacity, bool EvenOdd, bool Visible, bool NonScalingStroke)
    {
        public static Paint Default { get; } = new("#000000", "none", "#000000", 1, 1, 1, 1, false, true, false);
    }
}
