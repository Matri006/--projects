using RectangleTrainer.Core.Geometry;

namespace RectangleTrainer.Core.Exercises;

public sealed record Exercise(Guid Id, MeasureKind Kind, int Target, int ExampleWidth, int ExampleHeight)
{
    public static Exercise First => new(Guid.NewGuid(), MeasureKind.Area, 12, 3, 4);

    public CheckResult Check(GridFigure figure)
    {
        if (!figure.IsRectangle)
            return new(false, "Проверь прямые углы", "Сейчас фигура не является прямоугольником. Выровняй вершины по сетке: все четыре угла должны быть прямыми.");
        double actual = Kind == MeasureKind.Area ? figure.Area : figure.Perimeter;
        bool correct = Math.Abs(actual - Target) < 0.000001;
        string unit = Kind == MeasureKind.Area ? "ед²" : "ед";
        return correct
            ? new(true, "Всё верно!", $"Получилось {Target} {unit}. Подходит любой прямоугольник с таким значением, включая квадрат.")
            : new(false, "Пока не совпало", $"У твоего прямоугольника {(Kind == MeasureKind.Area ? "площадь" : "периметр")} {actual:0.##} {unit}, а нужно {Target} {unit}. Измени размеры и попробуй ещё раз.");
    }
}
