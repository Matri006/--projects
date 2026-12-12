using Avalonia.Controls;
using RectangleTrainer.Core.Geometry;
using RectangleTrainer.Core.Training;
using static RectangleTrainer.Tests.TestAssert;

namespace RectangleTrainer.Tests.UI;

internal static class AssessmentUiTests
{
    public static void Run(UiDriver ui)
    {
        CheckHiddenValues(ui);
        CheckCorrectAnswer(ui);
        CheckAreaMode(ui);
    }

    private static void CheckHiddenValues(UiDriver ui)
    {
        ui.Click("TestButton");
        Check(ui.Value("AreaValue").StartsWith("?") && ui.Value("PerimeterValue").StartsWith("?")
            && !ui.Find<Button>("ShowExampleButton").IsVisible, "Проверка знаний скрывает ответы и пример");
        ui.Capture("04-assessment-hidden");
        ui.Click("CheckButton");
        Check(!ui.Value("PerimeterValue").StartsWith("?") && ui.Value("FeedbackTitle").Contains("не совпало"),
            "После проверки показаны значения и объяснение ошибки");
        Check(ui.Value("StatisticsText").Contains("Проверено: 1"), "Первая проверка задания учитывается");
        ui.Click("CheckButton");
        Check(ui.Value("StatisticsText").Contains("Проверено: 1"), "Повторная проверка не увеличивает счётчик");
    }

    private static void CheckCorrectAnswer(UiDriver ui)
    {
        var board = ui.Board;
        ui.Click("NextButton");
        Check(ui.Value("PerimeterValue").StartsWith("?"), "Новое задание снова скрывает ответ");
        int target = int.Parse(ui.Value("TargetText").Split(' ')[0]);
        var answer = (from w in Enumerable.Range(1, 12)
                      from h in Enumerable.Range(1, 9)
                      where 2 * (w + h) == target
                      select (w, h)).First();
        board.SetFigure(GridFigure.Rectangle(answer.w, answer.h));
        ui.Click("CheckButton");
        Check(ui.Value("FeedbackTitle") == "Всё верно!" && ui.Value("StatisticsText").Contains("С первого раза: 1"),
            "Верный периметр принимается в режиме проверки");
        ui.Capture("05-assessment-success");
    }

    private static void CheckAreaMode(UiDriver ui)
    {
        var board = ui.Board;
        ui.Click("AreaButton");
        Check(ui.Value("QuestionTitle").Contains("площадью") && ui.Value("AreaValue").StartsWith("?"),
            "Задания на площадь работают в режиме проверки");
        ui.Click("PointsButton");
        Check(board.Mode == DragMode.Points && !ui.Find<Button>("ShowExampleButton").IsVisible,
            "Проверка знаний работает и в режиме точек");
    }
}
