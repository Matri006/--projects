namespace RectangleTrainer.Core.Exercises;

public sealed class ExerciseGenerator
{
    private readonly Random _random;

    public ExerciseGenerator(Random? random = null)
    {
        _random = random ?? new Random();
    }

    public Exercise Create(MeasureKind kind, int? previousTarget = null)
    {
        var options = (from width in Enumerable.Range(2, 7)
                       from height in Enumerable.Range(2, 5)
                       let target = kind == MeasureKind.Area ? width * height : 2 * (width + height)
                       where target != previousTarget && target != (kind == MeasureKind.Area ? 4 : 8)
                       select (width, height, target)).ToArray();
        var option = options[_random.Next(options.Length)];
        return new(Guid.NewGuid(), kind, option.target, option.width, option.height);
    }
}
