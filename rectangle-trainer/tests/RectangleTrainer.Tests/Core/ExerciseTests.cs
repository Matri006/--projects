using RectangleTrainer.Core.Exercises;
using RectangleTrainer.Core.Geometry;
using static RectangleTrainer.Tests.TestAssert;

namespace RectangleTrainer.Tests.Core;

internal static class ExerciseTests
{
    public static void Run()
    {
        CheckAnswers();
        CheckGeneratedExercises();
    }

    private static void CheckAnswers()
    {
        GridFigure skew = GridFigure.Rectangle(3, 4).MovePoint(0, 3, 2);
        Check(!Exercise.First.Check(skew).Correct, "Проверка задания сначала проверяет прямые углы");
        Check(Exercise.First.Check(GridFigure.Rectangle(2, 6)).Correct, "Для площади 12 принимается альтернативный ответ 2×6");
        Check(Exercise.First.Check(GridFigure.Rectangle(3, 4)).Correct, "Для площади 12 принимается ответ 3×4");
        Check(!Exercise.First.Check(GridFigure.Rectangle(4, 4)).Correct, "Неправильная площадь отклоняется");
        var perimeter = new Exercise(Guid.NewGuid(), MeasureKind.Perimeter, 16, 3, 5);
        Check(perimeter.Check(GridFigure.Rectangle(4, 4)).Correct && perimeter.Check(GridFigure.Rectangle(2, 6)).Correct,
            "Периметр 16: принимаются и 4×4, и 2×6");
    }

    private static void CheckGeneratedExercises()
    {
        var generator = new ExerciseGenerator(new Random(42));
        foreach (MeasureKind kind in Enum.GetValues<MeasureKind>())
        {
            int? previous = null;
            for (int i = 0; i < 300; i++)
            {
                Exercise exercise = generator.Create(kind, previous);
                GridFigure example = GridFigure.Rectangle(exercise.ExampleWidth, exercise.ExampleHeight);
                if (exercise.Target == previous || !exercise.Check(example).Correct
                    || exercise.Check(GridFigure.Rectangle(2, 2)).Correct)
                    throw new InvalidOperationException("Некорректное сгенерированное задание");
                previous = exercise.Target;
            }
        }
        Check(true, "600 сгенерированных заданий имеют решение и отличаются от предыдущего");
    }
}
