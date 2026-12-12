using Avalonia.Controls;
using Avalonia.Input;
using RectangleTrainer.Core.Training;
using static RectangleTrainer.Tests.TestAssert;

namespace RectangleTrainer.Tests.UI;

internal static class LearningUiTests
{
    public static void Run(UiDriver ui)
    {
        var board = ui.Board;
        Check(ui.Value("FeedbackTitle").Contains("3 × 4") && ui.Value("AreaValue") == "4 ед²", "Обучение сразу показывает ответ и текущую площадь");
        ui.Capture("01-learning-points");
        ui.Click("ShowExampleButton");
        Check(board.Figure.Area == 12 && board.Figure.IsRectangle, "Кнопка примера строит правильную фигуру");
        board.Focus();
        ui.PressKey(Key.D1);
        ui.PressKey(Key.Left);
        Check(!board.Figure.IsRectangle, "Клавиатура перемещает вершину независимо");
        ui.Click("CheckButton");
        Check(ui.Value("FeedbackTitle").Contains("углы"), "Интерфейс отклоняет неправильные углы");
        ui.Capture("02-invalid-figure");
        ui.Click("SidesButton");
        Check(board.Mode == DragMode.Sides && board.Figure.IsAxisAligned, "Режим сторон выравнивает фигуру");
        double previousArea = board.Figure.Area;
        ui.PressKey(Key.D2);
        ui.PressKey(Key.Right);
        Check(board.Figure.IsAxisAligned && board.Figure.Area > previousArea, "Перемещение стороны сохраняет прямые углы");
        ui.Click("PerimeterButton");
        Check(ui.Value("QuestionTitle").Contains("периметром") && ui.Find<Button>("ShowExampleButton").IsVisible,
            "Обучение поддерживает задания на периметр");
        ui.Capture("03-learning-sides");
    }
}
