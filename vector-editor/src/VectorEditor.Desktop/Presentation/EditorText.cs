using VectorEditor.Core.Geometry;

namespace VectorEditor.Desktop.Presentation;

internal static class EditorText
{
    private static readonly PaletteColor[] Colors =
    [
        new("Графит", "#27334D"),
        new("Синий", "#4961E8"),
        new("Лавандовый", "#C9D3FF"),
        new("Бирюзовый", "#159C91"),
        new("Мятный", "#A6E5D8"),
        new("Красный", "#D6475B"),
        new("Розовый", "#F8B5C2"),
        new("Оранжевый", "#DD7D27"),
        new("Жёлтый", "#FFD978"),
        new("Фиолетовый", "#8453C1"),
        new("Белый", "#FFFFFF"),
    ];

    public static PaletteColor[] Palette(bool allowEmpty, string? current)
    {
        List<PaletteColor> colors = [.. Colors];
        if (allowEmpty)
            colors.Insert(0, new("Нет", null));
        if (current is not null && !colors.Any(color => SameColor(color.Hex, current)))
            colors.Add(new(current, current));

        return colors.ToArray();
    }

    public static bool SameColor(string? first, string? second) =>
        string.Equals(first, second, StringComparison.OrdinalIgnoreCase);

    public static string ShapeName(ShapeKind kind) => kind switch
    {
        ShapeKind.Line => "Линия",
        ShapeKind.Curve => "Кривая",
        ShapeKind.SvgPath => "Контур SVG",
        ShapeKind.Rectangle => "Прямоугольник",
        ShapeKind.Ellipse => "Эллипс",
        ShapeKind.Triangle => "Треугольник",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    public static string Dimensions(VectorShape shape) => shape.Kind == ShapeKind.Line
        ? $"Длина {shape.Start.DistanceTo(shape.End):0.#} px"
        : $"{shape.Bounds.Width:0.#} × {shape.Bounds.Height:0.#} px";
}
