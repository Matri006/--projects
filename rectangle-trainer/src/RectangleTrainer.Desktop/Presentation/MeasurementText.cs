using System.Globalization;
using RectangleTrainer.Core.Geometry;

namespace RectangleTrainer.Desktop.Presentation;

internal sealed record MeasurementText(string AreaValue, string PerimeterValue, string AreaFormula, string PerimeterFormula)
{
    public static MeasurementText Create(GridFigure figure, bool showValues)
    {
        if (!showValues)
            return new("? ед²", "? ед", "Вычисли самостоятельно", "Вычисли самостоятельно");
        if (!figure.IsRectangle)
            return new("—", "—", "Нужен прямоугольник", "Нужен прямоугольник");

        double width = figure.SideLength(0);
        double height = figure.SideLength(1);
        string a = Format(width);
        string b = Format(height);
        string sign = IsInteger(width) && IsInteger(height) ? "=" : "≈";
        return new(
            $"{Format(figure.Area)} ед²",
            $"{Format(figure.Perimeter)} ед",
            $"{a} × {b} {sign} {Format(figure.Area)}",
            $"2 × ({a} + {b}) {sign} {Format(figure.Perimeter)}");
    }

    private static bool IsInteger(double value) => Math.Abs(value - Math.Round(value)) < 0.000001;

    private static string Format(double value) => value.ToString("0.##", CultureInfo.GetCultureInfo("ru-RU"));
}
