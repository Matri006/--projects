using RectangleTrainer.Core.Exercises;
using RectangleTrainer.Core.Geometry;

namespace RectangleTrainer.Core.Training;

/// <summary>Owns the current exercise and the rules for switching training modes.</summary>
public sealed class TrainingSession
{
    private readonly ExerciseGenerator _generator;

    public TrainingSession(ExerciseGenerator? generator = null)
    {
        _generator = generator ?? new ExerciseGenerator();
    }

    public Exercise Exercise { get; private set; } = Exercise.First;
    public GridFigure Figure { get; private set; } = GridFigure.Rectangle(2, 2);
    public StudyMode StudyMode { get; private set; } = StudyMode.Learning;
    public DragMode DragMode { get; private set; } = DragMode.Points;
    public SessionStatistics Statistics { get; } = new();
    public CheckResult? Result { get; private set; }
    public bool IsChecked => Result is not null;
    public bool IsLearning => StudyMode == StudyMode.Learning;
    public bool ShowValues => IsLearning || IsChecked;

    public void SetFigure(GridFigure figure)
    {
        Figure = figure;
        Result = null;
    }

    public void NextExercise(MeasureKind? kind = null)
    {
        MeasureKind next = kind ?? Exercise.Kind;
        int? previousTarget = next == Exercise.Kind ? Exercise.Target : null;
        Exercise = _generator.Create(next, previousTarget);
        ResetFigure();
    }

    public void ChangeStudyMode(StudyMode mode)
    {
        if (mode == StudyMode.Assessment && StudyMode == mode)
            return;

        StudyMode = mode;
        if (IsLearning)
            Result = null;
        else
            // Never reuse an answer that was already revealed during learning.
            NextExercise();
    }

    public void ChangeMeasureKind(MeasureKind kind)
    {
        if (Exercise.Kind != kind)
            NextExercise(kind);
    }

    public void ChangeDragMode(DragMode mode)
    {
        DragMode = mode;
        if (mode == DragMode.Sides && !Figure.IsAxisAligned)
            SetFigure(Figure.AlignToGrid());
    }

    public void ShowExample()
    {
        if (IsLearning)
            SetFigure(GridFigure.Rectangle(Exercise.ExampleWidth, Exercise.ExampleHeight));
    }

    public void ResetFigure() => SetFigure(GridFigure.Rectangle(2, 2));

    public void ResetStatistics()
    {
        Statistics.Reset();
        // An old attempt must not become a new result after resetting statistics.
        NextExercise();
    }

    public void Check(GridFigure figure)
    {
        if (IsChecked)
            return;

        Figure = figure;
        Result = Exercise.Check(figure);
        if (!IsLearning)
            Statistics.Record(Exercise, Result.Correct);
    }
}
