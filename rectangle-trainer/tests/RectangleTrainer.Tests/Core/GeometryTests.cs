using RectangleTrainer.Core.Geometry;
using static RectangleTrainer.Tests.TestAssert;

namespace RectangleTrainer.Tests.Core;

internal static class GeometryTests
{
    public static void Run()
    {
        CheckRectangles();
        CheckInvalidFigures();
        CheckAlignmentAndBounds();
        CheckSideMovement();
    }

    private static void CheckRectangles()
    {
        GridFigure rectangle = GridFigure.Rectangle(3, 4);
        Check(rectangle.IsRectangle && rectangle.Area == 12 && rectangle.Perimeter == 14,
            "3×4: площадь 12, периметр 14");
        Check(GridFigure.Rectangle(3, 3).IsRectangle, "Квадрат принимается как прямоугольник");
        GridFigure rotated = new([new(5, 2), new(7, 4), new(5, 6), new(3, 4)]);
        Check(rotated.IsRectangle && rotated.Area == 8, "Поворот прямоугольника не нарушает геометрию");
    }

    private static void CheckInvalidFigures()
    {
        GridFigure skew = GridFigure.Rectangle(3, 4).MovePoint(0, 3, 2);
        Check(!skew.IsRectangle, "Наклонный четырёхугольник отклоняется");
        GridFigure crossed = new([new(2, 2), new(6, 6), new(6, 2), new(2, 6)]);
        Check(!crossed.IsRectangle, "Самопересечение отклоняется");
        GridFigure degenerate = new([new(2, 2), new(2, 2), new(2, 2), new(2, 2)]);
        Check(!degenerate.IsRectangle, "Вырожденная фигура отклоняется");
    }

    private static void CheckAlignmentAndBounds()
    {
        GridFigure skew = GridFigure.Rectangle(3, 4).MovePoint(0, 3, 2);
        Check(skew.AlignToGrid().IsAxisAligned, "Режим сторон выравнивает неправильную фигуру");
        GridFigure degenerate = new([new(2, 2), new(2, 2), new(2, 2), new(2, 2)]);
        Check(degenerate.AlignToGrid().IsRectangle, "Выравнивание не оставляет нулевую ширину");
        GridFigure clamped = GridFigure.Rectangle(3, 4).MovePoint(0, -100, 100);
        Check(clamped.Points[0] == new GridPoint(0, 9), "Точки не выходят за пределы сетки");
    }

    private static void CheckSideMovement()
    {
        GridFigure rectangle = GridFigure.Rectangle(3, 4);
        foreach (Side side in Enum.GetValues<Side>())
        {
            for (int coordinate = -15; coordinate <= 25; coordinate++)
            {
                GridFigure resized = rectangle.MoveSide(side, coordinate);
                if (!resized.IsRectangle || !resized.IsAxisAligned || resized.Area < 1)
                    throw new InvalidOperationException("MoveSide нарушает прямоугольник");
            }
        }
        Check(true, "164 перемещения сторон сохраняют невырожденный прямоугольник");
    }
}
