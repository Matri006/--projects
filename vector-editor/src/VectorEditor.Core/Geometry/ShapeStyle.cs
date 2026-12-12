namespace VectorEditor.Core.Geometry;

public sealed record ShapeStyle(string Stroke, string? Fill, double StrokeWidth)
{
    public static ShapeStyle Default { get; } = new("#4961E8", "#C9D3FF", 3);

    public double StrokeOpacity { get; init; } = 1;
    public double FillOpacity { get; init; } = 1;

    public bool IsValid => IsColor(Stroke) && (Fill is null || IsColor(Fill))
        && StrokeWidth is >= 0 and <= 1000 && StrokeOpacity is >= 0 and <= 1 && FillOpacity is >= 0 and <= 1;

    private static bool IsColor(string? value) => value is { Length: 7 } && value[0] == '#'
        && value.Skip(1).All(Uri.IsHexDigit);
}
