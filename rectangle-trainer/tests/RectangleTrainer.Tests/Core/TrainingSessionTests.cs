using RectangleTrainer.Core.Exercises;
using RectangleTrainer.Core.Geometry;
using RectangleTrainer.Core.Training;
using static RectangleTrainer.Tests.TestAssert;

namespace RectangleTrainer.Tests.Core;

internal static class TrainingSessionTests
{
    public static void Run()
    {
        CheckLearningAndAssessment();
        CheckFirstAttemptStatistics();
        CheckFigureModes();
        CheckReset();
    }

    private static TrainingSession CreateSession() => new(new ExerciseGenerator(new Random(42)));

    private static GridFigure Example(TrainingSession session) =>
        GridFigure.Rectangle(session.Exercise.ExampleWidth, session.Exercise.ExampleHeight);

    private static void CheckLearningAndAssessment()
    {
        var session = CreateSession();
        Check(session.IsLearning && session.ShowValues && !session.IsChecked, "Новое занятие показывает значения в обучении");
        session.ShowExample();
        Check(session.Exercise.Check(session.Figure).Correct, "Пример занятия решает текущее задание");
        session.Check(session.Figure);
        Check(session.Result?.Correct == true && session.Statistics.Checked == 0, "Обучение не влияет на статистику");

        Exercise learningExercise = session.Exercise;
        session.ChangeStudyMode(StudyMode.Assessment);
        Check(session.Exercise.Id != learningExercise.Id && session.Exercise.Target != learningExercise.Target,
            "Проверка знаний получает новое условие после обучения");
        Check(!session.ShowValues && !session.IsChecked && session.Figure.Area == 4, "Проверка знаний скрывает ответ и сбрасывает фигуру");
        Exercise assessmentExercise = session.Exercise;
        session.ChangeStudyMode(StudyMode.Assessment);
        Check(session.Exercise == assessmentExercise, "Повторный выбор проверки сохраняет задание");
        session.ShowExample();
        Check(session.Figure.Area == 4, "В проверке знаний пример недоступен");
        session.ChangeStudyMode(StudyMode.Learning);
        Check(session.Exercise == assessmentExercise && session.ShowValues, "Возврат к обучению сохраняет задание и раскрывает значения");
    }

    private static void CheckFirstAttemptStatistics()
    {
        var session = CreateSession();
        session.ChangeStudyMode(StudyMode.Assessment);
        session.Check(session.Figure);
        Check(session.Result?.Correct == false && session.ShowValues && session.Statistics.Checked == 1,
            "Неудачная проверка раскрывает значения и учитывает попытку");
        session.Check(Example(session));
        Check(session.Result?.Correct == false, "Повторная проверка без изменения фигуры игнорируется");
        session.SetFigure(Example(session));
        Check(!session.IsChecked && !session.ShowValues, "Изменение фигуры очищает результат и снова скрывает значения");
        session.Check(session.Figure);
        Check(session.Result?.Correct == true && session.Statistics.Checked == 1 && session.Statistics.CorrectFirstTry == 0,
            "Исправленный ответ не меняет статистику первой попытки");
        session.NextExercise();
        session.SetFigure(Example(session));
        session.Check(session.Figure);
        Check(session.Statistics.Checked == 2 && session.Statistics.CorrectFirstTry == 1,
            "Первый верный ответ нового задания учитывается отдельно");
    }

    private static void CheckFigureModes()
    {
        var session = CreateSession();
        session.SetFigure(GridFigure.Rectangle(3, 4).MovePoint(0, 3, 2));
        session.Check(session.Figure);
        Check(session.Result?.Correct == false && !session.Figure.IsRectangle, "Занятие отклоняет неправильные углы");
        session.ChangeDragMode(DragMode.Sides);
        Check(session.Figure.IsAxisAligned && !session.IsChecked, "Режим сторон выравнивает фигуру и очищает результат");
        session.ShowExample();
        session.Check(session.Figure);
        session.ChangeDragMode(DragMode.Points);
        Check(session.Result?.Correct == true, "Смена маркеров без изменения фигуры сохраняет результат");
        session.ChangeMeasureKind(MeasureKind.Perimeter);
        Check(session.Exercise.Kind == MeasureKind.Perimeter && !session.IsChecked && session.Figure.Area == 4,
            "Смена величины создаёт задание и сбрасывает ответ");
        Exercise exercise = session.Exercise;
        session.ChangeMeasureKind(MeasureKind.Perimeter);
        Check(session.Exercise == exercise, "Повторный выбор величины сохраняет задание");
    }

    private static void CheckReset()
    {
        var session = CreateSession();
        session.ChangeStudyMode(StudyMode.Assessment);
        session.SetFigure(Example(session));
        session.Check(session.Figure);
        Exercise exercise = session.Exercise;
        session.ResetStatistics();
        Check(session.Statistics.Checked == 0 && session.Statistics.CorrectFirstTry == 0,
            "Сброс занятия очищает оба счётчика");
        Check(session.Exercise.Id != exercise.Id && !session.IsChecked && !session.ShowValues,
            "Сброс статистики создаёт новое скрытое задание");
        session.SetFigure(Example(session));
        session.Check(session.Figure);
        session.ResetFigure();
        Check(session.Figure.Area == 4 && !session.IsChecked && session.Statistics.Checked == 1,
            "Сброс фигуры очищает результат и сохраняет статистику");
    }
}
