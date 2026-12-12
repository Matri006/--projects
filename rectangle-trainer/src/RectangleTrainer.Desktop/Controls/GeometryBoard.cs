using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using RectangleTrainer.Core.Geometry;
using RectangleTrainer.Core.Training;

namespace RectangleTrainer.Desktop.Controls;

public sealed class GeometryBoard : Control
{
    private GridFigure _figure = GridFigure.Rectangle(2, 2);
    private DragMode _mode;
    private int? _dragging;
    private int _selected;

    public event EventHandler? FigureChanged;
    public GridFigure Figure => _figure;
    public bool HighlightCorrect { get; set; }

    public DragMode Mode
    {
        get => _mode;
        set
        {
            if (_mode == value)
                return;
            _mode = value;
            _dragging = null;
            InvalidateVisual();
        }
    }

    private BoardLayout Layout => BoardLayout.Create(Bounds.Size);

    public void SetFigure(GridFigure figure)
    {
        _figure = figure;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        BoardRenderer.Render(context, Bounds.Size, _figure, _mode, HighlightCorrect, IsFocused ? _selected : null);
    }

    private int? HitTestHandle(Point position) =>
        BoardHandles.HitTest(BoardHandles.Create(_figure, _mode, Layout), position);

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && e.Pointer.Type != PointerType.Touch)
            return;
        if (HitTestHandle(e.GetPosition(this)) is not int index)
            return;

        _dragging = _selected = index;
        e.Pointer.Capture(this);
        Focus();
        InvalidateVisual();
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        Point position = e.GetPosition(this);
        if (_dragging is int index)
        {
            Edit(index, Layout.ToGrid(position));
            e.Handled = true;
        }
        else
            UpdateCursor(HitTestHandle(position));
    }

    private void UpdateCursor(int? handle)
    {
        StandardCursorType type = handle is null ? StandardCursorType.Arrow
            : _mode == DragMode.Points ? StandardCursorType.SizeAll
            : handle is 0 or 2 ? StandardCursorType.SizeNorthSouth : StandardCursorType.SizeWestEast;
        Cursor = new Cursor(type);
    }

    private void Edit(int index, GridPoint point)
    {
        GridFigure next = _mode == DragMode.Points ? _figure.MovePoint(index, point.X, point.Y)
            : _figure.MoveSide((Side)index, index is 0 or 2 ? point.Y : point.X);
        if (_figure.Points.SequenceEqual(next.Points))
            return;

        _figure = next;
        HighlightCorrect = false;
        InvalidateVisual();
        FigureChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _dragging = null;
        e.Pointer.Capture(null);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _dragging = null;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key is >= Key.D1 and <= Key.D4)
            _selected = e.Key - Key.D1;
        else if (e.Key is Key.Left or Key.Right or Key.Up or Key.Down)
            MoveSelectedHandle(e.Key);
        else
            return;

        e.Handled = true;
        InvalidateVisual();
    }

    private void MoveSelectedHandle(Key key)
    {
        GridPoint position = BoardHandles.Anchor(_figure, _mode, _selected);
        int dx = key == Key.Left ? -1 : key == Key.Right ? 1 : 0;
        int dy = key == Key.Up ? -1 : key == Key.Down ? 1 : 0;
        Edit(_selected, new GridPoint(position.X + dx, position.Y + dy));
    }
}
