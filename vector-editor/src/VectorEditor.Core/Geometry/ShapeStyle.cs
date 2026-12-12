namespace VectorEditor.Core.Geometry;

public sealed record ShapeStyle(string Stroke, string? Fill, int StrokeWidth)
{
    public static ShapeStyle Default { get; } = new("#4961E8", "#C9D3FF", 3);

    public bool IsValid => IsColor(Stroke) && (Fill is null || IsColor(Fill)) && StrokeWidth is >= 1 and <= 20;

    private static bool IsColor(string? value) => value is { Length: 7 } && value[0] == '#'
        && value.Skip(1).All(Uri.IsHexDigit);
}
