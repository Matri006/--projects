using RectangleTrainer.Core.Exercises;

namespace RectangleTrainer.Core.Training;

/// <summary>Only the first assessment attempt for each exercise affects the statistics.</summary>
public sealed class SessionStatistics
{
    private readonly HashSet<Guid> _attempted = [];

    public int Checked => _attempted.Count;
    public int CorrectFirstTry { get; private set; }

    public void Record(Exercise exercise, bool correct)
    {
        if (_attempted.Add(exercise.Id) && correct)
            CorrectFirstTry++;
    }

    public void Reset()
    {
        _attempted.Clear();
        CorrectFirstTry = 0;
    }
}
