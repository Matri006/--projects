using RectangleTrainer.Core.Exercises;
using RectangleTrainer.Core.Training;

namespace RectangleTrainer.Desktop.Presentation;

internal sealed record FeedbackText(string Title, string Message, string Background)
{
    public static FeedbackText Create(TrainingSession session)
    {
        if (session.Result is { } result)
            return new(result.Title, result.Message, result.Correct ? "#E6F7EE" : "#FFF2DF");
        if (!session.IsLearning)
            return new("Теперь твоя очередь",
                "Измени фигуру на сетке, вычисли нужное значение и нажми «Проверить».", "#EDF3FF");

        Exercise exercise = session.Exercise;
        string message = exercise.Kind == MeasureKind.Area
            ? $"S = {exercise.ExampleWidth} × {exercise.ExampleHeight} = {exercise.Target} ед². Считаем клетки внутри прямоугольника."
            : $"P = 2 × ({exercise.ExampleWidth} + {exercise.ExampleHeight}) = {exercise.Target} ед. Складываем длины всех четырёх сторон.";
        return new($"Один из ответов: {exercise.ExampleWidth} × {exercise.ExampleHeight}", message, "#EDF3FF");
    }
}
