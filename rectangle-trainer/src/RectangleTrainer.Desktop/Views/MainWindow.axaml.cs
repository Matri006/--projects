using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using RectangleTrainer.Core.Exercises;
using RectangleTrainer.Core.Training;
using RectangleTrainer.Desktop.Presentation;

namespace RectangleTrainer.Desktop.Views;

public partial class MainWindow : Window
{
    private readonly TrainingSession _session = new();

    public MainWindow()
    {
        InitializeComponent();
        Board.FigureChanged += (_, _) =>
        {
            _session.SetFigure(Board.Figure);
            Refresh();
        };
        Refresh();
    }

    private void Refresh()
    {
        RefreshModes();
        RefreshExercise();
        RefreshMeasurements();
        RefreshFeedback();
        Board.Mode = _session.DragMode;
        Board.HighlightCorrect = _session.Result?.Correct == true;
        Board.SetFigure(_session.Figure);
    }

    private void RefreshModes()
    {
        SetActive(LearnButton, _session.IsLearning);
        SetActive(TestButton, !_session.IsLearning);
        SetActive(AreaButton, _session.Exercise.Kind == MeasureKind.Area);
        SetActive(PerimeterButton, _session.Exercise.Kind == MeasureKind.Perimeter);
        SetActive(PointsButton, _session.DragMode == DragMode.Points);
        SetActive(SidesButton, _session.DragMode == DragMode.Sides);
        ModeDescription.Text = _session.IsLearning
            ? "Ответ и значения фигуры видны сразу. Меняй размеры и наблюдай за формулами."
            : "Построй нужную фигуру. Ответ появится только после проверки.";
        DragDescription.Text = _session.DragMode == DragMode.Points
            ? "Каждая вершина двигается отдельно. Не забудь сохранить четыре прямых угла."
            : "Тяни маркеры посередине сторон. Фигура всегда остаётся прямоугольником.";
    }

    private void RefreshExercise()
    {
        bool area = _session.Exercise.Kind == MeasureKind.Area;
        QuestionTitle.Text = area ? "Построй прямоугольник площадью" : "Построй прямоугольник периметром";
        QuestionSubtitle.Text = "Подходит любой верный вариант размеров.";
        TargetText.Text = $"{_session.Exercise.Target} {(area ? "ед²" : "ед")}";
        StatisticsText.Text = $"Проверено: {_session.Statistics.Checked}  ·  С первого раза: {_session.Statistics.CorrectFirstTry}";
        ShowExampleButton.IsVisible = _session.IsLearning;
        CheckButton.IsEnabled = !_session.IsChecked;
        ShapeStatusText.Text = _session.Figure.IsRectangle ? "Четыре прямых угла" : "Проверь форму фигуры";
        ShapeBadge.Background = Brush.Parse(_session.Figure.IsRectangle ? "#EEF2FC" : "#FFF0DC");
    }

    private void RefreshMeasurements()
    {
        var text = MeasurementText.Create(_session.Figure, _session.ShowValues);
        AreaValue.Text = text.AreaValue;
        PerimeterValue.Text = text.PerimeterValue;
        AreaFormula.Text = text.AreaFormula;
        PerimeterFormula.Text = text.PerimeterFormula;
    }

    private void RefreshFeedback()
    {
        var text = FeedbackText.Create(_session);
        FeedbackTitle.Text = text.Title;
        FeedbackMessage.Text = text.Message;
        FeedbackBorder.Background = Brush.Parse(text.Background);
    }

    private static void SetActive(Button button, bool selected)
    {
        if (selected)
            button.Classes.Add("active");
        else
            button.Classes.Remove("active");
    }

    private void Apply(Action action)
    {
        action();
        Refresh();
    }

    private void Learn_Click(object? sender, RoutedEventArgs e) => Apply(() => _session.ChangeStudyMode(StudyMode.Learning));
    private void Test_Click(object? sender, RoutedEventArgs e) => Apply(() => _session.ChangeStudyMode(StudyMode.Assessment));
    private void Area_Click(object? sender, RoutedEventArgs e) => Apply(() => _session.ChangeMeasureKind(MeasureKind.Area));
    private void Perimeter_Click(object? sender, RoutedEventArgs e) => Apply(() => _session.ChangeMeasureKind(MeasureKind.Perimeter));
    private void Points_Click(object? sender, RoutedEventArgs e) => Apply(() => _session.ChangeDragMode(DragMode.Points));
    private void Sides_Click(object? sender, RoutedEventArgs e) => Apply(() => _session.ChangeDragMode(DragMode.Sides));
    private void Example_Click(object? sender, RoutedEventArgs e) => Apply(_session.ShowExample);
    private void ResetFigure_Click(object? sender, RoutedEventArgs e) => Apply(_session.ResetFigure);
    private void ResetStatistics_Click(object? sender, RoutedEventArgs e) => Apply(_session.ResetStatistics);
    private void Check_Click(object? sender, RoutedEventArgs e) => Apply(() => _session.Check(Board.Figure));
    private void Next_Click(object? sender, RoutedEventArgs e) => Apply(() => _session.NextExercise());

    private async void Help_Click(object? sender, RoutedEventArgs e) => await new HelpWindow().ShowDialog(this);
}
