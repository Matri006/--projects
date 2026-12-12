using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using VectorEditor.Core.Editing;
using VectorEditor.Core.Geometry;
using VectorEditor.Desktop.Presentation;

namespace VectorEditor.Desktop.Views;

public partial class MainWindow : Window
{
    private static readonly double[] StrokeWidths = Enumerable.Range(1, 20).Select(width => (double)width).ToArray();
    private readonly EditorSession _session = new();
    private VectorDocument? _listedDocument;
    private ShapeKind? _tool = ShapeKind.Rectangle;
    private ShapeStyle _drawingStyle = ShapeStyle.Default;
    private bool _refreshing;
    private bool _showGrid = true;
    private string? _projectPath;
    private string? _importedName;

    public MainWindow()
    {
        InitializeComponent();
        Board.SelectionChanged += index => Apply(() => _session.Select(index));
        Board.ShapeDrawn += shape => Apply(() => _session.AddShape(shape), "Фигура добавлена");
        Board.ShapeEdited += shape => Apply(() => _session.EditSelected(shape));
        Board.ZoomChanged += RefreshZoom;
        Closing += Window_Closing;

        StatusText.Text = "Новый документ";
        RefreshZoom();
        Refresh();
    }

    private void Refresh()
    {
        _refreshing = true;
        try
        {
            DocumentText.Text = (_projectPath is null ? _importedName ?? "Без названия" : Path.GetFileNameWithoutExtension(_projectPath))
                + (_session.IsModified ? " *" : "");
            RefreshTools();
            RefreshStyle();
            RefreshLayers();
            UndoButton.IsEnabled = _session.CanUndo;
            RedoButton.IsEnabled = _session.CanRedo;
            Board.SetState(_session.Document, _session.SelectedIndex, _tool, _drawingStyle, _showGrid);
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void RefreshTools()
    {
        SetActive(SelectButton, _tool is null);
        SetActive(LineButton, _tool == ShapeKind.Line);
        SetActive(CurveButton, _tool == ShapeKind.Curve);
        SetActive(RectangleButton, _tool == ShapeKind.Rectangle);
        SetActive(EllipseButton, _tool == ShapeKind.Ellipse);
        SetActive(TriangleButton, _tool == ShapeKind.Triangle);
        CanvasHint.Text = _tool switch
        {
            ShapeKind.Curve => "Протяни от начала до конца. Изгиб меняется в режиме выбора.",
            null => "Перетащи фигуру или потяни за маркер.",
            _ => "Зажми кнопку мыши и протяни по холсту.",
        };
    }

    private void RefreshZoom()
    {
        ZoomResetButton.Content = $"{Board.Zoom * 100:0}%";
        ZoomInButton.IsEnabled = Board.CanZoomIn;
        ZoomOutButton.IsEnabled = Board.CanZoomOut;
    }

    private void RefreshStyle()
    {
        VectorShape? selected = _session.SelectedShape;
        ShapeStyle style = _tool is null ? selected?.Style ?? _drawingStyle : _drawingStyle;
        bool enabled = _tool is not null || selected is not null;
        StyleTitle.Text = _tool is null ? "Оформление" : "Стиль фигуры";
        StrokeBox.IsEnabled = WidthBox.IsEnabled = enabled;
        FillBox.IsEnabled = enabled && (_tool ?? selected?.Kind) is not (ShapeKind.Line or ShapeKind.Curve);
        SetColor(StrokeBox, false, style.Stroke);
        SetColor(FillBox, true, style.Fill);
        if (WidthBox.SelectedItem is not double width || width != style.StrokeWidth)
        {
            WidthBox.ItemsSource = StrokeWidths.Contains(style.StrokeWidth) ? StrokeWidths : [.. StrokeWidths, style.StrokeWidth];
            WidthBox.SelectedItem = style.StrokeWidth;
        }
    }

    private void RefreshLayers()
    {
        VectorDocument document = _session.Document;
        int count = document.Shapes.Count;
        int index = _session.SelectedIndex;
        if (document != _listedDocument)
        {
            LayerList.ItemsSource = document.Shapes.Select((shape, i) => new LayerItem(i, shape)).Reverse().ToArray();
            _listedDocument = document;
        }

        LayerList.SelectedIndex = index < 0 ? -1 : count - index - 1;
        ShapeCount.Text = count.ToString();
        EmptyLayers.IsVisible = count == 0;
        RaiseButton.IsEnabled = index >= 0 && index < count - 1;
        LowerButton.IsEnabled = index > 0;
        DeleteButton.IsEnabled = index >= 0;

        VectorShape? selected = _session.SelectedShape;
        SelectionCard.IsVisible = selected is not null;
        if (selected is not null)
        {
            SelectionName.Text = EditorText.ShapeName(selected.Kind);
            SelectionDetails.Text = EditorText.Dimensions(selected);
        }
    }

    private static void SetColor(ComboBox box, bool allowEmpty, string? value)
    {
        if (box.SelectedItem is PaletteColor selected && EditorText.SameColor(selected.Hex, value))
            return;

        PaletteColor[] palette = EditorText.Palette(allowEmpty, value);
        box.ItemsSource = palette;
        box.SelectedItem = palette.First(color => EditorText.SameColor(color.Hex, value));
    }

    private static void SetActive(Button button, bool selected)
    {
        if (selected)
            button.Classes.Add("active");
        else
            button.Classes.Remove("active");
    }

    private void Apply(Action action, string? status = null)
    {
        VectorDocument previous = _session.Document;
        action();
        if (status is not null)
            StatusText.Text = status;
        else if (_session.Document != previous)
            StatusText.Text = _session.IsModified ? "Есть несохранённые изменения" : "Текущая версия сохранена";

        Refresh();
    }

    private void SetTool(ShapeKind? tool)
    {
        _tool = tool;
        Board.Focus();
        Refresh();
    }

    private void Style_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (_refreshing || StrokeBox.SelectedItem is not PaletteColor { Hex: string stroke }
            || FillBox.SelectedItem is not PaletteColor fill || WidthBox.SelectedItem is not double width)
            return;

        if (_tool is not null)
            Apply(() => _drawingStyle = new(stroke, fill.Hex, width));
        else if (_session.SelectedShape is { } selected)
        {
            ShapeStyle style = selected.Style with
            {
                Stroke = stroke,
                Fill = fill.Hex,
                StrokeWidth = width,
                StrokeOpacity = sender == StrokeBox ? 1 : selected.Style.StrokeOpacity,
                FillOpacity = sender == FillBox ? 1 : selected.Style.FillOpacity,
            };
            Apply(() => _session.EditSelected(selected with { Style = style }));
        }
    }

    private void Layer_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (_refreshing || LayerList.SelectedItem is not LayerItem layer)
            return;

        _tool = null;
        Apply(() => _session.Select(layer.Index));
    }

    private void MoveSelection(VectorPoint offset)
    {
        if (_session.SelectedShape is not { } shape)
            return;

        Apply(() => _session.EditSelected(VectorDocument.MoveWithinPage(shape, offset)));
    }

    private void Select_Click(object? sender, RoutedEventArgs e) => SetTool(null);
    private void Line_Click(object? sender, RoutedEventArgs e) => SetTool(ShapeKind.Line);
    private void Curve_Click(object? sender, RoutedEventArgs e) => SetTool(ShapeKind.Curve);
    private void Rectangle_Click(object? sender, RoutedEventArgs e) => SetTool(ShapeKind.Rectangle);
    private void Ellipse_Click(object? sender, RoutedEventArgs e) => SetTool(ShapeKind.Ellipse);
    private void Triangle_Click(object? sender, RoutedEventArgs e) => SetTool(ShapeKind.Triangle);
    private void Undo_Click(object? sender, RoutedEventArgs e) => Apply(_session.Undo);
    private void Redo_Click(object? sender, RoutedEventArgs e) => Apply(_session.Redo);
    private void Delete_Click(object? sender, RoutedEventArgs e) => Apply(_session.DeleteSelected);
    private void Raise_Click(object? sender, RoutedEventArgs e) => Apply(() => _session.ChangeOrder(1));
    private void Lower_Click(object? sender, RoutedEventArgs e) => Apply(() => _session.ChangeOrder(-1));
    private void Grid_Click(object? sender, RoutedEventArgs e) => Apply(() => _showGrid = GridButton.IsChecked == true);
    private void ZoomIn_Click(object? sender, RoutedEventArgs e) => ChangeView(Board.ZoomIn);
    private void ZoomOut_Click(object? sender, RoutedEventArgs e) => ChangeView(Board.ZoomOut);
    private void ZoomReset_Click(object? sender, RoutedEventArgs e) => ChangeView(Board.ResetView);

    private void ChangeView(Action change)
    {
        change();
        Board.Focus();
    }

    protected override async void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || _fileOperation || StrokeBox.IsDropDownOpen || FillBox.IsDropDownOpen || WidthBox.IsDropDownOpen)
            return;

        Action? zoomAction = e.Key switch
        {
            Key.Add or Key.OemPlus => Board.ZoomIn,
            Key.Subtract or Key.OemMinus => Board.ZoomOut,
            Key.D0 or Key.NumPad0 => Board.ResetView,
            _ => null,
        };
        if (zoomAction is not null && (e.KeyModifiers & KeyModifiers.Alt) == 0)
        {
            e.Handled = true;
            zoomAction();
            return;
        }

        bool shortcut = (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        if (shortcut)
            await RunShortcutAsync(e);
        else if ((e.KeyModifiers & KeyModifiers.Alt) == 0 && KeyboardAction(e.Key) is { } action)
        {
            e.Handled = true;
            action();
        }
    }

    private Action? KeyboardAction(Key key) => key switch
    {
        Key.V => () => SetTool(null),
        Key.L => () => SetTool(ShapeKind.Line),
        Key.C => () => SetTool(ShapeKind.Curve),
        Key.R => () => SetTool(ShapeKind.Rectangle),
        Key.E => () => SetTool(ShapeKind.Ellipse),
        Key.T => () => SetTool(ShapeKind.Triangle),
        Key.Delete or Key.Back when _tool is null => () => Apply(_session.DeleteSelected),
        Key.Escape => () =>
        {
            Board.CancelGesture();
            _tool = null;
            Apply(() => _session.Select(-1));
        },
        Key.Left when Board.IsFocused && _tool is null => () => MoveSelection(new(-1, 0)),
        Key.Right when Board.IsFocused && _tool is null => () => MoveSelection(new(1, 0)),
        Key.Up when Board.IsFocused && _tool is null => () => MoveSelection(new(0, -1)),
        Key.Down when Board.IsFocused && _tool is null => () => MoveSelection(new(0, 1)),
        _ => null,
    };

    private async Task RunShortcutAsync(KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.N:
                e.Handled = true;
                await RunFileActionAsync(NewAsync);
                break;
            case Key.O:
                e.Handled = true;
                await RunFileActionAsync(OpenAsync);
                break;
            case Key.S:
                e.Handled = true;
                bool saveAs = (e.KeyModifiers & KeyModifiers.Shift) != 0;
                await RunFileActionAsync(() => SaveAsync(saveAs));
                break;
            case Key.Z:
                e.Handled = true;
                bool redo = (e.KeyModifiers & KeyModifiers.Shift) != 0;
                Apply(redo ? _session.Redo : _session.Undo);
                break;
            case Key.Y:
                e.Handled = true;
                Apply(_session.Redo);
                break;
        }
    }
}
